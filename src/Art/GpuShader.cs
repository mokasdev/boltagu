using System;
using System.Collections.Concurrent;
using System.IO;

namespace Boltagu.Art
{
    /// 빌드할 때 컴파일해 exe에 넣어 둔 셰이더.
    internal static class GpuShader
    {
        static readonly ConcurrentDictionary<string, byte[]> Known = new ConcurrentDictionary<string, byte[]>();

        /// Art 폴더의 "<name>.hlsl"을 컴파일한 결과. 늘 같은 배열을 주므로 매 프레임 불러도 되고, 내용을 고치면 안 된다.
        public static byte[] Load(string name) => Known.GetOrAdd(name, Read);

        static byte[] Read(string name)
        {
            using Stream? stream = typeof(GpuShader).Assembly.GetManifestResourceStream(name + ".cso");
            if (stream == null) throw new ArgumentException("exe에 없는 셰이더: " + name, nameof(name));
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
