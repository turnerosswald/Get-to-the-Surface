"""Small flat-shape painting helpers used to repaint the upper bands of the
GTTS background in the same style as the finished lava->ice bands:
hard edges, flat fills, 2-4 value steps per material, slightly hand-jittered outlines."""
import math
import random
from PIL import Image, ImageDraw

W = 480


def hexc(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def mix(c1, c2, t):
    return tuple(int(round(c1[i] + (c2[i] - c1[i]) * t)) for i in range(3)) + (255,)


class Canvas:
    def __init__(self, w, h, seed=1):
        self.img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.rng = random.Random(seed)
        self.w, self.h = w, h

    # ---------- primitives ----------
    def poly(self, pts, fill, outline=None, jag=0.0, step=6):
        if jag > 0:
            pts = self.jitter(pts, jag, step)
        pts = [(round(x), round(y)) for x, y in pts]
        self.d.polygon(pts, fill=fill)
        if outline is not None:
            self.d.line(pts + [pts[0]], fill=outline, width=1)
        return pts

    def jitter(self, pts, amp, step):
        out = []
        n = len(pts)
        for i in range(n):
            x0, y0 = pts[i]
            x1, y1 = pts[(i + 1) % n]
            L = math.hypot(x1 - x0, y1 - y0)
            k = max(1, int(L / step))
            for j in range(k):
                t = j / k
                x = x0 + (x1 - x0) * t
                y = y0 + (y1 - y0) * t
                if j > 0:
                    x += self.rng.uniform(-amp, amp)
                    y += self.rng.uniform(-amp, amp)
                out.append((x, y))
        return out

    def rect(self, x0, y0, x1, y1, fill):
        self.d.rectangle([round(x0), round(y0), round(x1) - 1, round(y1) - 1], fill=fill)

    def ellipse(self, x0, y0, x1, y1, fill):
        self.d.ellipse([round(x0), round(y0), round(x1), round(y1)], fill=fill)

    def line(self, pts, fill, width=1):
        self.d.line([(round(x), round(y)) for x, y in pts], fill=fill, width=width)

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.img.putpixel((int(x), int(y)), c)

    # ---------- composite shapes ----------
    def ridge(self, y_base, y_bottom, peaks, fill, jag=1.5, x0=-10, x1=W + 10, outline=None):
        """Mountain/hill silhouette. peaks = list of (x, y) vertices along the top."""
        pts = [(x0, y_bottom), (x0, y_base)] + peaks + [(x1, y_base), (x1, y_bottom)]
        return self.poly(pts, fill, outline=outline, jag=jag)

    def wavy_band(self, y_top, y_bot, fill, amp=3.0, wl=60.0, phase=0.0, rough=1.0):
        """Fill from a wavy top edge down to y_bot."""
        pts = []
        x = -4
        while x <= self.w + 4:
            y = (y_top + amp * math.sin((x / wl) * math.tau + phase)
                 + amp * 0.6 * math.sin((x / (wl * 0.37)) * math.tau + phase * 2.3)
                 + amp * 0.35 * math.sin((x / (wl * 2.3)) * math.tau + phase * 0.7)
                 + self.rng.uniform(-rough, rough))
            pts.append((x, y))
            x += 4
        pts += [(self.w + 4, y_bot), (-4, y_bot)]
        self.poly(pts, fill)

    def stepped_sky(self, y0, y1, colors, amp=4.0, wl=90.0):
        """Posterized vertical gradient with gently wavy band boundaries."""
        n = len(colors)
        self.rect(0, y0, self.w, y1, colors[0])
        for i in range(1, n):
            yt = y0 + (y1 - y0) * i / n
            self.wavy_band(yt, y1, colors[i], amp=amp, wl=wl, phase=i * 1.7, rough=0.6)

    def blob(self, cx, cy, rx, ry, fill, n=14, irregular=0.18):
        pts = []
        for i in range(n):
            a = i / n * math.tau
            r = 1 + self.rng.uniform(-irregular, irregular)
            pts.append((cx + math.cos(a) * rx * r, cy + math.sin(a) * ry * r))
        return self.poly(pts, fill)

    def cloud(self, cx, cy, w, h, tones, flat_bottom=True):
        """Cumulus: stacked lobes, shade underneath, highlight on top-left, flat base.
        tones=(shade, mid, light). (cx, cy) is the centre of the flat base line."""
        shade, mid, light = tones
        pad = int(h * 2 + 8)
        tmp = Canvas(int(w + pad * 2), int(h * 2 + pad), seed=self.rng.randint(0, 99999))
        ox, oy = pad, h * 2  # base line inside tmp
        lobes = []
        k = max(3, int(w / (h * 0.8)))
        for i in range(k):
            t = (i + 0.5) / k
            lx = ox + w * t + tmp.rng.uniform(-3, 3)
            arch = math.sin(t * math.pi)
            lr = h * (0.40 + 0.60 * arch) * tmp.rng.uniform(0.8, 1.1)
            lobes.append((lx, oy - lr * 0.55, lr))
        for lx, ly, lr in lobes:
            tmp.blob(lx, ly + 1, lr * 1.0, lr * 0.85, shade, n=12, irregular=0.07)
        for lx, ly, lr in lobes:
            tmp.blob(lx - 1, ly - 2, lr * 0.9, lr * 0.72, mid, n=12, irregular=0.07)
        for lx, ly, lr in lobes:
            tmp.blob(lx - lr * 0.28, ly - lr * 0.38, lr * 0.5, lr * 0.36, light, n=10, irregular=0.1)
        if flat_bottom:
            tmp.d.rectangle([0, int(oy), tmp.w, tmp.h], fill=(0, 0, 0, 0))
            tmp.d.line([(ox - 2, int(oy) - 1), (ox + w + 2, int(oy) - 1)], fill=(0, 0, 0, 0))
        self.img.alpha_composite(tmp.img, (int(cx - w / 2 - pad), int(cy - oy)))

    def streak(self, x0, x1, y, th, fill):
        """Long thin cirrus streak with tapered ends."""
        pts = [(x0, y), (x0 + (x1 - x0) * 0.2, y - th / 2), (x1 - (x1 - x0) * 0.25, y - th / 2),
               (x1, y), (x1 - (x1 - x0) * 0.2, y + th / 2), (x0 + (x1 - x0) * 0.15, y + th / 2)]
        self.poly(pts, fill, jag=0.6, step=8)

    def layer(self):
        return Canvas(self.w, self.h, seed=self.rng.randint(0, 99999))

    def paste(self, other, x, y):
        self.img.alpha_composite(other.img if isinstance(other, Canvas) else other, (int(x), int(y)))


def clear_transparent_rows(img, y0, y1):
    """Utility: make rows [y0, y1) fully transparent."""
    d = ImageDraw.Draw(img)
    d.rectangle([0, y0, img.width - 1, y1 - 1], fill=(0, 0, 0, 0))
