"""Cuts the cosy Seat No.7 trailer from footage filmed in the real game by TrailerDirector.

Every shot is real gameplay. The music is the game's own soundtrack (the calm layer, with the
drive layer joining once the train leaves), and every sound effect is the game's own, put back
on the frame where the game played it. Cuts fall on the music's bars (92 BPM).

    python -I -X utf8 Tools/Trailer/make_trailer.py <footage folder> <out.mp4> [--still] [--audio]

The footage folder holds log.txt, clips/ and one .rgb file per take. The picture size comes from
the log, so the same script cuts the 16:9 and the vertical version.

    --still   writes a few graded frames as PNG next to the output instead of the video
    --audio   writes only the soundtrack, as a WAV next to the output
"""
import os
import sys
import wave

import numpy as np
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from png import write_png
from text import text_mask

FPS = 30
RATE = 48000
BAR = 4 * 60 / 92.0
XFADE = 10

CREAM = np.array([255, 247, 230], np.float32) / 255
GOLD = np.array([255, 205, 92], np.float32) / 255
SHADOW = np.array([46, 30, 26], np.float32) / 255


# ---------------------------------------------------------------- Footage

class Footage:
    def __init__(self, folder):
        self.folder = folder
        self.begin, self.count, self.marks, self.sfx, self.rumble, self.clips = {}, {}, {}, [], {}, {}
        for line in open(os.path.join(folder, "log.txt"), encoding="utf-8"):
            p = line.split()
            if not p:
                continue
            if p[0] == "size":
                self.w, self.h = int(p[1]), int(p[2])
            elif p[0] == "clip":
                self.clips[p[1]] = int(p[2])
            elif p[1] == "begin":
                self.begin[p[2]] = int(p[0])
            elif p[1] == "end":
                self.count[p[2]] = int(p[3])
            elif p[1] == "mark":
                self.marks.setdefault(p[2], []).append((int(p[0]), " ".join(p[3:])))
            elif p[1] == "sfx":
                self.sfx.append((int(p[0]), p[2], float(p[3]), float(p[4]), p[5]))
            elif p[1] == "rumble":
                self.rumble[int(p[0])] = float(p[2])
        self.maps = {}

    def frames(self, take):
        if take not in self.maps:
            path = os.path.join(self.folder, take + ".rgb")
            n = os.path.getsize(path) // (self.w * self.h * 3)
            self.maps[take] = np.memmap(path, np.uint8, "r", shape=(n, self.h, self.w, 3))
        return self.maps[take]

    def frame(self, take, index):
        m = self.frames(take)
        index = int(np.clip(index, 0, len(m) - 1))
        return m[index][::-1].astype(np.float32) / 255

    def sfx_time(self, take, name, nth=0):
        """Seconds into a take when the nth sound whose name contains `name` played."""
        hits = [f for f, n, _, _, t in self.sfx if t == take and name in n]
        if len(hits) <= nth:
            raise KeyError(f"no {name} #{nth} in {take}")
        return (hits[nth] - self.begin[take]) / FPS

    def mark_time(self, take, text):
        for f, t in self.marks.get(take, []):
            if t.startswith(text):
                return (f - self.begin[take]) / FPS
        raise KeyError(f"no mark {text} in {take}")

    def clip(self, name):
        data = np.fromfile(os.path.join(self.folder, "clips", name + ".f32"), np.float32)
        rate = self.clips.get(name, 22050)
        n = int(len(data) * RATE / rate)
        return np.interp(np.arange(n) * rate / RATE, np.arange(len(data)), data).astype(np.float32)


# ---------------------------------------------------------------- The cut

class Shot:
    def __init__(self, take, start, bars, caption=None, card=None, drive=None):
        self.take, self.start, self.bars = take, start, bars
        self.caption, self.card, self.drive = caption, card, drive


def script(f):
    """The edit, in bars. Starts are seconds into each take, found from the game's own sounds and marks."""
    drag = f.mark_time("plan", "drag")
    return [
        Shot("title", 0.6, 2, ("这趟列车，总会发生一点意外。", "This train always has a little accident.")),
        Shot("title", 18.3, 2, ("幸好，7 号座位永远有好运。", "Luckily, seat No.7 is always lucky.")),
        Shot("title", 6.4, 1, ("问题是——谁该坐在那里？", "The question is: who should sit there?")),
        Shot("title", 12.4, 1, ("问题是——谁该坐在那里？", "The question is: who should sit there?")),
        Shot("title", 23.2, 2, card="title"),
        Shot("plan", drag - 0.5, 3, ("拖动乘客换座位，移动幸运 7。", "Seat the passengers. Move the lucky 7.")),
        Shot("plan", f.mark_time("plan", "depart") - 0.3, 1, ("然后，发车。", "Then, depart."), drive=True),
        Shot("plan", f.sfx_time("plan", "screech") - 1.0, 2, ("看小小的意外，", "Watch the little accidents...")),
        Shot("lamp", f.sfx_time("lamp", "whoosh") - 1.6, 2, ("变成幸运的巧合。", "...turn into lucky coincidences.")),
        Shot("tunnel", f.sfx_time("tunnel", "heart") - 2.4, 1.5, ("16 个车站，", "16 stations,")),
        Shot("ticket", f.sfx_time("ticket", "click", 1) - 2.2, 1.5, ("每一站都是一个温柔的小谜题。", "each one a gentle little puzzle.")),
        Shot("plan", f.sfx_time("plan", "win") - 0.4, 1),
        Shot("title", 24.6, 2.5, card="end", drive=False),
    ]


def timeline(f):
    shots = script(f)
    t = 0.0
    for s in shots:
        s.at = t
        s.length = s.bars * BAR
        t += s.length
    return shots, t


# ---------------------------------------------------------------- Picture

def make_vignette(w, h):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    r = np.sqrt(((x - w / 2) / (w / 2)) ** 2 + ((y - h / 2) / (h / 2)) ** 2) / np.sqrt(2)
    return (1 - 0.24 * r ** 2.2)[..., None]


def grade(img, vignette):
    """Warm, soft and a little hazy, like late-afternoon light through a train window."""
    img = img * np.array([1.025, 1.0, 0.94], np.float32) + np.array([0.018, 0.010, 0.0], np.float32)
    small = img[::4, ::4]
    glow = ndimage.gaussian_filter(np.clip(small - 0.62, 0, 1), (6, 6, 0))
    glow = ndimage.zoom(glow, (img.shape[0] / small.shape[0], img.shape[1] / small.shape[1], 1), order=1)
    img = img + glow[:img.shape[0], :img.shape[1]] * 0.35
    lum = img.mean(axis=2, keepdims=True)
    img = lum + (img - lum) * 0.96
    img = 0.03 + img * 0.96
    return np.clip(img * vignette, 0, 1)


def blurred(img, sigma):
    small = img[::4, ::4]
    small = ndimage.gaussian_filter(small, (sigma, sigma, 0))
    return np.clip(ndimage.zoom(small, (img.shape[0] / small.shape[0], img.shape[1] / small.shape[1], 1), order=1), 0, 1)[:img.shape[0], :img.shape[1]]


_masks = {}


def mask(text, px, weight=500, spacing=0.0):
    key = (text, px, weight, spacing)
    if key not in _masks:
        m = text_mask(text, px, spacing=spacing, weight=weight)
        _masks[key] = (m, ndimage.gaussian_filter(np.pad(m, 24), px * 0.09))
    return _masks[key]


def put(img, text, px, cx, cy, color=CREAM, alpha=1.0, weight=500, spacing=0.0, shadow=0.55):
    """Draws a line of text centred on (cx, cy) with a soft shadow."""
    if alpha <= 0.003:
        return
    m, soft = mask(text, px, weight, spacing)
    h, w = img.shape[:2]
    for layer, offset, colour, strength in ((soft, (int(px * 0.05) - 24, int(px * 0.07) - 24), SHADOW, shadow), (m, (0, 0), color, 1.0)):
        mh, mw = layer.shape
        x0 = int(cx - m.shape[1] / 2) + offset[0]
        y0 = int(cy - m.shape[0] / 2) + offset[1]
        xa, ya = max(x0, 0), max(y0, 0)
        xb, yb = min(x0 + mw, w), min(y0 + mh, h)
        if xb <= xa or yb <= ya:
            continue
        a = layer[ya - y0:yb - y0, xa - x0:xb - x0, None] * (alpha * strength)
        region = img[ya:yb, xa:xb]
        region[:] = region * (1 - a) + colour * a


def ease(t):
    t = min(max(t, 0.0), 1.0)
    return t * t * (3 - 2 * t)


def caption(img, lines, local, length, portrait):
    zh, en = lines
    h, w = img.shape[:2]
    fade = min(ease(local / 0.45), ease((length - local) / 0.4))
    rise = (1 - ease(local / 0.6)) * 12
    if portrait:
        y, zpx, epx = h * 0.79, 58, 34
    else:
        y, zpx, epx = h - 168, 50, 30
    if portrait and len(zh) > 14:
        zpx = 46
    put(img, zh, zpx, w / 2, y + rise, alpha=fade, weight=600)
    put(img, en, epx, w / 2, y + zpx * 1.12 + rise, alpha=fade * 0.92, weight=400, spacing=0.5)


def title_card(img, local, length, portrait):
    h, w = img.shape[:2]
    fade = min(ease((local - 0.3) / 0.8), ease((length - local) / 0.5))
    cy = h * 0.2 if portrait else h * 0.17
    big = 132 if portrait else 120
    put(img, "Seat No.7", big, w / 2, cy, alpha=fade, weight=700, spacing=1.5, shadow=0.7)
    put(img, "七 号 座 位", big * 0.42, w / 2, cy + big * 0.86, color=GOLD, alpha=fade * 0.95, weight=600, shadow=0.7)


def end_card(img, local, length, portrait):
    h, w = img.shape[:2]
    a = ease(local / 0.9)
    img[:] = img * (1 - 0.42 * a) + SHADOW * 0.42 * a
    cy = h * 0.4 if portrait else h * 0.36
    big = 130 if portrait else 124
    put(img, "Seat No.7", big, w / 2, cy, alpha=ease((local - 0.2) / 0.8), weight=700, spacing=1.5, shadow=0.7)
    put(img, "七 号 座 位", big * 0.42, w / 2, cy + big * 0.86, color=GOLD, alpha=ease((local - 0.4) / 0.8), weight=600, shadow=0.7)
    b = ease((local - 1.0) / 0.8)
    y = cy + big * 1.85
    put(img, "浏览器免费玩 · itch.io", 44 if portrait else 40, w / 2, y, alpha=b, weight=600)
    put(img, "Free to play in your browser on itch.io", 32 if portrait else 30, w / 2, y + 52, alpha=b, weight=400, spacing=0.5)
    put(img, "Unity Game Jam 2026 · Lucky Number", 26 if portrait else 24, w / 2, y + 128, color=GOLD, alpha=b * 0.9, weight=400, spacing=1.0)


def render_frame(f, shots, t, vignette, portrait):
    """One output frame at time t: the shot, a dissolve into the next, the grade, then the words."""
    index = next(i for i, s in enumerate(shots) if t < s.at + s.length or i == len(shots) - 1)
    s = shots[index]
    local = t - s.at

    def picture(shot, at):
        img = f.frame(shot.take, round((shot.start + at) * FPS))
        if shot.card == "end":
            img = blurred(img, 5)
        return img

    img = picture(s, local)
    # Dissolve: the last XFADE frames of a shot fade into the next one.
    if index + 1 < len(shots):
        left = s.at + s.length - t
        if left < XFADE / FPS:
            nxt = shots[index + 1]
            k = ease(1 - left / (XFADE / FPS))
            img = img * (1 - k) + picture(nxt, t - nxt.at) * k
    img = grade(img, vignette)

    if s.caption:
        # Neighbouring shots with the same words keep one caption on screen across the cut.
        first = index
        while first > 0 and shots[first - 1].caption == s.caption:
            first -= 1
        last = index
        while last + 1 < len(shots) and shots[last + 1].caption == s.caption:
            last += 1
        span = shots[last].at + shots[last].length - shots[first].at
        caption(img, s.caption, t - shots[first].at, span, portrait)
    if s.card == "title":
        title_card(img, local, s.length, portrait)
    if s.card == "end":
        end_card(img, local, s.length, portrait)

    total = shots[-1].at + shots[-1].length
    img *= ease(t / 1.2) * ease((total - t) / 0.9)
    return (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)


# ---------------------------------------------------------------- Sound

def soundtrack(f, shots, total):
    n = int(total * RATE) + RATE
    music = np.zeros(n, np.float32)
    effects = np.zeros(n, np.float32)
    t = np.arange(n) / RATE

    names = list(f.clips)
    calm = f.clip(next(c for c in names if "calm" in c.lower()))
    drive = f.clip(next(c for c in names if "drive" in c.lower()))
    loop = len(calm)
    pos = np.arange(n) % loop

    # The drive layer (brushed drums, music box) joins when the train leaves and fades on the end card.
    drive_gain = np.zeros(n, np.float32)
    on = False
    for s in shots:
        if s.drive is not None:
            on = s.drive
        a, b = int(s.at * RATE), int((s.at + s.length) * RATE)
        drive_gain[a:b] = 0.85 if on else 0.0
    drive_gain = ndimage.uniform_filter1d(drive_gain, int(BAR * RATE))
    music += calm[pos] * 1.0 + drive[pos % len(drive)] * drive_gain
    music *= 0.5

    chug = f.clip(next(c for c in names if "chug" in c.lower()))
    rumble = np.zeros(n, np.float32)
    for s in shots:
        a = int(s.at * RATE)
        for k in range(int(s.length * FPS) + 1):
            frame = f.begin[s.take] + int(round((s.start * FPS) + k))
            r = f.rumble.get(frame, 0.0)
            rumble[a + int(k * RATE / FPS):a + int((k + 1) * RATE / FPS)] = r
        for frame, name, vol, pitch, take in f.sfx:
            if take != s.take or name in ("tick",):
                continue
            local = (frame - f.begin[take]) / FPS - s.start
            if local < -0.05 or local > s.length:
                continue
            data = f.clip(name)
            if pitch != 1.0:
                data = np.interp(np.arange(0, len(data), pitch), np.arange(len(data)), data).astype(np.float32)
            start = int((s.at + local) * RATE)
            end = min(start + len(data), n)
            if start >= 0 and end > start:
                effects[start:end] += data[:end - start] * vol * 0.75
    rumble = ndimage.uniform_filter1d(rumble, RATE // 5)
    effects += chug[np.arange(n) % len(chug)] * rumble * 0.35 * 0.6

    mix = music + effects
    fade = np.clip(t / 1.0, 0, 1) * np.clip((total - t) / 1.6, 0, 1)
    mix *= fade
    # Bring the whole mix up to a healthy level, with a gentle soft clip on the loudest moments.
    mix *= 0.9 / max(np.abs(mix).max(), 1e-6) * 1.35
    mix = np.tanh(mix * 1.1) / np.tanh(1.1) * 0.84
    pcm = (np.clip(mix, -1, 1) * 32767).astype(np.int16)
    return np.stack([pcm, pcm], axis=1)[:int(total * RATE)]


def write_wav(path, pcm):
    with wave.open(path, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


# ---------------------------------------------------------------- Main

def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    flags = [a for a in sys.argv[1:] if a.startswith("--")]
    folder, out = args
    f = Footage(folder)
    portrait = f.h > f.w
    shots, total = timeline(f)
    print(f"{f.w}x{f.h}, {len(shots)} shots, {total:.1f} s")
    for s in shots:
        print(f"  {s.at:6.2f}  {s.take:7s} from {s.start:6.2f}s for {s.length:5.2f}s  {s.caption[0] if s.caption else s.card or ''}")

    vignette = make_vignette(f.w, f.h)
    base = os.path.splitext(out)[0]
    if "--still" in flags:
        for s in shots:
            t = s.at + s.length * 0.55
            write_png(f"{base}_{s.at:05.1f}.png", render_frame(f, shots, t, vignette, portrait))
        return
    pcm = soundtrack(f, shots, total)
    if "--audio" in flags:
        write_wav(base + ".wav", pcm)
        return

    from mf_encoder import Mp4Writer
    writer = Mp4Writer(os.path.abspath(out), f.w, f.h, FPS, bitrate=14_000_000)
    frames = int(round(total * FPS))
    step = RATE // FPS
    for k in range(frames):
        writer.write_frame(render_frame(f, shots, k / FPS, vignette, portrait))
        writer.write_audio(pcm[k * step:(k + 1) * step])
        if k % 150 == 0:
            print(f"  frame {k}/{frames}", flush=True)
    writer.close()
    print("wrote", out)


if __name__ == "__main__":
    main()
