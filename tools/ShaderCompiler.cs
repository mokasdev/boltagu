// compile.ps1이 PowerShell 5.1의 Add-Type으로도 읽으므로 C# 5 문법만 쓴다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Boltagu.Build
{
    public sealed class ShaderMessage
    {
        public string File;
        public int Line;
        public int Column;
        public bool IsError;
        public string Code;
        public string Text;

        public override string ToString()
        {
            return File + "(" + Line + "," + Column + "): " + (IsError ? "error " : "warning ") + Code + ": " + Text;
        }
    }

    public sealed class ShaderResult
    {
        /// 컴파일에 실패하면 null이다.
        public byte[] Bytes;
        public int Instructions;
        public readonly List<ShaderMessage> Messages = new List<ShaderMessage>();
    }

    public static class ShaderCompiler
    {
        const uint FullOptimisation = 1u << 15;

        static readonly Regex Located = new Regex(@"^(?<file>.*)\((?<line>\d+),(?<column>\d+)(-\d+)?\): (?<kind>error|warning) (?<code>\w+): (?<text>.*)$");
        static readonly Regex Unlocated = new Regex(@"^error (?<code>\w+): (?<text>.*)$");
        static readonly Regex Slots = new Regex(@"Approximately (\d+) instruction");

        public static ShaderResult Compile(string path, string profile)
        {
            path = Path.GetFullPath(path);
            var result = new ShaderResult();
            byte[] source = ReadWithoutMark(path);
            using (var includes = new Includes(path))
            {
                IBlob code;
                IBlob errors;
                int status = D3DCompile(source, (UIntPtr)source.Length, Utf8(Path.GetFileName(path)), IntPtr.Zero, includes.Pointer,
                    "main", profile, FullOptimisation, 0, out code, out errors);
                if (errors != null)
                {
                    string log = Encoding.UTF8.GetString(ToArray(errors)).TrimEnd('\0');
                    Marshal.ReleaseComObject(errors);
                    Read(log, path, includes, result);
                }
                if (status < 0)
                {
                    if (!result.Messages.Exists(m => m.IsError)) result.Messages.Add(General(path, "D3DCompile failed: 0x" + status.ToString("X8")));
                    return result;
                }
                result.Bytes = ToArray(code);
                Marshal.ReleaseComObject(code);
            }
            result.Instructions = CountInstructions(result.Bytes);
            return result;
        }

        static void Read(string log, string path, Includes includes, ShaderResult result)
        {
            foreach (string raw in log.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                Match match = Located.Match(line);
                if (!match.Success)
                {
                    // 위치가 없는 줄은 바로 앞 오류를 잇는 설명이거나 파일 전체에 대한 오류다.
                    if (result.Messages.Count > 0) result.Messages[result.Messages.Count - 1].Text += " " + line;
                    else result.Messages.Add(General(path, line));
                    continue;
                }
                result.Messages.Add(new ShaderMessage
                {
                    File = includes.Locate(match.Groups["file"].Value),
                    Line = int.Parse(match.Groups["line"].Value),
                    Column = int.Parse(match.Groups["column"].Value),
                    IsError = match.Groups["kind"].Value == "error",
                    Code = match.Groups["code"].Value,
                    Text = match.Groups["text"].Value
                });
            }
        }

        static ShaderMessage General(string path, string text)
        {
            Match match = Unlocated.Match(text);
            return new ShaderMessage
            {
                File = path,
                Line = 1,
                Column = 1,
                IsError = true,
                Code = match.Success ? match.Groups["code"].Value : "HLSL",
                Text = match.Success ? match.Groups["text"].Value : text
            };
        }

        static int CountInstructions(byte[] bytes)
        {
            IBlob listing;
            if (D3DDisassemble(bytes, (UIntPtr)bytes.Length, 0, null, out listing) < 0) return 0;
            string text = Encoding.UTF8.GetString(ToArray(listing));
            Marshal.ReleaseComObject(listing);
            Match match = Slots.Match(text);
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        /// 컴파일러는 UTF-8 표식(BOM)을 잘못된 글자로 본다.
        static byte[] ReadWithoutMark(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 3 || bytes[0] != 0xEF || bytes[1] != 0xBB || bytes[2] != 0xBF) return bytes;
            byte[] rest = new byte[bytes.Length - 3];
            Array.Copy(bytes, 3, rest, 0, rest.Length);
            return rest;
        }

        static byte[] Utf8(string text)
        {
            return Encoding.UTF8.GetBytes(text + "\0");
        }

        static byte[] ToArray(IBlob blob)
        {
            byte[] bytes = new byte[(int)blob.GetBufferSize()];
            Marshal.Copy(blob.GetBufferPointer(), bytes, 0, bytes.Length);
            return bytes;
        }

        /// 기본 처리기는 경로를 ANSI로 다뤄 한글 폴더에서 깨질 수 있어 #include를 직접 읽어 준다.
        sealed class Includes : IDisposable
        {
            const int Failed = unchecked((int)0x80004005);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            delegate int OpenCall(IntPtr self, int kind, IntPtr name, IntPtr parent, out IntPtr data, out uint size);

            [UnmanagedFunctionPointer(CallingConvention.StdCall)]
            delegate int CloseCall(IntPtr self, IntPtr data);

            readonly string root;
            readonly Dictionary<IntPtr, string> open = new Dictionary<IntPtr, string>();
            readonly Dictionary<string, string> seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            readonly OpenCall openCall;
            readonly CloseCall closeCall;
            public readonly IntPtr Pointer;

            public Includes(string root)
            {
                this.root = root;
                openCall = Open;
                closeCall = Close;
                Pointer = Marshal.AllocHGlobal(IntPtr.Size * 3);
                Marshal.WriteIntPtr(Pointer, 0, IntPtr.Add(Pointer, IntPtr.Size));
                Marshal.WriteIntPtr(Pointer, IntPtr.Size, Marshal.GetFunctionPointerForDelegate(openCall));
                Marshal.WriteIntPtr(Pointer, IntPtr.Size * 2, Marshal.GetFunctionPointerForDelegate(closeCall));
            }

            public string Locate(string reported)
            {
                string full;
                if (seen.TryGetValue(reported, out full)) return full;
                if (seen.TryGetValue(Path.GetFileName(reported), out full)) return full;
                return root;
            }

            int Open(IntPtr self, int kind, IntPtr name, IntPtr parent, out IntPtr data, out uint size)
            {
                data = IntPtr.Zero;
                size = 0;
                try
                {
                    string wanted = ReadText(name);
                    string from;
                    if (!open.TryGetValue(parent, out from)) from = root;
                    string full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(from), wanted));
                    if (!File.Exists(full)) return Failed;
                    byte[] bytes = ReadWithoutMark(full);
                    data = Marshal.AllocHGlobal(Math.Max(1, bytes.Length));
                    Marshal.Copy(bytes, 0, data, bytes.Length);
                    size = (uint)bytes.Length;
                    open[data] = full;
                    seen[wanted] = full;
                    seen[Path.GetFileName(wanted)] = full;
                    return 0;
                }
                catch (Exception)
                {
                    return Failed;
                }
            }

            int Close(IntPtr self, IntPtr data)
            {
                open.Remove(data);
                Marshal.FreeHGlobal(data);
                return 0;
            }

            static string ReadText(IntPtr text)
            {
                var bytes = new List<byte>();
                for (int i = 0; ; i++)
                {
                    byte b = Marshal.ReadByte(text, i);
                    if (b == 0) return Encoding.UTF8.GetString(bytes.ToArray());
                    bytes.Add(b);
                }
            }

            public void Dispose()
            {
                Marshal.FreeHGlobal(Pointer);
                GC.KeepAlive(openCall);
                GC.KeepAlive(closeCall);
            }
        }

        [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IBlob
        {
            [PreserveSig]
            IntPtr GetBufferPointer();

            [PreserveSig]
            UIntPtr GetBufferSize();
        }

        [DllImport("d3dcompiler_47.dll")]
        static extern int D3DCompile(byte[] source, UIntPtr size, byte[] name, IntPtr defines, IntPtr include,
            [MarshalAs(UnmanagedType.LPStr)] string entry, [MarshalAs(UnmanagedType.LPStr)] string target,
            uint flags, uint effectFlags, out IBlob code, out IBlob errors);

        [DllImport("d3dcompiler_47.dll")]
        static extern int D3DDisassemble(byte[] code, UIntPtr size, uint flags, byte[] comments, out IBlob listing);
    }

#if !SCRIPT
    /// 빌드가 부르는 작업. Boltagu.csproj의 CompileShaders를 본다.
    public sealed class CompileShader : Microsoft.Build.Utilities.Task
    {
        [Microsoft.Build.Framework.Required]
        public string Source { get; set; }

        [Microsoft.Build.Framework.Required]
        public string Profile { get; set; }

        [Microsoft.Build.Framework.Required]
        public string Output { get; set; }

        public override bool Execute()
        {
            ShaderResult result = ShaderCompiler.Compile(Source, Profile);
            foreach (ShaderMessage m in result.Messages)
            {
                if (m.IsError) Log.LogError(null, m.Code, null, m.File, m.Line, m.Column, 0, 0, "{0}", m.Text);
                else Log.LogWarning(null, m.Code, null, m.File, m.Line, m.Column, 0, 0, "{0}", m.Text);
            }
            if (result.Bytes == null) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            File.WriteAllBytes(Output, result.Bytes);
            Log.LogMessage(Microsoft.Build.Framework.MessageImportance.High, "{0}: {1} instructions", Path.GetFileName(Source), result.Instructions);
            return true;
        }
    }
#endif
}
