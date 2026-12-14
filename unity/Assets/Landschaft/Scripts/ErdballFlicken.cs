using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Flicken auf dem Erdball (Wiki: Erdball, Abschnitt Flicken): die Wanderkarte Frankreich (2,5 km je Feld, ETOPO 2022)
    /// liegt fein auf der groben Kugel (rund 39 km je Viereck). Grobe Vierecke, die ganz im Flicken liegen, fallen weg.
    /// Die große Form (Höhe mit der Überhöhung der Kugel) kommt vom Erdball, dazu die feinen Täler und Grate der Wanderkarte
    /// mit <see cref="FlickenUeberhoehung"/>. Zum Rand hin (<see cref="FlickenRand"/> Felder) gehen die Einzelheiten
    /// gegen null, so schließt der Flicken ohne Stufe an die Kugel an. Farben, Jahreszeiten, Flüsse und Fundorte wie auf der Wanderkarte.
    /// </summary>
    public sealed partial class Erdball
    {
        [Header("Flicken (Wanderkarte, 2,5 km je Feld)")]
        [Tooltip("Wanderkarte_Frankreich.bytes; leer = kein Flicken")] public TextAsset FlickenDaten;
        [Tooltip("Wanderkarte_Frankreich.json (Projektion, Flüsse, Fundorte)")] public TextAsset FlickenInfo;
        [Tooltip("Überhöhung der feinen Täler und Grate (die Kugel: Land 25)")] public float FlickenUeberhoehung = 8f;
        [Tooltip("Felder am Rand, auf denen die Einzelheiten in die grobe Kugel übergehen")] public int FlickenRand = 20;
        [Tooltip("Feine Fundorte zeigen, wenn die Kamera näher als so viele Erdradien ist")] public float FlickenNah = 1.25f;

        [Serializable] class FlickenInhalt { public float km, lon0, lat0; public FlickenLauf[] fluesse; public FlickenOrt[] orte; }
        [Serializable] class FlickenLauf { public float breite; public float[] p; }
        [Serializable] class FlickenOrt { public string art, name, fund; public float x, z; public int alter; }

        int fw, fh; float fKm, fLon0, fLat0;
        short[] fEcke; byte[] fZone, fStufe;
        FlickenInhalt fInhalt;

        public bool HatFlicken => fEcke != null;
        public int FlickenBreite => fw;
        public int FlickenTiefe => fh;
        public int FlickenVierecke { get; private set; }
        public int FlickenFluesse { get; private set; }
        /// <summary>Grobe Vierecke der Kugel, die wegen des Flickens nicht gebaut wurden.</summary>
        public int GrobAusgespart { get; private set; }

        void LadeFlicken()
        {
            fEcke = null; fInhalt = null; FlickenVierecke = 0; FlickenFluesse = 0; GrobAusgespart = 0;
            if (FlickenDaten == null || FlickenInfo == null) return;
            Wanderkarte.LeseRaster(FlickenDaten.bytes, out fw, out fh, out var e, out fZone, out fStufe);
            fInhalt = JsonUtility.FromJson<FlickenInhalt>(FlickenInfo.text);
            fKm = fInhalt.km > 0f ? fInhalt.km : 2.5f; fLon0 = fInhalt.lon0; fLat0 = fInhalt.lat0;
            fEcke = e;
        }

        /// <summary>Breite, Länge → Feld der Wanderkarte (gleiche Projektion wie wanderkarte.py); true, wenn im Flicken.</summary>
        public bool FlickenFeld(float breite, float laenge, out float x, out float z)
        {
            x = z = 0f;
            if (fEcke == null) return false;
            z = (breite - fLat0) * 110.6f / fKm;
            x = fw / 2f + Mathf.DeltaAngle(fLon0, laenge) * 111.32f * Mathf.Cos(breite * Mathf.Deg2Rad) / fKm;
            return x >= 0f && z >= 0f && x <= fw && z <= fh;
        }
        public bool ImFlicken(float breite, float laenge) => FlickenFeld(breite, laenge, out _, out _);

        /// <summary>Feld der Wanderkarte → Breite, Länge.</summary>
        public void FlickenGrad(float x, float z, out float breite, out float laenge)
        {
            breite = fLat0 + z * fKm / 110.6f;
            laenge = fLon0 + (x - fw / 2f) * fKm / (111.32f * Mathf.Cos(breite * Mathf.Deg2Rad));
        }

        /// <summary>Höhe der Wanderkarte in m über dem heutigen Meer, zerlegt wie ihr Gelände (Dreiecke a-d-c und a-c-b).</summary>
        public float FlickenHoehe(float x, float z)
        {
            x = Mathf.Clamp(x, 0f, fw - 1e-3f); z = Mathf.Clamp(z, 0f, fh - 1e-3f);
            int j = (int)x, i = (int)z, w = fw + 1; float u = x - j, v = z - i;
            float a = fEcke[i * w + j], b = fEcke[i * w + j + 1], c = fEcke[(i + 1) * w + j + 1], d = fEcke[(i + 1) * w + j];
            return v > u ? a + (c - d) * u + (d - a) * v : a + (b - a) * u + (c - b) * v;
        }
        public int FlickenZone(float x, float z) => fZone[Mathf.Clamp((int)z, 0, fh - 1) * fw + Mathf.Clamp((int)x, 0, fw - 1)];

        /// <summary>0 am Rand des Flickens, 1 ab <see cref="FlickenRand"/> Feldern nach innen.</summary>
        public float FlickenGewicht(float x, float z) => Mathf.Clamp01(Mathf.Min(Mathf.Min(x, fw - x), Mathf.Min(z, fh - z)) / Mathf.Max(1, FlickenRand));

        /// <summary>Abstand vom Mittelpunkt im Flicken: grobe Form der Kugel plus feine Einzelheiten, Land über, Meer unter dem Meeresspiegel.</summary>
        float FeinRadius(float x, float z, float hf, bool land)
        {
            FlickenGrad(x, z, out float b, out float l);
            float hc = HoeheBei(b, l), g = FlickenGewicht(x, z);
            float r = Abstand(hc) + (hf - hc) * FlickenUeberhoehung / 1000f * (Radius / 6371f) * g;
            r = land ? Mathf.Max(r, Radius + 0.04f) : Mathf.Min(r, Radius - 0.05f);
            return r - (1f - g) * 0.02f * Radius / 64f;   // am Rand knapp unter der groben Kugel, die dort übersteht
        }
        float FeinRadius(float x, float z) => FeinRadius(x, z, FlickenHoehe(x, z), FlickenZone(x, z) != MEER);

        void BaueFlicken()
        {
            if (fEcke == null) return;
            var halter = new GameObject("Flicken") { hideFlags = HideFlags.DontSave }.transform; halter.SetParent(gebaut, false);
            int w = fw + 1; const int BLOCK = 64;
            // Ecken einmal rechnen: Richtung, Radius (Land, wenn mindestens zwei der angrenzenden Felder Land sind)
            var pos = new Vector3[w * (fh + 1)];
            for (int i = 0; i <= fh; i++)
                for (int j = 0; j <= fw; j++)
                {
                    int land = 0, alle = 0;
                    for (int a = -1; a <= 0; a++) for (int c = -1; c <= 0; c++)
                    {
                        int ii = i + a, jj = j + c; if (ii < 0 || jj < 0 || ii >= fh || jj >= fw) continue;
                        alle++; if (fZone[ii * fw + jj] != MEER) land++;
                    }
                    FlickenGrad(j, i, out float b, out float l);
                    pos[i * w + j] = Richtung(b, l) * FeinRadius(j, i, fEcke[i * w + j], land * 2 >= alle && land > 0);
                }
            for (int bi = 0; bi < fh; bi += BLOCK)
                for (int bj = 0; bj < fw; bj += BLOCK)
                {
                    var L = new Liste();
                    for (int i = bi; i < Mathf.Min(bi + BLOCK, fh); i++)
                        for (int j = bj; j < Mathf.Min(bj + BLOCK, fw); j++)
                        {
                            byte z = fZone[i * fw + j], st = fStufe[i * fw + j];
                            FlickenGrad(j + 0.5f, i + 0.5f, out float b, out float l);
                            float h = FlickenHoehe(j + 0.5f, i + 0.5f);
                            if (z == MEER) st = (byte)(h < -3000f ? 0 : h < -600f ? 1 : 2);   // Meer nach der Tiefe getönt wie auf der Kugel
                            L.Viereck(pos[i * w + j], pos[i * w + j + 1], pos[(i + 1) * w + j + 1], pos[(i + 1) * w + j], z, st, KlimaBei(z, b, h));
                            FlickenVierecke++;
                        }
                    Objekt("Flicken_" + bi + "_" + bj, L.Fertig(this, "Erdball_Flicken"), Boden, halter);
                }
        }

        void BaueFlickenFluesse()
        {
            if (fEcke == null || fInhalt?.fluesse == null) return;
            var L = new Liste(); float feld = fKm / 6371f * Radius;   // ein Feld in Einheiten
            foreach (var lauf in fInhalt.fluesse)
            {
                if (lauf.p == null || lauf.p.Length < 4) continue;
                // gleichmäßig nachsetzen (halbes Feld), damit das Band dem feinen Gelände folgt
                var q = new List<Vector2> { new Vector2(lauf.p[0], lauf.p[1]) };
                for (int i = 2; i + 1 < lauf.p.Length; i += 2)
                {
                    var a = q[q.Count - 1]; var c = new Vector2(lauf.p[i], lauf.p[i + 1]);
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, c) / 0.5f));
                    var von = a; for (int s = 1; s <= n; s++) q.Add(Vector2.Lerp(von, c, s / (float)n));
                }
                float halb = (0.3f + lauf.breite) * 0.5f;
                Vector3 la = default, lb = default; bool vorher = false;
                for (int i = 0; i < q.Count; i++)
                {
                    if (FlickenZone(q[i].x, q[i].y) == MEER) { vorher = false; continue; }
                    var r = i + 1 < q.Count ? q[i + 1] - q[Mathf.Max(0, i - 1)] : q[i] - q[i - 1];
                    var nrm = new Vector2(-r.y, r.x).normalized * halb;
                    Vector2 a2 = q[i] + nrm, b2 = q[i] - nrm;
                    float hoch = Mathf.Max(FeinRadius(q[i].x, q[i].y), Mathf.Max(FeinRadius(a2.x, a2.y), FeinRadius(b2.x, b2.y))) + 0.15f * feld;
                    FlickenGrad(a2.x, a2.y, out float ba, out float lo); var pa = Richtung(ba, lo) * hoch;
                    FlickenGrad(b2.x, b2.y, out float bb, out float lob); var pb = Richtung(bb, lob) * hoch;
                    if (vorher) L.Viereck(la, lb, pb, pa, SEE, 2, KlimaBei(SEE, ba, 0f));
                    la = pa; lb = pb; vorher = true;
                }
                FlickenFluesse++;
            }
            Objekt("Flicken_Fluesse", L.Fertig(this, "Erdball_Flicken_Fluesse"), Boden);
        }

        /// <summary>Fundorte der Wanderkarte als feine Orte (nur nah zu sehen, Taste M überspringt sie).</summary>
        IEnumerable<Ort> FlickenFundorte()
        {
            if (fEcke == null || fInhalt?.orte == null) yield break;
            foreach (var o in fInhalt.orte)
            {
                if (o.art != "Menschen") continue;
                FlickenGrad(o.x, o.z, out float b, out float l);
                yield return new Ort { art = o.art, name = o.name, fund = o.fund, alter = o.alter, breite = b, laenge = l, Fein = true };
            }
        }
    }
}
