/*
  Lightweight DXGI adapter probe via dxgi.dll P/Invoke.
  Returns DedicatedVideoMemory / SharedSystemMemory / vendor / device ids
  to enrich Win32_VideoController data.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VMViewer.Hardware.Display {

  public struct DxgiAdapterDescriptor {
    public string Description { get; set; }
    public uint VendorId { get; set; }
    public uint DeviceId { get; set; }
    public uint SubSysId { get; set; }
    public uint Revision { get; set; }
    public ulong DedicatedVideoMemoryBytes { get; set; }
    public ulong DedicatedSystemMemoryBytes { get; set; }
    public ulong SharedSystemMemoryBytes { get; set; }
    public bool IsSoftwareAdapter { get; set; }

    public string VendorName {
      get {
        switch (VendorId) {
          case 0x10DE: return "NVIDIA";
          case 0x1002: return "AMD/ATI";
          case 0x8086: return "Intel";
          case 0x1414: return "Microsoft";
          case 0x1AF4: return "VirtIO";
          case 0x15AD: return "VMware";
          case 0x80EE: return "VirtualBox";
          case 0x1D0F: return "Amazon";
          default: return string.Format("Vendor 0x{0:X4}", VendorId);
        }
      }
    }
  }

  public static class DxgiAdapterInfo {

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

    private const uint DXGI_ADAPTER_FLAG_SOFTWARE = 0x2;

    [DllImport("dxgi.dll")]
    private static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);

    private static readonly Guid IID_IDXGIFactory1 =
      new Guid("770aae78-f26f-4dba-a829-253c83d1b387");

    public static IList<DxgiAdapterDescriptor> EnumerateAdapters() {
      var result = new List<DxgiAdapterDescriptor>();

      IntPtr factoryPtr = IntPtr.Zero;
      try {
        Guid factoryGuid = IID_IDXGIFactory1;
        int hr = CreateDXGIFactory1(ref factoryGuid, out factoryPtr);
        if (hr < 0 || factoryPtr == IntPtr.Zero) {
          return result;
        }

        // IDXGIFactory1 vtable slot 12 is EnumAdapters1(uint, out IDXGIAdapter1)
        IntPtr vtblPtr = Marshal.ReadIntPtr(factoryPtr);
        IntPtr enumAdaptersPtr = Marshal.ReadIntPtr(vtblPtr, 12 * IntPtr.Size);

        var enumAdapters = (EnumAdapters1Delegate)Marshal.GetDelegateForFunctionPointer(
          enumAdaptersPtr, typeof(EnumAdapters1Delegate));

        for (uint i = 0; i < 32; i++) {
          IntPtr adapterPtr;
          int er = enumAdapters(factoryPtr, i, out adapterPtr);
          if (er != 0 || adapterPtr == IntPtr.Zero) {
            break;
          }

          try {
            // IDXGIAdapter1 vtable slot 10 is GetDesc1(out DXGI_ADAPTER_DESC1)
            IntPtr adapterVtbl = Marshal.ReadIntPtr(adapterPtr);
            IntPtr getDescPtr = Marshal.ReadIntPtr(adapterVtbl, 10 * IntPtr.Size);

            var getDesc = (GetDesc1Delegate)Marshal.GetDelegateForFunctionPointer(
              getDescPtr, typeof(GetDesc1Delegate));

            DXGI_ADAPTER_DESC1 desc;
            int dr = getDesc(adapterPtr, out desc);
            if (dr == 0) {
              result.Add(new DxgiAdapterDescriptor {
                Description = (desc.Description ?? string.Empty).Trim('\0').Trim(),
                VendorId = desc.VendorId,
                DeviceId = desc.DeviceId,
                SubSysId = desc.SubSysId,
                Revision = desc.Revision,
                DedicatedVideoMemoryBytes = (ulong)desc.DedicatedVideoMemory.ToUInt64(),
                DedicatedSystemMemoryBytes = (ulong)desc.DedicatedSystemMemory.ToUInt64(),
                SharedSystemMemoryBytes = (ulong)desc.SharedSystemMemory.ToUInt64(),
                IsSoftwareAdapter = (desc.Flags & DXGI_ADAPTER_FLAG_SOFTWARE) != 0
              });
            }
          } finally {
            Marshal.Release(adapterPtr);
          }
        }
      } catch {
        // dxgi missing or COM call failed — return whatever we have.
      } finally {
        if (factoryPtr != IntPtr.Zero) {
          Marshal.Release(factoryPtr);
        }
      }

      return result;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EnumAdapters1Delegate(IntPtr self, uint adapter, out IntPtr ppAdapter);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDesc1Delegate(IntPtr self, out DXGI_ADAPTER_DESC1 desc);
  }
}
