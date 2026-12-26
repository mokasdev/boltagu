using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Boltagu.Art;
using Xunit;

namespace Boltagu.Tests
{
    public class GpuCanvasTests
    {
        const string Plain = @"
            cbuffer Given : register(b0) { float4 color; };
            float4 main(float4 at : SV_Position) : SV_Target { return color; }";

        /// 빨강은 열 번호, 초록은 줄 번호.
        const string Places = @"
            float4 main(float4 at : SV_Position) : SV_Target { return float4(floor(at.xy) / 255, 0, 1); }";

        const string Tail = @"
            cbuffer Given : register(b0) { float4 first; float4 second; float4 third; };
            float4 main(float4 at : SV_Position) : SV_Target { return at.x < 1 ? second : third; }";

        const string Holes = @"
            float4 main(float4 at : SV_Position) : SV_Target { if (at.x > 2) discard; return 1; }";

        const string Curves = @"
            cbuffer Given : register(b0) { float4 light; };
            float4 main(float4 at : SV_Position) : SV_Target
            {
                float2 p = (at.xy - 60) / 50;
                float d = length(p);
                float3 n = float3(p, sqrt(saturate(1 - d * d)));
                float a = saturate((1 - d) * 25);
                return float4((0.2 + 0.8 * saturate(dot(n, normalize(light.xyz)))) * a * float3(1, 0.7, 0.4), a);
            }";

        static byte[] Draw(GpuCanvas canvas, byte[] shader, float[] constants, int width, int height, int stride)
        {
            var pixels = new byte[stride * height];
            GCHandle held = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try
            {
                canvas.Render(shader, constants, width, height, held.AddrOfPinnedObject(), stride);
            }
            finally
            {
                held.Free();
            }
            return pixels;
        }

        static byte[] Draw(GpuCanvas canvas, string source, float[] constants, int width, int height)
            => Draw(canvas, GpuTestShader.Compile(source), constants, width, height, width * 4);

        static void CheckPlaces(byte[] pixels, int width, int height, int stride)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int i = y * stride + x * 4;
                    if (pixels[i] == 0 && pixels[i + 1] == Math.Min(y, 255) && pixels[i + 2] == Math.Min(x, 255) && pixels[i + 3] == 255) continue;
                    Assert.Fail($"{width}x{height}의 ({x},{y}): B{pixels[i]} G{pixels[i + 1]} R{pixels[i + 2]} A{pixels[i + 3]}");
                }
            }
        }

        [Fact]
        public void 셰이더가_준_색과_알파를_그대로_BGRA로_적는다()
        {
            byte[] pixels = Draw(GpuCanvas.Shared, Plain, new[] { 0.4f, 0.2f, 0.0f, 0.6f }, 3, 2);
            for (int i = 0; i < pixels.Length; i += 4)
            {
                Assert.Equal(new byte[] { 0, 51, 102, 153 }, new[] { pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3] });
            }
        }

        [Fact]
        public void 맨_윗줄_왼쪽부터_적는다()
        {
            CheckPlaces(Draw(GpuCanvas.Shared, Places, new float[0], 200, 120), 200, 120, 800);
        }

        [Fact]
        public void 줄_끝의_남는_자리는_건드리지_않는다()
        {
            const int Width = 13;
            const int Height = 7;
            const int Stride = Width * 4 + 20;
            byte[] shader = GpuTestShader.Compile(Places);
            var pixels = new byte[Stride * Height + 64];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = 0xCD;
            }
            GCHandle held = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            GpuCanvas.Shared.Render(shader, new float[0], Width, Height, held.AddrOfPinnedObject(), Stride);
            held.Free();

            CheckPlaces(pixels, Width, Height, Stride);
            for (int i = 0; i < pixels.Length; i++)
            {
                bool inside = i < Stride * Height && i % Stride < Width * 4;
                if (!inside) Assert.Equal(0xCD, pixels[i]);
            }
        }

        [Fact]
        public void 상수는_16바이트로_올리고_모자란_자리는_0이다()
        {
            byte[] shader = GpuTestShader.Compile(Tail);
            using var canvas = new GpuCanvas();
            var full = new float[] { 0, 0, 0, 0, 1, 0, 0, 1, 1, 1, 1, 1 };
            Assert.Equal(new byte[] { 0, 0, 255, 255, 255, 255, 255, 255 }, Draw(canvas, shader, full, 2, 1, 8));
            var cut = new float[] { 0, 0, 0, 0, 0, 1 };
            Assert.Equal(new byte[] { 0, 255, 0, 0, 0, 0, 0, 0 }, Draw(canvas, shader, cut, 2, 1, 8));
        }

        [Fact]
        public void 버린_픽셀은_투명하다()
        {
            Draw(GpuCanvas.Shared, Plain, new float[] { 1, 1, 1, 1 }, 5, 1);
            byte[] pixels = Draw(GpuCanvas.Shared, Holes, new float[0], 5, 1);
            Assert.Equal(new byte[] { 255, 255, 255, 255, 255, 255, 255, 255, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, pixels);
        }

        [Fact]
        public void 여러_크기를_번갈아_그린다()
        {
            byte[] shader = GpuTestShader.Compile(Places);
            using var canvas = new GpuCanvas();
            for (int round = 0; round < 3; round++)
            {
                foreach (int side in new[] { 1, 16, 33, 64, 100, 129, 200, 255 })
                {
                    CheckPlaces(Draw(canvas, shader, new float[0], side, side + 1, side * 4), side, side + 1, side * 4);
                }
            }
        }

        [Fact]
        public void 가장_큰_그림도_그린_뒤에_작은_그림이_된다()
        {
            byte[] shader = GpuTestShader.Compile(Places);
            using var canvas = new GpuCanvas();
            CheckPlaces(Draw(canvas, shader, new float[0], 4096, 4096, 16384), 4096, 4096, 16384);
            CheckPlaces(Draw(canvas, shader, new float[0], 30, 20, 120), 30, 20, 120);
        }

        [Fact]
        public void 셰이더를_많이_바꿔도_제_것으로_그린다()
        {
            var shaders = new List<byte[]>();
            for (int i = 0; i < 12; i++)
            {
                shaders.Add(GpuTestShader.Compile("float4 main() : SV_Target { return float4(0, 0, " + i + " / 255.0, 1); }"));
            }
            using var canvas = new GpuCanvas();
            for (int round = 0; round < 2; round++)
            {
                for (int i = 0; i < shaders.Count; i++)
                {
                    Assert.Equal(new byte[] { (byte)i, 0, 0, 255 }, Draw(canvas, shaders[i], new float[0], 1, 1, 4));
                }
            }
        }

        [Fact]
        public void 여러_스레드가_함께_그려도_섞이지_않는다()
        {
            byte[] plain = GpuTestShader.Compile(Plain);
            byte[] places = GpuTestShader.Compile(Places);
            using var canvas = new GpuCanvas();
            Parallel.For(0, 400, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
            {
                int side = 20 + i % 9;
                if (i % 2 == 0)
                {
                    CheckPlaces(Draw(canvas, places, new float[0], side, side, side * 4), side, side, side * 4);
                    return;
                }
                byte shade = (byte)(i % 256);
                foreach (byte value in Draw(canvas, plain, new[] { shade / 255f, shade / 255f, shade / 255f, shade / 255f }, side, side, side * 4))
                {
                    Assert.Equal(shade, value);
                }
            });
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void 망가진_셰이더는_알기_쉬운_오류를_내고_다음_그림은_된다(bool software)
        {
            byte[] good = GpuTestShader.Compile(Plain);
            byte[] flipped = (byte[])good.Clone();
            flipped[flipped.Length - 9] ^= 0x55;
            byte[] cut = new byte[good.Length / 2];
            Array.Copy(good, cut, cut.Length);
            byte[] noise = new byte[500];
            new Random(1).NextBytes(noise);
            byte[] otherKind = GpuShader.Load("GpuTriangle");

            using var canvas = new GpuCanvas(software);
            foreach (byte[] bad in new[] { new byte[0], new byte[] { 1 }, noise, cut, flipped, otherKind })
            {
                Assert.IsType<GpuException>(Record.Exception(() => Draw(canvas, bad, new float[4], 4, 4, 16)));
            }
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, Draw(canvas, good, new float[] { 1, 1, 1, 1 }, 1, 1, 4));
        }

        [Fact]
        public void CPU로_그려도_같은_그림이다()
        {
            byte[] shader = GpuTestShader.Compile(Curves);
            using var warp = new GpuCanvas(softwareOnly: true);
            var light = new[] { -0.4f, -0.6f, 0.7f };
            byte[] slow = Draw(warp, shader, light, 120, 110, 480);
            byte[] fast = Draw(GpuCanvas.Shared, shader, light, 120, 110, 480);
            Assert.True(warp.Software);
            Assert.Equal(255, fast[60 * 480 + 60 * 4 + 3]);
            for (int i = 0; i < fast.Length; i++)
            {
                Assert.InRange(slow[i] - fast[i], -2, 2);
            }
        }

        static byte Shade(GpuCanvas canvas, object? viewer, byte[] shader, byte shade)
        {
            float value = shade / 255f;
            var pixel = new byte[4 * 40 * 40];
            GCHandle held = GCHandle.Alloc(pixel, GCHandleType.Pinned);
            var color = new[] { value, value, value, value };
            if (viewer == null) canvas.Render(shader, color, 40, 40, held.AddrOfPinnedObject(), 160);
            else canvas.RenderBehind(viewer, shader, color, 40, 40, held.AddrOfPinnedObject(), 160);
            held.Free();
            return pixel[pixel.Length - 1];
        }

        [Fact]
        public void 한_프레임_늦게_받아도_보는_쪽끼리_섞이지_않는다()
        {
            byte[] shader = GpuTestShader.Compile(Plain);
            using var canvas = new GpuCanvas();
            var pet = new object();
            var preview = new object();
            Shade(canvas, pet, shader, 1);
            Shade(canvas, preview, shader, 101);
            // 다른 시험 때문에 0.1초 넘게 밀리면 이번 그림이 나오는 것도 맞다.
            for (byte i = 2; i < 60; i++)
            {
                Assert.InRange(Shade(canvas, pet, shader, i), i - 1, i);
                Assert.InRange(Shade(canvas, preview, shader, (byte)(100 + i)), 99 + i, 100 + i);
                Assert.Equal(200, Shade(canvas, null, shader, 200));
            }
        }

        [Fact]
        public void 한참_쉬었다_그리면_지난_그림이_나오지_않는다()
        {
            byte[] shader = GpuTestShader.Compile(Plain);
            using var canvas = new GpuCanvas();
            Assert.Equal(10, Shade(canvas, this, shader, 10));
            Shade(canvas, this, shader, 20);
            Thread.Sleep(150);
            Assert.Equal(30, Shade(canvas, this, shader, 30));
        }

        [Fact]
        public void 잘못된_크기는_받지_않는다()
        {
            byte[] shader = GpuTestShader.Compile(Plain);
            IntPtr anywhere = new IntPtr(16);
            Assert.Throws<ArgumentOutOfRangeException>(() => GpuCanvas.Shared.Render(shader, new float[4], 0, 1, anywhere, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => GpuCanvas.Shared.Render(shader, new float[4], 1, 4097, anywhere, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => GpuCanvas.Shared.Render(shader, new float[4], 2, 1, anywhere, 7));
            Assert.Throws<ArgumentNullException>(() => GpuCanvas.Shared.Render(shader, new float[4], 1, 1, IntPtr.Zero, 4));
        }

        [Fact]
        public void 정리한_뒤에는_알기_쉬운_오류를_낸다()
        {
            byte[] shader = GpuTestShader.Compile(Plain);
            var canvas = new GpuCanvas();
            Draw(canvas, shader, new float[4], 2, 2, 8);
            canvas.Dispose();
            canvas.Dispose();
            Assert.Throws<GpuException>(() => Draw(canvas, shader, new float[4], 2, 2, 8));
        }
    }

    /// 시험용 셰이더는 앱에 넣지 않고 그 자리에서 컴파일한다.
    internal static class GpuTestShader
    {
        public static byte[] Compile(string source)
        {
            byte[] text = Encoding.UTF8.GetBytes(source);
            int status = D3DCompile(text, (UIntPtr)text.Length, null, IntPtr.Zero, IntPtr.Zero, "main", "ps_5_0", 0, 0, out IBlob code, out IBlob errors);
            if (status < 0) throw new InvalidOperationException(Marshal.PtrToStringAnsi(errors.GetBufferPointer()));
            var bytes = new byte[(int)code.GetBufferSize()];
            Marshal.Copy(code.GetBufferPointer(), bytes, 0, bytes.Length);
            return bytes;
        }

        [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IBlob
        {
            [PreserveSig]
            IntPtr GetBufferPointer();

            [PreserveSig]
            UIntPtr GetBufferSize();
        }

        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        static extern int D3DCompile(byte[] source, UIntPtr size, string? name, IntPtr defines, IntPtr include,
            string entry, string target, uint flags, uint effectFlags, out IBlob code, out IBlob errors);
    }
}
