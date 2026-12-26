using System;
using System.Threading;

namespace Boltagu.Art
{
    /// 그림을 그릴 수 없다. 장치를 잃은 것은 안에서 되살리므로 여기까지 오면 다시 해도 소용없을 때가 많다.
    internal class GpuException : Exception
    {
        public GpuException(string message, int status) : base(message + " (0x" + status.ToString("X8") + ")") => HResult = status;

        public GpuException(string message, Exception? cause = null) : base(message, cause) { }
    }

    /// 드라이버 갱신이나 재설정으로 장치가 사라졌다. GpuCanvas 밖으로는 나가지 않는다.
    internal sealed class GpuLostException : GpuException
    {
        public GpuLostException(int status) : base("그래픽 장치를 잃었습니다", status) { }
    }

    /// 픽셀 셰이더 하나로 그림 한 장을 그려 메모리로 가져온다. 여러 스레드에서 불러도 된다.
    internal sealed class GpuCanvas : IDisposable
    {
        public const int MaxSide = 4096;

        /// 상수 버퍼 하나는 64KB까지다.
        public const int MaxConstants = 16384;

        /// 새 하드웨어 장치로 한 번 더 해 보고, 그래도 잃으면 마지막은 CPU로 그린다.
        const int LastAttempt = 2;

        public static GpuCanvas Shared { get; } = new GpuCanvas();

        readonly object gate = new object();
        readonly bool softwareOnly;
        readonly Func<bool, IGpuDevice> open;
        IGpuDevice? device;
        bool closed;
        volatile bool software;

        public GpuCanvas(bool softwareOnly = false) : this(softwareOnly, GpuDevice.Open) { }

        /// open은 장치를 새로 만든다. 인자가 true면 CPU로 그리는 장치여야 한다.
        internal GpuCanvas(bool softwareOnly, Func<bool, IGpuDevice> open)
        {
            this.softwareOnly = softwareOnly;
            this.open = open;
            AppDomain.CurrentDomain.ProcessExit += OnExit;
        }

        /// 그래픽카드를 쓰지 못해 CPU로 그리고 있다. 처음 그린 뒤에 정해진다.
        public bool Software => software;

        /// shader는 컴파일된 픽셀 셰이더(ps_5_0 이하), constants는 b0 상수 버퍼의 내용이다.
        /// 셰이더가 돌려준 색을 그대로 적으므로 알파는 셰이더가 미리 곱해 두어야 한다.
        /// 결과는 BGRA이고 맨 윗줄부터다. 줄마다 width * 4바이트만 쓰고 stride의 남는 자리는 건드리지 않는다.
        /// 그릴 수 없으면 GpuException을 던지고, 그때 target은 그대로다.
        public void Render(byte[] shader, float[] constants, int width, int height, IntPtr target, int stride)
            => Paint(null, shader, constants, width, height, target, stride);

        /// 계속 움직이는 그림용. 그래픽카드를 기다리지 않도록 이번 그림은 보내만 두고 바로 앞에 보낸 그림을 받는다.
        /// viewer는 보는 쪽마다 하나씩 정한 물건(대개 this)이고, 크기와 함께 앞 그림을 찾는 데 쓴다.
        /// 앞 그림이 없거나 0.1초 넘게 지났으면 Render처럼 이번 그림을 기다려 받는다.
        /// 움직임을 멈출 때 마지막 모습까지 맞추려면 끝에 Render를 한 번 부른다.
        public void RenderBehind(object viewer, byte[] shader, float[] constants, int width, int height, IntPtr target, int stride)
        {
            if (viewer == null) throw new ArgumentNullException(nameof(viewer));
            Paint(viewer, shader, constants, width, height, target, stride);
        }

        void Paint(object? viewer, byte[] shader, float[] constants, int width, int height, IntPtr target, int stride)
        {
            if (shader == null) throw new ArgumentNullException(nameof(shader));
            if (constants == null) throw new ArgumentNullException(nameof(constants));
            if (constants.Length > MaxConstants) throw new ArgumentOutOfRangeException(nameof(constants));
            if (width < 1 || width > MaxSide) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 1 || height > MaxSide) throw new ArgumentOutOfRangeException(nameof(height));
            if (target == IntPtr.Zero) throw new ArgumentNullException(nameof(target));
            if (stride < width * 4) throw new ArgumentOutOfRangeException(nameof(stride));
            if (shader.Length == 0) throw new GpuException("셰이더가 비어 있습니다");

            lock (gate)
            {
                // CPU로 그리던 중에 그래픽카드가 생기거나 돌아오면 다시 하드웨어부터 해 본다.
                if (!softwareOnly && software && device != null && device.Outdated) Drop();

                for (int attempt = 0; ; attempt++)
                {
                    if (closed) throw new GpuException("이미 정리한 캔버스입니다");
                    try
                    {
                        if (device == null)
                        {
                            device = open(softwareOnly || attempt == LastAttempt);
                            software = device.Software;
                        }
                        device.Render(viewer, shader, constants, width, height, target, stride);
                        return;
                    }
                    catch (GpuLostException lost)
                    {
                        Drop();
                        if (attempt == LastAttempt) throw new GpuException("그래픽 장치를 되살리지 못했습니다", lost);
                    }
                }
            }
        }

        void Drop()
        {
            device?.Dispose();
            device = null;
        }

        public void Dispose()
        {
            AppDomain.CurrentDomain.ProcessExit -= OnExit;
            lock (gate)
            {
                closed = true;
                Drop();
            }
        }

        void OnExit(object? sender, EventArgs e)
        {
            // .NET Framework는 종료 처리에 2초만 준다. 다른 스레드가 아직 그리는 중이면 정리는 Windows에 맡긴다.
            if (!Monitor.TryEnter(gate, 1000)) return;
            try
            {
                closed = true;
                Drop();
            }
            finally
            {
                Monitor.Exit(gate);
            }
        }
    }
}
