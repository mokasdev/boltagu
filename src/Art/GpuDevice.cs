using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Boltagu.Art
{
    /// GpuCanvas가 쓰는 장치 하나. 한 번에 한 스레드만 부른다.
    internal interface IGpuDevice : IDisposable
    {
        bool Software { get; }

        /// 장치를 만든 뒤로 그래픽카드 구성이 바뀌었다.
        bool Outdated { get; }

        /// 장치를 잃었으면 GpuLostException을 던진다. viewer는 GpuCanvas.RenderBehind를 본다.
        void Render(object? viewer, byte[] shader, float[] constants, int width, int height, IntPtr target, int stride);
    }

    internal sealed unsafe class GpuDevice : IGpuDevice
    {
        const int MaxShaders = 8;
        const int MaxSurfaces = 6;

        /// 큰 그림을 한 번 뽑은 뒤에 그 메모리를 계속 쥐고 있지 않도록 하는 한도.
        const long MaxPixels = 4 * 1024 * 1024;

        /// 이보다 오래된 그림은 "한 프레임 전"이 아니라 멈추기 전의 그림이라 쓰지 않는다.
        static readonly long Stale = Stopwatch.Frequency / 10;

        static readonly Lazy<byte[]> Triangle = new Lazy<byte[]>(() => GpuShader.Load("GpuTriangle"));

        // 둘 다 가장 최근에 쓴 것이 앞에 있다.
        readonly List<PixelShader> shaders = new List<PixelShader>();
        readonly List<Surface> surfaces = new List<Surface>();

        IntPtr factory;
        IntPtr device;
        IntPtr context;
        IntPtr vertexShader;
        IntPtr constantBuffer;
        int constantBytes;

        public bool Software { get; private set; }

        public bool Outdated => factory != IntPtr.Zero && !GpuNative.IsCurrent(factory);

        GpuDevice() { }

        /// 하드웨어를 먼저 쓰고, 없거나 software가 true면 CPU로 그리는 WARP를 쓴다.
        public static GpuDevice Open(bool software)
        {
            var made = new GpuDevice();
            try
            {
                made.Start(software);
                return made;
            }
            catch
            {
                made.Dispose();
                throw;
            }
        }

        void Start(bool software)
        {
            // 장치를 만드는 사이의 변화도 놓치지 않도록 먼저 만든다.
            GpuNative.CreateFactory(out factory);
            int status = -1;
            if (!software)
            {
                status = GpuNative.CreateDevice(GpuNative.DriverHardware, out device, out context);
                Software = status >= 0 && GpuNative.IsBasicRender(device);
            }
            if (status < 0)
            {
                status = GpuNative.CreateDevice(GpuNative.DriverWarp, out device, out context);
                Software = true;
            }
            if (status < 0) throw new GpuException("그래픽 장치를 만들지 못했습니다", status);

            Check(GpuNative.CreateVertexShader(device, Triangle.Value, out vertexShader), "기본 셰이더를 만들지 못했습니다");
            GpuNative.SetVertexShader(context, vertexShader);
            GpuNative.UseTriangles(context);
        }

        public void Render(object? viewer, byte[] shader, float[] constants, int width, int height, IntPtr target, int stride)
        {
            IntPtr pixelShader = FindShader(shader);
            Surface surface = FindSurface(viewer, width, height);
            FillConstants(constants);

            GpuNative.SetPixelShader(context, pixelShader);
            GpuNative.SetPixelConstants(context, constantBuffer);
            GpuNative.SetViewport(context, new GpuViewport { Width = width, Height = height, MaxDepth = 1 });
            GpuNative.SetTarget(context, surface.View);
            // discard한 픽셀에 지난 그림이 남지 않게 한다.
            GpuNative.ClearTarget(context, surface.View);
            GpuNative.Draw(context, 3);
            if (viewer == null)
            {
                GpuNative.Copy(context, surface.Readback, surface.Texture);
                ReadBack(surface, surface.Readback, target, stride);
                return;
            }

            GpuNative.Copy(context, surface.NextReadback, surface.Texture);
            // 지금 보내 두어야 다음 프레임까지 다 그려진다.
            GpuNative.Flush(context);
            long now = Stopwatch.GetTimestamp();
            bool ready = surface.SentAt != 0 && now - surface.SentAt < Stale;
            ReadBack(surface, ready ? surface.Readback : surface.NextReadback, target, stride);
            surface.Swap(now);
        }

        void ReadBack(Surface surface, IntPtr readback, IntPtr target, int stride)
        {
            Check(GpuNative.Map(context, readback, GpuNative.MapRead, out GpuMapped mapped), "그린 그림을 가져오지 못했습니다");
            try
            {
                byte* from = (byte*)mapped.Data;
                byte* to = (byte*)target;
                long row = surface.Width * 4L;
                for (int y = 0; y < surface.Height; y++)
                {
                    Buffer.MemoryCopy(from, to, row, row);
                    from += mapped.RowPitch;
                    to += stride;
                }
            }
            finally
            {
                GpuNative.Unmap(context, readback);
            }
        }

        void FillConstants(float[] constants)
        {
            int used = constants.Length * sizeof(float);
            int needed = Math.Max(16, (used + 15) / 16 * 16);
            if (needed > constantBytes)
            {
                GpuNative.Release(ref constantBuffer);
                constantBytes = 0;
                var info = new GpuBufferInfo
                {
                    ByteWidth = (uint)needed,
                    Usage = GpuNative.UsageDynamic,
                    BindFlags = GpuNative.BindConstantBuffer,
                    CpuAccess = GpuNative.CpuWrite
                };
                Check(GpuNative.CreateBuffer(device, info, out constantBuffer), "상수 버퍼를 만들지 못했습니다");
                constantBytes = needed;
            }

            Check(GpuNative.Map(context, constantBuffer, GpuNative.MapWriteDiscard, out GpuMapped mapped), "상수 버퍼를 채우지 못했습니다");
            Marshal.Copy(constants, 0, mapped.Data, constants.Length);
            byte* rest = (byte*)mapped.Data;
            for (int i = used; i < constantBytes; i++)
            {
                rest[i] = 0;
            }
            GpuNative.Unmap(context, constantBuffer);
        }

        IntPtr FindShader(byte[] code)
        {
            for (int i = 0; i < shaders.Count; i++)
            {
                PixelShader known = shaders[i];
                if (!Same(known.Code, code)) continue;
                MoveToFront(shaders, i);
                return known.Shader;
            }

            Check(GpuNative.CreatePixelShader(device, code, out IntPtr made), "쓸 수 없는 픽셀 셰이더입니다");
            if (shaders.Count == MaxShaders)
            {
                shaders[MaxShaders - 1].Release();
                shaders.RemoveAt(MaxShaders - 1);
            }
            shaders.Insert(0, new PixelShader((byte[])code.Clone(), made));
            return made;
        }

        /// 컴파일된 셰이더는 앞쪽에 체크섬이 있어 다른 것이면 바로 갈린다.
        static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            fixed (byte* left = a)
            fixed (byte* right = b)
            {
                int i = 0;
                for (; i + 8 <= a.Length; i += 8)
                {
                    if (*(long*)(left + i) != *(long*)(right + i)) return false;
                }
                for (; i < a.Length; i++)
                {
                    if (left[i] != right[i]) return false;
                }
            }
            return true;
        }

        Surface FindSurface(object? viewer, int width, int height)
        {
            for (int i = 0; i < surfaces.Count; i++)
            {
                Surface known = surfaces[i];
                if (known.Width != width || known.Height != height || known.Viewer != viewer) continue;
                MoveToFront(surfaces, i);
                TrimSurfaces();
                return known;
            }

            var made = new Surface(viewer, width, height);
            surfaces.Insert(0, made);
            TrimSurfaces();
            try
            {
                Fill(made);
                return made;
            }
            catch
            {
                surfaces.RemoveAt(0);
                made.Release();
                throw;
            }
        }

        void Fill(Surface surface)
        {
            const string Problem = "그림 버퍼를 만들지 못했습니다";
            var info = new GpuTextureInfo
            {
                Width = (uint)surface.Width,
                Height = (uint)surface.Height,
                MipLevels = 1,
                ArraySize = 1,
                Format = GpuNative.FormatBgra8,
                SampleCount = 1,
                Usage = GpuNative.UsageDefault,
                BindFlags = GpuNative.BindRenderTarget
            };
            Check(GpuNative.CreateTexture(device, info, out surface.Texture), Problem);
            Check(GpuNative.CreateRenderTargetView(device, surface.Texture, out surface.View), Problem);
            info.Usage = GpuNative.UsageStaging;
            info.BindFlags = 0;
            info.CpuAccess = GpuNative.CpuRead;
            Check(GpuNative.CreateTexture(device, info, out surface.Readback), Problem);
            if (surface.Viewer != null)
            {
                Check(GpuNative.CreateTexture(device, info, out surface.NextReadback), Problem);
            }
        }

        void TrimSurfaces()
        {
            long pixels = 0;
            for (int i = 0; i < surfaces.Count; i++)
            {
                pixels += (long)surfaces[i].Width * surfaces[i].Height;
                if (i == 0 || (i < MaxSurfaces && pixels <= MaxPixels)) continue;
                for (int k = surfaces.Count - 1; k >= i; k--)
                {
                    surfaces[k].Release();
                    surfaces.RemoveAt(k);
                }
            }
        }

        static void MoveToFront<T>(List<T> list, int index)
        {
            if (index == 0) return;
            T item = list[index];
            list.RemoveAt(index);
            list.Insert(0, item);
        }

        void Check(int status, string problem)
        {
            if (status >= 0) return;
            // 장치를 잃으면 어느 호출이든 다른 오류로 실패할 수 있어 장치에 다시 묻는다.
            int removed = GpuNative.GetRemovedReason(device);
            if (removed < 0) throw new GpuLostException(removed);
            throw new GpuException(problem, status);
        }

        public void Dispose()
        {
            if (context != IntPtr.Zero)
            {
                GpuNative.ClearState(context);
            }
            foreach (Surface surface in surfaces)
            {
                surface.Release();
            }
            surfaces.Clear();
            foreach (PixelShader shader in shaders)
            {
                shader.Release();
            }
            shaders.Clear();
            GpuNative.Release(ref constantBuffer);
            constantBytes = 0;
            GpuNative.Release(ref vertexShader);
            if (context != IntPtr.Zero)
            {
                // Direct3D는 놓아준 자원을 다음 Flush까지 미뤄 둔다.
                GpuNative.Flush(context);
            }
            GpuNative.Release(ref context);
            GpuNative.Release(ref device);
            GpuNative.Release(ref factory);
        }

        sealed class PixelShader
        {
            public readonly byte[] Code;
            public IntPtr Shader;

            public PixelShader(byte[] code, IntPtr shader)
            {
                Code = code;
                Shader = shader;
            }

            public void Release() => GpuNative.Release(ref Shader);
        }

        sealed class Surface
        {
            public readonly object? Viewer;
            public readonly int Width;
            public readonly int Height;
            public IntPtr Texture;
            public IntPtr View;
            public IntPtr Readback;
            public IntPtr NextReadback;

            public Surface(object? viewer, int width, int height)
            {
                Viewer = viewer;
                Width = width;
                Height = height;
            }

            /// Readback의 그림을 그래픽카드로 보낸 때. 아직 없으면 0이다.
            public long SentAt { get; private set; }

            public void Swap(long sentAt)
            {
                IntPtr sent = NextReadback;
                NextReadback = Readback;
                Readback = sent;
                SentAt = sentAt;
            }

            public void Release()
            {
                GpuNative.Release(ref View);
                GpuNative.Release(ref Texture);
                GpuNative.Release(ref Readback);
                GpuNative.Release(ref NextReadback);
            }
        }
    }
}
