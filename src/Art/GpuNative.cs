using System;
using System.Runtime.InteropServices;

namespace Boltagu.Art
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct GpuTextureInfo
    {
        public uint Width;
        public uint Height;
        public uint MipLevels;
        public uint ArraySize;
        public uint Format;
        public uint SampleCount;
        public uint SampleQuality;
        public uint Usage;
        public uint BindFlags;
        public uint CpuAccess;
        public uint MiscFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GpuBufferInfo
    {
        public uint ByteWidth;
        public uint Usage;
        public uint BindFlags;
        public uint CpuAccess;
        public uint MiscFlags;
        public uint StructureStride;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GpuViewport
    {
        public float Left;
        public float Top;
        public float Width;
        public float Height;
        public float MinDepth;
        public float MaxDepth;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GpuMapped
    {
        public IntPtr Data;
        public uint RowPitch;
        public uint DepthPitch;
    }

    /// Direct3D 11 호출. 숫자는 d3d11.h와 dxgi.h에 적힌 함수표의 자리다.
    /// RCW는 스레드 아파트와 종료 시점의 정리 순서에 얽혀서 포인터로 직접 부른다.
    internal static unsafe class GpuNative
    {
        public const int DriverHardware = 1;
        public const int DriverWarp = 5;
        public const uint FormatBgra8 = 87;
        public const uint UsageDefault = 0;
        public const uint UsageDynamic = 2;
        public const uint UsageStaging = 3;
        public const uint BindConstantBuffer = 0x4;
        public const uint BindRenderTarget = 0x20;
        public const uint CpuWrite = 0x10000;
        public const uint CpuRead = 0x20000;
        public const uint MapRead = 1;
        public const uint MapWriteDiscard = 4;

        const uint FeatureLevel11 = 0xb000;
        const uint BgraSupport = 0x20;
        const uint SdkVersion = 7;
        const uint TriangleList = 4;
        const uint MicrosoftVendor = 0x1414;
        const uint BasicRenderDevice = 0x8c;

        static readonly Guid DxgiDevice = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
        static readonly Guid DxgiFactory1 = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");

        [DllImport("d3d11.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int D3D11CreateDevice(IntPtr adapter, int driver, IntPtr software, uint flags, uint* levels, uint levelCount,
            uint sdk, out IntPtr device, IntPtr level, out IntPtr context);

        [DllImport("dxgi.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int CreateDXGIFactory1(ref Guid kind, out IntPtr factory);

        static void* Slot(IntPtr self, int index) => (*(void***)self)[index];

        public static int CreateDevice(int driver, out IntPtr device, out IntPtr context)
        {
            uint level = FeatureLevel11;
            return D3D11CreateDevice(IntPtr.Zero, driver, IntPtr.Zero, BgraSupport, &level, 1, SdkVersion, out device, IntPtr.Zero, out context);
        }

        public static int CreateFactory(out IntPtr factory)
        {
            Guid kind = DxgiFactory1;
            return CreateDXGIFactory1(ref kind, out factory);
        }

        /// 만든 뒤로 그래픽카드 구성이 바뀌었으면 false.
        public static bool IsCurrent(IntPtr factory)
            => ((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(factory, 13))(factory) != 0;

        public static void Release(ref IntPtr thing)
        {
            if (thing == IntPtr.Zero) return;
            ((delegate* unmanaged[Stdcall]<IntPtr, uint>)Slot(thing, 2))(thing);
            thing = IntPtr.Zero;
        }

        /// 그래픽카드가 없으면 Windows는 CPU로 그리는 기본 장치를 하드웨어라고 내준다.
        public static bool IsBasicRender(IntPtr device)
        {
            IntPtr dxgi = IntPtr.Zero;
            IntPtr adapter = IntPtr.Zero;
            try
            {
                Guid kind = DxgiDevice;
                if (((delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)Slot(device, 0))(device, &kind, &dxgi) < 0) return false;
                if (((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(dxgi, 7))(dxgi, &adapter) < 0) return false;
                // DXGI_ADAPTER_DESC: 이름 256바이트 다음에 제조사와 장치 번호가 온다.
                byte* facts = stackalloc byte[512];
                if (((delegate* unmanaged[Stdcall]<IntPtr, byte*, int>)Slot(adapter, 8))(adapter, facts) < 0) return false;
                return *(uint*)(facts + 256) == MicrosoftVendor && *(uint*)(facts + 260) == BasicRenderDevice;
            }
            finally
            {
                Release(ref adapter);
                Release(ref dxgi);
            }
        }

        public static int CreateBuffer(IntPtr device, GpuBufferInfo info, out IntPtr buffer)
        {
            IntPtr made = IntPtr.Zero;
            int status = ((delegate* unmanaged[Stdcall]<IntPtr, GpuBufferInfo*, void*, IntPtr*, int>)Slot(device, 3))(device, &info, null, &made);
            buffer = made;
            return status;
        }

        public static int CreateTexture(IntPtr device, GpuTextureInfo info, out IntPtr texture)
        {
            IntPtr made = IntPtr.Zero;
            int status = ((delegate* unmanaged[Stdcall]<IntPtr, GpuTextureInfo*, void*, IntPtr*, int>)Slot(device, 5))(device, &info, null, &made);
            texture = made;
            return status;
        }

        public static int CreateRenderTargetView(IntPtr device, IntPtr texture, out IntPtr view)
        {
            IntPtr made = IntPtr.Zero;
            int status = ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, void*, IntPtr*, int>)Slot(device, 9))(device, texture, null, &made);
            view = made;
            return status;
        }

        public static int CreateVertexShader(IntPtr device, byte[] code, out IntPtr shader) => CreateShader(device, 12, code, out shader);

        public static int CreatePixelShader(IntPtr device, byte[] code, out IntPtr shader) => CreateShader(device, 15, code, out shader);

        static int CreateShader(IntPtr device, int slot, byte[] code, out IntPtr shader)
        {
            IntPtr made = IntPtr.Zero;
            int status;
            fixed (byte* bytes = code)
            {
                status = ((delegate* unmanaged[Stdcall]<IntPtr, byte*, UIntPtr, IntPtr, IntPtr*, int>)Slot(device, slot))(
                    device, bytes, (UIntPtr)code.Length, IntPtr.Zero, &made);
            }
            shader = made;
            return status;
        }

        public static int GetRemovedReason(IntPtr device)
            => ((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(device, 39))(device);

        public static void SetPixelShader(IntPtr context, IntPtr shader)
            => ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, void*, uint, void>)Slot(context, 9))(context, shader, null, 0);

        public static void SetVertexShader(IntPtr context, IntPtr shader)
            => ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, void*, uint, void>)Slot(context, 11))(context, shader, null, 0);

        public static void Draw(IntPtr context, uint vertices)
            => ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, void>)Slot(context, 13))(context, vertices, 0);

        public static int Map(IntPtr context, IntPtr resource, uint kind, out GpuMapped mapped)
        {
            GpuMapped found = default;
            int status = ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, uint, GpuMapped*, int>)Slot(context, 14))(
                context, resource, 0, kind, 0, &found);
            mapped = found;
            return status;
        }

        public static void Unmap(IntPtr context, IntPtr resource)
            => ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, void>)Slot(context, 15))(context, resource, 0);

        public static void SetPixelConstants(IntPtr context, IntPtr buffer)
            => ((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, IntPtr*, void>)Slot(context, 16))(context, 0, 1, &buffer);

        public static void UseTriangles(IntPtr context)
            => ((delegate* unmanaged[Stdcall]<IntPtr, uint, void>)Slot(context, 24))(context, TriangleList);

        public static void SetTarget(IntPtr context, IntPtr view)
            => ((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, IntPtr, void>)Slot(context, 33))(context, 1, &view, IntPtr.Zero);

        public static void SetViewport(IntPtr context, GpuViewport area)
            => ((delegate* unmanaged[Stdcall]<IntPtr, uint, GpuViewport*, void>)Slot(context, 44))(context, 1, &area);

        public static void Copy(IntPtr context, IntPtr to, IntPtr from)
            => ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, void>)Slot(context, 47))(context, to, from);

        public static void ClearTarget(IntPtr context, IntPtr view)
        {
            float* clear = stackalloc float[4];
            ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, float*, void>)Slot(context, 50))(context, view, clear);
        }

        public static void ClearState(IntPtr context)
            => ((delegate* unmanaged[Stdcall]<IntPtr, void>)Slot(context, 110))(context);

        public static void Flush(IntPtr context)
            => ((delegate* unmanaged[Stdcall]<IntPtr, void>)Slot(context, 111))(context);
    }
}
