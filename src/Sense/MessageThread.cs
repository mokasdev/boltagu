using System;
using System.Threading;
using System.Windows.Threading;

namespace Boltagu.Sense
{
    /// 보이지 않는 창 하나와 그 메시지를 도맡는 스레드.
    /// 막히거나 쏟아지는 메시지가 UI 스레드에 닿지 않게 한다.
    sealed class MessageThread : IDisposable
    {
        const uint Quit = Native.WM_APP;

        readonly Action<IntPtr> started;
        readonly Action<Native.MSG> received;
        readonly Action<IntPtr> stopping;
        readonly ManualResetEventSlim ready = new ManualResetEventSlim();
        readonly Thread thread;

        public IntPtr Window { get; private set; }

        public MessageThread(string name, Action<IntPtr> started, Action<Native.MSG> received, Action<IntPtr> stopping)
        {
            this.started = started;
            this.received = received;
            this.stopping = stopping;
            thread = new Thread(Run) { Name = name, IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            ready.Wait();
        }

        public void Post(uint message)
        {
            Native.PostMessageW(Window, message, IntPtr.Zero, IntPtr.Zero);
        }

        void Run()
        {
            Window = CreateHiddenWindow();
            if (Window == IntPtr.Zero)
            {
                ready.Set();
                return;
            }
            started(Window);
            ready.Set();
            while (Native.GetMessageW(out var message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.Window == Window)
                {
                    if (message.Message == Quit) break;
                    received(message);
                }
                Native.DispatchMessageW(ref message);
            }
            stopping(Window);
            Native.DestroyWindow(Window);
            // 그림을 풀면 WPF가 이 스레드에 디스패처를 만들어 두므로 함께 치운다.
            Dispatcher.FromThread(Thread.CurrentThread)?.InvokeShutdown();
        }

        public static IntPtr CreateHiddenWindow()
        {
            return Native.CreateWindowExW(0, "STATIC", null, 0, 0, 0, 0, 0,
                Native.HWND_MESSAGE, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        }

        public void Dispose()
        {
            if (!thread.IsAlive) return;
            Post(Quit);
            // 다른 프로그램이 클립보드 내용을 늦게 내주면 멈춰 있을 수 있어 끝까지 기다리지 않는다.
            thread.Join(500);
        }
    }
}
