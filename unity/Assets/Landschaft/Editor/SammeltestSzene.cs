using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die Sammel-Testszene: eine organisch geformte Insel mit Hügeln, einem See in einer Senke, einem
    /// Fluss, der aus dem See nach Osten abfließt, Wald, Beerenfeldern, Felsen, Steinkreis, Lager in der
    /// Mitte, Wolken und einer Low-Poly-Himmelskuppel; dazu animierte Menschen, die Beeren sammeln, und
    /// Tiere, die umherstreifen. Menü "Landschaft → Sammel-Testszene". Play drücken: die Figuren laufen los.
    /// </summary>
    public static class SammeltestSzene
    {
        const string Root = "Assets/Landschaft";
        const string SceneDir = Root + "/Szenen";
        const string MatDir = Root + "/Materialien";
        /// <summary>Szenendatei: Sammeltest_Gross.unity (die kleine 80-m-Insel ist stillgelegt, Größe 1 baut nur noch, wer Build(1f) selbst aufruft).</summary>
        public static string ScenePath => SceneDir + "/Sammeltest" + Suffix + ".unity";

        // Größe S: 2 = Insel 160 m × 160 m (Standard, die einzige gepflegte Welt). Lager und Beerenfelder bleiben beim Feuer;
        // Rand, See, Fluss, Hügel, Wälder, Herden und Felsen rücken mit S nach außen, Mengen wachsen mit S². Die kleine Welt
        // (S = 1, 80 m) wurde am 13.12.2026 in Rente geschickt: kein Menüpunkt mehr, keine Szenendatei, sie enthielt nichts,
        // was die große nicht auch hat (die große hat zusätzlich Süd- und Westwald, weitere Herden und die Spielkamera).
        static float S = 2f;
        static string Suffix => S > 1f ? "_Gross" : "";
        static float SeeGroesse => Mathf.Pow(S, 0.75f);  // der See wächst etwas langsamer als die Insel
        static int N = 161;                                // 80 m × 80 m in 0,5-m-Zellen: Insel plus Meeresboden
        static float Ursprung = -40f;
        const float Zelle = 0.5f, Wasser = -0.45f;
        const float Meer = -1.0f;                         // Meeresspiegel; der Strand liegt zwischen Meer und Wasser + 0,12
        static readonly Vector2 seeMitteGrund = new Vector2(-13f, 10f);
        static Vector2 seeMitte = seeMitteGrund;
        static readonly Vector2[] flussGrund =
        {
            new Vector2(-9.5f, 10.5f), new Vector2(-4f, 11.5f), new Vector2(2f, 10.5f), new Vector2(7f, 7f),
            new Vector2(10.5f, 2f), new Vector2(13f, -4f), new Vector2(16f, -10f), new Vector2(20f, -16f), new Vector2(27f, -23f),
        };
        static Vector2[] fluss = flussGrund;
        static Rect Flaeche(float x, float z, float w, float h) => new Rect(x * S, z * S, w * S, h * S);
        static int Anz(int n) => Mathf.RoundToInt(n * S * S);

        static List<LandschaftSzene.Model> models;
        static System.Random rng;
        static Transform welt, tiere, menschen;
        static Gelaende gel;
        static Jahresverlauf jahr;
        static Hindernisse hind;
        static List<Transform> baeumeListe, pflanzenListe;
        static MeshRenderer gelRenderer, wasserRenderer, meerRenderer;
        static readonly List<(Vector3 p, float r)> belegt = new List<(Vector3, float)>();
        static readonly List<(Vector3 p, float r)> sperre = new List<(Vector3, float)>();   // Lager: hier wächst nichts
        static int seedZaehler;

        [MenuItem("Landschaft/Sammel-Testszene erzeugen (neu)", priority = 3)]
        public static void BuildMenu() => Build(2f);

        [MenuItem("Landschaft/Sammel-Testszene öffnen", priority = 4)]
        public static void Open() => Oeffne(2f);

        static void Oeffne(float groesse)
        {
            S = groesse;
            if (!File.Exists(ScenePath)) { Build(groesse); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        /// <param name="groesse">2 = Standard (160 m × 160 m); 1 = die stillgelegte kleine Insel (80 m), nur noch per Code</param>
        public static void Build(float groesse = 2f)
        {
            namen = new Namen.Ziehung("de", 7);
            S = groesse; N = Mathf.RoundToInt(160f * S) + 1; Ursprung = -40f * S;
            seeMitte = seeMitteGrund * S; fluss = flussGrund.Select(v => v * S).ToArray();
            models = LandschaftSzene.FindModels();
            if (models.Count == 0) { Debug.LogWarning("[Landschaft] Keine FBX-Modelle unter " + Root + " gefunden."); return; }
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder(Root, "Szenen");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materialien");
            var active = SceneManager.GetActiveScene();
            if (active.path != ScenePath && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(7); belegt.Clear(); sperre.Clear(); seedZaehler = 0;
            var root = new GameObject("Sammeltest");
            welt = new GameObject("Welt").transform; welt.SetParent(root.transform);
            tiere = new GameObject("Tiere").transform; tiere.SetParent(root.transform);
            menschen = new GameObject("Menschen").transform; menschen.SetParent(root.transform);

            // ---------------------------------------------------------------- Licht (vor dem Himmel: die Sonne steht am Himmel)
            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 1.9f; sun.color = new Color(1f, 0.95f, 0.84f);
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.8f;
            sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.70f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.35f, 0.22f);

            // ---------------------------------------------------------------- Gelände, Wasser, Himmel, Wolken
            hind = root.AddComponent<Hindernisse>();
            baeumeListe = new List<Transform>(); pflanzenListe = new List<Transform>();
            jahr = root.AddComponent<Jahresverlauf>(); jahr.Jahreszeit = 1; jahr.Laufen = true; jahr.JahreszeitDauer = 240f;
            BaueGelaende();
            BaueWasser();
            jahr.Gelaende = gelRenderer; jahr.Wasser = wasserRenderer; jahr.Meer = meerRenderer;
            var himmel = BaueHimmel(root.transform);
            BaueGestirne(himmel.transform, out var sonneScheibe, out var mondScheibe, out var mondSchatten, out var sterne);
            BaueWolken(root.transform);

            // ---------------------------------------------------------------- Lager in der Mitte (dort ist das Gelände eben)
            var feuer = Vector3.zero;
            sperre.Add((feuer, 4.8f));
            Setze("Lager", "Lagerfeuer", feuer, 0f);
            var flamme = Setze("Lager", "Flamme_Mittel", feuer, 0f, 1f, false, null, false);   // sitzt auf dem Feuer
            Feuer lagerfeuer; var fackelFeuer = new List<Feuer>();
            {
                var fgo = new GameObject("Feuer"); fgo.transform.SetParent(welt); fgo.transform.position = new Vector3(feuer.x, gel.Hoehe(feuer.x, feuer.z), feuer.z);
                var f = fgo.AddComponent<Feuer>(); f.Staerke = 1f; f.Flammenmesh = flamme != null ? flamme.transform : null; lagerfeuer = f;
                if (flamme != null) foreach (var t in flamme.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            }
            // Lager: Feuer in der Mitte, drei Zelte gleichmäßig darum (Eingang zum Feuer), sechs Fackeln als Ring um Lager und Zelte
            // drei Zeltarten aus Meshy (Tools/Blender/meshy_zelte.py), je mit Baustufen für Auf- und Abbau; ohne die Modelle Zelt_01
            foreach (var (a, art) in new[] { (90f, "Zelt_Stangen"), (210f, "Zelt_Mammut"), (330f, "Zelt_Kuppel") })
            {
                var zelt = Setze("Lager", models.Any(x => x.Group == "Lager" && x.Name == art) ? art : "Zelt_01", Kreis(feuer, 3.4f, a), a + 180f);
                if (zelt != null) Zeltstufen(zelt);
            }
            foreach (var a in new[] { 30f, 90f, 150f, 210f, 270f, 330f })
            {
                var fackel = Setze("Menschen", "Fackel", Kreis(feuer, 5.2f, a), a + 180f, 1f, false, null, false);   // Leuchten für die Nacht, außen um die Zelte
                if (fackel != null)
                {
                    foreach (var t in fackel.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
                    // Flamme an die Spitze des Modells (aus den Renderer-Grenzen), klein und schwach
                    var rs = fackel.GetComponentsInChildren<Renderer>(); float spitze = rs.Length > 0 ? rs.Max(r => r.bounds.max.y) - fackel.transform.position.y - 0.03f : 0.4f;
                    var fg = new GameObject("Fackelfeuer"); fg.transform.SetParent(fackel.transform, false); fg.transform.localPosition = Vector3.up * spitze;
                    var ff = fg.AddComponent<Feuer>(); ff.Staerke = 0.35f; ff.Reichweite = 5f; ff.Helligkeit = 1.6f; fackelFeuer.Add(ff);   // Abendlicht: etwa ein Viertel des Lagerfeuers
                }
            }
            Speicherorte(feuer);   // Holzstapel, Trockengestell, Vorratsgrube, Körbe, Schläuche, Knochen, Werkplatz, Kräutergestell   // wächst mit dem Holzvorrat
            Setze("Lager", "Totem_02", Kreis(feuer, 6.2f, 180f), 0f);              // außerhalb des Fackelrings, frei
            Setze("Gegenstaende", "Fellbuendel", Kreis(feuer, 1.3f, 300f), 0f);

            // ---------------------------------------------------------------- See: Schilf am Ufer, Seerosen und Fische im Tiefen, Einbaum am Strand
            var see = new Vector3(seeMitte.x, 0, seeMitte.y);
            for (int i = 0, gesetzt = 0; i < 80 * S && gesetzt < 18 * SeeGroesse; i++)
            {
                float a = Zufall() * 360f;
                var u = Ufer(see, Kreis(Vector3.zero, 1f, a));
                if (u != null && Setze("Pflanzen", "Schilf", u.Value, Zufall() * 360f, 0.9f + 0.3f * Zufall(), true, u.Value.y) != null) gesetzt++;   // Uferhöhe mitgeben: Setze verwirft sonst alles unter Wasser + 0,25
            }
            for (int i = 0, gesetzt = 0; i < 40 && gesetzt < 3; i++)
            {
                var p = Kreis(see, 3.5f * Zufall(), Zufall() * 360f);
                if (gel.Hoehe(p.x, p.z) > Wasser - 0.4f) continue;
                var s = Setze("Pflanzen", "Seerosen", p, Zufall() * 360f, 1f, true, Wasser + 0.01f);
                if (s != null) foreach (var mr in s.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials; bool ge = false;
                    for (int q = 0; q < mats.Length; q++) if (mats[q] != null && mats[q].name.StartsWith("Wasser")) { mats[q] = Unsichtbar(); ge = true; }
                    if (ge) mr.sharedMaterials = mats;
                }
                if (s != null) gesetzt++;
            }
            foreach (var (name, p, yaw) in new[] { ("Fisch_01", see + new Vector3(0.8f, 0, -0.6f), 70f), ("Fisch_02", see + new Vector3(-1.2f, 0, 1.0f), 200f) })
                Setze("Wasser", name, p, yaw, 1f, false, Wasser - 0.03f);
            {
                var richtung = new Vector3(0.5f, 0, -0.85f);   // Strand auf der Lagerseite
                var u = Ufer(see, richtung);
                if (u != null) Setze("Lager", "Einbaum", u.Value + richtung * 0.2f, Mathf.Atan2(richtung.x, richtung.z) * Mathf.Rad2Deg + 90f);
            }

            // ---------------------------------------------------------------- Fluss: Schilf an beiden Ufern
            for (int i = 0, gesetzt = 0; i < 80 && gesetzt < 16; i++)
            {
                FlussPunkt(0.08f + Zufall() * 0.84f, out var q, out var tangente);
                var quer = new Vector3(-tangente.z, 0, tangente.x) * (Zufall() < 0.5f ? 1f : -1f);
                var u = Ufer(q, quer, 6f);
                if (u != null && Setze("Pflanzen", "Schilf", u.Value, Zufall() * 360f, 0.8f + 0.3f * Zufall(), true, u.Value.y) != null) gesetzt++;
            }

            // ---------------------------------------------------------------- Wald am Nord- und Ostrand, Mammutbäume auf dem Nordosthügel
            Setze("Baeume", "Mammutbaum", new Vector3(15f, 0, 15f) * S, Zufall() * 360f, 1f, true);
            Setze("Baeume", "Mammutbaum", new Vector3(18f, 0, 10f) * S, Zufall() * 360f, 1f, true);
            Streue("Baeume", "Nadelbaum", Anz(40), Flaeche(-24f, 13f, 48f, 12f), 0.36f);
            Streue("Baeume", "Laubbaum", Anz(26), Flaeche(-24f, 13f, 48f, 12f), 0.36f);
            Streue("Baeume", "Nadelbaum", Anz(22), Flaeche(13f, -24f, 12f, 37f), 0.36f);
            Streue("Baeume", "Laubbaum", Anz(16), Flaeche(13f, -24f, 12f, 37f), 0.36f);
            Streue("Baeume", "Laubbaum", Anz(5), Flaeche(-24f, -24f, 48f, 48f), 0.7f);   // einzelne Bäume in der Wiese
            Streue("Baeume", "Nadelbaum", Anz(3), Flaeche(-24f, -24f, 48f, 48f), 0.7f);
            Streue("Totholz", "Totbaum", Anz(2), Flaeche(-22f, 11f, 44f, 4f), 0.5f);
            Streue("Totholz", "Totholz", Anz(5), Flaeche(-24f, 10f, 48f, 14f), 0.4f);
            Streue("Totholz", "Baumstumpf", Anz(6), Flaeche(-24f, 10f, 48f, 14f), 0.45f);
            Streue("Pflanzen", "Farn", Anz(10), Flaeche(-24f, 11f, 48f, 13f), 0.3f);
            Streue("Pflanzen", "Pilze", Anz(8), Flaeche(-24f, 11f, 48f, 13f), 0.3f);
            Streue("Totholz", "Baumstumpf", Anz(2), Flaeche(-24f, -24f, 48f, 48f), 0.45f);

            if (S > 1f)
            {   // große Welt: Südwald und Westwald, Farn dazwischen
                Streue("Baeume", "Laubbaum", 40, new Rect(-22f, -48f, 44f, 12f), 0.36f);
                Streue("Baeume", "Nadelbaum", 30, new Rect(-22f, -48f, 44f, 12f), 0.36f);
                Streue("Baeume", "Nadelbaum", 36, new Rect(-48f, -16f, 12f, 40f), 0.36f);
                Streue("Baeume", "Laubbaum", 20, new Rect(-48f, -16f, 12f, 40f), 0.36f);
                Streue("Pflanzen", "Farn", 24, new Rect(-48f, -48f, 96f, 96f), 0.3f);
            }

            // ---------------------------------------------------------------- Beerenfelder (drei Flecken um das Lager, alle diesseits des Flusses)
            var felder = new[] { new Vector3(7.5f, 0, -6f), new Vector3(-8f, 0, -4.5f), new Vector3(4f, 0, 4.5f) };
            var straeucher = new List<Transform>[felder.Length];
            var pilze = new List<Transform>(); var felsen = new List<Transform>();
            for (int f = 0; f < felder.Length; f++)
            {
                straeucher[f] = new List<Transform>();
                int gesetzt = 0, tries = 0;
                while (gesetzt < 5 && tries++ < 200)
                {
                    var s = Setze("Pflanzen", "Beerenstrauch", Kreis(felder[f], 2.2f * Mathf.Sqrt(Zufall()), Zufall() * 360f), Zufall() * 360f, 0.9f + 0.25f * Zufall(), true);
                    if (s != null) { var v = s.AddComponent<Vorkommen>(); v.Max = 6 + (int)(Zufall() * 5f); v.Vorrat = v.Max; }   // 6–10 Beeren je Strauch
                    if (s != null) { straeucher[f].Add(s.transform); gesetzt++; }
                }
                for (int i = 0; i < 2; i++) Setze("Pflanzen", "Busch", Kreis(felder[f], 2.4f + 0.8f * Zufall(), Zufall() * 360f), Zufall() * 360f, 1f, true);
                for (int i = 0; i < 3; i++) Setze("Pflanzen", "Kraut", Kreis(felder[f], 1.5f + 1.5f * Zufall(), Zufall() * 360f), Zufall() * 360f, 1f, true);
                for (int i = 0; i < 2; i++) { var pz = Setze("Pflanzen", "Pilze", Kreis(felder[f], 1f + 2f * Zufall(), Zufall() * 360f), Zufall() * 360f, 1f, true); if (pz != null) pilze.Add(pz.transform); }
            }

            // ---------------------------------------------------------------- Felsen auf dem Südwesthügel, Steinkreis auf dem Südhügel
            Setze("Steine", "Felsplateau", new Vector3(-13f, 0, -12f), 25f, 1f, true);
            foreach (var fp in new[] { (new Vector3(-16f, 0, -8.5f) * S, 80f), (new Vector3(-14f, 0, -17f) * S, 200f), (new Vector3(14f, 0, -14.5f) * S, 300f) })
            { var fe = Setze("Steine", "Fels", fp.Item1, fp.Item2, 1f, true); if (fe != null) felsen.Add(fe.transform); }
            Setze("Steine", "Feuerstein_01", new Vector3(-11.5f, 0, -13.8f) * S, 0f, 1f, true);
            Setze("Heilig", "Steinkreis", new Vector3(6f, 0, -16f) * S, 0f, 1f, true);
            Setze("Heilig", "Opferstein", new Vector3(9.5f, 0, -13f) * S, 30f, 1f, true);
            Setze("Heilig", "Monolith", new Vector3(-18f, 0, 3f) * S, 0f, 1f, true);
            Streue("Steine", "Stein", Anz(12), Flaeche(-24f, -24f, 48f, 48f), 0.4f);
            Streue("Steine", "Kiesel", Anz(16), Flaeche(-24f, -24f, 48f, 48f), 0.3f);

            // ---------------------------------------------------------------- Gras und Kraut überall (zuletzt: füllt die Lücken)
            Streue("Pflanzen", "Gras", Anz(480), Flaeche(-24f, -24f, 48f, 48f), 0.16f);
            Streue("Pflanzen", "Trockengras", Anz(70), Flaeche(-24f, -24f, 48f, 48f), 0.16f);
            Streue("Pflanzen", "Kraut", Anz(30), Flaeche(-24f, -24f, 48f, 48f), 0.3f);

            // ---------------------------------------------------------------- Strand: Treibholz, Kiesel, Steine
            {
                int holz = 0, steine = 0, sollHolz = Mathf.RoundToInt(9 * S), sollSteine = Mathf.RoundToInt(16 * S);
                for (int k = 0; k < 600 * S && (holz < sollHolz || steine < sollSteine); k++)
                {
                    float a = Zufall() * Mathf.PI * 2f, r = (17f + 11f * Zufall()) * S;
                    var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                    float h = gel.Hoehe(p.x, p.z);
                    if (h < Meer + 0.12f || h > Meer + 0.55f || !Innen(p.x, p.z, 0.8f)) continue;
                    if (FlussAbstand(p.x, p.z) < 2.5f) continue;
                    if (holz < sollHolz && Zufall() < 0.4f) { Setze("Totholz", Zufall() < 0.5f ? "Totholz_01" : "Totholz_02", p, Zufall() * 360f, 0.8f + 0.3f * Zufall()); holz++; }
                    else if (steine < sollSteine) { Setze("Steine", Zufall() < 0.6f ? "Kiesel" : "Stein", p, Zufall() * 360f, 0.7f + 0.5f * Zufall()); steine++; }
                }
            }

            // ---------------------------------------------------------------- Tiere
            Herde("Rentier", 5, new Vector3(-4f, 0, -10f) * S, 3.2f, 0.6f, new[] { "Stehen", "Fressen", "Fressen" });
            Herde("Wildpferd", 3, new Vector3(-2f, 0, -19f) * S, 3f, 0.8f, new[] { "Stehen", "Fressen", "Fressen" });
            Herde("Hirsch", 2, new Vector3(9.5f, 0, 12f) * S, 2.5f, 0.6f, new[] { "Stehen", "Fressen" });
            Herde("Wildschwein", 2, new Vector3(-18f, 0, 7f) * S, 2f, 0.5f, new[] { "Stehen", "Fressen", "Fressen" });
            Herde("Mammut", 1, new Vector3(-9f, 0, -17f) * S, 3f, 0.35f, new[] { "Stehen", "Fressen" });
            Herde("Mammut_Kalb", 1, new Vector3(-9f, 0, -17f) * S, 3f, 0.4f, new[] { "Stehen", "Fressen" });
            Herde("Wolf", 2, new Vector3(-18f, 0, -6f) * S, 2.5f, 0.7f, new[] { "Stehen", "Liegen", "Stehen" });
            Herde("Hoehlenbaer", 1, new Vector3(-20f, 0, -15f), 3f, 0.45f, new[] { "Stehen", "Liegen", "Fressen" }, 4f, 10f);   // Einzelgänger hinter dem Felsplateau (−13, −12), feste Lage
            Herde("Hase", 2, felder[0], 2.8f, 0.9f, new[] { "Stehen", "Fressen" }, 1f, 4f);
            Herde("Hase", 2, felder[1], 2.8f, 0.9f, new[] { "Stehen", "Fressen" }, 1f, 4f);
            Herde("Gans", 3, new Vector3(-8f, 0, 5.5f) * S, 2f, 0.35f, new[] { "Stehen" });
            Herde("Hund", 1, new Vector3(1.5f, 0, -2.2f), 2.5f, 0.7f, new[] { "Stehen", "Liegen" });
            foreach (var st in UnityEngine.Object.FindObjectsByType<Streuner>(FindObjectsSortMode.None)) if (st.name.StartsWith("Hund") && st.GetComponent<Hund>() == null) { var h = st.gameObject.AddComponent<Hund>(); h.Lager = feuer; }   // Jagdbegleiter und Lagerwächter
            if (S > 1f)
            {   // große Welt: weitere Herden und ein zweites Wolfsrudel in den Außenbezirken
                Herde("Rentier", 6, new Vector3(24f, 0, -30f), 4f, 0.6f, new[] { "Stehen", "Fressen", "Fressen" });
                Herde("Hirsch", 3, new Vector3(-30f, 0, -22f), 3f, 0.6f, new[] { "Stehen", "Fressen" });
                Herde("Wildpferd", 4, new Vector3(34f, 0, 10f), 3.5f, 0.8f, new[] { "Stehen", "Fressen", "Fressen" });
                Herde("Wildschwein", 3, new Vector3(-36f, 0, 24f), 2.5f, 0.5f, new[] { "Stehen", "Fressen", "Fressen" });
                Herde("Mammut", 2, new Vector3(-26f, 0, -30f), 4f, 0.35f, new[] { "Stehen", "Fressen" });
                Herde("Mammut_Kalb", 1, new Vector3(-26f, 0, -30f), 4f, 0.4f, new[] { "Stehen", "Fressen" });
                Herde("Wolf", 3, new Vector3(30f, 0, 32f), 3f, 0.7f, new[] { "Stehen", "Liegen", "Stehen" });
                Herde("Hoehlenloewe", 2, new Vector3(-40f, 0, -8f), 4f, 0.6f, new[] { "Liegen", "Stehen", "Liegen" }, 4f, 12f);   // Paar im Westen
                Herde("Saebelzahnkatze", 1, new Vector3(38f, 0, -20f), 3f, 0.55f, new[] { "Liegen", "Stehen" }, 5f, 14f);      // lauert im Osten
                Herde("Hase", 3, new Vector3(16f, 0, -14f), 3f, 0.9f, new[] { "Stehen", "Fressen" }, 1f, 4f);
                Herde("Gans", 4, new Vector3(-22f, 0, 36f), 2.5f, 0.35f, new[] { "Stehen" });
            }
            // ---------------------------------------------------------------- Wassertiere: Enten, Fische, Biber, Otter
            for (int i = 0; i < 5; i++)
            {
                var ente = Figur("Tiere", "Ente", Kreis(see, 1.2f + Zufall(), i * 72f + 30f), Zufall() * 360f, tiere, Wasser);
                if (ente == null) continue;
                var s = ente.AddComponent<Streuner>();
                s.Mitte = new Vector3(see.x, Wasser, see.z); s.Radius = 3.5f; s.Tempo = 0.25f; s.Ruhe = new[] { "Stehen" }; s.Gehen = "Laufen";
                s.RuheMin = 2f; s.RuheMax = 5f; s.Drehen = 90f; s.Seed = ++seedZaehler; s.Lebensraum = Streuner.Raum.Wasser; s.Tiefe = 0.12f; s.Koerper = 0.15f;
            }
            {
                FlussPunkt(0.55f, out var fp, out _);
                for (int i = 0; i < 2; i++)
                {
                    var ente = Figur("Tiere", "Ente", fp + new Vector3(i * 0.8f - 0.4f, 0, 0), Zufall() * 360f, tiere, Wasser);
                    if (ente == null) continue;
                    var s = ente.AddComponent<Streuner>();
                    s.Mitte = new Vector3(fp.x, Wasser, fp.z); s.Radius = 2.2f; s.Tempo = 0.25f; s.Ruhe = new[] { "Stehen" }; s.Gehen = "Laufen";
                    s.RuheMin = 2f; s.RuheMax = 5f; s.Drehen = 90f; s.Seed = ++seedZaehler; s.Lebensraum = Streuner.Raum.Wasser; s.Tiefe = 0.12f; s.Koerper = 0.15f;
                }
            }
            // Fische: Schwärme im See und im Fluss, knapp unter der Oberfläche (Wasser ist halbdurchsichtig)
            Action<Vector3, float, int> Fische = (mitte, radius, anzahl) =>
            {
                for (int i = 0; i < anzahl; i++)
                {
                    var fisch = Figur("Wasser", "Fisch_0" + (1 + i % 3), Kreis(mitte, radius * 0.5f * Zufall(), Zufall() * 360f), Zufall() * 360f, tiere, Wasser - 0.12f);
                    if (fisch == null) return;
                    var s = fisch.AddComponent<Streuner>();
                    s.Mitte = new Vector3(mitte.x, Wasser, mitte.z); s.Radius = radius; s.Tempo = 0.35f + 0.3f * Zufall(); s.Ruhe = new string[0]; s.Gehen = "Schwimmen";
                    s.RuheMin = 0.2f; s.RuheMax = 1.2f; s.Drehen = 160f; s.Seed = ++seedZaehler;
                    s.Lebensraum = Streuner.Raum.Wasser; s.Tauchen = -0.12f; s.Tiefe = 0.3f; s.Koerper = 0.08f;
                }
            };
            Fische(see, 3.8f * SeeGroesse, Mathf.RoundToInt(7 * SeeGroesse));
            { FlussPunkt(0.3f, out var fp, out _); Fische(fp, 2.5f, 3); }
            { FlussPunkt(0.75f, out var fp, out _); Fische(fp, 2.5f, 3); }
            // Biber am Seeufer, Otter an der Flussmündung: an Land und im Wasser
            int amphibZaehler = 0;
            Action<string, Vector3, float, float> Amphib = (name, mitte, radius, tempo) =>
            {
                var fig = Figur("Tiere", Variante(name, amphibZaehler++), mitte, Zufall() * 360f, tiere);
                if (fig == null) return;
                var s = fig.AddComponent<Streuner>();
                s.Mitte = mitte; s.Radius = radius; s.Tempo = tempo; s.Ruhe = new[] { "Stehen", "Fressen" }; s.Gehen = "Laufen";
                s.RuheMin = 1.5f; s.RuheMax = 4f; s.Seed = ++seedZaehler; s.Lebensraum = Streuner.Raum.Beides; s.Koerper = 0.2f;
            };
            Amphib("Biber", Ufer(see, new Vector3(0.3f, 0, -1f)) ?? see + new Vector3(1.5f, 0, -5.5f), 3f, 0.4f);
            Amphib("Biber", Ufer(see, new Vector3(-1f, 0, 0.4f)) ?? see + new Vector3(-5.5f, 0, 2f), 3f, 0.4f);
            { FlussPunkt(0.08f, out var fp, out _); Amphib("Otter", fp + new Vector3(0, 0, 1.2f), 3f, 0.55f); Amphib("Otter", fp + new Vector3(0.8f, 0, -1.3f), 3f, 0.55f); }
            {
                var adler = Figur("Tiere", "Steinadler", new Vector3(6f, 0, -4f), 0f, tiere, 8f);
                if (adler != null)
                {
                    var s = adler.AddComponent<Streuner>();
                    s.Mitte = new Vector3(0, 0, 0); s.Radius = 15f; s.Hoehe = 8f; s.Tempo = 2.4f; s.Ruhe = new[] { "Fliegen" }; s.Gehen = "Fliegen";
                    s.Drehen = 45f; s.Seed = ++seedZaehler;
                }
            }

            // ---------------------------------------------------------------- Menschen: Rollen der Wirtschaft und Lagerleben
            var ablage = new Vector3(1.3f, 0, 1.0f);
            var holzplatz = Kreis(feuer, 4.2f, 150f);                         // Holzstapel
            int schlafplaetze = 0;
            Func<Vector3> Nachtplatz = () => Kreis(feuer, 1.7f, 35f + (schlafplaetze++) * 33f);
            var marken = new GameObject("Zielmarken").transform; marken.SetParent(welt);
            Func<string, Vector3, Transform> Marke = (n, p) => { var g = new GameObject(n); g.transform.SetParent(marken); g.transform.position = Gelaende.AufBoden(p); return g.transform; };
            // Wasserstellen: Flussufer auf der Lagerseite
            var wasserZiele = new List<Transform>();
            foreach (var t in new[] { 0.3f, 0.42f, 0.55f })
            {
                FlussPunkt(t, out var q, out var tangente);
                var n = Vector3.Cross(Vector3.up, tangente).normalized; if (Vector3.Dot(n, -q) < 0f) n = -n;
                var u = Ufer(q, n); if (u != null) wasserZiele.Add(Marke("Wasserstelle", u.Value - n * 0.35f));
            }
            // Fischplätze: Seeufer, dem Lager zugewandt
            var fischZiele = new List<Transform>();
            foreach (var a in new[] { -40f, -15f, 10f })
            {
                var r = Quaternion.Euler(0, a, 0) * (-see).normalized;
                var u = Ufer(see, r); if (u != null) fischZiele.Add(Marke("Fischplatz", u.Value - r * 0.4f));
            }
            // Jagdplätze bei den Herden diesseits des Flusses, Holz am Ostwaldrand, Nüsse unter den Laubbäumen der Wiese
            var jagdZiele = new[] { Marke("Jagdplatz", new Vector3(-4f, 0, -10f) * S), Marke("Jagdplatz", new Vector3(-2f, 0, -19f) * S), Marke("Jagdplatz", new Vector3(-18f, 0, 7f) * S) };
            var holzZiele = baeumeListe.Where(x => Vector3.Distance(x.position, holzplatz) > 5f).OrderBy(x => Vector3.Distance(x.position, holzplatz)).Take(8).ToArray();
            var nussZiele = baeumeListe.Where(x => x.name.StartsWith("Laubbaum")).OrderBy(x => x.position.sqrMagnitude).Take(5).ToArray();

            Sammler Holt(string name, float winkel, float tempo, Transform[] ziele, Vector3 lager, string arbeiten, float dauer, params (string, int, float)[] ertrag)
            {
                var fig = Figur("Menschen", name, Kreis(feuer, 1.9f, winkel), winkel, menschen);
                if (fig == null) return null;
                var sm = fig.AddComponent<Sammler>();
                sm.Ziele = ziele; sm.Lager = lager; sm.Nachtplatz = Nachtplatz(); sm.Tempo = tempo; sm.Arbeiten = arbeiten;
                sm.SammelDauer = dauer * (0.85f + 0.3f * Zufall()); sm.Pause = 1f + Zufall(); sm.Seed = ++seedZaehler;
                sm.Ertraege = ertrag.Select(e => new Sammler.Ertrag { Schluessel = e.Item1, Menge = e.Item2, Chance = e.Item3 }).ToArray();
                return sm;
            }
            Sammler sk;
            if ((sk = Holt("Frau_01", 20f, 0.5f, straeucher[0].ToArray(), ablage, "Sammeln", 4f, ("Beeren", 2, 1f))) != null) sk.Getragen = Steckteil(sk.gameObject, "Korb", "LeftHand");
            if ((sk = Holt("Frau_01", 80f, 0.5f, straeucher[1].ToArray(), ablage, "Sammeln", 4f, ("Beeren", 2, 1f))) != null) sk.Getragen = Steckteil(sk.gameObject, "Korb", "LeftHand");
            if ((sk = Holt("Alt_W", 140f, 0.4f, pilze.ToArray(), ablage, "Sammeln", 5f, ("Pilze", 1, 1f))) != null) sk.Getragen = Steckteil(sk.gameObject, "Korb", "LeftHand");
            Holt("Kind_M", 200f, 0.42f, nussZiele, ablage, "Sammeln", 4f, ("Nuesse", 2, 1f));
            Holt("Teen_W", 260f, 0.48f, felsen.ToArray(), ablage, "Sammeln", 6f, ("Feuerstein", 1, 0.7f), ("Ocker", 1, 0.2f));
            if ((sk = Holt("Frau_02", 320f, 0.5f, wasserZiele.ToArray(), ablage, "Knien", 3f, ("Wasser", 4, 1f))) != null) sk.Abstand = 0.7f;
            if ((sk = Holt("Mann_01", 50f, 0.55f, holzZiele, holzplatz, "Sammeln", 5f, ("Holz", 3, 1f))) != null) { sk.Braucht = "Faustkeile"; sk.Verschleiss = 0.1f; }
            if ((sk = Holt("Teen_M", 110f, 0.5f, fischZiele.ToArray(), ablage, "Stehen", 9f, ("Fisch", 1, 0.8f))) != null) { sk.Abstand = 0.6f; sk.Getragen = Steckteil(sk.gameObject, "Harpune", "RightHand"); }
            if ((sk = Holt("Mann_02", 170f, 0.6f, jagdZiele, ablage, "Jagen", 7f, ("Fleisch", 2, 1f), ("Fell", 1, 0.5f), ("Knochen", 1, 0.6f))) != null)
            { sk.Braucht = "Speere"; sk.Verschleiss = 0.25f; sk.Getragen = Steckteil(sk.gameObject, "Speer", "RightHand"); }
            var stamm = SpielstatusBauer.Baue(root.transform, models, menschen, zelte: 3, koerbe: 3);
            stamm.Name = "der " + Namen.Stammesname("de", 3);   // "Stamm der Mammuts"
            {   // Minikarte unten rechts: Kamera unter den Wolken (19 m), aber über dem höchsten Punkt des Geländes
                float maxY = 0f; foreach (var v in gel.GetComponent<MeshFilter>().sharedMesh.vertices) maxY = Mathf.Max(maxY, v.y);
                var spielKam = Camera.main != null ? Camera.main.GetComponent<Spielkamera>() : null;
                var mk = MinikarteBauer.Baue(GameObject.Find("Spielstatus").transform, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),
                    34f * S, Mathf.Clamp(maxY + 2f, 10f, 18.5f), spielKam, Vector3.zero);
                // Nebel des Krieges: Sichtfeld aller Mitglieder, Schleier über dem Gelände, Objekte im Unbekannten aus
                var sf = root.AddComponent<Sichtfeld>();
                sf.Radius = 34f * S; sf.Sichtweite = 12f * Mathf.Sqrt(S); sf.Lagerradius = 20f * Mathf.Sqrt(S); sf.Lager = Vector3.zero;
                stamm.Tagesradius = 22f * Mathf.Sqrt(S); stamm.Nachtradius = sf.Sichtweite;   // Selbstständige bleiben tags 22 m · √S, abends die Sichtweite vom Zentrum
                stamm.Lagerplaetze.Clear();
                foreach (Transform o in welt) if (o.name.StartsWith("Lagerfeuer") || o.name == "Feuer" || o.name.StartsWith("Zelt")) stamm.Lagerplaetze.Add(o);
                sf.Tiere = tiere;
                NebelSchleierBauer.Einrichten();   // Vollbild-Pass am PC-Renderer
                var hud = GameObject.Find("Spielstatus").transform;
                var gesperrt = new System.Collections.Generic.List<RectTransform>();
                foreach (var n in new[] { "Leiste", "Einstellungen", "Einstellungsfenster", "Stammesbanner", "Minikarte" }) { var g = hud.Find(n); if (g != null) gesperrt.Add(g as RectTransform); }
                StrategieBauer.Baue(hud, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), gesperrt);   // Stammesstrategien rechts zwischen Kopfleiste und Minikarte (sperrt Auswahlklicks)
                Meldungen.Baue(hud, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 112f);             // Ereigniszeilen über der Statusleiste, steigen auf und verblassen
                root.AddComponent<Strategie>();
                root.AddComponent<Lagerumzug>();   // Lager abbauen, wandern, aufbauen (Taste U)
                var auswahl = AuswahlBauer.Baue(hud, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), gesperrt.ToArray());
                auswahl.Gesperrt = gesperrt.Concat(new[] { auswahl.Fenster }).ToArray(); auswahl.Welt = welt;
                var befehle = auswahl.gameObject.AddComponent<Befehle>();
                befehle.Auswahl = auswahl; befehle.Welt = welt; befehle.Zielmarken = marken; befehle.Lager = feuer; befehle.Meeresspiegel = Meer + 0.1f;
                var stumpf = Modell("Totholz", "Baumstumpf"); if (stumpf != null) befehle.Stumpf = (GameObject[])stumpf.Variants.Clone();   // für gefällte Bäume
            }
            var wirtschaft = root.AddComponent<Wirtschaft>(); wirtschaft.Stamm = stamm; wirtschaft.Lagerfeuer = lagerfeuer; wirtschaft.Fackeln = fackelFeuer.ToArray();
            Steht("Kleinkind_W", new Vector3(1.5f, 0, -0.7f), feuer, "Stehen");
            Streift("Kind_W", new Vector3(-2.6f, 0, -1.6f), 2.2f, 0.45f, new[] { "Stehen", "Springen" }, 1f, 3f);
            // Kinder sind nie allein: bis 7 Jahre begleiten sie tagsüber ihre Mutter (nächste Frau, bevorzugt gleiches Zelt);
            // alle Kinder gehen von Sonnenuntergang bis Sonnenaufgang ins Zelt
            foreach (var p in UnityEngine.Object.FindObjectsByType<Person>(FindObjectsSortMode.None))
                if (p.Alter < 12 && p.GetComponent<Begleiter>() == null) { var bg = p.gameObject.AddComponent<Begleiter>(); bg.Folgt = p.Alter <= 7; bg.Tempo = p.Alter <= 4 ? 0.4f : 0.5f; }
            var zelte = new List<Transform>(); foreach (Transform o in welt) if (o.name.StartsWith("Zelt")) zelte.Add(o);
            foreach (var z in zelte) if (z.GetComponent<Zeltschild>() == null) z.gameObject.AddComponent<Zeltschild>();   // Namen derer, die drin liegen
            int zeltIndex = 0;
            foreach (var sm in UnityEngine.Object.FindObjectsByType<Sammler>(FindObjectsSortMode.None)) { Ausruesten(sm); sm.Welt = welt; sm.Zielmarken = marken; }   // Korb, Harpune, Speer; eigene Zielsuche
            // Zelte zuteilen (bis 4 je Zelt): Kinder zuerst, dann Frauen, dann Männer; Handwerker bleiben am Feuer
            foreach (var p in UnityEngine.Object.FindObjectsByType<Person>(FindObjectsSortMode.None).Where(x => x.GetComponent<Handwerker>() == null)
                         .OrderBy(x => x.Alter < 12 ? 0 : !x.Maennlich ? 1 : 2).ThenBy(x => x.name))
            {
                if (zelte.Count == 0 || zeltIndex >= zelte.Count * 4) break;
                var zelt = zelte[zeltIndex % zelte.Count]; zeltIndex++;
                var sm = p.GetComponent<Sammler>(); if (sm != null) sm.Zelt = zelt;
                var bg = p.GetComponent<Begleiter>(); if (bg != null) bg.Zelt = zelt;
            }
            // Handwerker am Feuer
            {
                var hp = new Vector3(-1.3f, 0, 0.9f); var d = feuer - hp;
                var fig = Figur("Menschen", "Alt_M", hp, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, menschen);
                if (fig != null) { var h = fig.AddComponent<Handwerker>(); h.Seed = ++seedZaehler; fig.GetComponent<ClipSpieler>().Start = "Knien"; }
            }
            // Statusleiste oben und Wirtschaft (Essen, Trinken, Feuerholz)

            // ---------------------------------------------------------------- Kamera
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = HimmelHorizont;
            cam.transform.position = new Vector3(-9f, 7.5f, -12f);
            cam.transform.LookAt(new Vector3(0.5f, 0.3f, 1.5f));
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f;

            // ---------------------------------------------------------------- Tag und Jahr
            var tag = root.AddComponent<Tagesverlauf>();
            tag.Licht = sun; tag.SonneScheibe = sonneScheibe; tag.MondScheibe = mondScheibe; tag.Himmel = himmel; tag.Sterne = sterne; tag.Kamera = cam;
            tag.Baender = HimmelRinge; tag.Zenit = HimmelZenit; tag.Horizont = HimmelHorizont; tag.Zeit = 0.4f; tag.TagDauer = 480f;
            tag.MondSchatten = mondSchatten; tag.MondSchattenRenderer = mondSchatten.GetComponent<MeshRenderer>(); tag.MondRadius = 7f; tag.Mondphase = 0.3f;
            tag.Anwenden();
            jahr.Setze(1);
            var wetter = root.AddComponent<Wetter>();
            wetter.Tag = tag; wetter.Jahr = jahr; wetter.Kamera = cam.transform; wetter.Baeume = baeumeListe; wetter.Pflanzen = pflanzenListe; wetter.Seed = 3;
            GeraeuscheBauer.Baue(root, wetter);   // Umgebung je Jahreszeit und Tageszeit, Wetter, Donner, Auswahllaute
            if (S > 1f)
            {   // große Welt: Spielkamera von oben seitlich (WASD schieben, Q/E drehen, Mausrad Abstand)
                var spiel = cam.gameObject.AddComponent<Spielkamera>();
                spiel.Ziel = new Vector3(0f, 0f, 0f); spiel.Mitte = Vector3.zero; spiel.Grenze = 40f * S; spiel.Abstand = 28f; spiel.Drehung = 0f; spiel.Zoomstufe = Zoomkette.Stufe.Lager;
                float hoechsterBaum = 0f;   // Kamera kommt der Erde höchstens bis zum höchsten Baum + 20 % nahe
                foreach (var b in baeumeListe) { if (b == null) continue; foreach (var r in b.GetComponentsInChildren<Renderer>()) hoechsterBaum = Mathf.Max(hoechsterBaum, r.bounds.max.y - b.position.y); }
                spiel.MinHoehe = hoechsterBaum * 1.2f; spiel.MinAbstand = Mathf.Max(spiel.MinAbstand, spiel.MinHoehe);
                Debug.Log($"[Landschaft] Spielkamera: höchster Baum {hoechsterBaum:F1} m, Mindesthöhe {spiel.MinHoehe:F1} m.");
            }
            else { var flug = cam.gameObject.AddComponent<Flugkamera>(); flug.Tempo = 6f; }
            // Regenbogen bei Sonne und Regen (Bogen 42° um den Sonnengegenpunkt)
            var regenbogen = new GameObject("Regenbogen").AddComponent<Regenbogen>(); regenbogen.transform.SetParent(root.transform);
            regenbogen.Kamera = cam; regenbogen.Vorlage = MatRegenbogen();
            // Nachbearbeitung: Tiefenschärfe mit Autofokus, Bloom, Vignette, ACES
            var volume = root.AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = Volumenprofil();   // sharedProfile: wird mit der Szene gespeichert (profile wäre nur eine Laufzeitkopie)
            var urp = cam.gameObject.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true; urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.gameObject.AddComponent<Schaerfe>().Volume = volume;

            EditorSceneManager.SaveScene(scene, ScenePath);
            ZoomketteEditor.InBuildListe();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Landschaft] Sammel-Testszene erzeugt (Größe {S}×): {ScenePath} ({welt.childCount} Weltobjekte, {tiere.childCount} Tiere, {menschen.childCount} Menschen). Play drücken.");
            Selection.activeGameObject = root;
        }

        // ================================================================== Geländeform
        static float Glatt(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - a) / (b - a)));

        /// <summary>Inselradius je Richtung (organischer Rand, 23–27).</summary>
        static float Rand(float winkel)
        {
            float grob = Mathf.PerlinNoise(5.5f + Mathf.Cos(winkel) * 1.3f, 9.5f + Mathf.Sin(winkel) * 1.3f);          // große Buchten
            float fein = Mathf.PerlinNoise(2.5f + Mathf.Cos(winkel) * 3.1f, 7.5f + Mathf.Sin(winkel) * 3.1f);          // Landzungen
            return (21f + 7f * grob + 3f * fein) * S;                                                                   // 21 … 31
        }

        static bool Innen(float x, float z, float abstand = 1f) => Mathf.Sqrt(x * x + z * z) < Rand(Mathf.Atan2(z, x)) - abstand;
        /// <summary>Abstand nach innen vom Inselrand (0 am Rand, negativ draußen).</summary>
        static float RandAbstand(float x, float z) => Rand(Mathf.Atan2(z, x)) - Mathf.Sqrt(x * x + z * z);
        /// <summary>Wasserspiegel von See und Fluss: zum Meer hin senkt sich der Fluss auf Meereshöhe.</summary>
        static float Wasserspiegel(float x, float z) => Mathf.Lerp(Meer + 0.02f, Wasser, Glatt(3f, 12f, RandAbstand(x, z)));

        static float Huegel(float x, float z, float cx, float cz, float r, float h)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz)) / r;
            if (d >= 1f) return 0f;
            float q = 1f - d * d;
            return h * q * q;
        }

        static float FlussAbstand(float x, float z)
        {
            var p = new Vector2(x, z); float best = float.MaxValue;
            for (int i = 0; i + 1 < fluss.Length; i++)
            {
                Vector2 a = fluss[i], b = fluss[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>Punkt und Tangente auf dem Flusslauf bei Anteil t (0 = Quelle am See, 1 = Inselrand).</summary>
        static void FlussPunkt(float t, out Vector3 punkt, out Vector3 tangente)
        {
            float gesamt = 0f; for (int i = 0; i + 1 < fluss.Length; i++) gesamt += Vector2.Distance(fluss[i], fluss[i + 1]);
            float ziel = t * gesamt, lauf = 0f;
            for (int i = 0; i + 1 < fluss.Length; i++)
            {
                float l = Vector2.Distance(fluss[i], fluss[i + 1]);
                if (lauf + l >= ziel || i + 2 == fluss.Length)
                {
                    float s = Mathf.Clamp01((ziel - lauf) / l);
                    var q = Vector2.Lerp(fluss[i], fluss[i + 1], s); var d = (fluss[i + 1] - fluss[i]).normalized;
                    punkt = new Vector3(q.x, 0, q.y); tangente = new Vector3(d.x, 0, d.y);
                    return;
                }
                lauf += l;
            }
            punkt = Vector3.zero; tangente = Vector3.forward;
        }

        /// <summary>Höhe der Insel: Rauschen + Hügel, Seesenke mit welligem Rand, ebenes Lager, Flussrinne.</summary>
        static float Form(float x, float z)
        {
            float n = 0f, amp = 1f, f = 1f / (14f * S);
            for (int o = 0; o < 3; o++) { n += (Mathf.PerlinNoise(100f + x * f + o * 0.37f, 100f + z * f + o * 0.71f) - 0.5f) * amp; amp *= 0.5f; f *= 2.1f; }
            float h = n * 3.0f + 0.25f;
            h = Mathf.Log(1f + Mathf.Exp(3f * h)) / 3f;   // weicher Boden bei 0: Senken nur dort, wo See und Fluss sind
            h += Huegel(x, z, -13f * S, -12f * S, 7f * S, 2.4f) + Huegel(x, z, 16f * S, 14f * S, 10f * S, 2.8f) + Huegel(x, z, 6f * S, -16f * S, 7f * S, 1.3f) + Huegel(x, z, -20f * S, 2f * S, 6f * S, 1.0f);
            if (S > 1f) h += Huegel(x, z, 22f, -36f, 12f, 3.4f) + Huegel(x, z, -32f, 26f, 11f, 2.6f) + Huegel(x, z, 4f, 34f, 9f, 1.8f) + Huegel(x, z, 36f, 8f, 8f, 1.4f);   // große Welt: Außenhügel
            // Feinrelief: Buckel und Mulden, damit der Boden nicht wie eine Platte wirkt
            h += (Mathf.PerlinNoise(200f + x * 0.9f, 200f + z * 0.9f) - 0.5f) * 0.18f + (Mathf.PerlinNoise(400f + x * 2.6f, 400f + z * 2.6f) - 0.5f) * 0.06f;
            // See: Senke, Rauschen am Ufer gedämpft
            float a = Mathf.Atan2(z - seeMitte.y, x - seeMitte.x);
            float seeR = (5.2f + 1.6f * (Mathf.PerlinNoise(7.7f + Mathf.Cos(a) * 1.1f, 3.3f + Mathf.Sin(a) * 1.1f) - 0.5f) * 2f) * SeeGroesse;
            float d = Vector2.Distance(new Vector2(x, z), seeMitte) / seeR;
            h = h * Glatt(0.6f, 1.4f, d) - 1.6f * (1f - Glatt(0.55f, 1.3f, d));
            // Lager eben auf Höhe 0
            h *= Glatt(3f, 9f, Mathf.Sqrt(x * x + z * z));
            // Fluss: Rinne unter den Wasserspiegel
            h = Mathf.Lerp(Wasser - 0.6f, h, Glatt(0.9f, 2.8f, FlussAbstand(x, z)));
            // Inselrand: sanfter Sandstrand, der unter den Meeresspiegel abfällt
            float dr = RandAbstand(x, z);
            h = Mathf.Lerp(Meer - 0.7f, h, Glatt(0f, 9f, dr));
            if (dr < 0f) h += dr * 0.1f;                       // Meeresboden fällt nach außen weiter ab
            return h;
        }

        /// <summary>Gefälle (Betrag des Gradienten) an einer Stelle.</summary>
        static float Steil(float x, float z)
        {
            float dx = gel.Hoehe(x + 0.4f, z) - gel.Hoehe(x - 0.4f, z), dz = gel.Hoehe(x, z + 0.4f) - gel.Hoehe(x, z - 0.4f);
            return Mathf.Sqrt(dx * dx + dz * dz) / 0.8f;
        }

        /// <summary>Von <paramref name="von"/> in <paramref name="richtung"/> bis ans Ufer: der erste Punkt knapp über dem Wasser; null, wenn keins.</summary>
        static Vector3? Ufer(Vector3 von, Vector3 richtung, float bis = 12f)
        {
            richtung.y = 0; richtung.Normalize();
            for (float t = 0f; t < bis; t += 0.2f)
            {
                var p = von + richtung * t; float h = gel.Hoehe(p.x, p.z);
                if (h > Wasser + 0.03f) { if (h < Wasser + 0.35f && Innen(p.x, p.z)) { p.y = h; return p; } return null; }
            }
            return null;
        }

        // ================================================================== Meshes
        static void BaueGelaende()
        {
            var go = new GameObject("Gelaende"); go.transform.SetParent(welt); go.isStatic = true;
            gel = go.AddComponent<Gelaende>();
            gel.N = N; gel.Zelle = Zelle; gel.Ursprung = Ursprung; gel.Wasser = Wasser; gel.Hoehen = new float[N * N];
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) gel.Hoehen[j * N + i] = Form(Ursprung + i * Zelle, Ursprung + j * Zelle);

            var verts = new List<Vector3>(); var sub = new List<int>[6]; for (int k = 0; k < 6; k++) sub[k] = new List<int>();
            var kanten = new Dictionary<long, int>();
            Func<int, int, Vector3> P = (i, j) => new Vector3(Ursprung + i * Zelle, gel.Hoehen[j * N + i], Ursprung + j * Zelle);
            Func<int, int, bool> In = (i, j) => true;                                      // ganzes Gitter, der Meeresboden gehört dazu
            Action<int, int> Kante = (a, b) => { long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; kanten[k] = kanten.TryGetValue(k, out var c) ? c + 1 : 1; };
            Func<Vector3, Vector3, Vector3, int> Stoff = (p0, p1, p2) =>
            {
                if (Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y)) < Wasser + 0.12f) return 2;                 // Sand: nur direkt am Ufer
                if (Mathf.Abs(Vector3.Cross(p1 - p0, p2 - p0).normalized.y) < 0.72f) return 3;         // Fels an Steilhängen
                var c = (p0 + p1 + p2) / 3f;
                float g = Mathf.PerlinNoise(50f + c.x * 0.33f, 50f + c.z * 0.33f) + (Mathf.PerlinNoise(80f + c.x * 1.7f, 80f + c.z * 1.7f) - 0.5f) * 0.25f;
                return g > 0.60f ? 5 : g < 0.44f ? 1 : 0;                                                  // drei Grasfarben
            };
            Action<Vector3, Vector3, Vector3, int, int, int, int> Dreieck = (p0, p1, p2, m, a, b, c) =>
            {
                if (Vector3.Cross(p1 - p0, p2 - p0).y < 0f) { var t = p1; p1 = p2; p2 = t; }
                int k = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2);
                sub[m].Add(k); sub[m].Add(k + 1); sub[m].Add(k + 2);
                Kante(a, b); Kante(b, c); Kante(a, c);
            };
            for (int j = 0; j < N - 1; j++)
                for (int i = 0; i < N - 1; i++)
                {
                    int a = j * N + i, b = a + 1, c = a + N, d = c + 1;
                    bool ia = In(i, j), ib = In(i + 1, j), ic = In(i, j + 1), id = In(i + 1, j + 1);
                    Vector3 pa = P(i, j), pb = P(i + 1, j), pc = P(i, j + 1), pd = P(i + 1, j + 1);
                    if (Gelaende.Diagonale(i, j))
                    {
                        if (ia && ib && id) Dreieck(pa, pb, pd, Stoff(pa, pb, pd), a, b, d);
                        if (ia && id && ic) Dreieck(pa, pd, pc, Stoff(pa, pd, pc), a, d, c);
                    }
                    else
                    {
                        if (ia && ib && ic) Dreieck(pa, pb, pc, Stoff(pa, pb, pc), a, b, c);
                        if (ib && id && ic) Dreieck(pb, pd, pc, Stoff(pb, pd, pc), b, d, c);
                    }
                }
            // Sockel: Randkanten als Erdwand nach unten ziehen (Diorama-Scheibe)
            foreach (var kv in kanten)
            {
                if (kv.Value != 1) continue;
                int a = (int)(kv.Key >> 32), b = (int)(kv.Key & 0xffffffff);
                Vector3 pa = P(a % N, a / N), pb = P(b % N, b / N);
                Vector3 ua = new Vector3(pa.x, Meer - 6f, pa.z), ub = new Vector3(pb.x, Meer - 6f, pb.z);
                var aussen = (pa + pb) * 0.5f; aussen.y = 0f;
                bool drehen = Vector3.Dot(Vector3.Cross(pb - pa, ub - pa), aussen) < 0f;
                int k = verts.Count;
                if (drehen) { verts.Add(pa); verts.Add(ub); verts.Add(pb); verts.Add(pa); verts.Add(ua); verts.Add(ub); }
                else { verts.Add(pa); verts.Add(pb); verts.Add(ub); verts.Add(pa); verts.Add(ub); verts.Add(ua); }
                for (int q = 0; q < 6; q++) sub[4].Add(k + q);
            }
            var mesh = new Mesh { name = "Sammeltest" + Suffix + "_Gelaende", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.subMeshCount = 6;
            for (int k = 0; k < 6; k++) mesh.SetTriangles(sub[k], k);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = Speichere(mesh, "Sammeltest" + Suffix + "_Gelaende");
            gelRenderer = go.AddComponent<MeshRenderer>();
            gelRenderer.sharedMaterials = new[]
            {
                LandschaftSzene.Mat("Gelaende_Gras", new Color(0.47f, 0.60f, 0.30f)),
                LandschaftSzene.Mat("Gelaende_Gras_Dunkel", new Color(0.40f, 0.54f, 0.27f)),
                LandschaftSzene.Mat("Gelaende_Sand", new Color(0.78f, 0.72f, 0.52f)),
                LandschaftSzene.Mat("Gelaende_Fels", new Color(0.55f, 0.53f, 0.49f)),
                LandschaftSzene.Mat("Gelaende_Erde", new Color(0.42f, 0.31f, 0.21f)),
                LandschaftSzene.Mat("Gelaende_Gras_Hell", new Color(0.54f, 0.66f, 0.33f)),
            };
        }

        /// <summary>Wasserfläche: alle Zellen (halbe Rasterweite), die unter den Wasserspiegel reichen (See und Fluss), leicht gewellt.</summary>
        static void BaueWasser()
        {
            const float wz = 0.5f; int M = Mathf.RoundToInt((N - 1) * Zelle / wz) + 1;
            var verts = new List<Vector3>(); var see = new List<int>(); var fluss = new List<int>();
            Func<int, int, float> H = (i, j) => gel.Hoehe(Ursprung + i * wz, Ursprung + j * wz);
            Func<int, int, float> S = (i, j) => Wasserspiegel(Ursprung + i * wz, Ursprung + j * wz);
            Func<int, int, bool> In = (i, j) => RandAbstand(Ursprung + i * wz, Ursprung + j * wz) > 2.5f;   // am Rand übernimmt das Meer
            Func<int, int, Vector3> W = (i, j) =>
            {
                float x = Ursprung + i * wz, z = Ursprung + j * wz;
                return new Vector3(x, S(i, j) + (Mathf.PerlinNoise(300f + x * 1.7f, 300f + z * 1.7f) - 0.5f) * 0.08f, z);
            };
            // See (friert im Winter zu) oder Fluss (bleibt offen)?
            Func<Vector3, bool> IstSee = c => Vector2.Distance(new Vector2(c.x, c.z), seeMitte) < 9.5f * SeeGroesse && !(FlussAbstand(c.x, c.z) < 1.6f && c.x > seeMitte.x + 4.8f * SeeGroesse);
            Action<Vector3, Vector3, Vector3> Dreieck = (p0, p1, p2) =>
            {
                if (Vector3.Cross(p1 - p0, p2 - p0).y < 0f) { var t = p1; p1 = p2; p2 = t; }
                var liste = IstSee((p0 + p1 + p2) / 3f) ? see : fluss;
                int k = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2); liste.Add(k); liste.Add(k + 1); liste.Add(k + 2);
            };
            for (int j = 0; j < M - 1; j++)
                for (int i = 0; i < M - 1; i++)
                {
                    if (!(In(i, j) && In(i + 1, j) && In(i, j + 1) && In(i + 1, j + 1))) continue;
                    float ha = H(i, j) - S(i, j), hb = H(i + 1, j) - S(i + 1, j), hc = H(i, j + 1) - S(i, j + 1), hd = H(i + 1, j + 1) - S(i + 1, j + 1);
                    Vector3 pa = W(i, j), pb = W(i + 1, j), pc = W(i, j + 1), pd = W(i + 1, j + 1);
                    if (((i + j) & 1) == 0)
                    {
                        if (Mathf.Min(ha, Mathf.Min(hb, hd)) < 0f) Dreieck(pa, pb, pd);
                        if (Mathf.Min(ha, Mathf.Min(hd, hc)) < 0f) Dreieck(pa, pd, pc);
                    }
                    else
                    {
                        if (Mathf.Min(ha, Mathf.Min(hb, hc)) < 0f) Dreieck(pa, pb, pc);
                        if (Mathf.Min(hb, Mathf.Min(hd, hc)) < 0f) Dreieck(pb, pd, pc);
                    }
                }
            var mesh = new Mesh { name = "Sammeltest" + Suffix + "_Wasser", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.subMeshCount = 2; mesh.SetTriangles(see, 0); mesh.SetTriangles(fluss, 1); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Wasser"); go.transform.SetParent(welt); go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = Speichere(mesh, "Sammeltest" + Suffix + "_Wasser");
            var mr = go.AddComponent<MeshRenderer>(); wasserRenderer = mr;
            mr.sharedMaterials = new[]
            {
                Durchsichtig(LandschaftSzene.Mat("Gelaende_Wasser", new Color(0.36f, 0.64f, 0.86f)), 0.72f),
                Durchsichtig(LandschaftSzene.Mat("Gelaende_Fluss", new Color(0.36f, 0.62f, 0.84f)), 0.72f),
            };
            mr.shadowCastingMode = ShadowCastingMode.Off;
            BaueMeer();
        }

        /// <summary>Meer rund um die Insel: große facettierte Scheibe auf Meereshöhe, innen ausgespart (sonst schiene sie im See durch).</summary>
        static void BaueMeer()
        {
            float R = 235f * S, zelle = 3f * S; int M = Mathf.CeilToInt(R / zelle);
            var verts = new List<Vector3>(); var tris = new List<int>();
            Func<int, int, Vector3> P = (i, j) =>
            {
                float x = i * zelle, z = j * zelle;
                float jitter = (Mathf.PerlinNoise(500f + x * 0.4f, 500f + z * 0.4f) - 0.5f) * 0.12f;
                return new Vector3(x, Meer + jitter, z);
            };
            Action<Vector3, Vector3, Vector3> Dreieck = (p0, p1, p2) =>
            {
                if (Vector3.Cross(p1 - p0, p2 - p0).y < 0f) { var t = p1; p1 = p2; p2 = t; }
                int k = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2); tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
            };
            for (int j = -M; j < M; j++)
                for (int i = -M; i < M; i++)
                {
                    float cx = (i + 0.5f) * zelle, cz = (j + 0.5f) * zelle;
                    if (cx * cx + cz * cz > R * R) continue;
                    if (RandAbstand(cx, cz) > 4f) continue;                   // Inselinneres aussparen
                    Vector3 pa = P(i, j), pb = P(i + 1, j), pc = P(i, j + 1), pd = P(i + 1, j + 1);
                    if (((i + j) & 1) == 0) { Dreieck(pa, pb, pd); Dreieck(pa, pd, pc); } else { Dreieck(pa, pb, pc); Dreieck(pb, pd, pc); }
                }
            var mesh = new Mesh { name = "Sammeltest" + Suffix + "_Meer", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Meer"); go.transform.SetParent(welt);
            go.AddComponent<MeshFilter>().sharedMesh = Speichere(mesh, "Sammeltest" + Suffix + "_Meer");
            var mr = go.AddComponent<MeshRenderer>(); meerRenderer = mr;
            mr.sharedMaterial = Durchsichtig(LandschaftSzene.Mat("Gelaende_Meer", new Color(0.24f, 0.48f, 0.74f)), 0.92f);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            go.AddComponent<Wellen>();
        }

        static readonly Color HimmelZenit = new Color(0.24f, 0.48f, 0.88f), HimmelHorizont = new Color(0.70f, 0.84f, 0.96f);

        const int HimmelRinge = 9;

        static Material Unsichtbar() => Durchsichtig(LandschaftSzene.Mat("Unsichtbar", new Color(0f, 0f, 0f, 0f)), 0f);

        /// <summary>Stellt ein URP-Lit-Material auf halbdurchsichtig (Wasser: Fische und Grund bleiben sichtbar).</summary>
        static Material Durchsichtig(Material m, float alpha)
        {
            if (!m.HasProperty("_Surface")) return m;
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0); m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var c = m.GetColor("_BaseColor"); c.a = alpha; m.SetColor("_BaseColor", c); m.color = c;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Low-Poly-Himmelskuppel: facettierte Kugel von innen, Farbverlauf in Bändern (Tagesfarben; der Tagesverlauf färbt sie um).</summary>
        static MeshRenderer BaueHimmel(Transform parent)
        {
            float R = 220f * S; const int ringe = HimmelRinge, segmente = 28; const float unten = -12f;
            var verts = new List<Vector3>(); var subs = new List<List<int>>(); var mats = new List<Material>();
            Func<int, int, int> Stoff = (band, schatt) =>
            {
                int idx = band * 2 + schatt;
                while (subs.Count <= idx)
                {
                    int b = subs.Count / 2, s = subs.Count % 2;
                    float t = Mathf.Pow(b / (float)(ringe - 1), 0.8f);
                    var c = Color.Lerp(HimmelHorizont, HimmelZenit, t) * (s == 0 ? 1f : 0.96f); c.a = 1f;
                    mats.Add(MatHimmel($"Himmel_{b}_{s}", c)); subs.Add(new List<int>());
                }
                return idx;
            };
            Action<Vector3, Vector3, Vector3, int> Dreieck = (p0, p1, p2, m) =>
            {
                // Innenseite: Normale zur Mitte
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), p0 + p1 + p2) > 0f) { var t = p1; p1 = p2; p2 = t; }
                int k = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2); subs[m].Add(k); subs[m].Add(k + 1); subs[m].Add(k + 2);
            };
            Func<int, int, Vector3> Pkt = (ring, seg) =>
            {
                float el = Mathf.Lerp(unten, 90f, ring / (float)(ringe - 1)) * Mathf.Deg2Rad, az = seg * 2f * Mathf.PI / segmente;
                return new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az)) * R;
            };
            for (int r = 0; r < ringe - 1; r++)
                for (int s = 0; s < segmente; s++)
                {
                    Vector3 a = Pkt(r, s), b = Pkt(r, s + 1), c = Pkt(r + 1, s), d = Pkt(r + 1, s + 1);
                    if (r == ringe - 2) { Dreieck(a, b, c, Stoff(r, rng.Next(2))); continue; }   // Kappe: c == d == Zenit
                    Dreieck(a, b, d, Stoff(r, rng.Next(2))); Dreieck(a, d, c, Stoff(r, rng.Next(2)));
                }
            var mesh = new Mesh { name = "Sammeltest" + Suffix + "_Himmel", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.subMeshCount = subs.Count;
            for (int k = 0; k < subs.Count; k++) mesh.SetTriangles(subs[k], k);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Himmel"); go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = Speichere(mesh, "Sammeltest" + Suffix + "_Himmel");
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats.ToArray();
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return mr;
        }

        /// <summary>Sonnen- und Mondscheibe (der Tagesverlauf setzt sie an die Kuppel) und Sterne.</summary>
        static void BaueGestirne(Transform himmel, out Transform sonne, out Transform mond, out Transform mondSchatten, out MeshRenderer sterne)
        {
            Func<Transform, string, float, int, Material, GameObject> Scheibe = (eltern, name, radius, ecken, mat) =>
            {
                var verts = new List<Vector3>(); var tris = new List<int>();
                for (int s = 0; s < ecken; s++)
                {
                    float a0 = s * Mathf.PI * 2f / ecken, a1 = (s + 1) * Mathf.PI * 2f / ecken;
                    int k = verts.Count; verts.Add(Vector3.zero);
                    verts.Add(new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * radius); verts.Add(new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius);
                    tris.Add(k); tris.Add(k + 2); tris.Add(k + 1);   // Vorderseite nach −z: zur Mitte, wenn das Objekt nach außen blickt
                }
                var mesh = new Mesh { name = "Sammeltest" + Suffix + "_" + name }; mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject(name); go.transform.SetParent(eltern, false);
                go.AddComponent<MeshFilter>().sharedMesh = Speichere(mesh, "Sammeltest" + Suffix + "_" + name);
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                return go;
            };
            sonne = Scheibe(himmel, "Sonne_Scheibe", 10f, 12, MatHimmel("Himmel_Sonne", new Color(1f, 0.96f, 0.78f))).transform;
            mond = Scheibe(himmel, "Mond_Scheibe", 7f, 10, MatHimmel("Himmel_Mond", new Color(0.86f, 0.89f, 0.96f))).transform;
            // Mondphase: zweite Scheibe in Himmelsfarbe, etwas größer und näher, die der Tagesverlauf seitlich verschiebt
            mondSchatten = Scheibe(mond, "Mond_Schatten", 7.3f, 10, MatHimmel("Himmel_Mondschatten", new Color(0.03f, 0.04f, 0.10f))).transform;
            mondSchatten.localPosition = new Vector3(0f, 0f, -0.6f);
            // Sterne: kleine Dreiecke an der Kuppel, nur nachts sichtbar
            {
                var verts = new List<Vector3>(); var tris = new List<int>();
                for (int i = 0; i < 180; i++)
                {
                    float el = Mathf.Lerp(8f, 88f, Mathf.Sqrt(Zufall())) * Mathf.Deg2Rad, az = Zufall() * Mathf.PI * 2f;
                    var d = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
                    var u = Vector3.Cross(d, Vector3.up).normalized; var v = Vector3.Cross(d, u); float g = 0.5f + 0.7f * Zufall();
                    Vector3 c = d * 214f, p0 = c + u * g, p1 = c + (u * -0.5f + v * 0.87f) * g, p2 = c + (u * -0.5f - v * 0.87f) * g;
                    if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), c) > 0f) { var t = p1; p1 = p2; p2 = t; }
                    int k = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2); tris.Add(k); tris.Add(k + 1); tris.Add(k + 2);
                }
                var mesh = new Mesh { name = "Sammeltest" + Suffix + "_Sterne" }; mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var go = new GameObject("Sterne"); go.transform.SetParent(himmel, false);
                go.AddComponent<MeshFilter>().sharedMesh = Speichere(mesh, "Sammeltest" + Suffix + "_Sterne");
                sterne = go.AddComponent<MeshRenderer>(); sterne.sharedMaterial = MatHimmel("Himmel_Stern", new Color(0.95f, 0.95f, 1f));
                sterne.shadowCastingMode = ShadowCastingMode.Off; sterne.receiveShadows = false;
            }
        }

        /// <summary>Wolken aus abgeflachten Icosphere-Klumpen mit flacher Unterseite, treiben langsam über die Insel.</summary>
        static void BaueWolken(Transform parent)
        {
            var halter = new GameObject("Wolken").transform; halter.SetParent(parent);
            var mat = LandschaftSzene.Mat("Wolke", new Color(0.97f, 0.97f, 0.99f));
            var formen = new Mesh[3];
            for (int f = 0; f < formen.Length; f++)
            {
                var verts = new List<Vector3>(); var tris = new List<int>();
                var iv = new List<Vector3>(); var it = new List<int>(); Icosphere(iv, it);
                int klumpen = 4 + rng.Next(4);
                for (int k = 0; k < klumpen; k++)
                {
                    float r = 0.8f + 0.8f * Zufall();
                    var c = new Vector3((Zufall() - 0.5f) * 4.5f, r * 0.25f, (Zufall() - 0.5f) * 1.8f);
                    var s = new Vector3(r, r * 0.55f, r * 0.9f);
                    for (int t = 0; t < it.Count; t += 3)
                    {
                        Vector3 p0 = c + Vector3.Scale(iv[it[t]], s), p1 = c + Vector3.Scale(iv[it[t + 1]], s), p2 = c + Vector3.Scale(iv[it[t + 2]], s);
                        p0.y = Mathf.Max(p0.y, 0f); p1.y = Mathf.Max(p1.y, 0f); p2.y = Mathf.Max(p2.y, 0f);
                        if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2) / 3f - c) < 0f) { var q = p1; p1 = p2; p2 = q; }
                        int n = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2); tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
                    }
                }
                var mesh = new Mesh { name = "Sammeltest" + Suffix + "_Wolke_" + f, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                formen[f] = Speichere(mesh, "Sammeltest" + Suffix + "_Wolke_" + f);
            }
            float feld = 48f * S;
            for (int i = 0; i < Anz(12); i++)
            {
                var go = new GameObject("Wolke_" + i); go.transform.SetParent(halter);
                go.AddComponent<MeshFilter>().sharedMesh = formen[i % formen.Length];
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
                float r = feld * Mathf.Sqrt(Zufall()), a = Zufall() * 360f;
                go.transform.position = Kreis(Vector3.zero, r, a) + Vector3.up * (30f + 10f * Zufall());   // über der Spielkamera bei mittlerem Abstand
                go.transform.rotation = Quaternion.Euler(0, Zufall() * 360f, 0);
                go.transform.localScale = Vector3.one * (1.1f + 1.0f * Zufall());
                var w = go.AddComponent<Wolke>();
                w.Richtung = new Vector3(1f, 0f, 0.25f); w.Tempo = 0.15f + 0.15f * Zufall(); w.Mitte = Vector3.zero; w.Radius = feld;
            }
        }

        /// <summary>Icosphere mit einer Unterteilung (80 Dreiecke), Radius 1.</summary>
        static void Icosphere(List<Vector3> v, List<int> t)
        {
            float ph = (1f + Mathf.Sqrt(5f)) / 2f;
            foreach (var p in new[]
            {
                new Vector3(-1, ph, 0), new Vector3(1, ph, 0), new Vector3(-1, -ph, 0), new Vector3(1, -ph, 0),
                new Vector3(0, -1, ph), new Vector3(0, 1, ph), new Vector3(0, -1, -ph), new Vector3(0, 1, -ph),
                new Vector3(ph, 0, -1), new Vector3(ph, 0, 1), new Vector3(-ph, 0, -1), new Vector3(-ph, 0, 1),
            }) v.Add(p.normalized);
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var mitte = new Dictionary<long, int>();
            Func<int, int, int> M = (a, b) =>
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mitte.TryGetValue(k, out var idx)) return idx;
                v.Add(((v[a] + v[b]) * 0.5f).normalized); mitte[k] = v.Count - 1; return v.Count - 1;
            };
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2], ab = M(a, b), bc = M(b, c), ca = M(c, a);
                t.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
        }

        static Mesh Speichere(Mesh m, string name)
        {
            string path = SceneDir + "/" + name + ".asset";
            var alt = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (alt != null) { alt.Clear(); EditorUtility.CopySerialized(m, alt); EditorUtility.SetDirty(alt); return alt; }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Unbeleuchtet und nebelfrei (Shader Landschaft/Himmel): Kuppel, Sonne, Mond, Sterne.</summary>
        static Material MatHimmel(string name, Color c)
        {
            var m = MatUnlit(name, c);
            var sh = Shader.Find("Landschaft/Himmel");
            if (sh != null && m.shader != sh) { m.shader = sh; m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); }
            return m;
        }

        static Material MatRegenbogen()
        {
            var m = MatUnlit("Regenbogen", new Color(1f, 1f, 1f, 0.5f));
            var sh = Shader.Find("Landschaft/Regenbogen");
            if (sh != null && m.shader != sh) { m.shader = sh; m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f)); EditorUtility.SetDirty(m); }
            return m;
        }

        static VolumeProfile Volumenprofil()
        {
            const string path = "Assets/Landschaft/Szenen/Sammeltest_Volume.asset";
            var alt = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (alt != null) AssetDatabase.DeleteAsset(path);
            var profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, path);
            T Add<T>() where T : VolumeComponent { var c = profil.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profil); return c; }
            var dof = Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(12f); dof.focalLength.Override(55f); dof.aperture.Override(4.5f); dof.bladeCount.Override(6);
            var bloom = Add<Bloom>(); bloom.intensity.Override(0.45f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.6f);
            var vig = Add<Vignette>(); vig.intensity.Override(0.26f); vig.smoothness.Override(0.5f); vig.color.Override(new Color(0.03f, 0.08f, 0.09f));
            var farbe = Add<ColorAdjustments>(); farbe.contrast.Override(10f); farbe.saturation.Override(8f); farbe.postExposure.Override(0.25f);
            var ton = Add<Tonemapping>(); ton.mode.Override(TonemappingMode.ACES);
            AssetDatabase.SaveAssets();
            return profil;
        }

        static Material MatUnlit(string name, Color c)
        {
            var path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            m = new Material(sh) { name = name, color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ================================================================== Helfer zum Setzen
        // ---------------------------------------------------------------- Speicher im Lager
        /// <summary>
        /// Die Speicher des Lagers (Wiki: Lager): je Rohstoff ein fester Ort, an dem abgeladen wird und der den Vorrat zeigt.
        /// Plätze in lokalen Modellmetern (Unity-Achsen: x entlang, y hoch, z Tiefe); Stücke in Weltmaßstab.
        /// </summary>
        static void Speicherorte(Vector3 feuer)
        {
            // Holz: der vorhandene Holzstapel wächst mit dem Vorrat
            var hs = Setze("Lager", "Holzstapel", Kreis(feuer, 4.2f, 150f), 150f + 90f);
            if (hs != null) { var sp = MitSpeicher(hs, "Holzstapel", feuer, "Holz"); sp.Wachsen = true; }

            // Fleisch, Fisch, Fell: das vorhandene Trockengestell, jetzt leer gebaut; Ware hängt je nach Vorrat daran
            var tg = Setze("Lager", "Trockengestell", Kreis(feuer, 4.1f, 270f), 0f);
            if (tg != null)
            {
                var sp = MitSpeicher(tg, "Trockengestell", feuer, "Fleisch", "Fisch", "Fell");
                Reihe(sp, "Fleisch", "Gegenstaende", "Fleischstreifen", Linie(-0.56f, -0.08f, 5, 0.87f, 0.01f), Quaternion.identity, 1f);
                Reihe(sp, "Fell", "Gegenstaende", "Fell_Haut", Linie(0.14f, 0.48f, 3, 0.89f, 0.03f), Quaternion.Euler(90f, 0f, 0f), 0.75f);
                Reihe(sp, "Fisch", "Gegenstaende", "Fisch_Beute", Linie(-0.5f, 0.5f, 5, 0.49f, 0.115f), Quaternion.Euler(0f, 0f, 90f), 0.85f);
            }
            // Knochen: Haufen neben dem Trockengestell
            {
                var kh = Haufen("Knochenhaufen", Kreis(feuer, 4.75f, 247f), 0.35f);
                var sp = MitSpeicher(kh, "Knochenhaufen", feuer, "Knochen");
                Reihe(sp, "Knochen", "Gegenstaende", "Knochen", Stapel(8, 0.16f, 0.045f, 3), null, 1f);
            }
            // Nüsse und Honig: die vorhandene Vorratsgrube, offen (Felldecke eingerollt am Rand)
            var vg = Setze("Lager", "Vorratsgrube", Kreis(feuer, 3.9f, 30f), 0f);
            if (vg != null)
            {
                var sp = MitSpeicher(vg, "Vorratsgrube", feuer, "Nuesse", "Honig");
                Reihe(sp, "Nuesse", "Gegenstaende", "Nuesse", new[] { new Vector3(-0.07f, -0.09f, 0.05f), new Vector3(0.06f, -0.08f, 0.07f), new Vector3(-0.1f, -0.05f, -0.09f), new Vector3(0.02f, -0.02f, 0.0f) }, null, 0.8f);
                Reihe(sp, "Honig", "Gegenstaende", "Honigwabe", new[] { new Vector3(0.08f, -0.08f, -0.06f), new Vector3(0.12f, -0.04f, 0.1f), new Vector3(-0.02f, 0.0f, -0.08f) }, null, 0.8f);
            }
            // Wasser: Wasserschläuche auf einem Fell neben der Grube
            {
                var ws = Haufen("Wasserschlaeuche", Kreis(feuer, 4.6f, 52f), 0.4f);
                Stueck(ws.transform, "Gegenstaende", "Fell_Haut", new Vector3(0f, 0.005f, -0.27f), Quaternion.identity, 1.3f);
                var sp = MitSpeicher(ws, "Wasserschläuche", feuer, "Wasser");
                Reihe(sp, "Wasser", "Gegenstaende", "Lederbeutel", new[] { new Vector3(-0.15f, 0.01f, -0.1f), new Vector3(0.0f, 0.01f, -0.12f), new Vector3(0.15f, 0.01f, -0.1f), new Vector3(-0.08f, 0.01f, 0.1f), new Vector3(0.08f, 0.01f, 0.1f), new Vector3(0.0f, 0.01f, 0.0f) }, null, 1.6f);
            }
            // Beeren und Pilze: der Beerenkorb (wie bisher am Feuer, größer) und ein zweiter Korb; die Füllung steigt im Korb
            foreach (var (titel, schluessel, fuellung, winkel) in new[] { ("Beerenkorb", "Beeren", "Fuellung_Beeren", 60f), ("Pilzkorb", "Pilze", "Fuellung_Pilze", 82f) })
            {
                var korb = Setze("Gegenstaende", "Korb_Leer", Kreis(feuer, 1.3f, winkel), 40f, 2.2f);
                if (korb == null) continue;
                korb.name = titel + "_Vorrat";
                var sp = MitSpeicher(korb, titel, feuer, schluessel);
                var fu = Stueck(korb.transform, "Gegenstaende", fuellung, Vector3.zero, Quaternion.identity, 2.2f);
                if (fu != null) { fu.transform.localPosition = new Vector3(0f, 0.115f, 0f); fu.transform.localRotation = Quaternion.identity; fu.transform.localScale = Vector3.one; sp.Fuellung = fu.transform; sp.FuellungUnten = 0.02f; sp.FuellungOben = 0.115f; }
            }
            // Feuerstein und Ocker: Werkplatz des Handwerkers (er kniet bei 1,6 m / 305°), Knollen und Brocken auf einem Fell
            {
                var wp = Haufen("Werkplatz", Kreis(feuer, 2.25f, 284f), 0.4f);
                Stueck(wp.transform, "Gegenstaende", "Fell_Haut", new Vector3(0f, 0.005f, -0.3f), Quaternion.identity, 1.45f);
                var sp = MitSpeicher(wp, "Werkplatz", feuer, "Feuerstein", "Ocker");
                var st = Stapel(6, 0.12f, 0.08f, 3); for (int i = 0; i < st.Length; i++) st[i] += new Vector3(-0.13f, 0.01f, 0f);
                Reihe(sp, "Feuerstein", "Gegenstaende", "Feuerstein_Knolle", st, null, 1f);
                var ok = Stapel(4, 0.07f, 0.04f, 3); for (int i = 0; i < ok.Length; i++) ok[i] += new Vector3(0.17f, 0.01f, 0.02f);
                Reihe(sp, "Ocker", "Gegenstaende", "Ocker", ok, null, 1f);
            }
            // Kräuter: ein zweites, kleineres Trockengestell; die Bündel hängen an der oberen Stange
            var kg = Setze("Lager", "Trockengestell", Kreis(feuer, 4.4f, 0f), 90f, 0.6f);
            if (kg != null)
            {
                kg.name = "Kraeutergestell";
                var sp = MitSpeicher(kg, "Kräutergestell", feuer, "Kraeuter");
                Reihe(sp, "Kraeuter", "Gegenstaende", "Kraeuterbuendel", Linie(-0.5f, 0.5f, 6, 0.87f, 0f), null, 0.8f);
            }
        }

        /// <summary>Speicher an ein Lagerteil hängen: Titel, Schlüssel, Ablage 0,5 m vor dem Rand auf der Feuerseite; nicht statisch (Stücke schalten).</summary>
        static Speicher MitSpeicher(GameObject go, string titel, Vector3 feuer, params string[] schluessel)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var sp = go.AddComponent<Speicher>(); sp.Titel = titel; sp.Schluessel = schluessel;
            var rs = go.GetComponentsInChildren<Renderer>(); float rad = 0.3f;
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); rad = 0.5f * Mathf.Max(b.size.x, b.size.z); }
            var zu = feuer - go.transform.position; zu.y = 0f; zu = zu.sqrMagnitude > 1e-4f ? zu.normalized : Vector3.forward;
            var ab = new GameObject("Ablage"); ab.transform.SetParent(go.transform, true);
            ab.transform.position = Gelaende.AufBoden(go.transform.position + zu * Mathf.Min(rad + 0.5f, Vector3.Distance(feuer, go.transform.position) - 1.2f));
            sp.Ablage = ab.transform;
            return sp;
        }

        /// <summary>Leerer Lagerplatz ohne eigenes Modell (Knochenhaufen, Schläuche, Werkplatz): belegt Platz und ist ein Hindernis.</summary>
        static GameObject Haufen(string name, Vector3 pos, float r)
        {
            pos.y = gel.Hoehe(pos.x, pos.z);
            var go = new GameObject(name); go.transform.SetParent(welt); go.transform.position = pos;
            var zu = -pos; zu.y = 0f; if (zu.sqrMagnitude > 1e-4f) go.transform.rotation = Quaternion.LookRotation(zu.normalized, Vector3.up);
            belegt.Add((pos, r)); if (hind != null) hind.Fuege(pos, r);
            return go;
        }

        /// <summary>Ein Stück (Gegenstand) an einem Platz des Speichers: lokale Lage im Modell, Drehung, Weltmaßstab; ohne Hindernis.</summary>
        static GameObject Stueck(Transform halter, string gruppe, string prefix, Vector3 lokal, Quaternion drehung, float masstab)
        {
            var m = Modell(gruppe, prefix); var src = m != null ? (m.Single ?? m.Variants.FirstOrDefault(v => v != null)) : null;
            if (src == null) { Debug.LogWarning($"[Landschaft] Sammeltest: kein Modell {gruppe}/{prefix}*"); return null; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = prefix; inst.transform.SetParent(halter, true);
            inst.transform.position = halter.TransformPoint(lokal); inst.transform.rotation = halter.rotation * drehung;
            var ps = halter.lossyScale; inst.transform.localScale = new Vector3(masstab / Mathf.Max(1e-4f, ps.x), masstab / Mathf.Max(1e-4f, ps.y), masstab / Mathf.Max(1e-4f, ps.z));
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            return inst;
        }

        /// <summary>Eine Reihe gleicher Stücke für einen Schlüssel; ohne feste Drehung zufällig um die Hochachse gedreht.</summary>
        static void Reihe(Speicher sp, string schluessel, string gruppe, string prefix, Vector3[] plaetze, Quaternion? drehung, float masstab)
        {
            var liste = new List<GameObject>();
            foreach (var p in plaetze)
            {
                var d = drehung ?? Quaternion.Euler(0f, Zufall() * 360f, 0f);
                if (drehung.HasValue) d = Quaternion.Euler(0f, (Zufall() - 0.5f) * 8f, 0f) * d;   // hängt nicht ganz gleich
                var st = Stueck(sp.transform, gruppe, prefix, p, d, masstab * (0.92f + 0.16f * Zufall()));
                if (st != null) { st.name = "Platz_" + schluessel + "_" + liste.Count; liste.Add(st); }
            }
            var r = new List<Speicher.Reihe>(sp.Reihen) { new Speicher.Reihe { Schluessel = schluessel, Stuecke = liste.ToArray() } };
            sp.Reihen = r.ToArray();
        }

        /// <summary>n Plätze gleichmäßig entlang x (von a bis b) in Höhe y und Tiefe z.</summary>
        static Vector3[] Linie(float a, float b, int n, float y, float z)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++) p[i] = new Vector3(n > 1 ? Mathf.Lerp(a, b, i / (float)(n - 1)) : 0.5f * (a + b), y, z);
            return p;
        }

        /// <summary>Haufen: n Plätze in Lagen (je Lage höchstens jeLage, Ring mit Halbmesser r), jede Lage um h höher und enger.</summary>
        static Vector3[] Stapel(int n, float r, float h, int jeLage)
        {
            var p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                int lage = i / jeLage, k = i % jeLage; float rr = r * Mathf.Pow(0.55f, lage), a = (k / (float)jeLage + lage * 0.3f) * Mathf.PI * 2f;
                p[i] = new Vector3(Mathf.Cos(a) * rr, lage * h, Mathf.Sin(a) * rr);
            }
            return p;
        }

        static float Zufall() => (float)rng.NextDouble();

        static Vector3 Kreis(Vector3 mitte, float r, float grad)
        {
            float a = grad * Mathf.Deg2Rad;
            return mitte + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
        }

        static LandschaftSzene.Model Modell(string group, string prefix)
        {
            var pool = models.Where(m => m.Group == group && m.Name.StartsWith(prefix)).ToList();
            return pool.Count == 0 ? null : pool[rng.Next(pool.Count)];
        }

        /// <summary>
        /// Prefab-Instanz. Modelle mit Jahreszeiten bekommen einen Halter mit vier Kindern (eins je Jahreszeit,
        /// nur die aktuelle aktiv), die der Jahresverlauf umschaltet. Spiegeln und Neigung für Baumvariation.
        /// </summary>
        /// <summary>Hindernisradius eines Weltobjekts: Bäume nur der Stamm, Gras und Kleinzeug gar nicht.</summary>
        static float HindernisRadius(LandschaftSzene.Model m, float scale)
        {
            float w = m.Width * scale;
            if (m.Name.StartsWith("Einbaum")) return w * 0.4f;   // liegt unter Lager/, ist aber ein langes, schmales Boot
            switch (m.Group)
            {
                case "Baeume": return Mathf.Clamp(w * 0.11f, 0.18f, 1.1f);
                case "Pflanzen":
                    if (m.Name.StartsWith("Beerenstrauch") || m.Name.StartsWith("Busch")) return w * 0.42f;
                    if (m.Name.StartsWith("Schilf") || m.Name.StartsWith("Kaktus")) return w * 0.3f;
                    return 0f;
                case "Wasser": return 0f;
                case "Gegenstaende": return w * 0.35f;
                case "Tiere": case "Menschen": return 0f;
                default: return Mathf.Max(0.15f, w * 0.45f);   // Steine, Totholz, Lager, Heilig
            }
        }

        static GameObject Instanz(LandschaftSzene.Model m, Transform parent, Vector3 pos, float yaw, float scale, bool spiegeln = false, float neigung = 0f)
        {
            float hr = HindernisRadius(m, scale);
            if (hr > 0f && hind != null) hind.Fuege(pos, hr);
            var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(neigung, 0, 0);
            var ls = new Vector3(spiegeln ? -scale : scale, scale, scale);
            if (m.Variants.Count(v => v != null) < 2)
            {
                var src = m.Single ?? m.Variants.FirstOrDefault(v => v != null);
                if (src == null) return null;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.name = m.Name; inst.transform.SetParent(parent);
                inst.transform.position = pos; inst.transform.rotation = rot; inst.transform.localScale = ls;
                return inst;
            }
            var halter = new GameObject(m.Name); halter.transform.SetParent(parent);
            halter.transform.position = pos; halter.transform.rotation = rot; halter.transform.localScale = ls;
            var (low, meshy) = Paar(m);
            if (low != null && meshy != null)
            {   // umschaltbar (Einstellungen): beide Stile als Gruppen mit je vier Jahreszeiten
                var ms = halter.AddComponent<Modellstil>();
                ms.LowPoly = new GameObject("LowPoly"); ms.LowPoly.transform.SetParent(halter.transform, false); Jahreszeiten(ms.LowPoly.transform, low);
                ms.Meshy = new GameObject("Meshy"); ms.Meshy.transform.SetParent(halter.transform, false); Jahreszeiten(ms.Meshy.transform, meshy);
                ms.Wende();
                return halter;
            }
            Jahreszeiten(halter.transform, m);
            return halter;
        }

        /// <summary>Vier Jahreszeiten-Varianten eines Modells als Kinder (Fruehling … Winter), beim Jahresverlauf angemeldet.</summary>
        static void Jahreszeiten(Transform halter, LandschaftSzene.Model m)
        {
            var satz = new Jahresverlauf.Satz();
            for (int s = 0; s < 4; s++)
            {
                var src = m.Variants[s] ?? m.Variants[1] ?? m.Variants.FirstOrDefault(v => v != null) ?? m.Single;
                if (src == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                inst.name = Jahresverlauf.Namen[s]; inst.transform.SetParent(halter, false);
                inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
                inst.SetActive(s == jahr.Jahreszeit); satz.Varianten[s] = inst;
            }
            jahr.Objekte.Add(satz);
        }

        /// <summary>Meshy-Zelte; ihr Low-Poly-Gegenstück ist Zelt_01.</summary>
        static readonly string[] MeshyZelte = { "Zelt_Stangen", "Zelt_Mammut", "Zelt_Kuppel" };

        /// <summary>Low-Poly- und Meshy-Fassung eines Modells, wenn es beide gibt (sonst null, null): Bäume aus Baeume/ und
        /// Baeume_Meshy/ mit gleichem Namen, die Meshy-Zelte mit Zelt_01.</summary>
        static (LandschaftSzene.Model low, LandschaftSzene.Model meshy) Paar(LandschaftSzene.Model m)
        {
            if (m.Group == "Baeume")
            {
                var z = models.FirstOrDefault(x => x.Group == "Baeume_Meshy" && x.Name == m.Name);
                return z != null ? (m, z) : (null, null);
            }
            if (m.Group == "Lager" && MeshyZelte.Contains(m.Name))
            {
                var z = models.FirstOrDefault(x => x.Group == "Lager" && x.Name == "Zelt_01");
                return z != null ? (z, m) : (null, null);
            }
            return (null, null);
        }

        /// <summary>Bäume und Gräser wiegen sich im Wind: nicht statisch, beim Wetter angemeldet.</summary>
        static bool Beweglich(LandschaftSzene.Model m, GameObject inst)
        {
            if (m.Group == "Baeume") { baeumeListe.Add(inst.transform); return true; }
            if (m.Group == "Pflanzen" && (m.Name.StartsWith("Gras") || m.Name.StartsWith("Trockengras") || m.Name.StartsWith("Kraut") || m.Name.StartsWith("Schilf") || m.Name.StartsWith("Farn")))
            { pflanzenListe.Add(inst.transform); return true; }
            return false;
        }

        static void Statisch(GameObject go) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true; }

        /// <summary>Ein Weltobjekt (Sommer-Variante) auf Geländehöhe (oder fester Höhe y). Mit pruefen: nur, wenn der Platz frei, an Land und auf der Insel ist.</summary>
        static GameObject Setze(string group, string prefix, Vector3 pos, float yaw, float scale = 1f, bool pruefen = false, float? y = null, bool ruecken = true)
        {
            var m = Modell(group, prefix);
            if (m == null) { Debug.LogWarning($"[Landschaft] Sammeltest: kein Modell {group}/{prefix}*"); return null; }
            float r = Mathf.Max(0.15f, m.Width * 0.5f * scale);
            // Überlappung mit schon Gesetztem: vom Nachbarn wegrücken, bis der Platz frei ist (Zelt und Totem standen ineinander)
            for (int k = 0; k < 12 && ruecken; k++)
            {
                var pk = pos; var kon = belegt.FirstOrDefault(q => Vector3.Distance(new Vector3(q.p.x, 0, q.p.z), new Vector3(pk.x, 0, pk.z)) < q.r + r);
                if (kon.r <= 0f) break;
                var weg = new Vector3(pos.x - kon.p.x, 0, pos.z - kon.p.z);
                if (weg.sqrMagnitude < 1e-4f) weg = new Vector3(Mathf.Cos(k * 0.9f), 0, Mathf.Sin(k * 0.9f));
                pos += weg.normalized * (kon.r + r - weg.magnitude + 0.25f);
                if (k == 11) { if (pruefen) return null; Debug.LogWarning($"[Landschaft] Sammeltest: {prefix} überlappt trotz Verschieben"); }
            }
            float h = gel.Hoehe(pos.x, pos.z);
            if (pruefen && (!Innen(pos.x, pos.z) || (y == null && h < Wasser + 0.25f))) return null;
            if (pruefen && sperre.Any(q => Vector3.Distance(q.p, pos) < q.r)) return null;
            pos.y = y ?? h;
            var inst = Instanz(m, welt, pos, yaw, scale);
            if (inst == null) return null;
            if (!Beweglich(m, inst)) Statisch(inst);
            belegt.Add((pos, r));
            return inst;
        }

        /// <summary>Zufällig in einem Rechteck verteilen: auf der Insel, an Land, nicht zu steil, ohne Überlappung, nicht im Lager.</summary>
        static void Streue(string group, string prefix, int count, Rect area, float rf, float maxSteil = 0.9f)
        {
            int done = 0, tries = 0;
            while (done < count && tries++ < count * 60)
            {
                var m = Modell(group, prefix); if (m == null) return;
                var p = new Vector3(area.xMin + Zufall() * area.width, 0, area.yMin + Zufall() * area.height);
                if (!Innen(p.x, p.z, 1.2f)) continue;
                p.y = gel.Hoehe(p.x, p.z);
                if (p.y < Wasser + 0.25f || Steil(p.x, p.z) > maxSteil) continue;
                // Bäume: breitere Größenstreuung, zufällig gespiegelt und leicht geneigt, damit sich kein Baum gleicht
                bool baum = group == "Baeume";
                float scale = baum ? 0.8f + 0.45f * Zufall() : 0.9f + 0.2f * Zufall();
                float r = Mathf.Max(0.12f, m.Width * rf * scale);
                if (belegt.Any(q => Vector3.Distance(q.p, p) < q.r + r)) continue;
                if (sperre.Any(q => Vector3.Distance(q.p, p) < q.r)) continue;
                var inst = Instanz(m, welt, p, Zufall() * 360f, scale, baum && Zufall() < 0.5f, baum ? (Zufall() - 0.5f) * 7f : 0f);
                if (inst == null) return;
                if (!Beweglich(m, inst)) Statisch(inst);
                belegt.Add((p, r));
                done++;
            }
        }

        /// <summary>Animierte Figur auf Geländehöhe (oder fester Höhe y): Prefab-Instanz mit Animator und ClipSpieler (Clips aus der FBX).</summary>
        static Namen.Ziehung namen = new Namen.Ziehung("de", 7);

        static GameObject Figur(string group, string name, Vector3 pos, float yaw, Transform parent, float? y = null)
        {
            var m = models.FirstOrDefault(x => x.Group == group && x.Name == name);
            if (m == null) { Debug.LogWarning($"[Landschaft] Sammeltest: Figur {group}/{name} fehlt"); return null; }
            var src = m.Single ?? m.Variants[1];
            pos.y = y ?? gel.Hoehe(pos.x, pos.z);
            var inst = Instanz(m, parent, pos, yaw, 1f);
            if (group == "Menschen")
            {   // jedes Stammesmitglied bekommt einen Namen aus den Pools des Webspiels
                bool mann = name.StartsWith("Mann") || name == "Alt_M" || name == "Teen_M" || name == "Kind_M" || name == "Kleinkind_M";
                var person = inst.AddComponent<Person>(); person.Name = namen.Naechster(mann); person.Maennlich = mann; person.Modell = name;
                person.Gruppe = name.StartsWith("Kind") || name.StartsWith("Kleinkind") ? "Kinder" : mann ? "Maenner" : "Frauen";
                person.Alter = name.StartsWith("Kleinkind") ? 2 + rng.Next(3) : name.StartsWith("Kind") ? 6 + rng.Next(6) : name.StartsWith("Teen") ? 13 + rng.Next(5)
                    : name.StartsWith("Alt") ? 56 + rng.Next(16) : name.EndsWith("_02") ? 30 + rng.Next(15) : 20 + rng.Next(12);
                inst.AddComponent<Koerper>();   // Energie, Reserve, Wasser, Müdigkeit (Ernaehrung)
            }
            if (inst == null) return null;
            inst.isStatic = false;
            var path = AssetDatabase.GetAssetPath(src);
            var clips = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<AnimationClip>().ToArray();
            if (inst.GetComponent<Animator>() == null) inst.AddComponent<Animator>();
            var cs = inst.AddComponent<ClipSpieler>();
            cs.Clips = clips; cs.Start = "Stehen";
            FigurStil(inst, cs, group, name);
            return inst;
        }

        /// <summary>Low-Poly-Fassung einer Figur, wenn es neben dem Meshy-Modell eine gibt: Tiere &lt;Art&gt;_M/_W ↔ &lt;Art&gt;,
        /// Menschen ↔ Menschen_LowPoly/&lt;Name&gt; (Baby_M/_W ↔ Baby_01).</summary>
        static LandschaftSzene.Model LowPolyFigur(string group, string name)
        {
            if (group == "Tiere" && (name.EndsWith("_M") || name.EndsWith("_W")))
                return models.FirstOrDefault(x => x.Group == "Tiere" && x.Name == name.Substring(0, name.Length - 2));
            if (group == "Menschen")
            {
                var n = name.StartsWith("Baby_") ? "Baby_01" : name;
                return models.FirstOrDefault(x => x.Group == "Menschen_LowPoly" && x.Name == n);
            }
            return null;
        }

        /// <summary>Umschaltbare Figur (<see cref="Modellstil"/>): Skelett, Animator und ClipSpieler der Meshy-Figur bleiben an der
        /// Wurzel (Steckteile hängen an ihren Händen); ihr Netz ist die Gruppe Meshy. Die Low-Poly-Figur liegt als Kind „LowPoly“
        /// darunter, mit eigenem Animator und eigenen Clips, und spielt als <see cref="ClipSpieler.Begleiter"/> denselben Clip.</summary>
        static void FigurStil(GameObject inst, ClipSpieler cs, string group, string name)
        {
            var low = LowPolyFigur(group, name);
            var src = low == null ? null : low.Single ?? low.Variants.FirstOrDefault(v => v != null);
            var netz = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (src == null || netz == null || netz.transform.parent != inst.transform) return;
            var lp = (GameObject)PrefabUtility.InstantiatePrefab(src);
            lp.name = "LowPoly"; lp.transform.SetParent(inst.transform, false);
            lp.transform.localPosition = Vector3.zero; lp.transform.localRotation = Quaternion.identity; lp.transform.localScale = Vector3.one;
            foreach (var t in lp.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            if (lp.GetComponent<Animator>() == null) lp.AddComponent<Animator>();
            var lcs = lp.AddComponent<ClipSpieler>();
            lcs.Clips = AssetDatabase.LoadAllAssetRepresentationsAtPath(AssetDatabase.GetAssetPath(src)).OfType<AnimationClip>().ToArray();
            lcs.Start = cs.Start; cs.Begleiter = lcs;
            var ms = inst.AddComponent<Modellstil>(); ms.Meshy = netz.gameObject; ms.LowPoly = lp; ms.Wende();
        }

        /// <summary>Raubtiere und ihre Jagdwerte: Jagdweite (m), Tempofaktor bei der Jagd, Verletzung je Biss, Pause nach dem Angriff (s), längste Jagd (s).</summary>
        static readonly Dictionary<string, (float jagdweite, float jagdtempo, float schaden, float pause, float dauer)> Raubtiere = new Dictionary<string, (float, float, float, float, float)>
        {
            { "Wolf",            (9f,  2.0f, 0.20f, 15f, 12f) },   // Rudel, schnell, kleiner Biss
            { "Hoehlenbaer",     (7f,  1.4f, 0.45f, 25f, 9f)  },   // Einzelgänger, langsam, schwerer Prankenhieb
            { "Hoehlenloewe",    (11f, 2.2f, 0.35f, 20f, 10f) },   // weites Revier, sehr schnell
            { "Saebelzahnkatze", (8f,  2.4f, 0.40f, 20f, 7f)  },   // Lauerjäger: kurzer, harter Sprint
        };

        static void Herde(string name, int count, Vector3 mitte, float radius, float tempo, string[] ruhe, float ruheMin = 2f, float ruheMax = 6f)
        {
            var gruppe = new List<Streuner>(); Transform leittier = null;   // das erste Tier führt, die anderen ziehen mit ihm
            for (int i = 0; i < count; i++)
            {
                var p = Kreis(mitte, radius * 0.7f * Mathf.Sqrt(Zufall()), Zufall() * 360f);
                for (int k = 0; k < 20 && gel.Hoehe(p.x, p.z) < Wasser + 0.2f; k++) p = Kreis(mitte, radius * 0.7f * Mathf.Sqrt(Zufall()), Zufall() * 360f);   // nicht im Wasser starten
                var modell = Variante(name, i);
                var fig = Figur("Tiere", modell, p, Zufall() * 360f, tiere);
                if (fig == null) return;
                var s = fig.AddComponent<Streuner>();
                s.Mitte = mitte; s.Radius = radius; s.Tempo = tempo; s.Ruhe = ruhe; s.Gehen = "Laufen";
                s.RuheMin = ruheMin; s.RuheMax = ruheMax; s.Seed = ++seedZaehler;
                s.Menschen = menschen;
                s.Gruppe = gruppe; gruppe.Add(s);
                if (leittier == null) leittier = fig.transform; else { s.Leittier = leittier; s.Folgeabstand = Mathf.Clamp(radius * 0.6f, 1.5f, 3f); }
                s.Art = Raubtiere.ContainsKey(name) ? Streuner.Wesen.Raubtier : name == "Hund" ? Streuner.Wesen.Gleichgueltig : Streuner.Wesen.Beute;   // Beute scheut Menschen, Raubtiere jagen sie
                if (Raubtiere.TryGetValue(name, out var rw)) { s.Jagdweite = rw.jagdweite; s.Jagdtempo = rw.jagdtempo; s.Schaden = rw.schaden; s.Angriffspause = rw.pause; s.Jagddauer = rw.dauer; }
                if (name.StartsWith("Mammut")) s.Scheu = 2.5f;                                                                          // Mammuts lassen sich nicht so leicht scheuchen
                var m = models.FirstOrDefault(x => x.Group == "Tiere" && x.Name == modell);
                if (m != null) s.Koerper = Mathf.Clamp(m.Width * 0.3f, 0.15f, 0.8f);
            }
        }

        /// <summary>Baustufen Bau_&lt;Zelt&gt;_1..3 als versteckte Kinder und die Komponente <see cref="Zeltbau"/>; ohne Stufenmodelle nichts.</summary>
        static void Zeltstufen(GameObject zelt)
        {
            var stufen = new List<GameObject>();
            for (int n = 1; n <= 3; n++)
            {
                var m = models.FirstOrDefault(x => x.Group == "Lager" && x.Name == "Bau_" + zelt.name + "_" + n);
                var src = m == null ? null : m.Single ?? m.Variants.FirstOrDefault(v => v != null);
                if (src == null) break;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src); go.name = "Baustufe_" + n;
                go.transform.SetParent(zelt.transform, false); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
                go.SetActive(false); stufen.Add(go);
            }
            if (stufen.Count == 0) return;
            var zb = zelt.AddComponent<Zeltbau>(); zb.Stufen = stufen.ToArray();
        }

        /// <summary>Meshy-Tier (Tools/Blender/meshy_tiere_binden.py), wenn es die Art als &lt;Art&gt;_M und &lt;Art&gt;_W gibt: das erste
        /// Tier der Gruppe (Leittier) männlich, dann abwechselnd; sonst das gebaute Tier.</summary>
        static string Variante(string name, int i)
        {
            string n = name + (i % 2 == 0 ? "_M" : "_W");
            return models.Any(x => x.Group == "Tiere" && x.Name == n) ? n : name;
        }

        static void Streift(string name, Vector3 mitte, float radius, float tempo, string[] ruhe, float ruheMin, float ruheMax)
        {
            var fig = Figur("Menschen", name, mitte, Zufall() * 360f, menschen);
            if (fig == null) return;
            var s = fig.AddComponent<Streuner>();
            s.Mitte = mitte; s.Radius = radius; s.Tempo = tempo; s.Ruhe = ruhe; s.Gehen = "Laufen";
            s.RuheMin = ruheMin; s.RuheMax = ruheMax; s.Seed = ++seedZaehler;
        }

        /// <summary>Mensch, der an Ort und Stelle bleibt und zu <paramref name="blick"/> schaut.</summary>
        static void Steht(string name, Vector3 pos, Vector3 blick, string clip)
        {
            var d = blick - pos; d.y = 0;
            var fig = Figur("Menschen", name, pos, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, menschen);
            if (fig == null) return;
            fig.GetComponent<ClipSpieler>().Start = clip;
        }

        /// <summary>Steckteil (Korb, Speer, Harpune …) an einen Handknochen hängen.</summary>
        /// <summary>Jeder Sammler bekommt Korb (linke Hand), Harpune und Speer (rechte Hand) als Steckteile; nur das der Aufgabe ist sichtbar.</summary>
        static void Ausruesten(Sammler sk)
        {
            var teile = new List<Transform>();
            foreach (var (teil, knochen) in new[] { ("Korb", "LeftHand"), ("Harpune", "RightHand"), ("Speer", "RightHand") })
            {
                Transform t = sk.Getragen != null && sk.Getragen.name == teil ? sk.Getragen : null;
                if (t == null) { t = Steckteil(sk.gameObject, teil, knochen); if (t != null) t.gameObject.SetActive(false); }
                if (t != null) teile.Add(t);
            }
            sk.Steckteile = teile.ToArray();
            if (string.IsNullOrEmpty(sk.Aufgabe))
            {
                var e = sk.Ertraege != null && sk.Ertraege.Length > 0 ? sk.Ertraege[0].Schluessel : "";
                sk.Aufgabe = e == "Beeren" ? "Beeren sammeln" : e == "Pilze" ? "Pilze sammeln" : e == "Nuesse" ? "Nüsse sammeln" : e == "Feuerstein" ? "Feuerstein suchen"
                    : e == "Wasser" ? "Wasser holen" : e == "Holz" ? "Holz sammeln" : e == "Fisch" ? "Fische fangen" : e == "Fleisch" ? "Tiere jagen" : e;
            }
        }

        static Transform Steckteil(GameObject fig, string teil, string knochen)
        {
            var m = models.FirstOrDefault(x => x.Group == "Menschen" && x.Name == teil);
            if (m == null) return null;
            Transform hand = null;
            foreach (var t in fig.GetComponentsInChildren<Transform>()) if (t.name == knochen) { hand = t; break; }
            if (hand == null) return null;
            var inst = Instanz(m, hand, hand.position, 0f, 1f);
            if (inst == null) return null;
            inst.name = teil;
            inst.transform.localPosition = Vector3.zero;
            return inst.transform;
        }
    }
}
