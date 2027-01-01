# JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
"""テーマの部品の絵（Assets/Themes/<テーマ>/*.png）を描く。使い方: python tools/make-theme-skins.py [テーマ...]
部品ごとに1枚ずつ、2倍の細かさで描く。画面では Ui/SkinSlice.cs が、角を保ったまま必要な大きさに伸ばす。
要るもの: numpy, Pillow。外のフォントや写真は使わない（「福」も、このファイルの中の線から描く）。"""
import os, sys
import numpy as np
from PIL import Image

S = 2
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'JPEmuRenamer', 'Assets', 'Themes')
C = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)

def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def ramp(v, st):
    k = [a for a, _ in st]; c = [C(h) for _, h in st]
    return np.stack([np.interp(v, k, [q[i] for q in c]) for i in range(3)], -1).astype(np.float32)
def grid(w, h, p):
    yy, xx = np.mgrid[0:int((h + 2 * p) * S), 0:int((w + 2 * p) * S)].astype(np.float32)
    return (xx + .5) / S - p, (yy + .5) / S - p
def sd(r, rad, X, Y):      # 角丸の四角までの距離（中がマイナス）
    x0, y0, x1, y1 = r; rad = min(rad, (x1 - x0) / 2, (y1 - y0) / 2)
    qx = abs(X - (x0 + x1) / 2) - (x1 - x0) / 2 + rad; qy = abs(Y - (y0 + y1) / 2) - (y1 - y0) / 2 + rad
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - rad
def nrm(d): gy, gx = np.gradient(d); n = np.hypot(gx, gy) + 1e-6; return gx / n, gy / n
def cov1(d): return np.clip(.5 - d * S, 0, 1)
def cov(d): return cov1(d)[..., None]
def blur(a, s):
    n = max(1, int(s * 3)); k = np.exp(-(np.arange(-n, n + 1) / s) ** 2 / 2); k /= k.sum()
    for ax in (0, 1):
        a = np.apply_along_axis(lambda m: np.convolve(np.pad(m, n, mode='edge'), k, 'valid'), ax, a)
    return a.astype(np.float32)
def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)

def save(theme, name, rgb, a):
    d = os.path.join(OUT, theme); os.makedirs(d, exist_ok=True)
    im = np.dstack([np.clip(rgb, 0, 1), np.clip(a, 0, 1)])
    Image.fromarray((im * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(d, name + '.png'), optimize=True)
def from_two(b, w):        # 黒い地と白い地に描いた2枚から、透けぐあいを求める
    a = 1 - (w - b).mean(-1); a = np.maximum(a, np.clip(b, 0, 1).max(-1)); a[a < .004] = 0
    return np.clip(b / np.maximum(a, 1e-4)[..., None], 0, 1), a

# ---------------------------------------------------------------- 「福」（自作の筆文字。1画ずつ、点の列と太さで表す）
FUKU = [
    [(22, 4, 3), (26, 8, 5), (31, 14, 5.6), (32, 17, 4)],
    [(8, 29, 4.6), (14, 28, 3.6), (26, 25.5, 3.6), (35, 23.5, 5.2), (36, 26, 5), (31, 35, 4.2), (22, 47, 3.6), (12, 57, 2.4), (4, 63, .7)],
    [(25, 44, 3.4), (26, 52, 4.2), (26, 70, 4.1), (26, 86, 4.6), (25, 96, 3.4)],
    [(31, 47, 2), (36, 52, 4), (42, 59, 5), (43, 62, 3.4)],
    [(47, 13, 4.4), (54, 12, 3.4), (72, 10, 3.3), (88, 8, 4.4), (94, 9.5, 4.2)],
    [(53, 23, 3.4), (55, 27, 3.8), (56.5, 36, 3.6), (57.5, 43, 3)],
    [(54, 24.5, 3), (66, 23, 3), (82, 21, 3.4), (87, 22, 4.4), (86, 27, 4), (83.5, 36, 3.6), (82, 42, 2.6)],
    [(57, 40, 2.6), (68, 39.4, 3), (83, 38.6, 3.2)],
    [(47, 53, 3.4), (49, 58, 4.2), (50, 76, 4), (51, 96, 3.8)],
    [(48, 55, 3), (62, 53.4, 3.2), (84, 51, 3.6), (92, 52.4, 5), (92, 58, 4.5), (91, 78, 4.3), (90, 97, 4.6)],
    [(70, 54, 3), (70.6, 66, 3.5), (70.6, 78, 3.4), (70.4, 89, 3)],
    [(51, 71.5, 2.6), (68, 70.6, 3), (90, 69.6, 2.9)],
    [(51, 91, 2.8), (68, 90, 3.3), (90, 89, 3.2)],
]
def fuku(px):              # px 四方の濃さの地図
    n = int(px * 2); k = n / 104.; yy, xx = np.mgrid[0:n, 0:n].astype(np.float32); m = np.full((n, n), 9., np.float32)
    ca, sa = np.cos(.72), np.sin(.72)
    for st in FUKU:
        P = np.array(st, float); P = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); Q = []
        for i in range(1, len(P) - 2):
            for t in np.linspace(0, 1, 26, endpoint=False):
                Q.append(.5 * ((2 * P[i]) + (P[i + 1] - P[i - 1]) * t + (2 * P[i - 1] - 5 * P[i] + 4 * P[i + 1] - P[i + 2]) * t * t + (3 * P[i] - P[i - 1] - 3 * P[i + 1] + P[i + 2]) * t ** 3))
        for x, y, r in Q + [P[-2]]:
            x, y, r = (x + 2) * k, (y + 2) * k, max(r, .4) * k * 1.12; R = int(r * 1.4) + 3
            s = slice(max(0, int(y - R)), int(y + R)), slice(max(0, int(x - R)), int(x + R)); dx, dy = xx[s] - x, yy[s] - y
            u, v = dx * ca + dy * sa, -dx * sa + dy * ca        # 斜めに構えた平たい筆
            m[s] = np.minimum(m[s], (np.hypot(u / 1.14, v / .82) - r))
    a = np.clip(.5 - m, 0, 1); return a.reshape(n // 2, 2, n // 2, 2).mean((1, 3)) if n % 2 == 0 else a

# ---------------------------------------------------------------- 立体を塗る（put でぬり重ねる）テーマに共通の台
class Paint:
    def __init__(s, w, h, p, bg): s.X, s.Y = grid(w, h, p); s.O = np.full(s.X.shape + (3,), bg, np.float32); s.w, s.h = w, h
    def put(s, m, c): s.O = s.O * (1 - m) + c * m
def two(w, h, p, f):
    r = []
    for bg in (0., 1.): c = Paint(w, h, p, bg); f(c); r.append(c.O)
    return from_two(*r)

# ---------------------------------------------------------------- China Red
GOLD = [(0, '#fff0b8'), (.30, '#f0c65a'), (.52, '#c98a26'), (.70, '#e9b94c'), (1, '#a8681a')]
def ch_rim(c, d): nx, ny = nrm(d); return nx, ny
def ch_edge(c, d, w):
    nx, ny = nrm(d); k = np.clip(-d / w, 0, 1); a = np.where(k < .5, ny, -ny * .8); c.put(cov(d), ramp(np.clip(.42 + a * .42 + nx * .10, 0, 1), GOLD))
def ch_shadow(c, r, rad, drop, sh):
    ds = sd((r[0] + 1, r[1] + drop * .8, r[2] + 2, r[3] + drop), rad, c.X, c.Y); c.O = c.O * (1 - sh * (1 - ss(-drop * .8, drop * 1.3, ds)))[..., None]
def ch_pocket(rad, depth=12, w=3.2, lo='#33050a', hi='#4f0a10'):
    def f(c):
        r = (0, 0, c.w, c.h); d = sd(r, rad, c.X, c.Y); ch_shadow(c, r, rad, 7, .55); ch_edge(c, d, w); i = (w, w, c.w - w, c.h - w); di = sd(i, rad - w, c.X, c.Y)
        v = np.clip((c.Y - w) / (i[3] - w), 0, 1); s = ss(-depth * .8, depth * .6, sd((i[0] - 3, i[1] + depth, i[2] - depth * .4, i[3] + 30), rad, c.X, c.Y)); c.put(cov(di), ramp(v, [(0, lo), (1, hi)]) * (1 - .72 * s)[..., None])
    return f
RED = [(0, '#d8241f'), (.16, '#c21318'), (.5, '#ab0c13'), (.8, '#950910'), (1, '#7c060c')]
def ch_lantern(rad, w=2.6, drop=7, rib=False, dome=1., st=RED):
    def f(c):
        X, Y = c.X, c.Y; r = (0, 0, c.w, c.h); d = sd(r, rad, X, Y); ch_shadow(c, r, rad, drop, .72); c.put(cov(d - 1), C('#2a0305')); ch_edge(c, d, w)
        i = (w, w, c.w - w, c.h - w); di = sd(i, max(rad - w, 2), X, Y); h = i[3] - i[1]; v = np.clip((Y - i[1]) / h, 0, 1); u = (X - i[0]) / (i[2] - i[0]) * 2 - 1
        q = ramp(v, st); b = min(h * .30, 13); k = np.clip(1 + di / b, 0, 1) ** 2; nx, ny = nrm(di); q = q * (1 + (k * np.clip(-ny * .40 - abs(nx) * .42, -.50, .45) * dome))[..., None]
        if rib:
            z = np.sqrt(np.clip(1 - ((v - .5) * 1.25) ** 2, .05, 1)); a = np.arcsin(np.clip(u / z * .985, -1, 1)) / np.pi * 12; g = abs(a - np.round(a))
            l = np.exp(-(g / .045) ** 2) * np.clip(1 - abs(u) ** 6, 0, 1); q = q * (1 - .26 * l)[..., None]; q = q * (1 + .16 * np.exp(-((a - np.round(a) - .085) / .05) ** 2))[..., None]
        q = q * (1 - .55 * np.exp(-np.maximum(-di, 0) / 1.0))[..., None]
        gl = np.exp(-((v - .13) / .055) ** 2) * ss(0, rad * .7 + 3, np.minimum(X - i[0], i[2] - X)); q = q + (gl * .13)[..., None] * C('#ffd9c0'); c.put(cov(di), np.clip(q, 0, 1))
    return f
def ch_bar(rad, drop=6):
    def f(c):
        X, Y = c.X, c.Y; r = (0, 0, c.w, c.h); d = sd(r, rad, X, Y); nx, ny = nrm(d); ch_shadow(c, r, rad, drop, .72); c.put(cov(d - 1), C('#2a0305')); v = np.clip(Y / c.h, 0, 1)
        q = ramp(v, [(0, '#fff3c6'), (.30, '#f6d781'), (.50, '#eec563'), (.56, '#e4b550'), (.85, '#efc96c'), (1, '#d9a744')]); k = np.clip(1 + d / 4.5, 0, 1) ** 1.5
        c.put(cov(d), np.clip(q * (1 + k * np.clip(-ny * .30 - nx * .08, -.42, .25))[..., None] + (.10 * np.exp(-((X / c.w - .3) / .10) ** 2))[..., None], 0, 1))
    return f
def china():
    T = 'ChinaRed'; go = lambda n, w, h, p, f: save(T, n, *two(w, h, p, f))
    go('logo', 202, 47, 16, ch_pocket(14, 8)); go('input', 200, 41, 16, ch_pocket(16, 8)); go('well', 240, 160, 16, ch_pocket(16))
    go('button', 140, 41, 16, ch_lantern(18)); go('seg', 110, 41, 16, ch_lantern(18)); go('seg-on', 110, 41, 16, ch_bar(18)); go('accent', 426, 54, 18, ch_lantern(22, 3.4, 9, True))
    go('side', 282, 69, 16, ch_lantern(18, rib=True)); go('side-on', 282, 69, 16, ch_bar(18)); go('row-on', 600, 32, 14, ch_bar(12)); go('tv', 426, 320, 18, ch_lantern(20, 3, 9, dome=.6)); go('tv-well', 401, 276, 14, ch_pocket(18, 8, 2.6, '#080203', '#120406'))
    b = lambda st, w=1.6, dr=3: ch_lantern(10.5, w, dr, dome=.8, st=st)
    go('badge-ok', 80, 21, 6, b(RED)); go('badge-ok-on', 80, 21, 6, b(RED, 1.2, 1.5))
    go('badge-warn', 80, 21, 6, b([(0, '#f7d079'), (.5, '#e9b24a'), (1, '#c98c2c')])); go('badge-err', 80, 21, 6, b([(0, '#5a5a62'), (.5, '#3d3d45'), (1, '#2b2b32')])); go('badge-other', 80, 21, 6, b([(0, '#6b1a1c'), (.5, '#551014'), (1, '#420a0e')]))
    m = fuku(540); save(T, 'fuku', np.ones(m.shape + (3,)) * C('#8a1a18'), m * .5)
    def medal(c):
        R = 18.5; ch_lantern(R, 2.4, 5)(c); d = np.hypot(c.X - R, c.Y - R); c.put((np.exp(-((d - R + 5.2) / .5) ** 2) * .8)[..., None], C('#f0c65a')); g = fuku(48); q = np.zeros(c.X.shape, np.float32); n = g.shape[0]; y = (q.shape[0] - n) // 2; q[y:y + n, y:y + n] = g
        b = blur(q, 1.1); gy, gx = np.gradient(b); e = (gy * .9 + gx * .35) / (np.abs(gy).max() + 1e-6); c.O = c.O * (1 - .5 * np.roll(blur(q, 1.6), 2, 0) * (1 - q))[..., None]; c.put(q[..., None], ramp(np.clip(.30 - e * .3, 0, 1), GOLD))
    go('medal', 37, 37, 10, medal)
    P = np.array([[int(x) for x in r] for r in ["11111110", "10000010", "10111010", "10101010", "10100010", "10111110", "10000000", "11111111"]], np.float32); t = np.kron(P, np.ones((4, 4), np.float32))
    v = np.linspace(0, 1, 32)[:, None] * np.ones_like(t); sh = np.roll(t, 2, 0) * (1 - t); save(T, 'meander', ramp(v, [(0, '#f7d98a'), (.5, '#d9a13c'), (1, '#b97a24')]) * t[..., None], np.maximum(t * .85, sh * .45))
    X, Y = (np.mgrid[0:44, 0:44][::-1].astype(np.float32) + .5) / 2; a = np.zeros_like(X)      # 地の模様：重なる円（七宝）
    for o in (0, 11): a = np.maximum(a, np.exp(-((np.hypot((X + o) % 22 - 11, (Y + o) % 22 - 11) - 10.6) / .5) ** 2))
    save(T, 'ground', np.ones(a.shape + (3,)) * C('#3d0a08'), a * .20)

# ---------------------------------------------------------------- Aqua Blue
PALE = [(0, '#e9f8ff'), (.40, '#c3e8fa'), (.52, '#a3d9f4'), (.78, '#b4e4f9'), (1, '#dcf6ff')]
DEEP = [(0, '#2a7aa6'), (.40, '#125c8a'), (.52, '#064870'), (.78, '#075683'), (1, '#2ba0cc')]
def aq_soft(c, r, rad, drop, sh): ds = sd((r[0] + 1, r[1] + drop * .8, r[2] + 1, r[3] + drop), rad, c.X, c.Y); c.put((sh * (1 - ss(-drop * .8, drop * 1.4, ds)))[..., None], C('#2a7fae'))
def aq_glass(rad, deep=False, drop=6, a=.93, gloss=1., st=None, line=None):
    def f(c):
        X, Y = c.X, c.Y; w, h = c.w, c.h; r = (0, 0, w, h); d = sd(r, rad, X, Y); aq_soft(c, r, rad, drop, .50); v = np.clip(Y / h, 0, 1); u = X / w * 2 - 1
        c.put(cov(d - .9), C(line or ('#0a4468' if deep else '#4d9fc6'))); q = ramp(v, st or (DEEP if deep else PALE))
        g = np.exp(-((u / .75) ** 2 + ((v - 1.08) / .36) ** 2)); q = q + ((.26 if deep else .55) * g)[..., None] * (C('#5fe0ff') if deep else np.array([.35, .38, .25], np.float32)) * (1 if st is None else .4)
        k = np.clip(1 + d / min(h * .22, 9), 0, 1) ** 2; nx, ny = nrm(d); q = q * (1 - (.20 if deep else .16) * k * np.clip(.35 + ny * .5 + abs(nx) * .5, 0, 1))[..., None]; c.put(cov(d) * (1 if deep else a), np.clip(q, 0, 1))
        i = (2.2, 1.8, w - 2.2, h * .52); gd = np.maximum(sd(i, max(min(rad - 2, (i[3] - i[1]) / 2), 2), X, Y), Y - h * (.50 - .10 * (1 - u ** 2) + .06))
        gg = (.62 - .42 * np.clip(Y / (h * .5), 0, 1)) * (.36 if deep else 1.15) * gloss; c.put(cov(gd) * np.clip(gg, 0, .95)[..., None], C('#ffffff')); c.put((np.exp(-((d + 1.3) / .6) ** 2) * (.55 if deep else .95))[..., None], C('#ffffff'))
    return f
def aq_panel(rad):
    def f(c):
        r = (0, 0, c.w, c.h); d = sd(r, rad, c.X, c.Y); aq_soft(c, r, rad, 8, .42); v = np.clip(c.Y / c.h, 0, 1); c.put(cov(d - .8), C('#62add0')); c.put(cov(d) * .93, ramp(v, [(0, '#f7fdff'), (.5, '#e9f7fe'), (1, '#d8f0fb')]))
        c.put((np.exp(-((d + 1.6) / 1.0) ** 2) * .95)[..., None], C('#ffffff')); c.put((np.exp(-((d + 4.6) / .6) ** 2) * .35)[..., None], C('#7cc3e2'))
    return f
def aq_well(rad):
    def f(c): d = sd((0, 0, c.w, c.h), rad, c.X, c.Y); nx, ny = nrm(d); c.put(cov(d - 1.2), np.clip(C('#5fb0d4') + (ny * .38)[..., None], 0, 1)); c.put(cov(d), C('#04090d'))
    return f
def aqua():
    T = 'Aqua'; go = lambda n, w, h, p, f: save(T, n, *two(w, h, p, f))
    go('logo', 202, 47, 16, aq_panel(16)); go('input', 200, 41, 16, aq_panel(20)); go('well', 240, 160, 16, aq_panel(18)); go('button', 140, 41, 14, aq_glass(20)); go('seg', 110, 41, 14, aq_glass(20)); go('seg-on', 110, 41, 14, aq_glass(20, True))
    go('accent', 426, 54, 18, aq_glass(24, True, 9)); go('side', 282, 69, 14, aq_glass(20, gloss=.75)); go('side-on', 282, 69, 14, aq_glass(20, True, gloss=.75)); go('row-on', 600, 32, 12, aq_glass(13, True, 5)); go('tv', 426, 320, 18, aq_glass(22, drop=9, gloss=.5)); go('tv-well', 401, 276, 6, aq_well(18))
    b = lambda st=None, line=None, dr=3: aq_glass(10.5, False, dr, st=st, line=line)
    go('badge-ok', 80, 21, 6, b()); go('badge-ok-on', 80, 21, 6, b(dr=1.5)); go('badge-warn', 80, 21, 6, b([(0, '#fff6d8'), (.40, '#ffe9a8'), (.52, '#fbd97c'), (1, '#fff0c0')], '#c9962e')); go('badge-err', 80, 21, 6, b([(0, '#ffeaea'), (.40, '#ffcfcf'), (.52, '#fbb4b4'), (1, '#ffe0e0')], '#c96a6a')); go('badge-other', 80, 21, 6, b([(0, '#f4f7f9'), (.4, '#e2e9ee'), (.52, '#cfd9e0'), (1, '#edf2f5')], '#8fa5b3'))
    W, H = 860, 462; yy, xx = np.mgrid[0:H, 0:W].astype(np.float32) * 2; t = np.clip(yy / 923 * .75 + (1 - xx / 1720) * .25, 0, 1); O = ramp(t, [(0, '#8fd3f3'), (.40, '#b4e4f9'), (.75, '#d3f1fc'), (1, '#aadff6')]); O = O + (np.exp(-(((xx - 1180) / 420) ** 2 + ((yy - 120) / 260) ** 2)) * .07)[..., None]
    for y0, a, l, ph, w, c, s, up in ((170, 70, 300, .4, 190, '#ffffff', .50, 1), (330, 95, 360, 2.2, 240, '#6cc5ec', .42, 1), (520, 80, 280, 4.0, 170, '#ffffff', .55, 1), (700, 46, 330, 1.2, 120, '#5dbde8', .42, 1), (795, 22, 260, 3.4, 60, '#ffffff', .55, -1)):
        e = (yy - (y0 + a * np.sin(xx / l + ph) + xx * .05)) * up; m = np.where(e > 0, np.exp(-e / w), np.clip(1 + e / 1.6, 0, 1)) * s; O = O * (1 - m[..., None]) + C(c) * m[..., None]
    Image.fromarray((np.clip(O, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, T, 'ground.png'), optimize=True)

# ---------------------------------------------------------------- Light Mode / Dark Mode
def soft(name):
    L = name == 'Light'
    P = dict(face=[(0, '#ffffff'), (.5, '#f0f3f8'), (1, '#dde3ec')], side='#a3afc0', line='#8b98ab', sh='#5b6a80', sa=.50, hi=1., well=('#e3e8ef', '#e9edf3'), lip='#ffffff', wl='#a9b4c3') if L else \
        dict(face=[(0, '#4d5664'), (.5, '#3d4552'), (1, '#313844')], side='#171b21', line='#0c0f13', sh='#000000', sa=.62, hi=.42, well=('#191d23', '#1e232a'), lip='#4a5260', wl='#0a0c10')
    ACC = ([(0, '#4fcfe0'), (1, '#6fe3b8')], '#27a58f', '#1f8f80') if L else ([(0, '#0d7184'), (1, '#0c7054')], '#07505a', '#053f47')
    B = {'ok': ([(0, '#e6faf1'), (1, '#c2ebd9')], '#7fbfa4', '#6aa88e'), 'warn': ([(0, '#fff6dc'), (1, '#f6df9f')], '#d0aa52', '#b48f3c'), 'err': ([(0, '#ffeaea'), (1, '#f7c6c6')], '#d08a8a', '#b87070'), 'other': ([(0, '#f7f9fb'), (1, '#dbe1e9')], '#a3afc0', '#8b98ab')} if L else \
        {'ok': ([(0, '#23563f'), (1, '#173d2c')], '#0b2016', '#07150e'), 'warn': ([(0, '#665018'), (1, '#483809')], '#221a05', '#161003'), 'err': ([(0, '#6b2c30'), (1, '#4c1c20')], '#260c0f', '#180709'), 'other': ([(0, '#4d5664'), (1, '#363d49')], '#171b21', '#0c0f13')}
    def key(rad, on=0, t=4, drop=7, st=None):
        def f(c):
            X, Y = c.X, c.Y; x1, y1 = c.w, c.h; r = (0, 0, x1, y1); d = sd(r, rad, X, Y); q = (1, 1, x1 - 1, y1 - t); df = sd(q, max(rad - 1, 2), X, Y); h = q[3] - q[1]
            ds = sd((2, drop * .8, x1 - 1, y1 + drop * .8), rad, X, Y); c.put((P['sa'] * (1 - ss(-drop * .7, drop * 1.5, ds)))[..., None], C(P['sh'])); s, side, line = ACC if on else st or (P['face'], P['side'], P['line'])
            c.put(cov(d), C(line)); c.put(cov(d + .9), C(side)); v = np.clip((Y - 1) / h, 0, 1); o = ramp(np.clip(X / x1, 0, 1), s) if on else ramp(v, s); gx, gy = nrm(df); e = np.clip(1 + df / min(h * .24, 8), 0, 1) ** 1.6; k = .55 if on else 1
            o = o * (1 + ((.10 if L else .22) * k * e * (-gy * .8 - gx * .35))[..., None]) + (on * (.05 * (1 - v) - .03 * v))[..., None]; c.put(cov(df), np.clip(o, 0, 1))
            c.put((np.exp(-((df + 1.1) / .75) ** 2) * np.clip(-gy * .8 - gx * .25 + .12, 0, 1) * ((.9 if L else .45) if on else P['hi']))[..., None] * (df < 0)[..., None], C('#ffffff'))
        return f
    def tray(rad, dp=9):
        def f(c):
            X, Y = c.X, c.Y; d = sd((0, 0, c.w, c.h), rad, X, Y); gx, gy = nrm(d); c.put((np.clip(1 - abs(d - 1.2) / 1.6, 0, 1) * np.clip(gy * .8 + gx * .4 + .1, 0, 1))[..., None], C(P['lip'])); c.put(cov(d), C(P['wl']))
            c.put(cov(d + 1), ramp(np.clip(Y / c.h, 0, 1), [(0, P['well'][0]), (1, P['well'][1])])); i = sd((3, 5, c.w + 4, c.h + 6), rad, X, Y); c.put(cov(d + 1) * ((.34 if L else .55) * ss(-dp, 2, i))[..., None], C(P['sh']))
        return f
    def well(c): d = sd((0, 0, c.w, c.h), 15, c.X, c.Y); gx, gy = nrm(d); c.put(cov(d - 2), np.clip(C(P['side']) + (gy * .22)[..., None], 0, 1)); c.put(cov(d), C('#05070a'))
    go = lambda n, w, h, p, f: save(name, n, *two(w, h, p, f))
    go('logo', 202, 47, 6, tray(12)); go('input', 200, 41, 6, tray(13)); go('well', 240, 160, 6, tray(16)); go('tray', 150, 47, 6, tray(13, 6)); go('button', 140, 41, 18, key(11.5)); go('seg', 110, 41, 18, key(11.5)); go('seg-on', 110, 41, 18, key(11.5, 1))
    go('accent', 426, 54, 20, key(14, 1, 6, 9)); go('side', 282, 69, 18, key(13)); go('side-on', 282, 69, 18, key(13, 1)); go('row-on', 600, 32, 14, key(8, 1, 3, 5)); go('tv', 426, 320, 20, key(20, 0, 6, 9)); go('tv-well', 401, 276, 6, well)
    for n, st in B.items(): go('badge-' + n, 80, 21, 8, key(6, 0, 2.5, 3, st))
    go('badge-ok-on', 80, 21, 8, key(6, 0, 2.5, 1.5, B['ok']))

# ---------------------------------------------------------------- Solid Metal
rng = np.random.default_rng(7)
def brush(h, w, n):
    a = rng.normal(0, 1, (h, w + n)).astype(np.float32); c = np.cumsum(a, 1); return (c[:, n:] - c[:, :-n]) / np.sqrt(n)
def metal():
    T = 'Metal'; ip = lambda u, st: np.interp(u, [k for k, _ in st], [v for _, v in st]).astype(np.float32); TINT = np.array([.975, .993, 1.02], np.float32)
    def go(n, w, h, p, fs):
        global rng
        r = []
        for bg in (0., 1.):
            rng = np.random.default_rng(7); X, Y = grid(w, h, p); B = brush(*X.shape, 160) * .6 + brush(*X.shape, 30) * .4; t = np.full(X.shape, bg, np.float32)
            for f in fs: t = f(t, X, Y, B, w, h)
            r.append(t[..., None] * np.ones(3, np.float32))
        c, a = from_two(*r); save(T, n, c * TINT, a)
    def pocket(rad, depth=9, lo=.175, hi=.315, grain=.020):
        def f(t, X, Y, B, w, h):
            r = (0, 0, w, h); d = sd(r, rad, X, Y); nx, ny = nrm(d); q = lo + (hi - lo) * np.clip(Y / h, 0, 1) + .055 * np.exp(-((X / w - .42) / .16) ** 2) + B * grain; s = ss(-depth * .75, depth * .55, sd((-3, depth, w - depth * .45, h + 30), rad, X, Y)); q = q * (1 - .80 * s)
            wall = np.clip(1 + d / 3.2, 0, 1) * (d < 0); q = q + wall * np.clip(ny * .55 - nx * .18, 0, 1) * .55; t = t * (1 - .30 * np.exp(-np.maximum(d, 0) / 2.2) * (ny < 0) * abs(ny)); t = t * (1 - cov1(d)) + q * cov1(d); e = np.exp(-((d - .55) / .75) ** 2)
            return t + e * np.clip(ny * .62 - nx * .25 + .10, -.05, .72)
        return f
    def key(rad, b=5, top=.93, mid=.70, bot=.82, sh=.75, drop=6, tint=1.):
        def f(t, X, Y, B, w, h):
            d = sd((0, 0, w, h), rad, X, Y); nx, ny = nrm(d); v = np.clip(Y / h, 0, 1); ds = sd((1, drop * .75, w + 1.5, h + drop * .8), rad, X, Y); t = t * (1 - sh * (1 - ss(-drop * .6, drop * .95, ds))); p = (X + Y * .8) / w
            q = ip(v, [(0, top), (.46, mid + .05), (.54, mid - .02), (1, bot)]) + .10 * np.exp(-((p - .30) / .09) ** 2) * (top > .5) + .05 * np.exp(-((p - .78) / .07) ** 2) * (top > .5) + B * .018
            k = np.clip(1 + d / b, 0, 1); k = k * k * (3 - 2 * k); q = q + k * np.clip(-ny * .42 - nx * .12, -.50, .42) * (1 if top > .5 else .75); q = q + .22 * np.exp(-((d + b) / .8) ** 2) * np.clip(ny, 0, 1) * (top > .5)
            t = t * (1 - cov1(d - .9)) + .05 * cov1(d - .9); return t * (1 - cov1(d)) + np.clip(q, 0, 1) * cov1(d)
        return f
    def pressed(rad, lamp=None):
        def f(t, X, Y, B, w, h):
            d = sd((0, 0, w, h), rad, X, Y); nx, ny = nrm(d); q = .085 + .12 * np.clip(Y / h, 0, 1) + B * .008; q = q * (1 - .75 * ss(-4, 3, sd((-2, 5, w - 2, h + 20), rad, X, Y))); e = np.exp(-((d + .9) / 1.0) ** 2); q = q + e * (.30 + .45 * np.clip(ny, -.4, 1)); return t * (1 - cov1(d)) + q * cov1(d)
        return f
    go('logo', 202, 47, 6, [pocket(10, 9, .07, .11)]); go('input', 200, 41, 6, [pocket(10)]); go('well', 240, 160, 6, [pocket(13, 16, .165, .275, 0)]); go('side-card', 240, 200, 6, [pocket(13, 14, .165, .275, 0)]); go('tray', 150, 41, 6, [pocket(10)])
    def inset(k, f):        # くぼみの中に、少し小さいボタンを置く
        def g(t, X, Y, B, w, h): return f(t, X - k, Y - k, B, w - 2 * k, h - 2 * k)
        return g
    go('button', 140, 41, 6, [pocket(10), inset(3.5, key(7))]); go('accent', 426, 54, 6, [pocket(12), inset(4, key(9, 8, 1.0, .76, .90, .85, 7))]); go('seg', 110, 34, 10, [key(7)]); go('seg-on', 110, 34, 10, [pressed(7)])
    go('side', 282, 69, 14, [key(8, 6, .90, .72, .80)]); go('side-on', 282, 69, 6, [pressed(8)]); go('row-on', 600, 32, 12, [key(7, 5, .95, .76, .86, .8, 6)])
    go('tv', 426, 320, 12, [key(18, 7, .94, .74, .72, .6, 5)]); go('tv-well', 401, 276, 6, [pocket(17, 7, .05, .10)]); go('tv-logo', 88, 20, 6, [pocket(9, 4, .045, .075)]); go('badge-ok', 80, 21, 8, [key(6, 4, .88, .68, .78, .7, 4)]); go('badge-ok-on', 80, 21, 6, [pressed(6)])
    base = np.asarray(Image.open(os.path.join(OUT, T, 'badge-ok.png'))).astype(np.float32) / 255
    for n, c in (('warn', '#ffd98a'), ('err', '#ffb3ad'), ('other', '#c3c9d2')): save(T, 'badge-' + n, base[..., :3] * C(c) * (1.12 if n != 'other' else 1), base[..., 3])
    # 継ぎ目のない、横向きの磨き目（白と黒の、ごくうすい筋）
    n = 512; a = np.random.default_rng(3).normal(0, 1, (256, n)).astype(np.float32); f = np.fft.fft(a, axis=1); m = sum(np.convolve(a[0] * 0, [0], 'same') for _ in ()) if False else None
    def ring(k): w = np.zeros(n, np.float32); w[:k] = 1 / np.sqrt(k); return np.fft.ifft(f * np.fft.fft(w), axis=1).real
    B = ring(160) * .6 + ring(30) * .4
    save(T, 'ground', np.where(B[..., None] > 0, 1., 0.) * np.ones(3), np.clip(abs(B) * .055, 0, .3)); save(T, 'grain', np.where(B[..., None] > 0, 1., 0.) * np.ones(3), np.clip(abs(B) * .030, 0, .2))

# ---------------------------------------------------------------- Bitter Choco / Strawberry Choco
def lit(h, base, gloss, sss):
    dk = 2.6 if base.mean() > .3 else .75; gy, gx = np.gradient(h, 1 / S); n = np.sqrt(gx * gx + gy * gy + 1); nx, ny, nz = -gx / n, -gy / n, 1 / n; L = np.array([-.42, -.62, .66]); L /= np.linalg.norm(L)
    d = np.clip(nx * L[0] + ny * L[1] + nz * L[2], 0, 1); rx, ry = 2 * nz * nx, 2 * nz * ny; so = ss(.10, .75, -(rx * .45 + ry * .9)); strip = np.exp(-((rx * .5 + ry * .86 + .62) / .11) ** 2); rim = np.exp(-((rx * .75 + ry * .66 - .80) / .10) ** 2) * .35; sh = .42 + .82 * d
    c = base[None, None, :] ** (1 + dk * np.clip(1 - sh, 0, 1))[..., None] * (.80 + .20 * np.clip(sh, 0, 1))[..., None] * np.maximum(sh, 1)[..., None]; c = c + sss[None, None, :] * ((1 - nz) ** 1.2)[..., None] * .35
    return c + (gloss[None, None, :] * (so * .15 + strip * .50 + rim * .45)[..., None])
def choco(T):
    K = T == 'BitterChoco'
    if K: D = dict(base=C('#55311f'), gloss=C('#ffe6cf'), sss=C('#7a4426'), plate=[(0, '#f7e2b0'), (.48, '#dcb673'), (.52, '#c39550'), (1, '#ecd096')], ring='#ecc983', sel=('#1e0a02', .38), sh=('#140600', .6), tv=[(0, '#f1d696'), (.5, '#b8873a'), (1, '#d9b46a')], bz=[(0, '#3b2213'), (1, '#24140a')], lip='#f0cc98', pf=('#1c0a03', .42), pfs=('#0f0400', .55), wet=.95, msh=('#3a1808', 1.),
                    badge={'ok': [(0, '#f3dfb2'), (1, '#e0c083')], 'ok-on': [(0, '#4a2818'), (1, '#4a2818')], 'warn': [(0, '#ffb45e'), (1, '#ee9238')], 'err': [(0, '#c4453a'), (1, '#a5302a')], 'other': [(0, '#8a6450'), (1, '#74513f')]},
                    dr=[(441, 913, 8, 8.5), (838, 913, 6, 7.5)], lb=[(404, 474, 911, 15), (470, 556, 902, 9), (556, 628, 895, 6), (812, 852, 900, 8), (1078, 1196, 898, 8), (1100, 1142, 906, 11)], parts=[(372, 660), (780, 884), (1046, 1228)])
    else: D = dict(base=C('#ffdde7'), gloss=C('#fff6f7') * .55, sss=C('#ffc0d3'), plate=[(0, '#5d433c'), (.48, '#48322c'), (.52, '#3b2722'), (1, '#4a342e')], ring='#46302b', sel=('#fff6f8', .5), sh=('#6e3c4b', .55), tv=[(0, '#ffe9f0'), (.5, '#eeaabf'), (1, '#ffd9e4')], bz=[(0, '#3f2f29'), (1, '#261c19')], lip='#ffe0e9', pf=('#ff96b9', .16), pfs=('#cd5f87', .38), wet=.55, msh=('#0c0605', 1.),
                    badge={'ok': [(0, '#5d433c'), (1, '#46302b')], 'ok-on': [(0, '#ffe0e9'), (1, '#ffe0e9')], 'warn': [(0, '#ffe3a0'), (1, '#f5cb6c')], 'err': [(0, '#c2305a'), (1, '#a32148')], 'other': [(0, '#f3eef0'), (1, '#ddd2d6')]},
                    dr=[(664, 911, 6, 7.5), (1101, 913, 8, 9)], lb=[(398, 492, 896, 6), (424, 458, 903, 9), (642, 686, 900, 9), (960, 1040, 896, 7), (1032, 1092, 904, 11), (1072, 1132, 911, 15)], parts=[(366, 524), (612, 718), (928, 1164)])
    def light(h):
        c = lit(h, D['base'], D['gloss'], D['sss'])
        if not K: k = D['base'][None, None, :]; top = C('#fffafc')[None, None, :]; c = np.where(c > k, k + (top - k + 1e-3) * (1 - np.exp(-(c - k) / (top - k + 1e-3) * .75)), c)
        return c
    def tile(n, w, h, b, r, face=0, extra=None, m=None):   # m：へこみの線の、枠からの距離。文字に重ならないよう、低い部品では外へ寄せる
        p = 4; X, Y = grid(w, h, p); d = sd((0, 0, w, h), r, X, Y); z = np.clip(-d / b, 0, 1); H = np.sin(z * np.pi / 2) * b * .9
        if face: m = m or b + (1 if face == 2 else 4); H = H - ss(0, 3, -sd((m, m - 1, w - m, h - m + 1), 4, X, Y)) * (2.2 if face == 2 else .9)
        c = np.clip(light(blur(H - 6, 1.0 * S)), 0, 1); a = 1 - ss(-1.6, 1.0, d); c = Paint(w, h, p, 0.); c.O = np.clip(light(blur(H - 6, 1.0 * S)), 0, 1)
        if extra: extra(c)
        save(T, n, c.O, a)
    def plate(l, t, rad=4):
        def f(c): r = (l, t, c.w - l, c.h - t); c.put((D['sh'][1] * .7 * (1 - ss(-1, 3, sd((l, t + 1, c.w - l, c.h - t + 1), rad, c.X, c.Y))))[..., None], C(D['sh'][0])); c.put(cov(sd(r, rad, c.X, c.Y)), ramp(np.clip((c.Y - t) / (c.h - 2 * t), 0, 1), D['plate']))
        return f
    def ring(c): d = sd((5, 5, c.w - 5, c.h - 5), 7, c.X, c.Y); c.put(cov(d + 1) * D['sel'][1], C(D['sel'][0])); c.put(cov1(abs(d + 1) - 1)[..., None], C(D['ring']))
    def floor(c): d = sd((9, 9, c.w - 9, c.h - 9), 5, c.X, c.Y); c.put(cov(d) * D['pf'][1], C(D['pf'][0])); s = 1 - ss(-6, 3, sd((9, 11, c.w - 9, c.h - 9), 5, c.X, c.Y)); c.put(cov(d) * ((1 - s) * D['pfs'][1])[..., None], C(D['pfs'][0]))
    tile('logo', 202, 47, 8, 4, 1); tile('input', 200, 41, 8, 4, 1, m=8); tile('well', 240, 160, 8, 7, 2, floor); tile('button', 140, 41, 7, 4); tile('seg', 110, 41, 8, 4, 1, m=8); tile('seg-on', 110, 41, 8, 4, 0, plate(8, 8)); tile('accent', 426, 54, 8, 5, 0, plate(10, 9)); tile('side', 282, 69, 10, 5, 1, m=8); tile('side-on', 282, 69, 10, 5, 1, ring, m=8); tile('filler', 282, 120, 10, 5, 1, m=8)
    def bar(rad, st, sh=1.):
        def f(c): c.put((D['sh'][1] * sh * (1 - ss(-2, 5, sd((0, 2, c.w, c.h + 2), rad, c.X, c.Y))))[..., None], C(D['sh'][0])); c.put(cov(sd((0, 0, c.w, c.h), rad, c.X, c.Y)), ramp(np.clip(c.Y / c.h, 0, 1), st))
        return f
    go = lambda n, w, h, p, f: save(T, n, *two(w, h, p, f)); go('row-on', 600, 32, 8, bar(7, D['plate']))
    for n, st in D['badge'].items(): go('badge-' + n, 80, 21, 2, lambda c: c.put(cov(sd((0, 0, c.w, c.h), 7, c.X, c.Y)), ramp(np.clip(c.Y / c.h, 0, 1), st)))
    def tv(c): c.put((D['sh'][1] * (1 - ss(-5, 11, sd((0, 5, c.w, c.h + 5), 18, c.X, c.Y))))[..., None], C(D['sh'][0])); v = np.clip(c.Y / c.h, 0, 1); d = sd((0, 0, c.w, c.h), 18, c.X, c.Y); c.put(cov(d), ramp(v, D['tv'])); c.put(cov(d + 2), ramp(v, D['bz']))
    go('tv', 426, 320, 18, tv)
    def tvw(c): r = (0, 0, c.w, c.h); d = sd(r, 14, c.X, c.Y); c.put(cov(d), C('#0c0604')); e = ss(-3, 3, sd((-30, -30, c.w - 7, c.h - 7), 9, c.X, c.Y)); c.put(cov(d) * e[..., None], C(D['lip']))
    go('tv-well', 401, 276, 4, tvw)
    # 下の端：溶けて垂れた形。y=0 が一覧の下の端、6 あたりから下地が見える。両端は同じ高さなので、間にふつうの縁をはさんでつなげる
    def melt(n, x0, x1, lobes):
        w = x1 - x0; top, bot = -16, 62; yy, xx = np.mgrid[0:(bot - top) * S, 0:int(w * S)].astype(np.float32); xx = (xx + .5) / S + x0; yy = (yy + .5) / S + top + 883; edge = np.minimum(xx - x0, x1 - xx); win = ss(0, 26, edge)
        E = 889 + win * (1.3 * np.sin(xx / 47. + x0) + .9 * np.sin(xx / 21. + 2)); d = yy - E
        if lobes:
            for a, b, yb, rr in D['lb']:
                if a >= x0 and b <= x1: v = .6 * np.sin(xx / 12. + a) + 1.3 * np.sin(xx / 24. + a); d = smin(d, sd((a, 850, b, yb, ), rr, xx, yy + v), 13 * win + .01)
            for x, y1, ra, rb in D['dr']:
                if x0 < x < x1: y0 = 869.; t = np.clip((yy - y0) / (y1 - y0), 0, 1); r = ra + (rb * .74 - ra) * ss(0, .6, t) + rb * .26 * ss(.55, .95, t); d = smin(d, np.hypot(xx - x - 2 * np.sin(yy / 37. + x), yy - (y0 + (y1 - y0) * t)) - r, 14 * win + .01)
        pad = 40; ext = lambda m: np.pad(m, ((pad, pad), (pad, pad)), mode='edge'); D2 = ext(d.astype(np.float32)); D2[-pad:] = np.maximum(D2[-pad:], D2[-pad - 1]); t = np.clip(-D2 / 20, 0, 1); H = blur(13 * np.sqrt(1 - (1 - t) ** 2), S); c = light(H)
        ly = np.pad(yy - 881, pad, mode='edge'); gy, gx = np.gradient(blur(H, 1.6 * S), 1 / S); nz = 1 / np.sqrt(1 + gx * gx + gy * gy); wet = ss(7, 15, ly) * ss(0, 2, -D2); s1 = np.clip((gx * .30 + gy * .62 + .72) * nz, 0, 1); s2 = np.clip((-gx * .45 - gy * .45 + .77) * nz, 0, 1)
        c = c + (np.clip(s1 ** 60 * D['wet'] + s2 ** 38 * D['wet'] * .28, 0, 1) * wet)[..., None] * (C('#fff0e2') - np.clip(c, 0, 1)); m = np.clip(.5 - D2, 0, 1); off = np.roll(np.roll(m, 9 * S, 0), 5 * S, 1); off[:9 * S] = 1; a = cov1(D2)
        s = np.maximum(blur(off, 8 * S * .6) * .55, blur(np.roll(m, 3 * S, 0), 2.5 * S * .6) * .42) * (1 - a); s = s * np.pad(ss(0, 1, yy - 880), pad, mode='edge'); A = a + s; rgb = (np.clip(c, 0, 1) * a[..., None] + C(D['msh'][0]) * s[..., None]) / np.maximum(A, 1e-4)[..., None]
        cut = lambda q: q[pad:-pad, pad:-pad]; save(T, n, cut(rgb), cut(A) * ss(-8, 0, yy - 883))
    melt('melt-edge', 100, 400, False)
    for i, (a, b) in enumerate(D['parts']): melt(f'melt-{i + 1}', a, b, True)

ALL = {'Light': lambda: soft('Light'), 'Dark': lambda: soft('Dark'), 'Aqua': aqua, 'Metal': metal, 'BitterChoco': lambda: choco('BitterChoco'), 'StrawberryChoco': lambda: choco('StrawberryChoco'), 'ChinaRed': china}
if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: os.makedirs(os.path.join(OUT, n), exist_ok=True); ALL[n](); print(n)
