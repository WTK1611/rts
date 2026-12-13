#!/usr/bin/env python3
"""Knopfbilder der Stammesstrategien: rastert unity/Tools/Strategien/*.svg mit qlmanage (macOS) zu 128-px-PNG mit Alpha
nach unity/Tools/Strategien/png/ (Ersatz; die Knöpfe nutzen seit den ElevenLabs-Bildern strategie-kacheln.py). qlmanage kennt keine Transparenz; daher wird jedes Bild zweimal gerendert,
vor Weiß und vor Schwarz, und die Deckkraft aus dem Unterschied berechnet (wie SymbolBilder.cs bei den 3D-Symbolen)."""
import os, struct, subprocess, sys, tempfile, zlib

hier = os.path.dirname(os.path.abspath(__file__))
quelle = os.path.join(hier, "Strategien")
ziel = os.path.join(hier, "Strategien", "png")   # nur Ersatzbilder; die Knöpfe nutzen die ElevenLabs-Kacheln (strategie-kacheln.py)

def lies_png(pfad):
    d = open(pfad, "rb").read(); pos = 8; idat = b""
    while pos < len(d):
        l, = struct.unpack(">I", d[pos:pos + 4]); t = d[pos + 4:pos + 8]
        if t == b"IHDR": w, h, bit, typ = struct.unpack(">IIBB", d[pos + 8:pos + 18])
        if t == b"IDAT": idat += d[pos + 8:pos + 8 + l]
        pos += 12 + l
    assert bit == 8 and typ == 6, "erwartet RGBA 8 bit"
    raw = zlib.decompress(idat); n = w * 4; zeilen = []; vor = bytearray(n)
    for y in range(h):
        f = raw[y * (n + 1)]; z = bytearray(raw[y * (n + 1) + 1:(y + 1) * (n + 1)])
        for i in range(n):
            a = z[i - 4] if i >= 4 else 0; b = vor[i]; c = vor[i - 4] if i >= 4 else 0
            if f == 1: z[i] = (z[i] + a) & 255
            elif f == 2: z[i] = (z[i] + b) & 255
            elif f == 3: z[i] = (z[i] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                z[i] = (z[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        zeilen.append(z); vor = z
    return w, h, zeilen

def schreibe_png(pfad, w, h, zeilen):
    raw = b"".join(b"\x00" + bytes(z) for z in zeilen)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    open(pfad, "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

def rendere(svg, tmp, name):
    pfad = os.path.join(tmp, name + ".svg"); open(pfad, "w").write(svg)
    subprocess.run(["qlmanage", "-t", "-s", "128", "-o", tmp, pfad], check=True, capture_output=True)
    return lies_png(pfad + ".png")

os.makedirs(ziel, exist_ok=True)
with tempfile.TemporaryDirectory() as tmp:
    for datei in sorted(os.listdir(quelle)):
        if not datei.endswith(".svg"): continue
        name = datei[:-4]; svg = open(os.path.join(quelle, datei)).read()
        svg = svg.replace('width="128" height="128"', 'width="300" height="300"', 1)   # qlmanage zeichnet 300 px breite SVG genau 128 px groß
        i = svg.index(">") + 1
        schwarz = svg[:i] + '<rect x="-10" y="-10" width="104" height="104" fill="#000"/>' + svg[i:]
        w, h, weiss_z = rendere(svg, tmp, name + "_w")
        _, _, schwarz_z = rendere(schwarz, tmp, name + "_s")
        aus = []
        for y in range(h):
            z = bytearray(w * 4)
            for x in range(w):
                ws = weiss_z[y][x * 4:x * 4 + 3]; sz = schwarz_z[y][x * 4:x * 4 + 3]
                a = 255 - max(0, min(255, round(sum(ws[k] - sz[k] for k in range(3)) / 3)))
                z[x * 4 + 3] = a
                for k in range(3): z[x * 4 + k] = min(255, round(sz[k] * 255 / a)) if a > 0 else 0
            aus.append(z)
        schreibe_png(os.path.join(ziel, name + ".png"), w, h, aus)
        print("geschrieben:", name + ".png")
