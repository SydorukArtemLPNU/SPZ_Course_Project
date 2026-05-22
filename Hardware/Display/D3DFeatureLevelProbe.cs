/*
  Probes the maximum Direct3D feature level supported by each physical
  graphics adapter via a transient D3D11CreateDevice() call. AIDA64 reports
  this value in "DirectX Video Accelerator" — we surface it the same way.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VMViewer.Hardware.Display {

  public class D3DFeatureLevelInfo {
    public uint VendorId { get; set; }
    public uint DeviceId { get; set; }
    public string Description { get; set; }
    public int FeatureLevelRaw { get; set; }
    public string FeatureLevelText {
      get { return FormatLevel(FeatureLevelRaw); }
    }

    public static string FormatLevel(int raw) {
      switch (raw) {
        case 0xC200: return "12.2";
        case 0xC100: return "12.1";
        case 0xC000: return "12.0";
        case 0xB100: return "11.1";
        case 0xB000: return "11.0";
        case 0xA100: return "10.1";
        case 0xA000: return "10.0";
        case 0x9300: return "9.3";
        case 0x9200: return "9.2";
        case 0x9100: return "9.1";
        default:
          return raw == 0
            ? "Unknown"
            : string.Format("0x{0:X4}", raw);
      }
    }
  }

  public static class D3DFeatureLevelProbe {

    private static readonly int[] FeatureLevels = {
      0xC200, 0xC100, 0xC000,
      0xB100, 0xB000,
      0xA100, 0xA000,
      0x9300, 0x9200, 0x9100
    };

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DXGI_ADAPTER_DESC1 {
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
      public string Description;
      public uint VendorId;
      public uint DeviceId;
      public uint SubSysId;
      public uint Revision;
      public UIntPtr DedicatedVideoMemory;
      public UIntPtr DedicatedSystemMemory;
      public UIntPtr SharedSystemMemory;
      public ulong AdapterLuid;
      public uint Flags;
    }

    [DllImport("dxgi.dll")]
    private static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);

    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(
      IntPtr pAdapter,
      uint driverType,
      IntPtr software,
      uint flags,
      int[] pFeatureLevels,
      uint featureLevels,
      uint sdkVersion,
      out IntPtr ppDevice,
      out int pFeatureLevel,
      out IntPtr ppImmediateContext);

    private static readonly Guid IID_IDXGIFactory1 =
      new Guid("770aae78-f26f-4dba-a829-253c83d1b387");

    public static IList<D3DFeatureLevelInfo> Probe() {
      var result = new List<D3DFeatureLevelInfo>();

      IntPtr factoryPtr = IntPtr.Zero;
      try {
        Guid factoryGuid = IID_IDXGIFactory1;
        int hr = CreateDXGIFactory1(ref factoryGuid, out factoryPtr);
        if (hr < 0 || factoryPtr == IntPtr.Zero) return result;

        IntPtr vtblPtr = Marshal.ReadIntPtr(factoryPtr);
        IntPtr enumAdaptersPtr = Marshal.ReadIntPtr(vtblPtr, 12 * IntPtr.Size);
        var enumAdapters = (EnumAdapters1Delegate)Marshal.GetDelegateForFunctionPointer(
          enumAdaptersPtr, typeof(EnumAdapters1Delegate));

        for (uint i = 0; i < 32; i++) {
          IntPtr adapterPtr;
          if (enumAdapters(factoryPtr, i, out adapterPtr) != 0 ||
              adapterPtr == IntPtr.Zero) break;

          try {
            IntPtr adapterVtbl = Marshal.ReadIntPtr(adapterPtr);
            IntPtr getDescPtr = Marshal.ReadIntPtr(adapterVtbl, 10 * IntPtr.Size);
            var getDesc = (GetDesc1Delegate)Marshal.GetDelegateForFunctionPointer(
              getDescPtr, typeof(GetDesc1Delegate));

            DXGI_ADAPTER_DESC1 desc;
            if (getDesc(adapterPtr, out desc) != 0) continue;

            IntPtr device = IntPtr.Zero;
            IntPtr context = IntPtr.Zero;
            int level = 0;
            try {
              // D3D_DRIVER_TYPE_UNKNOWN = 0 (required when pAdapter != null).
              int hrDev = D3D11CreateDevice(adapterPtr, 0, IntPtr.Zero, 0,
                FeatureLevels, (uint)FeatureLevels.Length, 7,
                out device, out level, out context);
              if (hrDev < 0) {
                level = 0;
              }
            } finally {
              if (context != IntPtr.Zero) Marshal.Release(context);
              if (device != IntPtr.Zero) Marshal.Release(device);
            }

            result.Add(new D3DFeatureLevelInfo {
              VendorId = desc.VendorId,
              DeviceId = desc.DeviceId,
              Description = (desc.Description ?? string.Empty).Trim('\0').Trim(),
              FeatureLevelRaw = level
            });
          } finally {
            Marshal.Release(adapterPtr);
          }
        }
      } catch {
        // d3d11.dll / dxgi.dll missing or call failed.
      } finally {
        if (factoryPtr != IntPtr.Zero) Marshal.Release(factoryPtr);
      }

      return result;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EnumAdapters1Delegate(IntPtr self, uint adapter, out IntPtr ppAdapter);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDesc1Delegate(IntPtr self, out DXGI_ADAPTER_DESC1 desc);
  }
}
