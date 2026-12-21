#!/usr/bin/env python3
"""Clean-room asset generator for AIO PC Doctor (Phase 1).

Generates ORIGINAL flag / logo / feed-tile artwork programmatically.
No upstream or third-party artwork is read or copied.

Output files keep their historical .png names but contain 24bpp BMP data:
every byte is < 128 (UTF-8-safe for the GitHub text push path) and pixel
components avoid byte values 10/13 so no CRLF sequence can appear.
.NET GDI+ (Image.FromStream / Bitmap / ResXFileRef) sniffs the real format
from the stream header, independent of the file extension.

Usage: python3 generate_cleanroom_assets.py <output_root> [feed_titles.json]
feed_titles.json maps feed filename -> display title (for tile initials).
"""
import colorsys
import hashlib
import json
import math
import os
import struct
import sys

from PIL import Image, ImageDraw, ImageFont

SS = 4  # supersampling factor for flags/logo


def q(v):
    """Quantize a component to <=127 and avoid CR/LF byte values."""
    v = max(0, min(127, int(round(v))))
    if v in (10, 13):
        v += 1
    return v


def write_bmp(path, img):
    """Write a 24bpp bottom-up BMP with all bytes < 128."""
    img = img.convert("RGB")
    w, h = img.size
    px = img.load()
    row = w * 3
    pad = (-row) % 4
    data = bytearray()
    for y in range(h - 1, -1, -1):
        for x in range(w):
            r, g, b = px[x, y]
            data += bytes((q(b), q(g), q(r)))
        data += b"\x00" * pad
    size = 54 + len(data)

    def field(n):
        b = struct.pack("<I", n)
        # bfSize/biSizeImage are ignored by GDI+/PIL for BI_RGB; zero them
        # when a byte would exceed 127 (e.g. the 128x128 logo).
        return b if max(b) < 128 else b"\x00\x00\x00\x00"

    header = b"BM" + field(size) + b"\x00\x00\x00\x00" + struct.pack("<I", 54)
    header += struct.pack("<IiiHHIIiiII", 40, w, h, 1, 24, 0,
                          struct.unpack("<I", field(len(data)))[0], 0, 0, 0, 0)
    blob = header + bytes(data)
    assert max(blob) < 128, path
    assert b"\r\n" not in blob, path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(blob)
    return len(blob)


# Muted palette (all components <= 127)
W = (127, 127, 127)      # white
K = (28, 28, 28)         # near-black
R = (127, 36, 36)        # red
DR = (104, 28, 28)       # dark red
B = (36, 72, 127)        # blue
NB = (28, 44, 104)       # navy
SB = (76, 108, 127)      # sky blue
G = (28, 112, 64)        # green
DG = (20, 88, 52)        # dark green
Y = (127, 112, 28)       # yellow/gold
O = (127, 84, 28)        # orange
T = (28, 108, 104)       # teal


def canvas(w=32, h=19):
    img = Image.new("RGB", (w * SS, h * SS), W)
    return img, ImageDraw.Draw(img)


def finish(img, w=32, h=19):
    return img.resize((w, h), Image.LANCZOS)


def hstripes(d, colors, w=32, h=19):
    n = len(colors)
    for i, c in enumerate(colors):
        d.rectangle([0, i * h * SS / n, w * SS, (i + 1) * h * SS / n], fill=c)


def vstripes(d, colors, w=32, h=19):
    n = len(colors)
    for i, c in enumerate(colors):
        d.rectangle([i * w * SS / n, 0, (i + 1) * w * SS / n, h * SS], fill=c)


def star(d, cx, cy, r, color, points=5, rot=-90):
    pts = []
    for i in range(points * 2):
        rad = r if i % 2 == 0 else r * 0.45
        a = math.radians(rot + i * 180 / points)
        pts.append(((cx + rad * math.cos(a)) * SS, (cy + rad * math.sin(a)) * SS))
    d.polygon(pts, fill=color)


def disc(d, cx, cy, r, color):
    d.ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=color)


def crescent(d, cx, cy, r, color, bg):
    disc(d, cx, cy, r, color)
    disc(d, cx + r * 0.38, cy, r * 0.82, bg)


def flag(name):
    img, d = canvas()
    if name == "brazil":
        d.rectangle([0, 0, 128, 76], fill=G)
        d.polygon([(64, 6), (122, 38), (64, 70), (6, 38)], fill=Y)
        disc(d, 16, 9.5, 5.2, NB)
    elif name == "bulgaria":
        hstripes(d, [W, G, R])
    elif name == "china":
        d.rectangle([0, 0, 128, 76], fill=R)
        star(d, 7, 5, 3.4, Y)
        for cx, cy in [(13, 2.5), (15, 5), (15, 8), (13, 10.5)]:
            star(d, cx, cy, 1.2, Y)
    elif name == "croatia":
        hstripes(d, [R, W, B])
        d.rectangle([56, 26, 72, 50], fill=R)
        for i in range(3):
            for j in range(3):
                if (i + j) % 2 == 0:
                    d.rectangle([56 + i * 5.3, 26 + j * 8, 56 + (i + 1) * 5.3, 26 + (j + 1) * 8], fill=W)
    elif name == "czech":
        hstripes(d, [W, R])
        d.polygon([(0, 0), (64, 38), (0, 76)], fill=B)
    elif name == "dutch":
        hstripes(d, [DR, W, NB])
    elif name == "egypt":
        hstripes(d, [R, W, K])
        d.rectangle([60, 30, 68, 46], fill=Y)
    elif name == "france":
        vstripes(d, [NB, W, R])
    elif name == "germany":
        hstripes(d, [K, R, Y])
    elif name == "greece":
        hstripes(d, [B, W, B, W, B, W, B, W, B])
        d.rectangle([0, 0, 42, 42], fill=B)
        d.rectangle([17, 0, 25, 42], fill=W)
        d.rectangle([0, 17, 42, 25], fill=W)
    elif name == "hungary":
        hstripes(d, [R, W, G])
    elif name == "indonesia":
        hstripes(d, [R, W])
    elif name == "iran":
        hstripes(d, [G, W, R])
        disc(d, 16, 9.5, 2.6, R)
    elif name == "italy":
        vstripes(d, [G, W, R])
    elif name == "japan":
        d.rectangle([0, 0, 128, 76], fill=W)
        disc(d, 16, 9.5, 5.5, R)
    elif name == "korea":
        d.rectangle([0, 0, 128, 76], fill=W)
        d.pieslice([44, 18, 84, 58], 180, 360, fill=R)
        d.pieslice([44, 18, 84, 58], 0, 180, fill=B)
        disc(d, 54 / SS, 38 / SS, 5, B)
        disc(d, 74 / SS, 38 / SS, 5, R)
        for cx, cy in [(6, 4), (26, 4), (6, 15), (26, 15)]:
            for i in range(3):
                d.rectangle([(cx - 2.5) * SS, (cy - 1.6 + i * 1.3) * SS,
                             (cx + 2.5) * SS, (cy - 1.0 + i * 1.3) * SS], fill=K)
    elif name == "kurdish":
        hstripes(d, [R, W, G])
        disc(d, 16, 9.5, 4.2, Y)
    elif name == "nepal":
        d.rectangle([0, 0, 128, 76], fill=SB)
        d.polygon([(8, 70), (8, 8), (52, 34), (30, 34), (64, 70)], fill=DR)
        disc(d, 16, 13, 3.4, W)
        star(d, 17, 15.5, 3.6, W, points=8)
    elif name == "pakistan":
        d.rectangle([0, 0, 128, 76], fill=DG)
        d.rectangle([0, 0, 32, 76], fill=W)
        crescent(d, 20, 9.5, 5.5, W, DG)
        star(d, 23.5, 5.5, 2.0, W)
    elif name == "poland":
        hstripes(d, [W, R])
    elif name == "romania":
        vstripes(d, [NB, Y, R])
    elif name == "russia":
        hstripes(d, [W, B, R])
    elif name == "spain":
        d.rectangle([0, 0, 128, 76], fill=R)
        d.rectangle([0, 19, 128, 57], fill=Y)
        d.rectangle([34, 30, 46, 48], fill=R)
    elif name == "taiwan":
        d.rectangle([0, 0, 128, 76], fill=R)
        d.rectangle([0, 0, 64, 38], fill=NB)
        disc(d, 8, 4.75, 3.6, W)
        star(d, 8, 4.75, 4.6, W, points=12)
        disc(d, 8, 4.75, 2.2, NB)
    elif name == "turkey":
        d.rectangle([0, 0, 128, 76], fill=R)
        crescent(d, 13.5, 9.5, 6, W, R)
        star(d, 21.5, 9.5, 2.6, W, rot=-90)
    elif name == "ukraine":
        hstripes(d, [B, Y])
    elif name == "united-kingdom":
        d.rectangle([0, 0, 128, 76], fill=NB)
        d.line([0, 0, 128, 76], fill=W, width=14)
        d.line([128, 0, 0, 76], fill=W, width=14)
        d.line([0, 0, 128, 76], fill=R, width=5)
        d.line([128, 0, 0, 76], fill=R, width=5)
        d.rectangle([52, 0, 76, 76], fill=W)
        d.rectangle([0, 26, 128, 50], fill=W)
        d.rectangle([57, 0, 71, 76], fill=R)
        d.rectangle([0, 31, 128, 45], fill=R)
    elif name == "vietnam":
        d.rectangle([0, 0, 128, 76], fill=R)
        star(d, 16, 9.5, 5.6, Y)
    else:
        raise ValueError(name)
    return finish(img)


FLAGS = ["brazil", "bulgaria", "china", "croatia", "czech", "dutch", "egypt",
         "france", "germany", "greece", "hungary", "indonesia", "iran",
         "italy", "japan", "korea", "kurdish", "nepal", "pakistan", "poland",
         "romania", "russia", "spain", "taiwan", "turkey", "ukraine",
         "united-kingdom", "vietnam"]


def logo(size=127):  # 128 would put byte 128 in the BMP width field
    """Original geometric mark matching the app's LogoArt polygons,
    full-bleed (BMP has no alpha) in muted purple."""
    s = size * SS
    img = Image.new("RGB", (s, s), (88, 80, 127))
    d = ImageDraw.Draw(img)
    k = s / 36.0
    for poly in ([(5, 23), (13, 9), (18, 9), (10, 23)],
                 [(15, 23), (21, 12), (30, 27), (24, 27), (21, 21), (20, 23)]):
        d.polygon([(x * k, y * k) for x, y in poly], fill=W)
    return img.resize((size, size), Image.LANCZOS)


def initials(title, filename):
    special = {"7zip.png": "7", "netfw.png": "N", "notepadpp.png": "N+",
               "vscode.png": "VS", "vscodium.png": "VC", "ddu.png": "DD",
               "uui.png": "UU", "flux.png": "F.", "foobar.png": "F2",
               "mp3tag.png": "M3", "klite.png": "K", "tcpoptimizer.png": "TC",
               "bulkcrapuninstaller.png": "BC", "antiexploit.png": "AE",
               "bsplayer.png": "BS", "qview.png": "qV", "qbittorrent.png": "qB"}
    if filename in special:
        return special[filename]
    words = [w for w in title.replace(".", " ").replace("-", " ").split()
             if w and w[0].isalnum()]
    if len(words) >= 2:
        return (words[0][0] + words[1][0]).upper()
    return title[:2].upper() if title else filename[:2].upper()


def tile(filename, title, size=64):
    hue = int(hashlib.md5(filename.encode()).hexdigest()[:6], 16) % 360 / 360.0
    r, g, b = colorsys.hsv_to_rgb(hue, 0.55, 0.50)  # muted, max ~127
    bg = (q(r * 255), q(g * 255), q(b * 255))
    img = Image.new("RGB", (size * SS, size * SS), bg)
    d = ImageDraw.Draw(img)
    # subtle lighter inner border
    lite = tuple(q(c * 1.35) for c in bg)
    d.rounded_rectangle([6, 6, size * SS - 7, size * SS - 7], radius=28,
                        outline=lite, width=5)
    text = initials(title, filename)
    font_path = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
    font = ImageFont.truetype(font_path, 92 if len(text) <= 2 else 76)
    box = d.textbbox((0, 0), text, font=font)
    d.text(((size * SS - (box[2] - box[0])) / 2 - box[0],
            (size * SS - (box[3] - box[1])) / 2 - box[1]),
           text, font=font, fill=W)
    return img.resize((size, size), Image.LANCZOS)


def main():
    root = sys.argv[1]
    titles = {}
    if len(sys.argv) > 2:
        titles = json.load(open(sys.argv[2], encoding="utf-8"))
    total = 0
    for name in FLAGS:
        p = os.path.join(root, "AIO_PC_Doctor/Resources/Flags", name + ".png")
        total += write_bmp(p, flag(name))
    total += write_bmp(os.path.join(root, "AIO_PC_Doctor/Resources/Assets/logo.png"), logo())
    feed_dir = os.path.join(root, "images/feed")
    os.makedirs(feed_dir, exist_ok=True)
    for filename in sorted(titles):
        total += write_bmp(os.path.join(feed_dir, filename),
                           tile(filename, titles[filename]))
    print("generated bytes:", total)


if __name__ == "__main__":
    main()
