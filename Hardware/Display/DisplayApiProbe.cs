/*
  Probes installed graphics APIs: DirectX (registry), OpenGL (wgl/glGetString),
  Vulkan (vkEnumerateInstanceVersion). All probes are best-effort and degrade
  gracefully on systems without the corresponding runtime.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

using Microsoft.Win32;

namespace VMViewer.Hardware.Display {

  public struct ApiSupport {
    public string DirectX { get; set; }
    public string OpenGL { get; set; }
    public string OpenGLVendor { get; set; }
    public string OpenGLRenderer { get; set; }
    public string OpenGLShadingLanguage { get; set; }
    public string Vulkan { get; set; }
  }

  public static class DisplayApiProbe {

    public static ApiSupport Probe() {
      var support = new ApiSupport {
        DirectX = ProbeDirectX(),
        Vulkan = ProbeVulkan()
      };
      ProbeOpenGL(ref support);
      return support;
    }

    // ---------- DirectX ----------

    private static string ProbeDirectX() {
      // Win10+ ships with DirectX 12; modern systems should also expose
      // Direct3D feature levels via DXGI, but the simplest portable signal is
      // the registry key written by the DirectX runtime.
      try {
        using (var key = Registry.LocalMachine.OpenSubKey(
          @"SOFTWARE\Microsoft\DirectX")) {
          if (key != null) {
            object version = key.GetValue("Version");
            if (version != null) {
              return "DirectX " + version;
            }
          }
        }
      } catch { }

      // Fallback: just assume DX runtime present on supported Windows.
      return Environment.OSVersion.Version.Major >= 10
        ? "DirectX 12 (assumed)"
        : "DirectX (unknown)";
    }

    // ---------- OpenGL ----------

    private const uint PFD_DRAW_TO_WINDOW = 0x4;
    private const uint PFD_SUPPORT_OPENGL = 0x20;
    private const uint PFD_DOUBLEBUFFER = 0x1;
    private const byte PFD_TYPE_RGBA = 0;
    private const byte PFD_MAIN_PLANE = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct PIXELFORMATDESCRIPTOR {
      public short nSize;
      public short nVersion;
      public uint dwFlags;
      public byte iPixelType;
      public byte cColorBits;
      public byte cRedBits, cRedShift, cGreenBits, cGreenShift, cBlueBits, cBlueShift;
      public byte cAlphaBits, cAlphaShift;
      public byte cAccumBits, cAccumRedBits, cAccumGreenBits, cAccumBlueBits, cAccumAlphaBits;
      public byte cDepthBits, cStencilBits, cAuxBuffers;
      public byte iLayerType, bReserved;
      public uint dwLayerMask, dwVisibleMask, dwDamageMask;
    }

    private const int GL_VENDOR = 0x1F00;
    private const int GL_RENDERER = 0x1F01;
    private const int GL_VERSION = 0x1F02;
    private const int GL_SHADING_LANGUAGE_VERSION = 0x8B8C;

    [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern int ChoosePixelFormat(IntPtr hdc, ref PIXELFORMATDESCRIPTOR ppfd);
    [DllImport("gdi32.dll")]
    private static extern bool SetPixelFormat(IntPtr hdc, int format, ref PIXELFORMATDESCRIPTOR ppfd);

    [DllImport("opengl32.dll")] private static extern IntPtr wglCreateContext(IntPtr hdc);
    [DllImport("opengl32.dll")] private static extern bool wglMakeCurrent(IntPtr hdc, IntPtr hglrc);
    [DllImport("opengl32.dll")] private static extern bool wglDeleteContext(IntPtr hglrc);
    [DllImport("opengl32.dll")] private static extern IntPtr glGetString(int name);

    private static void ProbeOpenGL(ref ApiSupport support) {
      IntPtr hWnd = IntPtr.Zero;
      IntPtr hDC = IntPtr.Zero;
      IntPtr hRC = IntPtr.Zero;

      try {
        hWnd = GetDesktopWindow();
        hDC = GetDC(hWnd);
        if (hDC == IntPtr.Zero) return;

        PIXELFORMATDESCRIPTOR pfd = new PIXELFORMATDESCRIPTOR();
        pfd.nSize = (short)Marshal.SizeOf(typeof(PIXELFORMATDESCRIPTOR));
        pfd.nVersion = 1;
        pfd.dwFlags = PFD_DRAW_TO_WINDOW | PFD_SUPPORT_OPENGL | PFD_DOUBLEBUFFER;
        pfd.iPixelType = PFD_TYPE_RGBA;
        pfd.cColorBits = 24;
        pfd.cDepthBits = 16;
        pfd.iLayerType = PFD_MAIN_PLANE;

        int pf = ChoosePixelFormat(hDC, ref pfd);
        if (pf == 0) return;

        SetPixelFormat(hDC, pf, ref pfd);

        hRC = wglCreateContext(hDC);
        if (hRC == IntPtr.Zero) return;

        wglMakeCurrent(hDC, hRC);

        string version  = ReadGlString(GL_VERSION);
        string vendor   = ReadGlString(GL_VENDOR);
        string renderer = ReadGlString(GL_RENDERER);
        string glsl     = ReadGlString(GL_SHADING_LANGUAGE_VERSION);

        support.OpenGL = string.IsNullOrEmpty(version)
          ? "OpenGL (unknown)"
          : "OpenGL " + version;
        support.OpenGLVendor = vendor;
        support.OpenGLRenderer = renderer;
        support.OpenGLShadingLanguage = glsl;
      } catch {
        // Best-effort; leave fields null.
      } finally {
        if (hRC != IntPtr.Zero) {
          try { wglMakeCurrent(IntPtr.Zero, IntPtr.Zero); } catch { }
          try { wglDeleteContext(hRC); } catch { }
        }
        if (hDC != IntPtr.Zero && hWnd != IntPtr.Zero) {
          try { ReleaseDC(hWnd, hDC); } catch { }
        }
      }
    }

    private static string ReadGlString(int name) {
      IntPtr p = glGetString(name);
      return p == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(p);
    }

    // ---------- Vulkan ----------

    [DllImport("vulkan-1.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int vkEnumerateInstanceVersion(out uint pApiVersion);

    private static string ProbeVulkan() {
      try {
        uint apiVersion;
        int result = vkEnumerateInstanceVersion(out apiVersion);
        if (result != 0) return null;

        uint major = (apiVersion >> 22) & 0x7F;
        uint minor = (apiVersion >> 12) & 0x3FF;
        uint patch = apiVersion & 0xFFF;

        return string.Format(CultureInfo.InvariantCulture,
          "Vulkan {0}.{1}.{2}", major, minor, patch);
      } catch (DllNotFoundException) {
        return "Vulkan not installed";
      } catch (EntryPointNotFoundException) {
        return "Vulkan 1.0";
      } catch {
        return null;
      }
    }
  }
}
