using System;
using System.Collections.Generic;
using Boltagu.Art;
using Xunit;

namespace Boltagu.Tests
{
    /// 진짜 그래픽카드를 멈추면 화면 전체가 깜박이므로 가짜 장치로 되살리는 순서만 본다.
    public class GpuRecoveryTests
    {
        const int Removed = unchecked((int)0x887A0005);

        sealed class FakeDevice : IGpuDevice
        {
            public bool Software { get; set; }
            public bool Outdated { get; set; }
            public bool Lost;
            public bool Disposed;
            public int Drawn;

            public void Render(object? viewer, byte[] shader, float[] constants, int width, int height, IntPtr target, int stride)
            {
                Assert.False(Disposed);
                if (Lost) throw new GpuLostException(Removed);
                Drawn++;
            }

            public void Dispose() => Disposed = true;
        }

        readonly List<FakeDevice> made = new List<FakeDevice>();
        int lostFromStart;

        FakeDevice Open(bool software)
        {
            var device = new FakeDevice { Software = software, Lost = made.Count < lostFromStart };
            made.Add(device);
            return device;
        }

        static void Draw(GpuCanvas canvas) => canvas.Render(new byte[1], new float[0], 1, 1, new IntPtr(16), 4);

        [Fact]
        public void 장치를_잃으면_새로_만들어_같은_그림을_다시_그린다()
        {
            using var canvas = new GpuCanvas(false, Open);
            Draw(canvas);
            made[0].Lost = true;
            Draw(canvas);
            Assert.Equal(2, made.Count);
            Assert.True(made[0].Disposed);
            Assert.Equal(1, made[1].Drawn);
            Assert.False(canvas.Software);
        }

        [Fact]
        public void 하드웨어를_거듭_잃으면_CPU로_그린다()
        {
            lostFromStart = 2;
            using var canvas = new GpuCanvas(false, Open);
            Draw(canvas);
            Assert.Equal(3, made.Count);
            Assert.True(canvas.Software);
        }

        [Fact]
        public void CPU로_그리다가_그래픽카드가_돌아오면_다시_쓴다()
        {
            lostFromStart = 2;
            using var canvas = new GpuCanvas(false, Open);
            Draw(canvas);
            Draw(canvas);
            Assert.Equal(3, made.Count);
            made[2].Outdated = true;
            Draw(canvas);
            Assert.Equal(4, made.Count);
            Assert.False(canvas.Software);
        }

        [Fact]
        public void 끝내_안_되면_한_가지_오류를_내고_다음에_다시_해_본다()
        {
            lostFromStart = 3;
            using var canvas = new GpuCanvas(false, Open);
            Assert.IsType<GpuException>(Record.Exception(() => Draw(canvas)));
            Assert.All(made, device => Assert.True(device.Disposed));
            Draw(canvas);
            Assert.Equal(1, made[3].Drawn);
        }
    }
}
