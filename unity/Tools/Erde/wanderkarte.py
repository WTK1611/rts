#!/usr/bin/env python3
"""Wanderkarte Frankreich vor 21 000 Jahren: 1 Feld = 500 m, 3 200 × 3 500 Felder (1600 × 1750 km).

Seit dem 14.12.2026 fünfmal feiner (vorher 1 Feld = 2,5 km, 640 × 700 Felder). Gerechnet wird in zwei Durchgängen:
  grob (2,5 km): Gletscher (Schneegrenze und Eisgefälle), Abfluss und Flussläufe, Rauschen der Zonen. Daraus entsteht wie bisher
                 der Flicken für den Erdball (Erdball_Flicken_Frankreich.*) und das Kartenbild.
  fein (500 m):  Höhen aus ETOPO (2 Stichproben je Feld und Achse), Meer, Eisschild, Eis (die grobe Eisoberfläche, mit dem feinen
                 Gelände verschnitten: Talgletscher folgen den Tälern), Zonen, heutige Küste; die Flüsse aus dem groben Durchgang,
                 fünffach vergrößert und in die feinen Täler gelegt.

Seit dem 14.12.2026 nach Westen und Norden vergrößert (vorher 440 × 416, Mittelmeridian 2° O): mit der trockenen Keltischen
Ebene zwischen Bretagne und Cornwall, Südengland, Doggerland, der Nordsee bis Jütland und dem Britisch-Irischen Eisschild bis 58° N.

Quelle: ETOPO 2022, 15 Bogensekunden (NOAA, gemeinfrei), vier Kacheln in Tools/Erde/ETOPO2022 (werden bei Bedarf geladen).
Dazu wie beim Erdball: Meer 120 m tiefer, Gletscher aus Schneegrenze und Eisgefälle, der Britisch-Irische Eisschild
aus dem Umriss EURASIEN von erde_eiszeit.py, Zonen nach Höhe und Breite,
Flüsse aus dem Gelände (Priority-Flood, mit eingebrannten Natural-Earth-Flüssen), Fundorte aus erde_eiszeit.py.

Ausgabe nach Assets/Landschaft/Erde (die Erdball_Flicken_Frankreich.* gleich aufgebaut, nur grob):
  Wanderkarte_Frankreich.bytes  gzip: int32 W, H; int16 Eckhöhen (H+1)·(W+1) in m (heutiger Meeresspiegel = 0, Eis = Eisoberfläche),
                                uint8 Zone H·W, uint8 Stufe H·W; Zeilen von Süden nach Norden, Spalten von Westen nach Osten
  Wanderkarte_Frankreich.json   Flüsse, Namen, Fundorte, Startpunkt des Stammes, Projektion, heutige Küste (Linienzüge)
und das Kartenbild Docs/Erde/Wanderkarte_Frankreich_Karte.jpg.

Aufruf: python3 -I wanderkarte.py
"""
import gzip, heapq, json, math, os, struct, sys, urllib.request
import numpy as np
from scipy import ndimage
from PIL import Image

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HIER)
import erde_eiszeit as E   # Zonen-Codes, Fundorte, Natural Earth

UNITY = os.path.normpath(os.path.join(HIER, "..", ".."))
AUS = os.path.join(UNITY, "Assets", "Landschaft", "Erde")
DOCS = os.path.join(UNITY, "Docs", "Erde")
DEM = os.path.join(HIER, "ETOPO2022")
QUELLE = "https://www.ngdc.noaa.gov/mgg/global/relief/ETOPO2022/data/15s/15s_surface_elev_gtif/"
KACHELN = ["N60W015", "N60E000", "N45W015", "N45E000"]   # obere linke Ecke, je 15° × 15°

GROB = (2.5, 640, 700, 6)    # km je Feld, Felder Ost–West, Süd–Nord, Stichproben je Feld und Achse (Erdball-Flicken, Gletscher, Flüsse)
FEIN = (0.5, 3200, 3500, 2)  # die Wanderkarte (Westrand bei 50° N: 12,5° W hinter der Schelfkante, Nordrand 58° N)
F = 5                        # fein je grob
KM, W, H, S = GROB
LON0, LAT0 = -1.3, 42.2  # Mittelmeridian, Südrand
MEER = -120.0


def setze(raster):
    """Raster wechseln (grob oder fein): alle Funktionen rechnen mit KM, W, H, S."""
    global KM, W, H, S
    KM, W, H, S = raster

# ---------------------------------------------------------------- Projektion (sinusförmig: Nord–Süd und Flächen stimmen)
def breite(z): return LAT0 + z * KM / 110.6
def nach_lonlat(x, z):
    la = breite(z); return LON0 + (x - W / 2) * KM / (111.32 * np.cos(np.radians(la))), la
def nach_xz(lon, lat):
    return W / 2 + (lon - LON0) * 111.32 * math.cos(math.radians(lat)) / KM, (lat - LAT0) * 110.6 / KM

# ---------------------------------------------------------------- Höhen
def lade_dem():
    os.makedirs(DEM, exist_ok=True)
    teile = {}
    for k in KACHELN:
        pfad = os.path.join(DEM, f"ETOPO_2022_v1_15s_{k}_surface.tif")
        if not os.path.exists(pfad):
            print("lade", QUELLE + os.path.basename(pfad)); urllib.request.urlretrieve(QUELLE + os.path.basename(pfad), pfad)
        teile[k] = np.array(Image.open(pfad), dtype=np.float32)
    oben = np.hstack([teile["N60W015"], teile["N60E000"]]); unten = np.hstack([teile["N45W015"], teile["N45E000"]])
    return np.vstack([oben, unten])          # 60° N … 30° N, 15° W … 15° O, 240 Zellen je Grad


def stichproben(dem):
    """Feines Raster (H·S × W·S) der Höhen, Zeile 0 im Süden (in Streifen, damit der Speicher reicht)."""
    aus = np.empty((H * S, W * S), np.float32); xs = (np.arange(W * S) + 0.5) / S
    for z0 in range(0, H * S, 400):
        zs = (np.arange(z0, min(z0 + 400, H * S)) + 0.5) / S
        X, Z = np.meshgrid(xs, zs)
        lon, lat = nach_lonlat(X, Z)
        r = np.clip(((60.0 - lat) * 240).astype(np.int32), 0, dem.shape[0] - 1)
        c = np.clip(((lon + 15.0) * 240).astype(np.int32), 0, dem.shape[1] - 1)
        aus[z0:z0 + len(zs)] = dem[r, c]
    return aus


def hoehen(fein):
    blk = fein.reshape(H, S, W, S)
    mittel, hoch = blk.mean(axis=(1, 3)), blk.max(axis=(1, 3))
    feld = np.where(mittel > MEER, 0.5 * mittel + 0.5 * hoch, mittel)
    # Ecken: Stichproben in ±½ Feld um die Ecke, Gipfel nicht wegmitteln
    m = ndimage.uniform_filter(fein, S, mode="nearest"); x = ndimage.maximum_filter(fein, S, mode="nearest")
    ii = np.clip(np.arange(H + 1) * S, 0, H * S - 1); jj = np.clip(np.arange(W + 1) * S, 0, W * S - 1)
    mc, xc = m[np.ix_(ii, jj)], x[np.ix_(ii, jj)]
    ecke = np.where(mc > MEER, 0.45 * mc + 0.55 * xc, mc)
    return feld, mittel, ecke

# ---------------------------------------------------------------- Gletscher
# Schneegrenze (m) und Eisgefälle (m/km) der Eiszeit an Stützpunkten, dazwischen nach Abstand gewichtet
STUETZEN = [  # Länge, Breite, Schneegrenze (m), Eisgefälle (m/km), größte Eisdicke (m)
    (7.0, 48.0, 950, 25, 450),     # Vogesen
    (8.1, 47.9, 1000, 25, 450),    # Schwarzwald
    (6.0, 46.6, 1100, 18, 900),    # Jura
    (7.6, 46.4, 1250, 13, 1600),   # Alpen, Nordseite
    (6.3, 45.3, 1350, 13, 1500),   # Savoyer Alpen
    (6.9, 44.3, 1850, 30, 800),    # Seealpen
    (5.5, 45.0, 1500, 25, 700),    # Vercors und Chartreuse
    (5.5, 44.35, 1800, 40, 400),   # Südliche Voralpen (Diois, Baronnies): nur kleine Gletscher
    (2.8, 45.2, 1200, 45, 400),    # Zentralmassiv (Cantal, Mont-Dore): Eiskappe von einigen 1000 km²
    (3.9, 44.4, 1450, 50, 300),    # Cevennen
    (-0.5, 42.9, 1600, 45, 600),   # Westpyrenäen: Talgletscher bis Lourdes und Montréjeau (Gargas davor eisfrei)
    (1.8, 42.6, 1900, 45, 600),    # Ostpyrenäen
    (-4.0, 43.1, 1500, 45, 500),   # Kantabrisches Gebirge
    (-3.0, 48.2, 900, 40, 300), (2.3, 48.8, 1000, 40, 300), (0.0, 45.0, 1200, 40, 300), (4.8, 43.5, 1700, 40, 300),
]


def stuetzfeld(lon, lat, spalte):
    w = np.zeros_like(lon); s = np.zeros_like(lon)
    for p in STUETZEN:
        d2 = ((lon - p[0]) * 0.7) ** 2 + (lat - p[1]) ** 2 + 0.05
        g = 1.0 / d2 ** 1.5; w += g; s += g * p[spalte]
    return s / w


def gletscher(hm, meer, lon, lat):
    ela = stuetzfeld(lon, lat, 2); gef = stuetzfeld(lon, lat, 3)
    # höchste Eisoberfläche: in großen Gebirgen 1500 m über der Schneegrenze, sonst kaum über den Gipfeln der Umgebung
    # und nie dicker als die Eisdicke der Gegend, unterhalb der Schneegrenze immer dünner: so bleiben Talgletscher in den Tälern
    dicke = stuetzfeld(lon, lat, 4) * np.clip((hm - (ela - 1400.0)) / 1400.0, 0.15, 1.0)
    deckel = np.minimum(np.minimum(ela + 1500.0, ndimage.maximum_filter(hm, 15) + 100.0), hm + dicke)
    nae = (hm > ela) & ~meer
    eis_s = np.where(nae, np.minimum(hm + 250.0, deckel), -1e9)
    schritte = [(-1, 0, 1.0), (1, 0, 1.0), (0, -1, 1.0), (0, 1, 1.0), (-1, -1, 1.414), (-1, 1, 1.414), (1, -1, 1.414), (1, 1, 1.414)]
    for _ in range(400):
        neu = eis_s.copy()
        for di, dj, d in schritte:
            nb = np.full_like(eis_s, -1e9)
            si = slice(max(di, 0), H + min(di, 0)); ti = slice(max(-di, 0), H + min(-di, 0))
            sj = slice(max(dj, 0), W + min(dj, 0)); tj = slice(max(-dj, 0), W + min(-dj, 0))
            nb[ti, tj] = eis_s[si, sj] - gef[ti, tj] * KM * d
            neu = np.maximum(neu, nb)
        neu = np.where((neu > hm + 30.0) & ~meer, np.minimum(neu, deckel), -1e9)
        neu = np.maximum(neu, eis_s)
        if np.array_equal(neu, eis_s): break
        eis_s = neu
    eis = eis_s > hm + 30.0
    eis = ndimage.binary_opening(eis, iterations=1) | (nae & eis)
    eis |= (hm > ela + 900.0) & ~meer                           # hohe Gipfel über dem Eisstrom tragen Firn und Eiskappen
    return eis, np.where(eis, eis_s, hm), ela

def im_polygon(poly, x, y):
    """Gerade-ungerade-Regel wie in erde_eiszeit.im_polygon, für das Raster der Wanderkarte."""
    drin = np.zeros_like(x, dtype=bool)
    for i in range(len(poly)):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % len(poly)]
        drin ^= ((y1 > y) != (y2 > y)) & (x < (x2 - x1) * (y - y1) / ((y2 - y1) if y2 != y1 else 1e-9) + x1)
    return drin


def eisschild(hm, lon, lat):
    """Britisch-Irischer Eisschild: Umriss EURASIEN wie beim Erdball, Oberfläche nach dem Profil eines Eisschilds
    (Dicke = Wurzel aus 13,3 · Abstand zum Rand in m), auch über dem Meer (Irische See)."""
    maske = im_polygon(E.EURASIEN, lon, lat)
    if not maske.any(): return maske, hm
    d = ndimage.distance_transform_edt(maske) * KM * 1000.0
    dicke = np.sqrt(13.3 * d); grund = np.maximum(hm, MEER)
    flaeche = np.maximum(grund + 0.25 * dicke, dicke * 0.9 + np.minimum(grund, 0) * 0.3)
    return maske, np.where(maske, np.maximum(flaeche, grund + 120.0), hm)

# ---------------------------------------------------------------- heutige Küste (zur Orientierung)
def heutige_kueste(fein, k=2, tol=0.25, mindest=10.0):
    """Höhenlinie 0 m (heutiger Meeresspiegel) als Linienzüge in Feldkoordinaten (Marching Squares auf dem Raster
    der Stichproben, je k × k gemittelt). Vor 21 000 Jahren lag hier Land, die Linie hilft nur beim Wiedererkennen."""
    n = S // k
    g = fein.reshape(H * n, k, W * n, k).mean(axis=(1, 3))
    land = g > 0.0
    R, C = g.shape
    def pos(i, j): return ((j + 0.5) / n, (i + 0.5) / n)
    # Knoten: Schnittpunkte auf waagrechten (h) und senkrechten (v) Kanten
    def kante_h(i, j):   # zwischen (i, j) und (i, j+1)
        a, b = g[i, j], g[i, j + 1]; t = a / (a - b); x0, z0 = pos(i, j); return (x0 + t / n, z0)
    def kante_v(i, j):   # zwischen (i, j) und (i+1, j)
        a, b = g[i, j], g[i + 1, j]; t = a / (a - b); x0, z0 = pos(i, j); return (x0, z0 + t / n)
    nb = {}
    def verbinde(p, q): nb.setdefault(p, []).append(q); nb.setdefault(q, []).append(p)
    ii, jj = np.nonzero((land[:-1, :-1] != land[:-1, 1:]) | (land[1:, :-1] != land[1:, 1:]) | (land[:-1, :-1] != land[1:, :-1]) | (land[:-1, 1:] != land[1:, 1:]))
    for i, j in zip(ii.tolist(), jj.tolist()):
        kn = []
        if land[i, j] != land[i, j + 1]: kn.append(("h", i, j))           # unten
        if land[i, j + 1] != land[i + 1, j + 1]: kn.append(("v", i, j + 1))  # rechts
        if land[i + 1, j] != land[i + 1, j + 1]: kn.append(("h", i + 1, j))  # oben
        if land[i, j] != land[i + 1, j]: kn.append(("v", i, j))           # links
        if len(kn) == 2: verbinde(kn[0], kn[1])
        elif len(kn) == 4:   # Sattel: nach dem Mittelwert trennen
            if (g[i:i + 2, j:j + 2].mean() > 0) == land[i, j]: verbinde(kn[0], kn[1]); verbinde(kn[2], kn[3])
            else: verbinde(kn[0], kn[3]); verbinde(kn[1], kn[2])
    def xy(kn): return kante_h(kn[1], kn[2]) if kn[0] == "h" else kante_v(kn[1], kn[2])
    besucht = set(); zuege = []
    start = [p for p, q in nb.items() if len(q) == 1] + list(nb.keys())
    for p0 in start:
        if p0 in besucht: continue
        zug = [p0]; besucht.add(p0); p = p0
        while True:
            weiter = [q for q in nb[p] if q not in besucht]
            if not weiter: break
            p = weiter[0]; besucht.add(p); zug.append(p)
        a = np.array([xy(q) for q in zug])
        if np.ptp(a[:, 0]) + np.ptp(a[:, 1]) >= mindest:   # kleine Ringe (Polder unter 0 m, Seen, Inselchen) weglassen
            pk = E.vereinfache([list(v) for v in a], tol)
            if len(pk) >= 2: zuege.append({"p": [round(v, 2) for xz in pk for v in xz]})
    return zuege

# ---------------------------------------------------------------- Zonen
def rauschen(seed, sigma):
    r = ndimage.gaussian_filter(np.random.default_rng(seed).standard_normal((H, W), dtype=np.float64 if W * H < 1_000_000 else np.float32), sigma)
    return r / r.std()


def zonen(hf, hm, meer, eis, ela, lat, lon, n1, n2, rel=5, kies_breite=3):
    """n1, n2: Rauschen (rauschen(1, 9), rauschen(2, 4) des groben Rasters, für das feine vergrößert); rel, kies_breite in Feldern."""
    z = np.full((H, W), E.STEPPE, np.uint8)
    relief = ndimage.maximum_filter(hm, rel) - ndimage.minimum_filter(hm, rel)
    nordtundra = (lat > 49.2 + 0.5 * n1) | ((lat > 48.0 + 0.4 * n1) & (lon < -1.0 + 1.2 * n2))     # atlantischer Norden: Tundra (Ostrand verrauscht, keine gerade Linie)
    z[nordtundra] = E.TUNDRA
    z[(hm > ela - 750) | ((hm > 550) & (lat > 46.5))] = E.TUNDRA
    sued = lat < 45.0 + 0.6 * n1
    z[sued & (hm < 650) & (n2 > -0.2) & ((lon < 1.5) | (lat < 44.0))] = E.TAIGA          # Kiefern und Birken in Aquitanien und im Süden
    z[(lat < 43.9 + 0.3 * n1) & (hm < 450) & (n2 > 0.35)] = E.WALD                       # Rückzugsgebiete der Bäume
    z[(lat < 43.6) & (lon > 2.8) & (lon < 6.0) & (hm < 300) & (n2 < -0.6)] = E.STEPPE    # trockene Ebenen am Golfe du Lion
    z[(hf > ela - 200) | ((relief > 1000) & (hm > 800))] = E.GEBIRGE
    kies = ndimage.binary_dilation(eis, iterations=kies_breite) & ~eis & (hm < ela - 150)
    z[kies] = E.KIES
    z[eis] = E.EIS
    z[meer] = E.MEERZ
    return z

# ---------------------------------------------------------------- Flüsse
NAMEN_FLUSS = {"Seine": "Seine", "Loire": "Loire", "Rhône": "Rhône", "Rhone": "Rhône", "Garonne": "Garonne", "Dordogne": "Dordogne",
    "Rhine": "Rhein", "Rhein": "Rhein", "Meuse": "Maas", "Maas": "Maas", "Moselle": "Mosel", "Mosel": "Mosel", "Saône": "Saône", "Saone": "Saône",
    "Lot": "Lot", "Tarn": "Tarn", "Allier": "Allier", "Vienne": "Vienne", "Marne": "Marne", "Oise": "Oise", "Somme": "Somme",
    "Charente": "Charente", "Adour": "Adour", "Durance": "Durance", "Isère": "Isère", "Doubs": "Doubs", "Cher": "Cher", "Yonne": "Yonne",
    "Thames": "Themse", "Ebro": "Ebro", "Aisne": "Aisne", "Scheldt": "Schelde", "Escaut": "Schelde"}


def ne_linien():
    """Natural-Earth-Flüsse im Kartenbereich als Punktlisten (x, z) mit deutschem Namen."""
    aus = []
    for f in E.ne("ne_10m_rivers_lake_centerlines"):
        p = f["properties"]
        if p.get("featurecla") not in ("River", "River (Intermittent)"): continue
        for lin in E.linien(f["geometry"]):
            pk = [nach_xz(lo, la) for lo, la in lin]
            pk = [(x, z) for x, z in pk if -5 < x < W + 5 and -5 < z < H + 5]
            if len(pk) >= 2: aus.append((NAMEN_FLUSS.get(p.get("name") or "", None), pk))
    return aus


def einbrennen(hm, linien):
    maske = np.zeros((H, W), bool)
    for _, pk in linien:
        for (x0, z0), (x1, z1) in zip(pk, pk[1:]):
            n = int(max(abs(x1 - x0), abs(z1 - z0)) * 2) + 1
            for t in np.linspace(0, 1, n):
                j, i = int(x0 + (x1 - x0) * t), int(z0 + (z1 - z0) * t)
                if 0 <= i < H and 0 <= j < W: maske[i, j] = True
    return hm - np.where(maske, 40.0, 0.0), maske


def abfluss(hr, meer, eis, zone):
    land = ~meer
    zf = hr.astype(np.float64).ravel().copy(); landf = land.ravel()
    fertig = np.zeros(H * W, bool); unten = np.full(H * W, -1, np.int64); reihe = []; heap = []
    rand = land & (ndimage.binary_dilation(meer, np.ones((3, 3), bool)))
    rand[0, :] |= land[0, :]; rand[-1, :] |= land[-1, :]; rand[:, 0] |= land[:, 0]; rand[:, -1] |= land[:, -1]   # auch aus der Karte hinaus
    for idx in np.flatnonzero(rand.ravel()):
        heapq.heappush(heap, (zf[idx], int(idx))); fertig[idx] = True
    nach = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]
    while heap:
        hz, idx = heapq.heappop(heap); reihe.append(idx); i, j = divmod(idx, W)
        for di, dj in nach:
            ii, jj = i + di, j + dj
            if ii < 0 or ii >= H or jj < 0 or jj >= W: continue
            k = ii * W + jj
            if fertig[k] or not landf[k]: continue
            fertig[k] = True; unten[k] = idx; zf[k] = max(zf[k], hz + 1e-3); heapq.heappush(heap, (zf[k], k))
    gew = {E.EIS: 1.6, E.GEBIRGE: 1.2, E.TUNDRA: 0.7, E.STEPPE: 0.5, E.TAIGA: 0.9, E.WALD: 1.0, E.KIES: 0.7}
    menge = np.vectorize(lambda c: gew.get(int(c), 0.0))(zone).ravel().astype(np.float64)
    for idx in reversed(reihe):
        u = unten[idx]
        if u >= 0: menge[u] += menge[idx]
    return menge.reshape(H, W), unten


def glaette(pk, mal=2):
    for _ in range(mal):
        if len(pk) < 3: break
        neu = [pk[0]]
        for a, b in zip(pk, pk[1:]):
            neu += [(0.75 * a[0] + 0.25 * b[0], 0.75 * a[1] + 0.25 * b[1]), (0.25 * a[0] + 0.75 * b[0], 0.25 * a[1] + 0.75 * b[1])]
        neu.append(pk[-1]); pk = neu
    return pk


def flusslaeufe(menge, unten, meer, eis, schwelle=160.0):
    fluss = (menge >= schwelle) & ~meer & ~eis
    ff, uf, mf = fluss.ravel(), unten, menge.ravel()
    zu = np.zeros(H * W, np.int32)
    for idx in np.flatnonzero(ff):
        u = uf[idx]
        if u >= 0 and ff[u]: zu[u] += 1
    besucht = np.zeros(H * W, bool); laeufe = []
    # vom Rand der Fläche aus (Quellen und unter dem Gletschertor) bis zur nächsten Mündung oder einem schon gezogenen Lauf
    for s in sorted(np.flatnonzero(ff & (zu == 0)), key=lambda k: mf[k]):
        kette = [s]; idx = s
        while True:
            u = uf[idx]
            if u < 0 or meer.ravel()[u]:
                if u >= 0: kette.append(u)
                break
            kette.append(u)
            if besucht[u] or not ff[u]: break
            besucht[u] = True; idx = u
        if len(kette) < 3: continue
        pk = [(divmod(int(k), W)[1] + 0.5, divmod(int(k), W)[0] + 0.5) for k in kette]
        q = [float(mf[k]) for k in kette]
        laeufe.append({"pk": glaette(pk), "menge": max(q)})
    return laeufe


def flussbreite(menge): return float(np.clip(0.14 + 0.07 * math.log2(max(menge, 1.0) / 160.0), 0.14, 0.75))

# ---------------------------------------------------------------- Namen und Fundorte
NAMEN = [("Gebirge", "Alpen", 7.3, 45.5), ("Gebirge", "Pyrenäen", 0.8, 42.75), ("Gebirge", "Zentralmassiv", 2.9, 45.4),
    ("Gebirge", "Vogesen", 7.0, 48.2), ("Gebirge", "Jura", 5.9, 46.7), ("Gebirge", "Schwarzwald", 8.2, 48.1), ("Gebirge", "Ardennen", 5.4, 50.05),
    ("Gebirge", "Cevennen", 3.7, 44.2), ("Gebirge", "Kantabrisches Gebirge", -4.3, 43.0),
    ("Land", "Bretagne", -3.0, 48.2), ("Land", "Pariser Becken", 2.4, 48.5), ("Land", "Aquitanien", -0.6, 44.2), ("Land", "Burgund", 4.3, 47.2),
    ("Land", "Ärmelkanal (trocken)", -1.6, 50.2), ("Land", "Rhônetal", 4.75, 44.7), ("Land", "Provence", 5.8, 43.7),
    ("Land", "Vézère-Tal (Höhlen)", 1.05, 45.1), ("Land", "England", -1.5, 51.4),
    ("Land", "Keltische Ebene (trocken)", -6.6, 49.6), ("Land", "Cornwall", -4.9, 50.45), ("Land", "Doggerland", 3.0, 54.9), ("Land", "Jütland", 9.0, 56.3),
    ("Eis", "Skandinavischer Eisschild", 8.0, 57.75),
    ("Eis", "Britisch-Irischer Eisschild", -4.2, 53.2),
    ("Eis", "Alpengletscher", 7.6, 46.25), ("Eis", "Rhônegletscher", 6.0, 45.9),
    ("Meer", "Atlantik", -5.0, 45.8), ("Meer", "Golfe du Lion", 4.1, 42.55), ("Meer", "Mittelmeer", 7.2, 42.7),
    ("Fluss", "Ärmelkanal-Strom", -3.4, 49.55)]
# Fundorte in Frankreich und gleich daneben (Alter in Jahren vor heute); die großen aus erde_eiszeit.MENSCHEN kommen dazu
FUNDORTE = [
    ("Lascaux", 1.17, 45.05, 17000, "Höhle mit Pferden, Stieren und Hirschen"),
    ("Font-de-Gaume", 1.04, 44.93, 17000, "mehrfarbige Wisente"),
    ("Rouffignac", 0.99, 45.01, 13000, "Höhle der hundert Mammuts"),
    ("Laugerie-Haute", 1.01, 44.95, 21000, "Felsdach der Solutréen-Jäger"),
    ("La Madeleine", 1.03, 44.97, 15000, "Felsdach, Namensgeber des Magdalénien"),
    ("Laussel", 1.1, 44.92, 25000, "Venus mit dem Horn"),
    ("Cussac", 0.85, 44.8, 28000, "Gravuren und Gräber"),
    ("Pech Merle", 1.64, 44.51, 25000, "gefleckte Pferde und Handnegative"),
    ("Gargas", 0.53, 43.05, 27000, "über 200 Handnegative"),
    ("Niaux", 1.59, 42.82, 14000, "Salon noir mit Wisenten"),
    ("Mas d'Azil", 1.36, 43.07, 13000, "Höhle, durch die ein Fluss fließt"),
    ("Brassempouy", -0.7, 43.63, 25000, "Dame von Brassempouy, ältestes Gesicht aus Elfenbein"),
    ("Solutré", 4.72, 46.3, 20000, "Fels über dem Pferdejagdplatz, Namensgeber des Solutréen"),
    ("Arcy-sur-Cure", 3.77, 47.6, 28000, "Grande Grotte mit Mammuts"),
    ("Étiolles", 2.47, 48.63, 14000, "Rentierjäger-Lager an der Seine"),
    ("Chauvet-Höhle", 4.42, 44.39, 36000, "älteste große Höhlenmalerei"),
    ("Grotte Cosquer", 5.45, 43.2, 27000, "Eingang heute 37 m unter dem Meer, damals am Land"),
    ("Pincevent", 2.87, 48.4, 14000, "Rentierjäger-Lager mit Feuerstellen"),
    ("Gönnersdorf", 7.4, 50.45, 15500, "Zeltlager mit gravierten Schieferplatten"),
    ("Altamira", -4.12, 43.38, 18500, "Decke mit Wisenten"),
    ("El Castillo", -3.97, 43.29, 40000, "rote Scheiben, älteste Höhlenkunst Europas"),
    ("Isturitz", -1.21, 43.36, 22000, "Flöten aus Geierknochen"),
    # ergänzt am 14.12.2026 aus der Fundstätten-Liste (Wiki „Fundstaetten“): Koordinaten aus Wikidata, Alter oder Kultur aus
    # Wikipedia; steht nur die Kultur fest, ist das Alter ihre Mitte (Gravettien 26 000, Solutréen 20 000, Magdalénien 15 000)
    ("Pair-non-Pair", -0.5, 45.04, 30000, "Gravuren"),
    ("La Gravette", 0.73, 44.8, 26000, "Felsdach, Namensgeber des Gravettien"),
    ("Goyet", 5.01, 50.45, 36000, "Hundeschädel, ob schon ein Hund, ist umstritten"),
    ("Tête du Lion", 4.55, 44.33, 21000, "rotes Wildrind, gemalt im Solutréen"),
    ("Grotte Chabot", 4.54, 44.32, 20000, "Gravuren aus dem Solutréen"),
    ("Gorge d'Enfer", 1.0, 44.94, 20000, "Fundplatz des Solutréen bei Les Eyzies"),
    ("Fourneau du Diable", 0.6, 45.33, 20000, "Werkplatz und Relief des Solutréen"),
    ("Roc-de-Sers", 0.33, 45.58, 19000, "Steinfries mit Tieren als Relief"),
    ("Le Placard", 0.42, 45.69, 19000, "Spitzen des Solutréen, Gravuren"),
    ("Chufín", -4.46, 43.29, 20000, "Bilderhöhle des Solutréen"),
    ("El Mirón", -3.45, 43.25, 19000, "Öhrnadel aus dem oberen Solutréen"),
    ("Erralla", -2.18, 43.21, 17500, "erster unbestrittener Hund"),
    ("Ekain", -2.28, 43.24, 14000, "Pferde"),
    ("Les Combarelles", 1.04, 44.94, 13000, "Hunderte Gravuren"),
    ("Teyjat", 0.57, 45.59, 15000, "Gravuren"),
    ("Verberie", 2.73, 49.31, 15000, "Rentierjäger-Lager an der Oise"),
    ("Bonn-Oberkassel", 7.16, 50.72, 14200, "Doppelgrab mit Hund"),
]
SPAET = [("Carnac", -3.08, 47.59, 6500), ("Gavrinis", -2.9, 47.57, 6200), ("Barnenez", -3.86, 48.67, 6800),
    ("Stonehenge", -1.83, 51.18, 5000), ("Avebury", -1.85, 51.43, 4600), ("Langweiler (Rheinland)", 6.3, 50.9, 7300),
    ("Pfahlbauten am Bodensee", 9.2, 47.72, 5900), ("Chassey", 4.71, 46.86, 6000)]
SPAET_FUND = {"Gavrinis": "Ganggrab mit verzierten Steinen", "Barnenez": "Steinhügel mit elf Grabkammern, älter als die Pyramiden",
    "Chassey": "befestigtes Dorf, Namensgeber der Chasséen-Kultur"}
START = ("Vézère-Tal bei Les Eyzies", 1.01, 44.94)

# ---------------------------------------------------------------- Bild
FARBE = {E.MEERZ: (40, 86, 124), E.EIS: (236, 243, 248), E.KIES: (176, 168, 150), E.TUNDRA: (150, 160, 110), E.STEPPE: (196, 182, 112),
    E.TAIGA: (96, 128, 80), E.WALD: (70, 120, 60), E.GEBIRGE: (132, 128, 124), E.SEE: (70, 130, 180)}


def bild(zone, ecke, fluesse, orte, pfad, kueste=()):
    sk = 3
    rgb = np.zeros((H, W, 3), np.float32)
    for c, f in FARBE.items(): rgb[zone == c] = f
    hm = ecke[:-1, :-1]
    gx, gy = np.gradient(ndimage.gaussian_filter(hm, 1.0))
    licht = np.clip(1.0 + (gy - gx) / 300.0, 0.6, 1.35)[..., None]
    rgb = np.clip(rgb * np.where(zone[..., None] == E.MEERZ, 1.0, licht), 0, 255)
    img = Image.fromarray(rgb[::-1].astype(np.uint8)).resize((W * sk, H * sk), Image.NEAREST)
    from PIL import ImageDraw
    d = ImageDraw.Draw(img)
    for f in fluesse:
        p = f["p"]; pts = [(p[i] * sk, (H - p[i + 1]) * sk) for i in range(0, len(p), 2)]
        d.line(pts, fill=(60, 120, 200), width=max(1, int(f["breite"] * sk * 2)))
    for k in kueste:
        p = k["p"]; d.line([(p[i] * sk, (H - p[i + 1]) * sk) for i in range(0, len(p), 2)], fill=(250, 250, 240), width=1)
    for o in orte:
        x, z = o["x"] * sk, (H - o["z"]) * sk
        d.rectangle([x - 3, z - 3, x + 3, z + 3], fill=(230, 120, 30) if o["art"] == "Menschen" else (200, 190, 240))
    img.convert("RGB").save(pfad, quality=88)


def eis_in_ecken(ecke, eis, eis_s):
    """Eisoberfläche in die Ecken: jede Ecke an einem Eisfeld bekommt das Mittel der Eisoberflächen ringsum."""
    pad = np.pad(np.where(eis, eis_s, np.nan).astype(np.float32), 1, constant_values=np.nan)
    stapel = np.stack([pad[:-1, :-1], pad[:-1, 1:], pad[1:, :-1], pad[1:, 1:]])
    with np.errstate(all="ignore"):
        import warnings; warnings.simplefilter("ignore", RuntimeWarning); eis_ecke = np.nanmean(stapel, axis=0)
    return np.where(np.isnan(eis_ecke), ecke, np.maximum(ecke, eis_ecke))


def meer_von(hm):
    """Meer: tiefer als 120 m unter heute und mit dem Kartenrand verbunden (Senken im Land bleiben Land)."""
    lab, _ = ndimage.label(hm < MEER)
    rand_ids = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    return np.isin(lab, list(rand_ids))


def gitter():
    t = np.float64 if W * H < 1_000_000 else np.float32   # fein: halber Speicher
    zc = (np.arange(H, dtype=t) + 0.5)[:, None] * np.ones((1, W), t); xc = np.ones((H, 1), t) * (np.arange(W, dtype=t) + 0.5)[None, :]
    return nach_lonlat(xc, zc)


def namen_und_orte(flussnamen):
    namen = []
    for art, name, lo, la in NAMEN:
        x, z = nach_xz(lo, la); namen.append({"art": art, "name": name, "x": round(x, 2), "z": round(z, 2)})
    namen += flussnamen
    orte = []
    gross = {o[0] for o in FUNDORTE}
    for name, lo, la, alter, fund in FUNDORTE + [m for m in E.MENSCHEN if m[0] not in gross]:
        x, z = nach_xz(lo, la)
        doppelt = name not in gross and any(name.split(" ")[0] in g for g in gross)   # nur Sammelorte des Erdballs prüfen
        if 1 <= x < W - 1 and 1 <= z < H - 1 and not doppelt:
            orte.append({"art": "Menschen", "name": name, "x": round(x, 2), "z": round(z, 2), "alter": alter, "fund": fund})
    spaet_fund = {s[0]: s[4] for s in E.SPAETER}
    for name, lo, la, alter in SPAET:
        x, z = nach_xz(lo, la)
        orte.append({"art": "Jungsteinzeit", "name": name, "x": round(x, 2), "z": round(z, 2), "alter": alter,
                     "fund": SPAET_FUND.get(name) or spaet_fund.get(name, "")})
    return namen, orte


def schreibe(name, ecke, zone, stufe, fluesse, namen, orte, kueste):
    sx, sz = nach_xz(START[1], START[2])
    meta = {"breite": W, "hoehe": H, "km": KM, "lon0": LON0, "lat0": LAT0, "meer": MEER,
            "quelle": "ETOPO 2022 15″ (NOAA), Natural Earth 1:10 Mio.; Eiszeit-Regeln wie Erde_Eiszeit",
            "start": {"name": START[0], "x": round(sx, 2), "z": round(sz, 2)},
            "fluesse": fluesse, "namen": namen, "orte": orte, "kueste": kueste}
    os.makedirs(AUS, exist_ok=True)
    with gzip.open(os.path.join(AUS, name + ".bytes"), "wb") as f:
        f.write(struct.pack("<ii", W, H))
        f.write(np.clip(np.round(ecke), -32000, 32000).astype("<i2").tobytes())
        f.write(zone.astype(np.uint8).tobytes()); f.write(stufe.astype(np.uint8).tobytes())
    json.dump(meta, open(os.path.join(AUS, name + ".json"), "w"), ensure_ascii=False, separators=(",", ":"))
    anteil = {E.ZONEN[c][1]: round(float((zone == c).mean() * 100), 1) for c in np.unique(zone)}
    print(name, json.dumps({"felder": [W, H], "km": KM, "küste": len(kueste), "flüsse": len(fluesse), "namen": len(namen), "orte": len(orte), "zonen": anteil}, ensure_ascii=False), flush=True)


def grob_karte(dem):
    """Grober Durchgang (2,5 km): alles wie bisher; schreibt den Erdball-Flicken und das Kartenbild."""
    setze(GROB)
    fein = stichproben(dem)
    hf, hm, ecke = hoehen(fein)
    kueste = heutige_kueste(fein)
    del fein
    lon, lat = gitter()
    meer = meer_von(hm)
    schild, schild_s = eisschild(hm, lon, lat)
    meer &= ~schild
    eis, eis_s, ela = gletscher(hm, meer, lon, lat)
    eis_s = np.where(schild, np.maximum(np.where(eis, eis_s, -1e9), schild_s), eis_s); eis |= schild
    n1, n2 = rauschen(1, 9), rauschen(2, 4)
    zone = zonen(hf, hm, meer, eis, ela, lat, lon, n1, n2)
    # Stufe (dunkel, mittel, hell) in groben Flecken
    st = rauschen(7, 2.2); stufe = np.where(st < -1.0, 0, np.where(st > 1.0, 2, 1)).astype(np.uint8)
    ecke = eis_in_ecken(ecke, eis, eis_s)
    # Flüsse
    linien = ne_linien()
    hr, _ = einbrennen(hm + 4.0 * rauschen(5, 1.5), linien)   # etwas Rauschen: in Ebenen keine schnurgeraden Läufe; Abfluss über das Felsbett
    menge, unten = abfluss(hr, meer, eis, zone)
    laeufe = flusslaeufe(menge, unten, meer, eis)
    fluesse = []
    for l in laeufe:
        pk = l["pk"]; b = flussbreite(l["menge"])
        fluesse.append({"breite": round(b, 3), "p": [round(v, 2) for xz in pk for v in xz]})
    # Flussnamen: Mitte des längsten Natural-Earth-Stücks auf eisfreiem Land, nahe an einem gezogenen Lauf
    flusspkt = np.array([(f["p"][i], f["p"][i + 1]) for f in fluesse for i in range(0, len(f["p"]), 2)])
    beste = {}; flussnamen = []
    for name, pk in linien:
        if not name: continue
        ok = [(x, z) for x, z in pk if 0 <= x < W and 0 <= z < H and not eis[int(z), int(x)] and not meer[int(z), int(x)]]
        if len(ok) > len(beste.get(name, [])): beste[name] = ok
    for name, ok in beste.items():
        if len(ok) < 4: continue
        x, z = ok[len(ok) // 2]
        dmin = np.min(np.hypot(flusspkt[:, 0] - x, flusspkt[:, 1] - z))
        if dmin < 3.0: flussnamen.append({"art": "Fluss", "name": name, "x": round(float(x), 2), "z": round(float(z), 2)})
    namen, orte = namen_und_orte(flussnamen)
    schreibe("Erdball_Flicken_Frankreich", ecke, zone, stufe, fluesse, namen, orte, kueste)
    os.makedirs(DOCS, exist_ok=True)
    bild(zone, ecke, fluesse, orte, os.path.join(DOCS, "Wanderkarte_Frankreich_Karte.jpg"), kueste)
    return {"hm": hm, "eis": eis, "eis_s": eis_s, "ela": ela, "n1": n1, "n2": n2, "st": st, "fluesse": fluesse, "flussnamen": flussnamen}


def vergroessere(a):
    """Grobes Feld → feines (F-fach, Feldmitten deckungsgleich, linear dazwischen)."""
    return ndimage.zoom(np.asarray(a, np.float32), F, order=1, grid_mode=True, mode="nearest")


def in_taeler(fluesse, hm, meer, r=3):
    """Flüsse des groben Rasters F-fach vergrößert und jeden Punkt in die tiefste Stelle seiner Umgebung (r Felder) gelegt:
    so folgen sie den feinen Tälern. Breite in feinen Feldern (140 m bis 750 m)."""
    tief = np.where(meer, 1e9, hm).astype(np.float32)
    aus = []
    for f in fluesse:
        p = f["p"]; pk = []
        for i in range(0, len(p), 2):
            x, z = p[i] * F, p[i + 1] * F
            j0, i0 = int(np.clip(x, 0, W - 1)), int(np.clip(z, 0, H - 1))
            a, b = max(0, i0 - r), min(H, i0 + r + 1); c, d = max(0, j0 - r), min(W, j0 + r + 1)
            blk = tief[a:b, c:d]; k = int(np.argmin(blk)); ii, jj = divmod(k, blk.shape[1])
            if blk[ii, jj] < 1e8 and blk[ii, jj] < tief[i0, j0] - 5.0: x, z = c + jj + 0.5, a + ii + 0.5
            pk.append((x, z))
        pk = glaette(pk, 1)
        aus.append({"breite": round(float(np.clip(f["breite"] * F * 0.4, 0.28, 1.5)), 3), "p": [round(v, 2) for xz in pk for v in xz]})
    return aus


def fein_karte(dem, g):
    """Feiner Durchgang (500 m): die Wanderkarte."""
    setze(FEIN)
    fein = stichproben(dem)
    hf, hm, ecke = hoehen(fein)
    kueste = heutige_kueste(fein, k=2, tol=1.0, mindest=50.0)
    del fein
    lon, lat = gitter()
    meer = meer_von(hm)
    schild, schild_s = eisschild(hm, lon, lat)
    meer &= ~schild
    # Eis: die grobe Eisoberfläche (ohne Eis 500 m unter dem Boden) über das feine Gelände gelegt
    flaeche = vergroessere(np.where(g["eis"], g["eis_s"], g["hm"] - 500.0)); ela = vergroessere(g["ela"])
    flaeche = ndimage.gaussian_filter(flaeche, 2.0)
    # die grobe Eismaske gilt; nur Grate, die deutlich über das Eis ragen, bleiben als Nunatakker frei
    eis = (vergroessere(g["eis"].astype(np.float32)) > 0.5) & ~meer
    frei = eis & (hm > flaeche + 150.0) & (hm < ela + 1400.0)
    frei = ndimage.binary_opening(frei, iterations=2)
    eis &= ~frei
    eis_s = np.where(eis, np.maximum(flaeche, hm + 20.0), hm)
    eis_s = np.where(schild, np.maximum(np.where(eis, eis_s, -1e9), schild_s), eis_s); eis |= schild
    del flaeche
    zone = zonen(hf, hm, meer, eis, ela, lat, lon, vergroessere(g["n1"]), vergroessere(g["n2"]), rel=5 * F, kies_breite=3 * F)
    # Stufe (dunkel, mittel, hell) in Flecken von etwa 3 km: feiner als früher (5,5 km), aber fern kein Flimmern
    st = rauschen(7, 6.0); stufe = np.where(st < -1.0, 0, np.where(st > 1.0, 2, 1)).astype(np.uint8)
    del st
    ecke = eis_in_ecken(ecke, eis, eis_s)
    fluesse = in_taeler(g["fluesse"], hm, meer)
    flussnamen = [dict(n, x=round(n["x"] * F, 2), z=round(n["z"] * F, 2)) for n in g["flussnamen"]]
    namen, orte = namen_und_orte(flussnamen)
    schreibe("Wanderkarte_Frankreich", ecke, zone, stufe, fluesse, namen, orte, kueste)


def main():
    dem = lade_dem()
    g = grob_karte(dem)
    fein_karte(dem, g)


if __name__ == "__main__":
    main()
