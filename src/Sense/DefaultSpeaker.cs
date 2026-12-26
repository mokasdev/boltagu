using System;
using System.Runtime.InteropServices;

namespace Boltagu.Sense
{
    /// 기본 재생 장치의 음량 막대. 소리의 크기만 나오고 내용은 나오지 않는다.
    sealed class DefaultSpeaker : IPeakSource
    {
        const int Render = 0;
        const int Multimedia = 1;
        const int InProcess = 1;

        readonly IMMDeviceEnumerator devices;
        IMMDevice? device;
        IAudioMeterInformation? meter;
        string id = "";

        DefaultSpeaker(IMMDeviceEnumerator devices)
        {
            this.devices = devices;
        }

        /// 재생 장치가 없으면 null.
        public static IPeakSource? Open()
        {
            IMMDeviceEnumerator devices;
            try
            {
                devices = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            }
            catch (Exception e) when (e is COMException || e is InvalidCastException)
            {
                return null;
            }
            var speaker = new DefaultSpeaker(devices);
            if (speaker.Connect()) return speaker;
            speaker.Dispose();
            return null;
        }

        bool Connect()
        {
            if (devices.GetDefaultAudioEndpoint(Render, Multimedia, out device) < 0 || device == null) return false;
            if (device.GetId(out id) < 0) return false;
            var wanted = typeof(IAudioMeterInformation).GUID;
            if (device.Activate(ref wanted, InProcess, IntPtr.Zero, out var found) < 0) return false;
            meter = found as IAudioMeterInformation;
            return meter != null;
        }

        public float Peak()
        {
            return meter != null && meter.GetPeakValue(out var peak) >= 0 ? peak : -1;
        }

        public bool IsDefault()
        {
            if (devices.GetDefaultAudioEndpoint(Render, Multimedia, out var current) < 0 || current == null) return false;
            try
            {
                return current.GetId(out var currentId) >= 0 && currentId == id;
            }
            finally
            {
                Marshal.ReleaseComObject(current);
            }
        }

        public void Dispose()
        {
            if (meter != null) Marshal.ReleaseComObject(meter);
            if (device != null) Marshal.ReleaseComObject(device);
            Marshal.ReleaseComObject(devices);
            meter = null;
            device = null;
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumerator
        {
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int states, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice? device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid wanted, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object? found);
            [PreserveSig] int OpenPropertyStore(int access, out IntPtr store);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float peak);
        }
    }
}
