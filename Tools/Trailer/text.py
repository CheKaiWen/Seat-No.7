"""Anti-aliased text masks from the game's bundled Noto Sans SC (OFL), drawn through Windows GDI.
No Pillow needed."""
import ctypes as C
import os

import numpy as np

_gdi = C.WinDLL("gdi32")
_gdi.CreateCompatibleDC.restype = C.c_void_p
_gdi.CreateCompatibleDC.argtypes = [C.c_void_p]
_gdi.CreateDIBSection.restype = C.c_void_p
_gdi.CreateDIBSection.argtypes = [C.c_void_p, C.c_void_p, C.c_uint, C.POINTER(C.c_void_p), C.c_void_p, C.c_uint]
_gdi.CreateFontW.restype = C.c_void_p
_gdi.CreateFontW.argtypes = [C.c_int] * 5 + [C.c_uint] * 8 + [C.c_wchar_p]
_gdi.SelectObject.restype = C.c_void_p
_gdi.SelectObject.argtypes = [C.c_void_p, C.c_void_p]
_gdi.DeleteObject.argtypes = [C.c_void_p]
_gdi.DeleteDC.argtypes = [C.c_void_p]
_gdi.SetBkColor.argtypes = [C.c_void_p, C.c_uint]
_gdi.SetTextColor.argtypes = [C.c_void_p, C.c_uint]
_gdi.SetBkMode.argtypes = [C.c_void_p, C.c_int]
_gdi.SetTextCharacterExtra.argtypes = [C.c_void_p, C.c_int]
_gdi.TextOutW.argtypes = [C.c_void_p, C.c_int, C.c_int, C.c_wchar_p, C.c_int]
_gdi.GetTextExtentPoint32W.argtypes = [C.c_void_p, C.c_wchar_p, C.c_int, C.c_void_p]
_gdi.AddFontResourceExW.argtypes = [C.c_wchar_p, C.c_uint, C.c_void_p]

HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Resources", "Fonts", "NotoSansSC-Regular.otf"))
_loaded = False


class _BMI(C.Structure):
    _fields_ = [("size", C.c_uint32), ("w", C.c_int32), ("h", C.c_int32), ("planes", C.c_uint16), ("bits", C.c_uint16), ("comp", C.c_uint32),
                ("szimg", C.c_uint32), ("xp", C.c_int32), ("yp", C.c_int32), ("used", C.c_uint32), ("imp", C.c_uint32)]


def text_mask(text, px, spacing=0.0, weight=400, ss=4):
    """Coverage (0..1) for one line of text, trimmed to the ink. px is the em size in final pixels."""
    global _loaded
    if not _loaded:
        if _gdi.AddFontResourceExW(FONT, 0x10, None) == 0:
            raise OSError("could not load " + FONT)
        _loaded = True
    size = int(px * ss)
    dc = _gdi.CreateCompatibleDC(None)
    font = _gdi.CreateFontW(-size, 0, 0, 0, weight, 0, 0, 0, 1, 0, 0, 4, 0, "Noto Sans SC")
    _gdi.SelectObject(dc, font)
    _gdi.SetTextCharacterExtra(dc, int(spacing * ss))
    sz = (C.c_long * 2)()
    _gdi.GetTextExtentPoint32W(dc, text, len(text), sz)
    w, h = sz[0] + size, int(sz[1] * 1.2) + size // 2
    w = (w + ss - 1) // ss * ss
    h = (h + ss - 1) // ss * ss
    bmi = _BMI(40, w, -h, 1, 32, 0, 0, 0, 0, 0, 0)
    bits = C.c_void_p()
    bmp = _gdi.CreateDIBSection(dc, C.byref(bmi), 0, C.byref(bits), None, 0)
    _gdi.SelectObject(dc, bmp)
    _gdi.SetBkMode(dc, 2)
    _gdi.SetBkColor(dc, 0)
    _gdi.SetTextColor(dc, 0xFFFFFF)
    _gdi.TextOutW(dc, size // 2, size // 4, text, len(text))
    arr = np.ctypeslib.as_array(C.cast(bits, C.POINTER(C.c_ubyte)), shape=(h, w, 4))[..., 1].astype(np.float32) / 255.0
    arr = arr.copy()
    _gdi.DeleteObject(bmp)
    _gdi.DeleteObject(font)
    _gdi.DeleteDC(dc)
    m = arr.reshape(h // ss, ss, w // ss, ss).mean((1, 3))
    ys, xs = np.nonzero(m > 0.01)
    if ys.size == 0:
        return m
    pad = int(2 + px * 0.05)
    return m[max(ys.min() - pad, 0):ys.max() + pad, max(xs.min() - pad, 0):xs.max() + pad]
