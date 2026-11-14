"""Exports the itch.io cover (630 x 500) and screenshots (1920 x 1080) from the 16:9 trailer footage.

    python -I -X utf8 Tools/Trailer/make_stills.py <16:9 footage folder> Builds/Itch

Writes cover.png, cover_wide.png (1920 x 1080, for the video thumbnail) and screenshots/*.png.
"""
import os
import sys

import numpy as np
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from make_trailer import FPS, GOLD, Footage, grade, make_vignette, put
from png import write_png


def still(f, take, seconds, vignette):
    return grade(f.frame(take, round(seconds * FPS)), vignette)


def u8(img):
    return (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)


def main():
    folder, out = sys.argv[1:3]
    f = Footage(folder)
    vignette = make_vignette(f.w, f.h)
    shots = os.path.join(out, "screenshots")
    os.makedirs(shots, exist_ok=True)

    picks = [
        ("01_compartment", "title", 27.0),
        ("02_planning", "plan", f.mark_time("plan", "seven") + 0.6),
        ("03_caught", "plan", f.sfx_time("plan", "catch") + 0.3),
        ("04_lucky_lamp", "lamp", f.sfx_time("lamp", "lucky") + 0.2),
        ("05_tunnel", "tunnel", f.sfx_time("tunnel", "heart") + 0.4),
        ("06_ticket_check", "ticket", f.sfx_time("ticket", "click", 1) + 0.3),
        ("07_window", "title", 3.0),
    ]
    for name, take, t in picks:
        write_png(os.path.join(shots, name + ".png"), u8(still(f, take, t, vignette)))
        print("wrote", name)

    # Wide cover: the whole compartment with the title over the sky.
    wide = still(f, "title", 28.5, vignette)
    put(wide, "Seat No.7", 150, f.w / 2, f.h * 0.17, weight=700, spacing=2, shadow=0.75)
    put(wide, "七 号 座 位", 62, f.w / 2, f.h * 0.17 + 130, color=GOLD, weight=600, shadow=0.75)
    write_png(os.path.join(out, "cover_wide.png"), u8(wide))

    # itch.io cover, 630 x 500: crop the middle of the wide shot, scale down, then letter it at its own size.
    base = still(f, "title", 28.5, vignette)
    crop_h = f.h
    crop_w = int(crop_h * 630 / 500)
    x0 = (f.w - crop_w) // 2
    crop = base[:, x0:x0 + crop_w]
    cover = ndimage.zoom(crop, (500 / crop.shape[0], 630 / crop.shape[1], 1), order=1)[:500, :630]
    cover = np.ascontiguousarray(cover)
    put(cover, "Seat No.7", 74, 315, 70, weight=700, spacing=1, shadow=0.8)
    put(cover, "七 号 座 位", 30, 315, 132, color=GOLD, weight=600, shadow=0.8)
    write_png(os.path.join(out, "cover.png"), u8(cover))
    print("wrote covers")


if __name__ == "__main__":
    main()
