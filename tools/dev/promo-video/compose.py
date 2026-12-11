"""
NTA Athlete CRMS - 60-second product ad, composed from real app footage (ReelCheck pictures + reel.json).
Usage: python compose.py <footage dir> <music.wav> <out.mp4> [--preview N] [--still t1,t2,...]
Story: six chapters coloured like the belt ranks (white -> black), each a part of running a club, then dark mode,
the cloud, the plans, and the end card. Every app picture is the real app with a year of demo data.
"""
import json, math, os, subprocess, sys
from functools import lru_cache
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FOOT, MUSIC, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
ARGS = sys.argv[4:]
W, H, FPS, DUR = 1920, 1080, 30, 60.0
FONTS = r'C:\Users\63960\source\repos\backend\UI\Fonts'
TB = 34   # title bar height drawn around the client area

INK = (46, 58, 47); DEEP = (17, 22, 18); SAGE = (107, 127, 91); SAGE_L = (174, 199, 140)
SAND = (217, 201, 178); CLAY = (201, 111, 79); PAPER = (248, 246, 238); MUTED = (181, 188, 168)
BELTS = {
    'white': ((238, 233, 220), (200, 192, 176)), 'yellow': ((232, 194, 70), (190, 150, 40)),
    'green': ((94, 140, 74), (60, 100, 48)), 'blue': ((60, 111, 168), (36, 76, 126)),
    'red': ((184, 57, 46), (130, 34, 28)), 'black': ((26, 26, 26), (205, 170, 95)),
}

# ---------------------------------------------------------------------------------------------- assets
SHOTS = {s['name']: s for s in json.load(open(os.path.join(FOOT, 'reel.json'), encoding='utf-8'))}


@lru_cache(maxsize=256)
def pic(name):
    if name not in SHOTS:
        raise KeyError(name)
    return Image.open(os.path.join(FOOT, SHOTS[name]['file'])).convert('RGBA')


def have(name):
    return name in SHOTS


def first(*names):
    for n in names:
        if have(n):
            return n
    raise KeyError(names)


def poi(name, key):
    """A control's rectangle (x, y, w, h) in the client area of the picture."""
    s = SHOTS.get(name, {})
    r = (s.get('poi') or {}).get(key)
    return tuple(r) if r else None


@lru_cache(maxsize=64)
def font(kind, size):
    files = {'display': 'BricolageGrotesque-Display-ExtraBold.ttf', 'xb': 'BricolageGrotesque-Text-ExtraBold.ttf',
             'semi': 'BricolageGrotesque-Text-SemiBold.ttf', 'reg': 'BricolageGrotesque-Text-Regular.ttf',
             'data': 'AtkinsonHyperlegible-Regular.ttf', 'datab': 'AtkinsonHyperlegible-Bold.ttf'}
    return ImageFont.truetype(os.path.join(FONTS, files[kind]), size)


# ---------------------------------------------------------------------------------------------- easing
def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def ease(x):          # in-out cubic
    x = clamp(x)
    return 4 * x ** 3 if x < 0.5 else 1 - (-2 * x + 2) ** 3 / 2


def ease_out(x):
    x = clamp(x)
    return 1 - (1 - x) ** 3


def ease_back(x):     # out, slight overshoot
    x = clamp(x)
    c1 = 1.4; c3 = c1 + 1
    return 1 + c3 * (x - 1) ** 3 + c1 * (x - 1) ** 2


def lerp(a, b, p):
    return a + (b - a) * p


def lerp3(a, b, p):
    return tuple(lerp(x, y, p) for x, y in zip(a, b))


def keys(track, t, f=ease):
    """Value at t from [(time, value), ...] with eased moves between keys (values are tuples or floats)."""
    if t <= track[0][0]:
        return track[0][1]
    for (t0, v0), (t1, v1) in zip(track, track[1:]):
        if t <= t1:
            p = f((t - t0) / max(1e-6, t1 - t0))
            return lerp3(v0, v1, p) if isinstance(v0, tuple) else lerp(v0, v1, p)
    return track[-1][1]


# ---------------------------------------------------------------------------------------------- background
def make_bg():
    y = np.linspace(0, 1, H)[:, None]
    x = np.linspace(0, 1, W)[None, :]
    base = np.zeros((H, W, 3))
    for i, (a, b) in enumerate(zip(DEEP, (31, 40, 32))):
        base[..., i] = a + (b - a) * (0.6 * y + 0.4 * x)
    # vignette
    d = np.sqrt((x - 0.55) ** 2 * 1.2 + (y - 0.5) ** 2)
    base *= (1 - 0.35 * np.clip(d - 0.25, 0, 1))[..., None]
    return base


BG = make_bg()
GLOW = None


def glow_layer():
    global GLOW
    if GLOW is None:
        g = 900
        yy, xx = np.mgrid[0:g, 0:g]
        r = np.sqrt((xx - g / 2) ** 2 + (yy - g / 2) ** 2) / (g / 2)
        GLOW = np.clip(1 - r, 0, 1) ** 2.2
    return GLOW


def background(t, tint=SAGE, strength=0.22):
    img = BG.copy()
    g = glow_layer()
    gx = int(W * (0.62 + 0.12 * math.sin(t * 0.21)) - g.shape[1] / 2)
    gy = int(H * (0.42 + 0.10 * math.cos(t * 0.17)) - g.shape[0] / 2)
    x0, y0 = max(0, gx), max(0, gy)
    x1, y1 = min(W, gx + g.shape[1]), min(H, gy + g.shape[0])
    piece = g[y0 - gy:y1 - gy, x0 - gx:x1 - gx][..., None] * strength
    img[y0:y1, x0:x1] = img[y0:y1, x0:x1] * (1 - piece) + np.array(tint) * piece
    return Image.fromarray(img.clip(0, 255).astype(np.uint8), 'RGB').convert('RGBA')


BG_CACHE = {}


def bg_at(t, tint=SAGE, strength=0.22):
    key = (round(t * 6) / 6, tint, strength)   # the glow drifts slowly: six steps a second are enough
    if key not in BG_CACHE:
        if len(BG_CACHE) > 40:
            BG_CACHE.clear()
        BG_CACHE[key] = background(key[0], tint, strength)
    return BG_CACHE[key].copy()


# ---------------------------------------------------------------------------------------------- window chrome
@lru_cache(maxsize=8)
def rounded_mask(w, h, r):
    m = Image.new('L', (w * 2, h * 2), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, w * 2 - 1, h * 2 - 1), r * 2, fill=255)
    return m.resize((w, h), Image.LANCZOS)


@lru_cache(maxsize=8)
def title_bar(w, dark, title='NTA Athlete CRMS'):
    surface = (42, 47, 41) if dark else (231, 221, 205)
    ink = (234, 228, 211) if dark else INK
    bar = Image.new('RGBA', (w, TB), surface + (255,))
    d = ImageDraw.Draw(bar)
    d.text((16, TB // 2), title, font=font('semi', 14), fill=ink, anchor='lm')
    x = w - 24
    c = ink + (200,)
    d.line((x - 6, TB // 2 - 6, x + 6, TB // 2 + 6), fill=c, width=2); d.line((x - 6, TB // 2 + 6, x + 6, TB // 2 - 6), fill=c, width=2)
    x -= 46
    d.rectangle((x - 6, TB // 2 - 6, x + 6, TB // 2 + 6), outline=c, width=2)
    x -= 46
    d.line((x - 6, TB // 2, x + 6, TB // 2), fill=c, width=2)
    return bar


def framed(content, dark, title='NTA Athlete CRMS'):
    """The client-area picture inside a window: title bar, rounded corners, fine edge."""
    w, h = content.size
    win = Image.new('RGBA', (w, h + TB), (0, 0, 0, 0))
    win.paste(title_bar(w, dark, title), (0, 0))
    win.paste(content, (0, TB))
    edge = Image.new('RGBA', win.size, (0, 0, 0, 0))
    ImageDraw.Draw(edge).rounded_rectangle((0, 0, w - 1, h + TB - 1), 12, outline=(255, 255, 255, 40) if dark else (0, 0, 0, 45), width=1)
    win.alpha_composite(edge)
    win.putalpha(Image.composite(win.getchannel('A'), Image.new('L', win.size, 0), rounded_mask(w, h + TB, 12)))
    return win


@lru_cache(maxsize=8)
def shadow(w, h, blur=36, alpha=150):
    pad = blur * 3
    s = Image.new('L', (w + pad * 2, h + pad * 2), 0)
    ImageDraw.Draw(s).rounded_rectangle((pad, pad, pad + w, pad + h), 14, fill=alpha)
    s = s.filter(ImageFilter.GaussianBlur(blur))
    img = Image.new('RGBA', s.size, (0, 0, 0, 0))
    img.putalpha(s)
    return img, pad


def blit(frame, src, x, y, s, alpha=1.0, resample=Image.LANCZOS):
    """Pastes src scaled by s with its top-left at (x, y), cutting it to the frame first (fast zooms)."""
    sw, sh = src.size
    dx0, dy0, dx1, dy1 = max(0.0, x), max(0.0, y), min(W, x + sw * s), min(H, y + sh * s)
    if dx1 <= dx0 or dy1 <= dy0:
        return
    ix0, iy0 = max(0, int(math.floor((dx0 - x) / s))), max(0, int(math.floor((dy0 - y) / s)))
    ix1, iy1 = min(sw, int(math.ceil((dx1 - x) / s))), min(sh, int(math.ceil((dy1 - y) / s)))
    crop = src.crop((ix0, iy0, ix1, iy1))
    ow, oh = max(1, int(round((ix1 - ix0) * s))), max(1, int(round((iy1 - iy0) * s)))
    piece = crop.resize((ow, oh), resample) if abs(s - 1) > 1e-3 else crop
    px, py = int(round(x + ix0 * s)), int(round(y + iy0 * s))
    if alpha < 0.999:
        a = piece.getchannel('A').point(lambda v: int(v * alpha))
        piece = piece.copy(); piece.putalpha(a)
    # keep inside the frame
    cx0, cy0 = max(0, -px), max(0, -py)
    cx1, cy1 = min(piece.width, W - px), min(piece.height, H - py)
    if cx1 <= cx0 or cy1 <= cy0:
        return
    if (cx0, cy0, cx1, cy1) != (0, 0, piece.width, piece.height):
        piece = piece.crop((cx0, cy0, cx1, cy1))
    frame.alpha_composite(piece, (px + cx0, py + cy0))


# ---------------------------------------------------------------------------------------------- the window on stage
class Cam:
    """Where the window sits: its centre (cx, cy) on the frame and its scale."""

    def __init__(self, cx, cy, s):
        self.cx, self.cy, self.s = cx, cy, s

    def tup(self):
        return (self.cx, self.cy, self.s)


CW, CH = Image.open(os.path.join(FOOT, SHOTS['dash']['file'])).size   # client area of every main picture
WW, WH = CW, CH + TB          # window with its title bar
def home(sc=0.88, dy=0.0):
    """The window resting at the right, its right edge fixed, so the text column on the left stays clear."""
    return (W - 46 - WW * sc / 2, H / 2 + 8 + dy, sc)


HOME = home()
CENTER = (W / 2, H / 2 + 4, 0.95)


def focus(rect, fill=0.55, maxs=1.55, minx=None):
    """A camera that frames a client-area rectangle (x, y, w, h) at about `fill` of the frame width."""
    x, y, w, h = rect
    s = clamp(min(W * fill / max(w, 1), H * 0.62 / max(h, 1)), 0.7, maxs)
    # rectangle centre in window coordinates (title bar included)
    rx, ry = x + w / 2, y + TB + h / 2
    tx = minx if minx is not None else W * 0.69
    cx = tx - (rx - WW / 2) * s
    cy = H / 2 - (ry - WH / 2) * s
    return (cx, cy, s)


def to_frame(cam, wx, wy):
    """Window point (client coordinates) -> frame point."""
    cx, cy, s = cam
    return (cx + (wx - WW / 2) * s, cy + (wy + TB - WH / 2) * s)


def place_window(frame, win, cam, alpha=1.0):
    cx, cy, s = cam
    w, h = win.size
    x, y = cx - w * s / 2, cy - h * s / 2
    sh, pad = shadow(w, h)
    blit(frame, sh, x - pad * s, y - pad * s + 18 * s, s, alpha * 0.9, Image.BILINEAR)
    blit(frame, win, x, y, s, alpha)


# ---------------------------------------------------------------------------------------------- content (client area at a time)
def dim(img, amount):
    over = Image.new('RGBA', img.size, (8, 10, 8, int(255 * amount)))
    out = img.copy(); out.alpha_composite(over)
    return out


@lru_cache(maxsize=32)
def dialog_framed(name):
    d = pic(name)
    s = SHOTS[name]
    dark = s.get('dark', False)
    return framed(d, dark, s.get('title') or '')


def with_dialog(base, dlg, p):
    """Main picture `base` with dialog picture `dlg` popped in by p (0..1)."""
    img = dim(pic(base), 0.42 * clamp(p * 1.5))
    d = dialog_framed(dlg)
    s = SHOTS[dlg]
    x, y = s.get('x', (CW - d.width) // 2), s.get('y', (CH - d.height) // 2) - TB
    q = ease_back(p)
    scale = 0.94 + 0.06 * q
    dw, dh = d.size
    sh, pad = shadow(dw, dh, 28, 170)
    ox = x + dw * (1 - scale) / 2; oy = y + dh * (1 - scale) / 2
    tmp = Image.new('RGBA', (CW, CH), (0, 0, 0, 0))
    sh_s = sh.resize((max(1, int(sh.width * scale)), max(1, int(sh.height * scale))), Image.BILINEAR)
    d_s = d.resize((max(1, int(dw * scale)), max(1, int(dh * scale))), Image.LANCZOS) if scale < 0.999 else d
    a = clamp(p * 2.2)
    if a < 0.999:
        d_s = d_s.copy(); d_s.putalpha(d_s.getchannel('A').point(lambda v: int(v * a)))
        sh_s = sh_s.copy(); sh_s.putalpha(sh_s.getchannel('A').point(lambda v: int(v * a)))
    paste_clip(tmp, sh_s, int(ox - pad * scale), int(oy - pad * scale + 14))
    paste_clip(tmp, d_s, int(ox), int(oy))
    img.alpha_composite(tmp)
    return img


def paste_clip(dst, src, x, y):
    cx0, cy0 = max(0, -x), max(0, -y)
    cx1, cy1 = min(src.width, dst.width - x), min(src.height, dst.height - y)
    if cx1 <= cx0 or cy1 <= cy0:
        return
    dst.alpha_composite(src.crop((cx0, cy0, cx1, cy1)), (x + cx0, y + cy0))


def with_menu(base, menu, p):
    img = pic(base).copy()
    m = pic(menu)
    s = SHOTS[menu]
    a = clamp(p * 2)
    sh, pad = shadow(m.width, m.height, 14, 120)
    ms = m.copy(); ms.putalpha(ms.getchannel('A').point(lambda v: int(v * a)))
    shs = sh.copy(); shs.putalpha(shs.getchannel('A').point(lambda v: int(v * a)))
    y = s['y'] - int((1 - ease_out(p)) * 8)
    paste_clip(img, shs, s['x'] - pad, y - pad + 8)
    paste_clip(img, ms, s['x'], y)
    return img


def blend(a, b, p):
    if p <= 0:
        return a
    if p >= 1:
        return b
    return Image.blend(a, b, p)


# A content track: [(local start, spec), ...]; consecutive specs crossfade over XF seconds.
XF = 0.32


def spec_image(spec, t):
    kind = spec[0]
    if kind == 'pic':
        return pic(spec[1])
    if kind == 'seq':                      # ('seq', [names], seconds per picture)
        names, step = spec[1], spec[2]
        return pic(names[min(len(names) - 1, int(t / step))])
    if kind == 'dialog':                   # ('dialog', base, [dialog pictures], seconds per picture, pop-in time)
        base, names, step, pop = spec[1], spec[2], spec[3], spec[4] if len(spec) > 4 else 0.28
        n = names[min(len(names) - 1, int(t / step))]
        return with_dialog(base, n, clamp(t / pop))
    if kind == 'menu':
        return with_menu(spec[1], spec[2], clamp(t / 0.2))
    raise ValueError(kind)


def is_dark(spec):
    names = [spec[1]] if spec[0] in ('pic',) else spec[1] if spec[0] == 'seq' else [spec[1]]
    return any(SHOTS.get(n, {}).get('dark') for n in names)


def content_at(track, t):
    idx = 0
    for i, (st, _) in enumerate(track):
        if t >= st:
            idx = i
    st, spec = track[idx]
    img = spec_image(spec, t - st)
    dark = is_dark(spec)
    if idx + 1 < len(track):
        nst, nspec = track[idx + 1]
        if t > nst - XF:
            p = ease((t - (nst - XF)) / XF)
            img = blend(img.convert('RGBA'), spec_image(nspec, 0).convert('RGBA'), p)
            dark = is_dark(nspec) if p > 0.5 else dark
    return img, dark


# ---------------------------------------------------------------------------------------------- text
def spaced(d, xy, text, f, fill, spacing):
    x, y = xy
    for ch in text:
        d.text((x, y), ch, font=f, fill=fill)
        x += d.textlength(ch, font=f) + spacing
    return x


def text_width(text, f):
    return ImageDraw.Draw(Image.new('L', (1, 1))).textlength(text, font=f)


def wrap(text, f, width):
    words, lines, cur = text.split(' '), [], ''
    for w_ in words:
        trial = (cur + ' ' + w_).strip()
        if text_width(trial, f) <= width or not cur:
            cur = trial
        else:
            lines.append(cur); cur = w_
    lines.append(cur)
    return lines


@lru_cache(maxsize=512)
def word_img(word, kind, size, color):
    f = font(kind, size)
    w = int(text_width(word, f)) + 8
    h = int(size * 1.35)
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(img).text((2, int(size * 0.12)), word, font=f, fill=color)
    return img


def headline(frame, text, x, y, t, t_in, t_out, size=68, color=PAPER, width=560, kind='display', align='left', stagger=0.055):
    """Words rise and fade in one after another; the whole block fades and lifts out at t_out."""
    if t < t_in - 0.01 or t > t_out + 0.35:
        return y
    f = font(kind, size)
    lines = wrap(text, f, width)
    out = clamp((t - t_out) / 0.3)
    lh = int(size * 1.08)
    k = 0
    for li, line in enumerate(lines):
        lw = text_width(line, f)
        cx = x if align == 'left' else x - lw / 2
        for word in line.split(' '):
            p = ease_out((t - t_in - k * stagger) / 0.42)
            k += 1
            a = p * (1 - out)
            if a > 0.01:
                img = word_img(word, kind, size, color)
                if a < 0.999:
                    img = img.copy(); img.putalpha(img.getchannel('A').point(lambda v, a=a: int(v * a)))
                frame.alpha_composite(img, (int(cx), int(y + li * lh + (1 - p) * 26 - out * 14)))
            cx += text_width(word + ' ', f)
    return y + len(lines) * lh


def eyebrow(frame, text, x, y, t, t_in, t_out, color=SAGE_L, belt=None, size=17):
    if t < t_in or t > t_out + 0.35:
        return
    a = ease_out((t - t_in) / 0.4) * (1 - clamp((t - t_out) / 0.3))
    layer = Image.new('RGBA', (900, 40), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    tx = 0
    if belt:
        c, edge = BELTS[belt]
        d.rounded_rectangle((0, 12, 46, 26), 4, fill=c + (255,), outline=edge + (255,), width=2)
        tx = 60
    spaced(d, (tx, 9), text, font('xb', size), color + (255,), size * 0.16)
    if a < 0.999:
        layer.putalpha(layer.getchannel('A').point(lambda v: int(v * a)))
    frame.alpha_composite(layer, (int(x - (1 - a) * 18), int(y)))


def scrim(frame, strength=0.75, width=820, solid=0):
    """Darkens the left of the frame behind the text: solid up to `solid` px, then fading out by `width`."""
    xs = np.arange(width)
    fade = np.clip((width - xs) / max(1, width - solid), 0, 1) ** 1.4
    fade[:solid] = 1
    a = Image.fromarray(np.tile((fade * 255 * strength).astype(np.uint8), (H, 1)), 'L')
    layer = Image.new('RGBA', (width, H), DEEP + (0,))
    layer.putalpha(a)
    frame.alpha_composite(layer, (0, 0))


# ---------------------------------------------------------------------------------------------- pointer
ARROW = [(0, 0), (0, 22), (5.5, 17), (9.5, 26), (13, 24.5), (9, 16), (16, 16)]


def cursor(frame, x, y, press=0.0):
    s = 1.25 * (1 - 0.12 * press)
    pts = [(x + px * s, y + py * s) for px, py in ARROW]
    sh = Image.new('RGBA', (60, 70), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([(p[0] - x + 14, p[1] - y + 16) for p in pts], fill=(0, 0, 0, 120))
    sh = sh.filter(ImageFilter.GaussianBlur(3))
    paste_clip(frame, sh, int(x - 12), int(y - 12))
    d = ImageDraw.Draw(frame)
    d.polygon(pts, fill=(255, 255, 255, 255), outline=(20, 20, 20, 255))
    d.line(pts + [pts[0]], fill=(20, 20, 20, 255), width=2, joint='curve')


def ripple(frame, x, y, p, color=SAGE_L):
    if p <= 0 or p >= 1:
        return
    r = 10 + 46 * ease_out(p)
    a = int(220 * (1 - p))
    layer = Image.new('RGBA', (140, 140), (0, 0, 0, 0))
    ImageDraw.Draw(layer).ellipse((70 - r, 70 - r, 70 + r, 70 + r), outline=color + (a,), width=4)
    paste_clip(frame, layer, int(x - 70), int(y - 70))


class Pointer:
    """Keys: (time, ('poi', picture, control) | (x, y) client point, click?)."""

    def __init__(self, keys_):
        self.keys = keys_

    def point(self, k):
        target = k[1]
        if target[0] == 'poi':
            r = poi(target[1], target[2])
            if not r:
                return None
            return (r[0] + r[2] * 0.5, r[1] + r[3] * 0.55)
        return target

    def draw(self, frame, t, cam):
        pts = [(k[0], self.point(k), k[2] if len(k) > 2 else False) for k in self.keys]
        pts = [p for p in pts if p[1] is not None]
        if not pts or t < pts[0][0] - 0.25 or t > pts[-1][0] + 0.9:
            return
        pos = keys([(p[0], p[1]) for p in pts], t)
        fx, fy = to_frame(cam, *pos)
        press = 0.0
        for when, _, click in pts:
            if click and when - 0.05 <= t <= when + 0.6:
                ripple(frame, fx, fy, (t - when) / 0.6)
                press = max(press, 1 - abs(t - when - 0.06) / 0.12) if t < when + 0.2 else press
        cursor(frame, fx, fy, clamp(press))


# ---------------------------------------------------------------------------------------------- an app scene
class AppScene:
    def __init__(self, t0, t1, track, cams, texts=(), pointer=None, belt=None, eyebrow_text=None, layout='left'):
        self.t0, self.t1, self.track, self.cams = t0, t1, track, cams
        self.texts, self.pointer, self.belt, self.eyebrow_text, self.layout = texts, pointer, belt, eyebrow_text, layout

    def render(self, t):
        lt = t - self.t0
        frame = bg_at(t)
        content, dark = content_at(self.track, lt)
        win = framed(content, dark)
        cam = keys(self.cams, lt)
        place_window(frame, win, cam)
        if self.texts or self.eyebrow_text:
            zoomed = cam[2] > 0.95
            scrim(frame, 0.97 if zoomed else 0.7, 1060 if zoomed else 760, 640 if zoomed else 0)
        if self.eyebrow_text:
            eyebrow(frame, self.eyebrow_text, 96, 300, lt, 0.25, (self.t1 - self.t0) - 0.25, belt=self.belt)
        for (txt, a, b) in self.texts:
            headline(frame, txt, 96, 350, lt, a, b, size=64, width=520)
        if self.pointer:
            self.pointer.draw(frame, lt, cam)
        return frame


# ---------------------------------------------------------------------------------------------- belt mark and title cards
BELT_PARTS = [
    [(2, 9), (24, 9), (24, 17), (2, 17)], [(40, 9), (62, 9), (62, 17), (40, 17)],
    [(25, 4), (39, 5), (41, 20), (24, 21)], [(27, 21), (33, 21), (18, 38), (11, 34)], [(31, 21), (37, 21), (53, 34), (46, 38)],
]


def belt_mark(frame, cx, cy, width, t, t_in, color=SAND, stagger=0.16, alpha=1.0):
    s = width / 64
    layer = Image.new('RGBA', (int(width + 40), int(40 * s + 40)), (0, 0, 0, 0))
    big = Image.new('RGBA', (layer.width * 2, layer.height * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    order = [2, 0, 1, 3, 4]
    for k, i in enumerate(order):
        p = ease_back((t - t_in - k * stagger) / 0.45)
        if p <= 0:
            continue
        poly = BELT_PARTS[i]
        mx = sum(x for x, _ in poly) / 4; my = sum(y for _, y in poly) / 4
        sc = 0.6 + 0.4 * p
        pts = [((mx + (x - mx) * sc) * s * 2 + 40, (my + (y - my) * sc - (1 - clamp(p)) * 6) * s * 2 + 40) for x, y in poly]
        a = int(255 * clamp(p) * alpha)
        d.polygon(pts, fill=color + (a,))
    layer = big.resize(layer.size, Image.LANCZOS)
    paste_clip(frame, layer, int(cx - layer.width / 2), int(cy - layer.height / 2))


def center_text(frame, text, cy, kind, size, color, alpha=1.0, spacing=0):
    f = font(kind, size)
    d = ImageDraw.Draw(frame)
    if spacing:
        w = sum(text_width(c, f) for c in text) + spacing * (len(text) - 1)
        layer = Image.new('RGBA', (int(w) + 10, int(size * 1.5)), (0, 0, 0, 0))
        spaced(ImageDraw.Draw(layer), (0, 0), text, f, color + (int(255 * alpha),), spacing)
        paste_clip(frame, layer, int(W / 2 - w / 2), int(cy - size * 0.6))
        return
    layer = Image.new('RGBA', (int(text_width(text, f)) + 10, int(size * 1.5)), (0, 0, 0, 0))
    ImageDraw.Draw(layer).text((0, 0), text, font=f, fill=color + (int(255 * alpha),))
    paste_clip(frame, layer, int(W / 2 - layer.width / 2), int(cy - size * 0.6))


# ---------------------------------------------------------------------------------------------- belt wipe between chapters
def belt_wipe(old, new, p, belt):
    """A belt sweeps across: the new chapter is behind it, the old one ahead of it."""
    c, edge = BELTS[belt]
    band = 300
    skew = 220
    x = lerp(-band - skew, W + skew, ease(p))     # band's left edge at the top
    mask = Image.new('L', (W, H), 0)
    ImageDraw.Draw(mask).polygon([(0, 0), (x, 0), (x - skew, H), (0, H)], fill=255)
    out = Image.composite(new, old, mask)
    d = ImageDraw.Draw(out)
    poly = [(x, 0), (x + band, 0), (x + band - skew, H), (x - skew, H)]
    d.polygon(poly, fill=c + (255,))
    # stitching along the belt and a darker edge
    for off in (34, band - 34):
        for k in range(0, H, 26):
            y0, y1 = k, k + 14
            x0 = x + off - skew * y0 / H; x1 = x + off - skew * y1 / H
            d.line((x0, y0, x1, y1), fill=edge + (255,), width=3)
    d.line((x, 0, x - skew, H), fill=edge + (255,), width=6)
    d.line((x + band, 0, x + band - skew, H), fill=edge + (255,), width=6)
    return out


# ---------------------------------------------------------------------------------------------- the story
def P(name, *control):
    return ('poi', name, control[0]) if control else None


def seq_names(prefix):
    return sorted(n for n in SHOTS if n.startswith(prefix))


SCENES = []
CHAPTER_WIPES = {8.0: 'white', 14.0: 'yellow', 20.0: 'green', 26.0: 'blue', 32.0: 'red', 38.0: 'black'}


class Intro:
    t0, t1 = 0.0, 4.0

    def render(self, t):
        frame = bg_at(t, SAGE, 0.18)
        up = ease((t - 3.2) / 0.8)
        belt_mark(frame, W / 2, H / 2 - 70 - up * 40, 300 - up * 60, t, 0.05, SAND)
        a = 1 - clamp((t - 3.45) / 0.5)
        if a > 0:
            headline(frame, 'Every club runs on discipline.', W / 2, H / 2 + 70, t, 1.0, 3.45, size=74, width=1500, align='center')
        return frame


class Title:
    t0, t1 = 4.0, 8.0

    def render(self, t):
        lt = t - self.t0
        frame = bg_at(t, SAGE, 0.26)
        # the window rises in from below with a tilt that settles
        rise = ease_out((lt - 1.2) / 1.4)
        if lt > 1.1:
            cam = (W / 2, lerp(H + 420, H / 2 + 150, rise), lerp(0.62, 0.74, rise))
            win = framed(pic('dash'), False)
            place_window(frame, win, cam, alpha=clamp((lt - 1.1) / 0.4))
            # fade the lower part into the stage so the lockup stays readable
            g = np.linspace(0, 1, 420) ** 1.4 * 255
            layer = Image.new('RGBA', (W, 420), DEEP + (0,))
            layer.putalpha(Image.fromarray(np.tile(g[::-1].astype(np.uint8)[:, None], (1, W)), 'L'))
            frame.alpha_composite(layer, (0, 0))
        lift = ease((lt - 1.0) / 1.2)
        cy = lerp(H / 2 - 40, 190, lift)
        sz = lerp(1.0, 0.72, lift)
        belt_mark(frame, W / 2, cy - 165 * sz, 170 * sz, lt, -1, SAND)
        a = ease_out(lt / 0.35)
        center_text(frame, 'INTRODUCING', cy - 40 * sz - 34, 'xb', int(18 * sz + 2), SAGE_L, a * (1 - clamp((lt - 1.0) / 0.4)), spacing=5)
        center_text(frame, 'NTA Athlete CRMS', cy + 26 * sz, 'display', int(108 * sz), PAPER, a)
        b = ease_out((lt - 1.5) / 0.6) * (1 - clamp((lt - 3.75) / 0.25))
        if b > 0:
            center_text(frame, 'The club management system built for taekwondo.', cy + 110 * sz, 'semi', 34, MUTED, b)
        return frame


def chapter(t0, belt, number, title, track, cams, texts, pointer=None):
    return AppScene(t0, t0 + 6.0, track, cams, texts, pointer, belt, f'{number} · {belt.upper()} BELT · {title}')


def build():
    S = SCENES
    S.append(Intro())
    S.append(Title())

    # 01 white: first contact
    leads, trials, emails = first('leads'), first('trials'), first('emails')
    S.append(chapter(8.0, 'white', '01', 'FIRST CONTACT',
                     [(0, ('pic', leads)), (2.3, ('pic', trials)), (4.1, ('pic', emails))],
                     [(0, home(0.84)), (2.2, home(0.88)), (2.3, home(0.86)), (4.0, home(0.89)), (4.1, home(0.86)), (6, home(0.9))],
                     [('Capture every inquiry.', 0.35, 2.1), ('Book the free trial.', 2.45, 3.9), ('Follow-up emails, drafted for you.', 4.2, 5.75)],
                     Pointer([(0.3, (420, 300)), (0.9, ('poi', leads, 'btnNavLeads')), (1.15, ('poi', leads, 'btnNavLeads'), True),
                              (2.0, (560, 120)), (2.25, (560, 120), True), (3.9, (640, 120)), (4.05, (640, 120), True), (5.6, (900, 330))])))

    # 02 yellow: enrollment (typing, the derived age and weight classes, then the payment and its change)
    typing = seq_names('enroll-type-')
    track = [(0, ('pic', 'dash')),
             (0.9, ('dialog', 'dash', ['enroll-0'] + typing, 1.3 / max(1, len(typing) + 1))),
             (2.3, ('dialog', 'dash', ['enroll-filled'], 1, 0.001)),
             (3.6, ('dialog', 'dash', ['enroll-plan', 'enroll-paid'], 0.7, 0.001))]
    df = SHOTS.get('enroll-filled', {})
    cat = poi('enroll-filled', 'txtAgeCategory')
    cams = [(0, home(0.86)), (2.3, home(0.88))]
    if cat:
        r = (df.get('x', 0) + cat[0] - 190, df.get('y', 0) + cat[1] - 70, 560, 190)
        cams += [(2.8, focus(r, 0.48, 1.4)), (3.4, focus(r, 0.48, 1.4))]
    pay = poi('enroll-paid', 'txtChange')
    dp = SHOTS.get('enroll-paid', {})
    cams += [(3.75, home(0.88))]
    if pay:
        r = (dp.get('x', 0) + pay[0] - 260, dp.get('y', 0) + pay[1] - 90, 520, 220)
        cams += [(4.5, home(0.88)), (5.0, focus(r, 0.46, 1.35)), (6, focus(r, 0.46, 1.38))]
    S.append(chapter(14.0, 'yellow', '02', 'ENROLLMENT', track, cams,
                     [('Enroll in two simple steps.', 0.35, 3.45), ('Paid at the counter. Change worked out.', 3.7, 5.75)],
                     Pointer([(0.1, (560, 380)), (0.6, ('poi', 'dash', 'btnEnroll')), (0.75, ('poi', 'dash', 'btnEnroll'), True),
                              (1.3, dlg_point('enroll-0', 'txtFirst')), (2.2, dlg_point('enroll-0', 'txtFirst')),
                              (3.2, dlg_point('enroll-filled', 'btnNext')), (3.42, dlg_point('enroll-filled', 'btnNext'), True),
                              (4.4, dlg_point('enroll-paid', 'txtChange')), (5.6, dlg_point('enroll-paid', 'txtChange'))])))

    # 03 green: attendance
    ctyping = seq_names('checkin-type-')
    track = [(0, ('pic', first('dash-hover-checkin', 'dash'))),
             (0.8, ('dialog', 'dash', ['checkin-0'] + ctyping, 1.2 / max(1, len(ctyping) + 1))),
             (2.1, ('dialog', 'dash', ['checkin-verdict', 'checkin-hover'], 0.9, 0.001)),
             (3.5, ('pic', first('dash-after'))),
             (4.6, ('pic', first('reports-scroll-10', 'reports-scroll-08', 'reports-scroll-00')))]
    verdict = SHOTS.get('checkin-verdict', {})
    out = poi('checkin-verdict', 'pnlOutcome')
    cams = [(0, home(0.86)), (2.1, home(0.88))]
    if out:
        r = (verdict.get('x', 0) + out[0], verdict.get('y', 0) + out[1], out[2], out[3])
        cams += [(2.6, focus(r, 0.5, 1.4)), (3.3, focus(r, 0.5, 1.4))]
    recent = poi('dash-after', 'pnlRecent')
    cams += [(3.5, home(0.88))]
    if recent:
        cams += [(4.4, focus(recent, 0.5, 1.3))]
    cams += [(4.6, home(0.88)), (6, home(0.9))]
    S.append(chapter(20.0, 'green', '03', 'ATTENDANCE', track, cams,
                     [("Check-ins that know who's paid.", 0.35, 4.4), ('See your busiest days.', 4.75, 5.75)],
                     Pointer([(0.05, (900, 300)), (0.5, ('poi', 'dash', 'btnCheckIn')), (0.62, ('poi', 'dash', 'btnCheckIn'), True),
                              (1.2, dlg_point('checkin-0', 'cboAthlete')), (2.0, dlg_point('checkin-0', 'cboAthlete')),
                              (3.0, dlg_point('checkin-verdict', 'btnCheckIn')), (3.3, dlg_point('checkin-verdict', 'btnCheckIn'), True)])))

    # 04 blue: promotion tests and tournaments
    tests, tour = first('tests-open'), first('tour-open')
    track = [(0, ('pic', tests)), (0.9, ('dialog', tests, ['results-0', 'results-passed'], 0.75)),
             (2.5, ('pic', tour)), (3.2, ('dialog', tour, ['entries-0', 'entries-all'], 0.85)), (5.0, ('pic', first('tour-submitted', 'tour-open')))]
    S.append(chapter(26.0, 'blue', '04', 'TESTS & TOURNAMENTS', track,
                     [(0, home(0.86)), (2.4, home(0.89)), (2.5, home(0.86)), (4.9, home(0.89)), (5.0, home(0.87)), (6, home(0.9))],
                     [('Promotion tests, start to finish.', 0.35, 2.3), ('Tournament rosters, divisions assigned.', 2.6, 5.75)],
                     Pointer([(0.3, ('poi', tests, 'btnCollect')), (0.6, ('poi', tests, 'btnAdd')),
                              (1.2, dlg_point('results-0', 'btnAllPassed')), (1.5, dlg_point('results-0', 'btnAllPassed'), True),
                              (2.7, ('poi', tour, 'btnAdd')), (3.0, ('poi', tour, 'btnAdd'), True), (3.9, (760, 220)), (4.1, (760, 220), True)])))

    # 05 red: retention and email
    emails_ = first('emails')
    track = [(0, ('pic', first('atrisk'))), (1.7, ('dialog', emails_, ['email-0', 'email-hover'], 0.9)),
             (3.6, ('pic', first('insights-evidence'))), (4.8, ('pic', first('insights-campaigns', 'insights-works')))]
    S.append(chapter(32.0, 'red', '05', 'RETENTION', track,
                     [(0, home(0.86)), (1.6, home(0.89)), (1.7, home(0.88)), (3.5, home(0.9)), (3.6, home(0.86)), (6, home(0.9))],
                     [("Spot who's slipping away.", 0.35, 1.5), ("Every email reviewed before it's sent.", 1.8, 3.4), ('Retention backed by evidence.', 3.75, 5.75)],
                     Pointer([(0.4, (700, 300)), (1.3, (760, 360)), (2.4, dlg_point('email-hover', 'btnSend')), (2.9, dlg_point('email-hover', 'btnSend')),
                              (3.1, dlg_point('email-hover', 'btnSend'), True)])))

    # 06 black: mastery (catalogs, reports, branches)
    scroll = seq_names('reports-scroll-')
    track = [(0, ('pic', first('catalog-belts', 'catalog'))), (0.9, ('pic', first('catalog-weights', 'catalog-plans', 'catalog', 'catalog-belts'))),
             (2.0, ('seq', scroll, 2.2 / max(1, len(scroll)))), (4.4, ('pic', first('consolidation')))]
    S.append(chapter(38.0, 'black', '06', 'MASTERY', track,
                     [(0, home(0.86)), (2.0, home(0.88)), (4.3, home(0.9)), (4.4, home(0.86)), (6, home(0.9))],
                     [('Your belts. Your plans. Your rules.', 0.35, 1.85), ('Reports that answer.', 2.15, 4.2), ('Every branch in one view.', 4.55, 5.75)]))

    S.append(DarkScene())
    S.append(CloudScene())
    S.append(EndScene())


def dlg_point(name, control):
    """A dialog control's centre in main-window client coordinates."""
    s = SHOTS.get(name)
    r = poi(name, control)
    if not s or not r:
        return (CW / 2, CH / 2)
    return (s.get('x', 0) + r[0] + r[2] / 2, s.get('y', 0) + r[1] + r[3] / 2)


class DarkScene:
    """Day shift, night shift: the settings menu, the switch, night spreading from it, then a cut on every beat."""
    t0, t1 = 44.0, 50.0

    def render(self, t):
        lt = t - self.t0
        frame = bg_at(t, SAGE, 0.2)
        gear = poi('dark-before', 'btnSettings') or (1100, 20, 38, 38)
        gx, gy = gear[0] + gear[2] / 2, gear[1] + gear[3] / 2
        menu = SHOTS.get('settings-menu')
        sw = (gx, gy)
        if menu:
            item = (menu.get('poi') or {}).get('mnuDarkMode')
            if item:
                sw = (menu['x'] + item[0] + item[2] - 34, menu['y'] + item[1] + item[3] / 2)
        if lt < 2.0:
            zs = 1.12
            near = (W / 2 + 120 - (gx - WW / 2) * zs, 470 - (gy + TB - WH / 2) * zs, zs)
            cam = keys([(0, (W / 2, H / 2 + 150, 0.8)), (0.7, near), (2.0, near)], lt)
            if lt < 0.75:
                win = framed(pic('dark-before'), False)
            elif lt < 1.15:
                win = framed(with_menu('dark-before', 'settings-menu', (lt - 0.75) / 0.2), False)
            else:
                light = with_menu('dark-before', 'settings-menu', 1)
                night = with_menu('dark-dash', first('settings-menu-dark', 'settings-menu'), 1) if lt < 1.6 else pic('dark-dash')
                r = ease((lt - 1.15) / 0.75) * 1700
                mask = Image.new('L', (CW, CH + TB), 0)
                ImageDraw.Draw(mask).ellipse((sw[0] - r, sw[1] + TB - r, sw[0] + r, sw[1] + TB + r), fill=255)
                win = Image.composite(framed(night, True), framed(light, False), mask)
            place_window(frame, win, cam)
            top_shade(frame)
            headline(frame, 'Day shift.', W / 2, 150, lt, 0.2, 1.3, size=80, width=1600, align='center')
            headline(frame, 'Night shift.', W / 2, 150, lt, 1.45, 3.9, size=80, width=1600, align='center', color=SAGE_L)
            Pointer([(0.2, (gx - 160, gy + 140)), (0.62, ('poi', 'dark-before', 'btnSettings')), (0.72, ('poi', 'dark-before', 'btnSettings'), True),
                     (1.0, sw), (1.12, sw, True)]).draw(frame, lt, cam)
            return frame
        # 46-50: a cut on every beat through the app at night
        shots = [n for n in ('dark-dash', 'dark-reports', 'dark-payments', 'dark-attendance', 'dark-tests', 'dark-insights', 'dark-catalog', 'dark-consolidation') if have(n)]
        k = min(len(shots) - 1, int((lt - 2.0) / 0.5))
        within = (lt - 2.0) - k * 0.5
        zoom = 0.78 + 0.03 * within / 0.5
        cam = (W / 2, H / 2 + 120, zoom)
        place_window(frame, framed(pic(shots[k]), True), cam)
        top_shade(frame)
        headline(frame, 'Night shift.', W / 2, 150, lt, 1.45, 3.9, size=80, width=1600, align='center', color=SAGE_L)
        if lt > 3.9:
            a = ease_out((lt - 3.9) / 0.4)
            center_text(frame, 'DARK MODE', 150, 'xb', 22, SAGE_L, a, spacing=5)
            center_text(frame, 'One click. Every screen.', 205, 'display', 64, PAPER, a)
        return frame


def top_shade(frame, height=330):
    g = np.linspace(1, 0, height) ** 1.2 * 255 * 0.96
    top = Image.new('RGBA', (W, height), DEEP + (0,))
    top.putalpha(Image.fromarray(np.tile(g.astype(np.uint8)[:, None], (1, W)), 'L'))
    frame.alpha_composite(top, (0, 0))


class CloudScene:
    """Sync to the cloud, then the three plans."""
    t0, t1 = 50.0, 54.0

    def render(self, t):
        lt = t - self.t0
        frame = bg_at(t, SAGE, 0.24)
        if lt < 1.7:
            sync = poi('dash', 'btnSync') or (900, 20, 180, 40)
            sx, sy = sync[0] + sync[2] / 2, sync[1] + TB + sync[3] / 2
            zs = 1.3
            near = (W / 2 - (sx - WW / 2) * zs, 600 - (sy - WH / 2) * zs, zs)
            cam = keys([(0, (W / 2, H / 2 + 170, 0.86)), (0.6, near)], lt)
            win = framed(pic('dash'), False)
            place_window(frame, win, cam, alpha=1 - clamp((lt - 1.45) / 0.25))
            g = np.linspace(1, 0, 520) ** 1.3 * 255
            top = Image.new('RGBA', (W, 520), DEEP + (0,))
            top.putalpha(Image.fromarray(np.tile(g.astype(np.uint8)[:, None], (1, W)), 'L'))
            frame.alpha_composite(top, (0, 0))
            center_text(frame, 'CLOUD BACKUP', 150, 'xb', 18, SAGE_L, ease_out((lt - 0.1) / 0.4) * (1 - clamp((lt - 1.45) / 0.25)), spacing=4)
            headline(frame, 'Every change backed up to the cloud.', W / 2, 190, lt, 0.2, 1.45, size=66, width=1500, align='center')
            Pointer([(0.2, (sync[0] - 80, sync[1] + 140)), (0.75, ('poi', 'dash', 'btnSync')), (0.95, ('poi', 'dash', 'btnSync'), True)]).draw(frame, lt, cam)
            return frame
        plans = [('Basic', '₱0', ['Leads, trials & emails', 'Enrollment & attendance', 'Payments & feedback']),
                 ('Standard', '₱999', ['Everything in Basic', 'Promotion tests & tournaments', 'Retention & reports']),
                 ('Premium', '₱2,799', ['Everything in Standard', 'More branches', 'Consolidated reports'])]
        center_text(frame, 'Pick the plan that fits your club', 190, 'display', 54, PAPER, ease_out((lt - 1.75) / 0.4))
        cw, ch, gap = 470, 440, 46
        x0 = (W - (3 * cw + 2 * gap)) / 2
        for i, (name, price, lines) in enumerate(plans):
            p = ease_back((lt - 1.85 - i * 0.12) / 0.5)
            if p <= 0:
                continue
            card = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
            d = ImageDraw.Draw(card)
            top = (53, 59, 50) if i < 2 else (62, 74, 55)
            d.rounded_rectangle((0, 0, cw - 1, ch - 1), 26, fill=top + (255,), outline=(255, 255, 255, 28), width=2)
            if i == 2:
                d.rounded_rectangle((cw - 170, 24, cw - 24, 58), 17, fill=SAGE_L + (255,))
                d.text((cw - 97, 41), 'BRANCHES', font=font('xb', 15), fill=(26, 32, 24), anchor='mm')
            spaced(d, (36, 32), name.upper(), font('xb', 18), SAGE_L + (255,), 3)
            d.text((36, 78), price, font=font('display', 72), fill=PAPER)
            d.text((40 + text_width(price, font('display', 72)), 128), '/ month', font=font('semi', 22), fill=MUTED)
            for k, line in enumerate(lines):
                y = 206 + k * 62
                d.ellipse((38, y + 6, 52, y + 20), fill=SAGE_L)
                d.text((68, y), line, font=font('semi', 25), fill=(234, 228, 211))
            sh, pad = shadow(cw, ch, 26, 160)
            y = 290 + (1 - clamp(p)) * 80
            x = x0 + i * (cw + gap)
            blit(frame, sh, x - pad, y - pad + 16, 1.0, clamp(p) * 0.9, Image.BILINEAR)
            if clamp(p) < 0.999:
                card.putalpha(card.getchannel('A').point(lambda v, a=clamp(p): int(v * a)))
            frame.alpha_composite(card, (int(x), int(y)))
        return frame


class EndScene:
    t0, t1 = 54.0, 60.0

    def render(self, t):
        lt = t - self.t0
        frame = bg_at(t, SAGE, 0.3)
        out = 1 - clamp((lt - 5.2) / 0.8)
        belt_mark(frame, W / 2, H / 2 - 150, 230, lt, 0.0, SAND, alpha=out)
        center_text(frame, 'NTA Athlete CRMS', H / 2 + 10, 'display', 104, PAPER, ease_out((lt - 0.35) / 0.5) * out)
        center_text(frame, 'Run your club like a black belt.', H / 2 + 118, 'semi', 40, SAGE_L, ease_out((lt - 1.0) / 0.5) * out)
        center_text(frame, 'LEADS · ENROLLMENT · ATTENDANCE · PAYMENTS · TESTS · TOURNAMENTS · RETENTION · REPORTS',
                    H / 2 + 220, 'xb', 17, MUTED, ease_out((lt - 1.7) / 0.6) * out, spacing=3)
        return frame


# ---------------------------------------------------------------------------------------------- render
def scene_at(t):
    for s in SCENES:
        if s.t0 <= t < s.t1:
            return s
    return SCENES[-1]


def render(t):
    for c, belt in CHAPTER_WIPES.items():
        if c - 0.3 <= t < c + 0.3:
            old = scene_at(c - 0.3).render(min(t, c - 0.001))
            new = scene_at(c).render(max(t, c))
            return belt_wipe(old.convert('RGB'), new.convert('RGB'), (t - (c - 0.3)) / 0.6, belt)
    frame = scene_at(t).render(t)
    # dissolves where scenes change without a belt
    for c in (4.0, 44.0, 50.0, 54.0):
        if c - 0.18 <= t < c + 0.18 and not (c - 0.001 < t < c + 0.001):
            other = scene_at(c - 0.01 if t >= c else c).render(c - 0.001 if t >= c else c)
            p = (t - (c - 0.18)) / 0.36
            a, b = (other, frame) if t >= c else (frame, other)
            return Image.blend(a.convert('RGB'), b.convert('RGB'), ease(p))
    return frame.convert('RGB')


def main():
    build()
    if '--still' in ARGS:
        times = [float(x) for x in ARGS[ARGS.index('--still') + 1].split(',')]
        os.makedirs(OUT, exist_ok=True)
        for tt in times:
            render(tt).save(os.path.join(OUT, f'still-{tt:05.2f}.png'))
        return
    ffmpeg = __import__('imageio_ffmpeg').get_ffmpeg_exe()
    frames = int(DUR * FPS)
    if '--preview' in ARGS:
        frames = int(ARGS[ARGS.index('--preview') + 1])
    cmd = [ffmpeg, '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
           '-i', MUSIC, '-map', '0:v', '-map', '1:a', '-c:v', 'libx264', '-preset', 'slow', '-crf', '17', '-pix_fmt', 'yuv420p',
           '-c:a', 'aac', '-b:a', '192k', '-af', 'loudnorm=I=-14:TP=-1.5:LRA=11', '-ar', '48000', '-shortest', '-movflags', '+faststart', OUT]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    import time
    start = time.time()
    for i in range(frames):
        img = render(i / FPS)
        proc.stdin.write(img.tobytes())
        if i % 150 == 0:
            print(f'{i}/{frames} frames, {time.time() - start:.0f}s', flush=True)
    proc.stdin.close()
    proc.wait()
    print('done', OUT)


if __name__ == '__main__':
    main()
