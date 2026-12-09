using System;
using System.Runtime.InteropServices;
using System.Text;
using AwAUI.Graphics;
using AwAUI.Graphics.Interop;

namespace AwA.Arc.Graphics3D;

/// <summary>
/// Zero-copy macOS GPU presenter: renders the 3D scene through a CGL OpenGL 4.1 Core context
/// into a rotating pool of <c>IOSurface</c>-backed rectangle textures and hands them directly to
/// AwAUI's Metal compositor via <see cref="GpuInteropFeature"/> (no CPU readback).
/// </summary>
internal sealed unsafe class MacSurfacePresenter : IDisposable
{
    private const int SlotCount = 3;

    private const string CoreFoundationPath = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string IoSurfacePath = "/System/Library/Frameworks/IOSurface.framework/IOSurface";
    private const string OpenGlPath = "/System/Library/Frameworks/OpenGL.framework/OpenGL";

    private const uint KCfStringEncodingUtf8 = 0x08000100;
    private const nint KCfNumberSInt32Type = 3;
    private const int BgraFourCc = 0x42475241; // 'BGRA'

    private const int GlFramebuffer = 0x8D40;
    private const int GlRenderbuffer = 0x8D41;
    private const int GlColorAttachment0 = 0x8CE0;
    private const int GlDepthStencilAttachment = 0x821A;
    private const int GlFramebufferComplete = 0x8CD5;
    private const int GlTextureRectangle = 0x84F5;
    private const int GlRgba = 0x1908;
    private const int GlBgra = 0x80E1;
    private const int GlUnsignedInt8888Rev = 0x8367;
    private const int GlDepth24Stencil8 = 0x88F0;
    private const int GlTextureMinFilter = 0x2801;
    private const int GlTextureMagFilter = 0x2800;
    private const int GlTextureWrapS = 0x2802;
    private const int GlTextureWrapT = 0x2803;
    private const int GlLinear = 0x2601;
    private const int GlClampToEdge = 0x812F;
    private const int GlFrontAndBack = 0x0408;
    private const int GlLine = 0x1B01;
    private const int GlFill = 0x1B02;

    private sealed class SurfaceSlot
    {
        public nint IoSurface;
        public uint Fbo;
        public uint ColorTex;
        public uint DepthRb;
        public ImportedGpuTexture? ImportedTexture;
    }

    private readonly CglOffscreenContext _glContext;
    private readonly GpuInteropFeature _interop;

    private readonly delegate* unmanaged[Cdecl]<nint, byte*, uint, nint> _cfStringCreate;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, void*, nint> _cfNumberCreate;
    private readonly delegate* unmanaged[Cdecl]<nint, nint*, nint*, nint, nint, nint, nint> _cfDictCreate;
    private readonly delegate* unmanaged[Cdecl]<nint, void> _cfRelease;
    private readonly nint _cfKeyCallbacks;
    private readonly nint _cfValueCallbacks;
    private readonly delegate* unmanaged[Cdecl]<nint, nint> _ioSurfaceCreate;
    private readonly delegate* unmanaged[Cdecl]<nint, int, int, int, int, int, int, nint, uint, int> _cglTexImageIoSurface2D;

    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _genFramebuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _deleteFramebuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint, void> _bindFramebuffer;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, uint, int, void> _framebufferTexture2D;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, uint, void> _framebufferRenderbuffer;
    private readonly delegate* unmanaged[Cdecl]<int, int> _checkFramebufferStatus;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _genTextures;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _deleteTextures;
    private readonly delegate* unmanaged[Cdecl]<int, uint, void> _bindTexture;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, void> _texParameteri;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _genRenderbuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint*, void> _deleteRenderbuffers;
    private readonly delegate* unmanaged[Cdecl]<int, uint, void> _bindRenderbuffer;
    private readonly delegate* unmanaged[Cdecl]<int, int, int, int, void> _renderbufferStorage;
    private readonly delegate* unmanaged[Cdecl]<void> _finish;
    private readonly delegate* unmanaged[Cdecl]<int, int, void> _polygonMode;

    private SurfaceSlot[]? _slots;
    private int _slotIndex;
    private int _width;
    private int _height;
    private bool _disposed;

    public int Width => _width;
    public int Height => _height;

    private MacSurfacePresenter(
        CglOffscreenContext glContext,
        GpuInteropFeature interop,
        nint cfLib,
        nint ioSurfLib,
        nint glLib)
    {
        _glContext = glContext;
        _interop = interop;

        _cfStringCreate = (delegate* unmanaged[Cdecl]<nint, byte*, uint, nint>)Req(cfLib, "CFStringCreateWithCString");
        _cfNumberCreate = (delegate* unmanaged[Cdecl]<nint, nint, void*, nint>)Req(cfLib, "CFNumberCreate");
        _cfDictCreate = (delegate* unmanaged[Cdecl]<nint, nint*, nint*, nint, nint, nint, nint>)Req(cfLib, "CFDictionaryCreate");
        _cfRelease = (delegate* unmanaged[Cdecl]<nint, void>)Req(cfLib, "CFRelease");
        _cfKeyCallbacks = Req(cfLib, "kCFTypeDictionaryKeyCallBacks");
        _cfValueCallbacks = Req(cfLib, "kCFTypeDictionaryValueCallBacks");
        _ioSurfaceCreate = (delegate* unmanaged[Cdecl]<nint, nint>)Req(ioSurfLib, "IOSurfaceCreate");
        _cglTexImageIoSurface2D = (delegate* unmanaged[Cdecl]<nint, int, int, int, int, int, int, nint, uint, int>)Req(glLib, "CGLTexImageIOSurface2D");

        var getProc = glContext.GetProcAddress;
        _genFramebuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)ReqGl(getProc, "glGenFramebuffers");
        _deleteFramebuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)ReqGl(getProc, "glDeleteFramebuffers");
        _bindFramebuffer = (delegate* unmanaged[Cdecl]<int, uint, void>)ReqGl(getProc, "glBindFramebuffer");
        _framebufferTexture2D = (delegate* unmanaged[Cdecl]<int, int, int, uint, int, void>)ReqGl(getProc, "glFramebufferTexture2D");
        _framebufferRenderbuffer = (delegate* unmanaged[Cdecl]<int, int, int, uint, void>)ReqGl(getProc, "glFramebufferRenderbuffer");
        _checkFramebufferStatus = (delegate* unmanaged[Cdecl]<int, int>)ReqGl(getProc, "glCheckFramebufferStatus");
        _genTextures = (delegate* unmanaged[Cdecl]<int, uint*, void>)ReqGl(getProc, "glGenTextures");
        _deleteTextures = (delegate* unmanaged[Cdecl]<int, uint*, void>)ReqGl(getProc, "glDeleteTextures");
        _bindTexture = (delegate* unmanaged[Cdecl]<int, uint, void>)ReqGl(getProc, "glBindTexture");
        _texParameteri = (delegate* unmanaged[Cdecl]<int, int, int, void>)ReqGl(getProc, "glTexParameteri");
        _genRenderbuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)ReqGl(getProc, "glGenRenderbuffers");
        _deleteRenderbuffers = (delegate* unmanaged[Cdecl]<int, uint*, void>)ReqGl(getProc, "glDeleteRenderbuffers");
        _bindRenderbuffer = (delegate* unmanaged[Cdecl]<int, uint, void>)ReqGl(getProc, "glBindRenderbuffer");
        _renderbufferStorage = (delegate* unmanaged[Cdecl]<int, int, int, int, void>)ReqGl(getProc, "glRenderbufferStorage");
        _finish = (delegate* unmanaged[Cdecl]<void>)ReqGl(getProc, "glFinish");
        _polygonMode = (delegate* unmanaged[Cdecl]<int, int, void>)getProc("glPolygonMode");
    }

    public static MacSurfacePresenter? TryCreate(CglOffscreenContext glContext, GpuInteropFeature? interop)
    {
        if (!OperatingSystem.IsMacOS() || interop is null || !interop.IsAvailable)
        {
            return null;
        }

        bool supportsIoSurface = false;
        for (int i = 0; i < interop.SupportedHandleKinds.Count; i++)
        {
            if (interop.SupportedHandleKinds[i] == ExternalGpuHandleKind.IOSurface)
            {
                supportsIoSurface = true;
                break;
            }
        }
        if (!supportsIoSurface) return null;

        if (!NativeLibrary.TryLoad(CoreFoundationPath, out var cfLib)
            || !NativeLibrary.TryLoad(IoSurfacePath, out var ioSurfLib)
            || !NativeLibrary.TryLoad(OpenGlPath, out var glLib))
        {
            return null;
        }

        try
        {
            return new MacSurfacePresenter(glContext, interop, cfLib, ioSurfLib, glLib);
        }
        catch
        {
            return null;
        }
    }

    public void SetWireframe(bool wireframe)
    {
        if (_polygonMode is not null)
        {
            _polygonMode(GlFrontAndBack, wireframe ? GlLine : GlFill);
        }
    }

    /// <summary>
    /// Ensures the rotating IOSurface pool matches <paramref name="width"/> × <paramref name="height"/>
    /// and returns the next slot's OpenGL framebuffer ID ready for rendering.
    /// Must be called with <see cref="_glContext"/> current.
    /// </summary>
    public uint BeginSlot(int width, int height, out ImportedGpuTexture importedTexture)
    {
        width = Math.Max(1, width);
        height = Math.Max(1, height);

        if (_slots is null || _width != width || _height != height)
        {
            ReleaseSlots();
            _slots = CreateSlots(width, height);
            _width = width;
            _height = height;
            _slotIndex = 0;
        }

        var slot = _slots[_slotIndex];
        _slotIndex = (_slotIndex + 1) % _slots.Length;
        importedTexture = slot.ImportedTexture!;
        return slot.Fbo;
    }

    /// <summary>Flushes and completes OpenGL rendering into the current IOSurface so Metal sees the finished frame.</summary>
    public void FinishSlot()
    {
        _finish();
    }

    private SurfaceSlot[] CreateSlots(int width, int height)
    {
        var slots = new SurfaceSlot[SlotCount];
        try
        {
            for (int i = 0; i < SlotCount; i++)
            {
                slots[i] = CreateSlot(width, height);
            }
            return slots;
        }
        catch
        {
            foreach (var s in slots)
            {
                if (s is not null) DestroySlot(s);
            }
            throw;
        }
    }

    private SurfaceSlot CreateSlot(int width, int height)
    {
        nint ioSurface = CreateIoSurface(width, height);
        if (ioSurface == 0)
        {
            throw new InvalidOperationException($"IOSurfaceCreate failed for {width}x{height}.");
        }

        uint fbo = 0, tex = 0, depthRb = 0;
        try
        {
            _genTextures(1, &tex);
            _bindTexture(GlTextureRectangle, tex);
            int cglErr = _cglTexImageIoSurface2D(
                _glContext.NativeContextHandle,
                GlTextureRectangle,
                GlRgba,
                width,
                height,
                GlBgra,
                GlUnsignedInt8888Rev,
                ioSurface,
                0);
            if (cglErr != 0)
            {
                throw new InvalidOperationException($"CGLTexImageIOSurface2D failed with error {cglErr}.");
            }

            _texParameteri(GlTextureRectangle, GlTextureMinFilter, GlLinear);
            _texParameteri(GlTextureRectangle, GlTextureMagFilter, GlLinear);
            _texParameteri(GlTextureRectangle, GlTextureWrapS, GlClampToEdge);
            _texParameteri(GlTextureRectangle, GlTextureWrapT, GlClampToEdge);

            _genRenderbuffers(1, &depthRb);
            _bindRenderbuffer(GlRenderbuffer, depthRb);
            _renderbufferStorage(GlRenderbuffer, GlDepth24Stencil8, width, height);

            _genFramebuffers(1, &fbo);
            _bindFramebuffer(GlFramebuffer, fbo);
            _framebufferTexture2D(GlFramebuffer, GlColorAttachment0, GlTextureRectangle, tex, 0);
            _framebufferRenderbuffer(GlFramebuffer, GlDepthStencilAttachment, GlRenderbuffer, depthRb);

            int status = _checkFramebufferStatus(GlFramebuffer);
            if (status != GlFramebufferComplete)
            {
                throw new InvalidOperationException($"IOSurface OpenGL framebuffer incomplete (0x{status:X}).");
            }

            var imported = _interop.ImportTexture(new ExternalGpuTextureDesc
            {
                HandleKind = ExternalGpuHandleKind.IOSurface,
                Handle = ioSurface,
                Width = width,
                Height = height,
                Format = ExternalGpuPixelFormat.Bgra8Unorm,
                TopLeftOrigin = false,
                IsPremultiplied = true,
                OwnsHandle = false,
            });

            return new SurfaceSlot
            {
                IoSurface = ioSurface,
                Fbo = fbo,
                ColorTex = tex,
                DepthRb = depthRb,
                ImportedTexture = imported,
            };
        }
        catch
        {
            if (fbo != 0) _deleteFramebuffers(1, &fbo);
            if (tex != 0) _deleteTextures(1, &tex);
            if (depthRb != 0) _deleteRenderbuffers(1, &depthRb);
            _cfRelease(ioSurface);
            throw;
        }
    }

    private nint CreateIoSurface(int width, int height)
    {
        int bytesPerElement = 4;
        int bytesPerRow = (width * bytesPerElement + 15) & ~15;
        int allocSize = bytesPerRow * height;
        int pixelFormat = BgraFourCc;

        nint* keys = stackalloc nint[6];
        nint* vals = stackalloc nint[6];
        int count = 0;
        try
        {
            keys[count] = CfStr("IOSurfaceWidth"); vals[count] = CfInt(width); count++;
            keys[count] = CfStr("IOSurfaceHeight"); vals[count] = CfInt(height); count++;
            keys[count] = CfStr("IOSurfaceBytesPerElement"); vals[count] = CfInt(bytesPerElement); count++;
            keys[count] = CfStr("IOSurfaceBytesPerRow"); vals[count] = CfInt(bytesPerRow); count++;
            keys[count] = CfStr("IOSurfaceAllocSize"); vals[count] = CfInt(allocSize); count++;
            keys[count] = CfStr("IOSurfacePixelFormat"); vals[count] = CfInt(pixelFormat); count++;

            nint dict = _cfDictCreate(0, keys, vals, count, _cfKeyCallbacks, _cfValueCallbacks);
            if (dict == 0) return 0;
            try
            {
                return _ioSurfaceCreate(dict);
            }
            finally
            {
                _cfRelease(dict);
            }
        }
        finally
        {
            for (int i = 0; i < count; i++)
            {
                if (keys[i] != 0) _cfRelease(keys[i]);
                if (vals[i] != 0) _cfRelease(vals[i]);
            }
        }
    }

    private nint CfStr(string ascii)
    {
        var bytes = Encoding.UTF8.GetBytes(ascii + "\0");
        fixed (byte* p = bytes)
        {
            return _cfStringCreate(0, p, KCfStringEncodingUtf8);
        }
    }

    private nint CfInt(int value)
    {
        return _cfNumberCreate(0, KCfNumberSInt32Type, &value);
    }

    private void DestroySlot(SurfaceSlot slot)
    {
        slot.ImportedTexture?.Dispose();
        slot.ImportedTexture = null;
        uint fbo = slot.Fbo, tex = slot.ColorTex, rb = slot.DepthRb;
        slot.Fbo = 0;
        slot.ColorTex = 0;
        slot.DepthRb = 0;
        if (fbo != 0) _deleteFramebuffers(1, &fbo);
        if (tex != 0) _deleteTextures(1, &tex);
        if (rb != 0) _deleteRenderbuffers(1, &rb);
        if (slot.IoSurface != 0)
        {
            _cfRelease(slot.IoSurface);
            slot.IoSurface = 0;
        }
    }

    private void ReleaseSlots()
    {
        var slots = _slots;
        _slots = null;
        _width = 0;
        _height = 0;
        if (slots is null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] is { } slot)
            {
                DestroySlot(slot);
            }
        }
    }

    /// <summary>Must be called with <see cref="_glContext"/> current.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ReleaseSlots();
    }

    private static nint Req(nint lib, string name)
    {
        if (!NativeLibrary.TryGetExport(lib, name, out var p))
        {
            throw new EntryPointNotFoundException($"Native symbol '{name}' not found.");
        }
        return p;
    }

    private static nint ReqGl(Func<string, nint> getProc, string name)
    {
        var p = getProc(name);
        if (p == 0) throw new EntryPointNotFoundException($"OpenGL function '{name}' not found.");
        return p;
    }
}
