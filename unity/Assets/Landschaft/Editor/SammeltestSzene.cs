using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die Sammel-Testszene: eine ausgewogene kleine Welt (Lager in der Mitte, See, Wald am Rand,
    /// Beerenfelder, Felsen, Steinkreis, Gras) mit animierten Menschen, die Beeren sammeln und zum Lager
    /// tragen, und Tieren, die umherstreifen (Rentiere, Hasen, Wildpferde, Mammut, Wölfe, Enten, Adler ...).
    /// Menü "Landschaft → Sammel-Testszene". Play drücken: die Figuren laufen los.
    /// </summary>
    public static class SammeltestSzene
    {
        const string Root = "Assets/Landschaft";
        const string SceneDir = Root + "/Szenen";
        public const string ScenePath = SceneDir + "/Sammeltest.unity";

        static List<LandschaftSzene.Model> models;
        static System.Random rng;
        static Transform welt, tiere, menschen;
        static readonly List<(Vector3 p, float r)> belegt = new List<(Vector3, float)>();
        static readonly List<(Vector3 p, float r)> sperre = new List<(Vector3, float)>();   // Lager, See: hier wächst nichts
        static int seedZaehler;

        [MenuItem("Landschaft/Sammel-Testszene erzeugen (neu)", priority = 3)]
        public static void BuildMenu() => Build();

        [MenuItem("Landschaft/Sammel-Testszene öffnen", priority = 4)]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) { Build(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Build()
        {
            models = LandschaftSzene.FindModels();
            if (models.Count == 0) { Debug.LogWarning("[Landschaft] Keine FBX-Modelle unter " + Root + " gefunden."); return; }
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder(Root, "Szenen");
            var active = SceneManager.GetActiveScene();
            if (active.path != ScenePath && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            rng = new System.Random(7); belegt.Clear(); sperre.Clear(); seedZaehler = 0;
            var root = new GameObject("Sammeltest");
            welt = new GameObject("Welt").transform; welt.SetParent(root.transform);
            tiere = new GameObject("Tiere").transform; tiere.SetParent(root.transform);
            menschen = new GameObject("Menschen").transform; menschen.SetParent(root.transform);

            // Boden 56 × 56, Welt spielt sich in ±22 ab
            var boden = GameObject.CreatePrimitive(PrimitiveType.Plane);
            boden.name = "Boden"; boden.transform.SetParent(welt); boden.transform.position = new Vector3(0, -0.01f, 0);
            boden.transform.localScale = new Vector3(5.6f, 1, 5.6f);
            boden.GetComponent<MeshRenderer>().sharedMaterial = LandschaftSzene.Mat("Boden", new Color(0.45f, 0.58f, 0.30f));
            boden.isStatic = true;

            // ---------------------------------------------------------------- Lager in der Mitte
            var feuer = Vector3.zero;
            sperre.Add((feuer, 4.8f));
            Setze("Lager", "Lagerfeuer", feuer, 0f);
            Setze("Lager", "Flamme_Mittel", feuer, 0f);
            foreach (var a in new[] { 150f, 205f, 255f })
                Setze("Lager", "Zelt_01", Kreis(feuer, 3.3f, a), a + 180f);   // Eingang zum Feuer
            Setze("Lager", "Holzstapel", new Vector3(2.7f, 0, -1.9f), 20f);
            Setze("Lager", "Trockengestell", new Vector3(-3.1f, 0, 2.3f), -30f);
            Setze("Lager", "Vorratsgrube", new Vector3(3.1f, 0, 1.6f), 0f);
            Setze("Lager", "Totem_02", new Vector3(-1.6f, 0, -3.6f), 160f);
            Setze("Gegenstaende", "Beerenkorb", new Vector3(1.0f, 0, 1.1f), 40f);
            Setze("Gegenstaende", "Fellbuendel", new Vector3(-2.2f, 0, 0.2f), 0f);

            // ---------------------------------------------------------------- See im Nordwesten
            var see = new Vector3(-13f, 0, 10f); const float seeR = 5f;
            sperre.Add((see, seeR + 0.6f));
            var wasser = Setze("Wasser", "Wasserflaeche_04", see, 0f);
            float wasserHoehe = 0.01f;
            if (wasser != null) { wasser.transform.localScale = new Vector3(seeR / 2f, 1f, seeR / 2f); wasserHoehe = LandschaftSzene.Bounds(wasser).max.y + 0.005f; }
            // Die Wasserfläche ist quadratisch (±seeR): Schilf am Ufer entlang, Seerosen innen
            for (int i = 0; i < 18; i++)
            {
                float t = (Zufall() * 2f - 1f) * seeR, aussen = seeR * (1.0f + 0.08f * Zufall());
                var ufer = (i % 4) switch { 0 => new Vector3(t, 0, aussen), 1 => new Vector3(t, 0, -aussen), 2 => new Vector3(aussen, 0, t), _ => new Vector3(-aussen, 0, t) };
                Setze("Pflanzen", "Schilf", see + ufer, Zufall() * 360f, 0.9f + 0.3f * Zufall());
            }
            for (int i = 0; i < 3; i++) Setze("Pflanzen", "Seerosen", see + new Vector3((Zufall() * 2f - 1f) * seeR * 0.6f, 0, (Zufall() * 2f - 1f) * seeR * 0.6f), Zufall() * 360f);
            Setze("Lager", "Einbaum", see + new Vector3(seeR * 0.75f, 0, -seeR * 1.08f), 80f);
            Setze("Wasser", "Fisch_01", see + new Vector3(0.8f, wasserHoehe - 0.03f, -0.6f), 70f);
            Setze("Wasser", "Fisch_02", see + new Vector3(-1.2f, wasserHoehe - 0.03f, 1.0f), 200f);

            // ---------------------------------------------------------------- Wald am Nord- und Ostrand, Mammutbäume in der Ecke
            Setze("Baeume", "Mammutbaum", new Vector3(17f, 0, 17f), 0f, 1f, true);
            Setze("Baeume", "Mammutbaum", new Vector3(19.5f, 0, 11.5f), 0f, 1f, true);
            Streue("Baeume", "Nadelbaum", 40, new Rect(-22f, 13f, 44f, 9f), 0.36f);
            Streue("Baeume", "Laubbaum", 26, new Rect(-22f, 13f, 44f, 9f), 0.36f);
            Streue("Baeume", "Nadelbaum", 22, new Rect(13f, -22f, 9f, 35f), 0.36f);
            Streue("Baeume", "Laubbaum", 16, new Rect(13f, -22f, 9f, 35f), 0.36f);
            Streue("Baeume", "Laubbaum", 5, new Rect(-22f, -22f, 44f, 44f), 0.7f);   // einzelne Bäume in der Wiese
            Streue("Baeume", "Nadelbaum", 3, new Rect(-22f, -22f, 44f, 44f), 0.7f);
            Streue("Totholz", "Totbaum", 2, new Rect(-20f, 11f, 40f, 4f), 0.5f);
            Streue("Totholz", "Totholz", 5, new Rect(-22f, 10f, 44f, 12f), 0.4f);
            Streue("Totholz", "Baumstumpf", 6, new Rect(-22f, 10f, 44f, 12f), 0.45f);
            Streue("Pflanzen", "Farn", 10, new Rect(-22f, 11f, 44f, 11f), 0.3f);
            Streue("Pflanzen", "Pilze", 8, new Rect(-22f, 11f, 44f, 11f), 0.3f);
            Streue("Totholz", "Baumstumpf", 2, new Rect(-22f, -22f, 44f, 44f), 0.45f);

            // ---------------------------------------------------------------- Beerenfelder (drei Flecken um das Lager)
            var felder = new[] { new Vector3(7.5f, 0, -6f), new Vector3(-8f, 0, -4.5f), new Vector3(5f, 0, 7.5f) };
            var straeucher = new List<Transform>[felder.Length];
            for (int f = 0; f < felder.Length; f++)
            {
                straeucher[f] = new List<Transform>();
                int gesetzt = 0, tries = 0;
                while (gesetzt < 5 && tries++ < 200)
                {
                    var s = Setze("Pflanzen", "Beerenstrauch", Kreis(felder[f], 2.2f * Mathf.Sqrt(Zufall()), Zufall() * 360f), Zufall() * 360f, 0.9f + 0.25f * Zufall(), true);
                    if (s != null) { straeucher[f].Add(s.transform); gesetzt++; }
                }
                for (int i = 0; i < 2; i++) Setze("Pflanzen", "Busch", Kreis(felder[f], 2.4f + 0.8f * Zufall(), Zufall() * 360f), Zufall() * 360f, 1f, true);
                for (int i = 0; i < 3; i++) Setze("Pflanzen", "Kraut", Kreis(felder[f], 1.5f + 1.5f * Zufall(), Zufall() * 360f), Zufall() * 360f, 1f, true);
                for (int i = 0; i < 2; i++) Setze("Pflanzen", "Pilze", Kreis(felder[f], 1f + 2f * Zufall(), Zufall() * 360f), Zufall() * 360f, 1f, true);
            }

            // ---------------------------------------------------------------- Felsen im Südwesten, Steinkreis im Südosten
            Setze("Steine", "Felsplateau", new Vector3(-13f, 0, -12f), 25f, 1f, true);
            Setze("Steine", "Fels", new Vector3(-16f, 0, -8.5f), 80f, 1f, true);
            Setze("Steine", "Fels", new Vector3(-10f, 0, -15.5f), 200f, 1f, true);
            Setze("Steine", "Fels", new Vector3(16f, 0, -17f), 300f, 1f, true);
            Setze("Steine", "Feuerstein_01", new Vector3(-11.5f, 0, -13.8f), 0f, 1f, true);
            Setze("Heilig", "Steinkreis", new Vector3(14f, 0, -10f), 0f, 1f, true);
            Setze("Heilig", "Opferstein", new Vector3(11f, 0, -13f), 30f, 1f, true);
            Setze("Heilig", "Monolith", new Vector3(-18f, 0, 3f), 0f, 1f, true);
            Streue("Steine", "Stein", 12, new Rect(-22f, -22f, 44f, 44f), 0.4f);
            Streue("Steine", "Kiesel", 16, new Rect(-22f, -22f, 44f, 44f), 0.3f);

            // ---------------------------------------------------------------- Gras und Kraut überall (zuletzt: füllt die Lücken)
            Streue("Pflanzen", "Gras", 150, new Rect(-22f, -22f, 44f, 44f), 0.2f);
            Streue("Pflanzen", "Trockengras", 30, new Rect(-22f, -22f, 44f, 44f), 0.2f);
            Streue("Pflanzen", "Kraut", 12, new Rect(-22f, -22f, 44f, 44f), 0.3f);

            // ---------------------------------------------------------------- Tiere
            Herde("Rentier", 5, new Vector3(-3f, 0, 9.5f), 3.5f, 0.6f, new[] { "Stehen", "Fressen", "Fressen" });
            Herde("Wildpferd", 3, new Vector3(0f, 0, -14f), 4f, 0.8f, new[] { "Stehen", "Fressen", "Fressen" });
            Herde("Hirsch", 2, new Vector3(9.5f, 0, 12f), 2.5f, 0.6f, new[] { "Stehen", "Fressen" });
            Herde("Wildschwein", 2, new Vector3(-8f, 0, 12.5f), 2.5f, 0.5f, new[] { "Stehen", "Fressen", "Fressen" });
            Herde("Mammut", 1, new Vector3(10f, 0, -2f), 3f, 0.35f, new[] { "Stehen", "Fressen" });
            Herde("Mammut_Kalb", 1, new Vector3(10f, 0, -2f), 3f, 0.4f, new[] { "Stehen", "Fressen" });
            Herde("Wolf", 2, new Vector3(-17.5f, 0, -3f), 3f, 0.7f, new[] { "Stehen", "Liegen", "Stehen" });
            Herde("Hase", 2, felder[0], 2.8f, 0.9f, new[] { "Stehen", "Fressen" }, 1f, 4f);
            Herde("Hase", 2, felder[1], 2.8f, 0.9f, new[] { "Stehen", "Fressen" }, 1f, 4f);
            Herde("Gans", 3, new Vector3(-8f, 0, 5.5f), 2f, 0.35f, new[] { "Stehen" });
            Herde("Hund", 1, new Vector3(1.5f, 0, -2.2f), 2.5f, 0.7f, new[] { "Stehen", "Liegen" });
            for (int i = 0; i < 2; i++)
            {
                var ente = Figur("Tiere", "Ente", Kreis(see, 1.5f, i * 180f + 30f), Zufall() * 360f, tiere);
                if (ente == null) continue;
                var p = ente.transform.position; p.y = wasserHoehe; ente.transform.position = p;
                var s = ente.AddComponent<Streuner>();
                s.Mitte = new Vector3(see.x, wasserHoehe, see.z); s.Radius = seeR * 0.6f; s.Tempo = 0.25f; s.Ruhe = new[] { "Stehen" }; s.Gehen = "Laufen";
                s.RuheMin = 2f; s.RuheMax = 5f; s.Drehen = 90f; s.Seed = ++seedZaehler;
            }
            {
                var adler = Figur("Tiere", "Steinadler", new Vector3(6f, 7f, -4f), 0f, tiere);
                if (adler != null)
                {
                    var s = adler.AddComponent<Streuner>();
                    s.Mitte = new Vector3(0, 0, 0); s.Radius = 15f; s.Hoehe = 7f; s.Tempo = 2.4f; s.Ruhe = new[] { "Fliegen" }; s.Gehen = "Fliegen";
                    s.Drehen = 45f; s.Seed = ++seedZaehler;
                }
            }

            // ---------------------------------------------------------------- Menschen: Sammler und Lagerleben
            var ablage = new Vector3(1.3f, 0, 1.0f);
            var sammler = new (string name, int feld, float tempo)[]
            {
                ("Frau_01", 0, 0.5f), ("Frau_01", 1, 0.5f), ("Mann_01", 2, 0.52f), ("Teen_W", 1, 0.48f), ("Kind_M", 0, 0.42f),
            };
            for (int i = 0; i < sammler.Length; i++)
            {
                var start = Kreis(feuer, 1.8f, 20f + i * 60f);
                var fig = Figur("Menschen", sammler[i].name, start, 20f + i * 60f, menschen);
                if (fig == null) continue;
                var s = fig.AddComponent<Sammler>();
                s.Straeucher = straeucher[sammler[i].feld].ToArray();
                s.Lager = ablage; s.Tempo = sammler[i].tempo; s.SammelDauer = 3.5f + 1.5f * Zufall(); s.Pause = 1f + Zufall();
                s.Seed = ++seedZaehler;
                s.Korb = Korb(fig);
            }
            Steht("Alt_M", new Vector3(-1.3f, 0, 0.9f), feuer, "Stehen");
            Steht("Frau_02", new Vector3(0.95f, 0, -1.15f), feuer, "Knien");
            Steht("Kleinkind_W", new Vector3(1.5f, 0, -0.7f), feuer, "Stehen");
            Streift("Kind_W", new Vector3(-2.6f, 0, -1.6f), 2.2f, 0.45f, new[] { "Stehen", "Springen" }, 1f, 3f);
            Streift("Mann_02", new Vector3(3.2f, 0, -1.0f), 1.8f, 0.45f, new[] { "Stehen", "Tragen" }, 2f, 5f);

            // ---------------------------------------------------------------- Licht und Kamera
            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.70f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.35f, 0.22f);

            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.70f, 0.90f);
            cam.transform.position = new Vector3(-9f, 7.5f, -12f);
            cam.transform.LookAt(new Vector3(0.5f, 0.3f, 1.5f));
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 300f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Landschaft] Sammel-Testszene erzeugt: {ScenePath} ({welt.childCount} Weltobjekte, {tiere.childCount} Tiere, {menschen.childCount} Menschen). Play drücken.");
            Selection.activeGameObject = root;
        }

        // ------------------------------------------------------------------ Helfer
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

        static GameObject Instanz(LandschaftSzene.Model m, Transform parent, Vector3 pos, float yaw, float scale)
        {
            var src = m.Variants[1] ?? m.Single ?? m.Variants.FirstOrDefault(v => v != null);
            if (src == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = m.Name;
            inst.transform.SetParent(parent);
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0, yaw, 0);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        /// <summary>Ein Weltobjekt an fester Stelle (Sommer-Variante). Mit pruefen: nur, wenn der Platz frei ist.</summary>
        static GameObject Setze(string group, string prefix, Vector3 pos, float yaw, float scale = 1f, bool pruefen = false)
        {
            var m = Modell(group, prefix);
            if (m == null) { Debug.LogWarning($"[Landschaft] Sammeltest: kein Modell {group}/{prefix}*"); return null; }
            float r = Mathf.Max(0.15f, m.Width * 0.45f * scale);
            if (pruefen && (belegt.Any(q => Vector3.Distance(q.p, pos) < q.r + r) || sperre.Any(q => Vector3.Distance(q.p, pos) < q.r))) return null;
            var inst = Instanz(m, welt, pos, yaw, scale);
            if (inst == null) return null;
            inst.isStatic = true;
            belegt.Add((pos, r));
            return inst;
        }

        /// <summary>Zufällig in einem Rechteck verteilen, ohne Überlappung und nicht in den Sperrkreisen (Lager, See).</summary>
        static void Streue(string group, string prefix, int count, Rect area, float rf)
        {
            int done = 0, tries = 0;
            while (done < count && tries++ < count * 60)
            {
                var m = Modell(group, prefix); if (m == null) return;
                var p = new Vector3(area.xMin + Zufall() * area.width, 0, area.yMin + Zufall() * area.height);
                float scale = 0.9f + 0.2f * Zufall();
                float r = Mathf.Max(0.12f, m.Width * rf * scale);
                if (belegt.Any(q => Vector3.Distance(q.p, p) < q.r + r)) continue;
                if (sperre.Any(q => Vector3.Distance(q.p, p) < q.r)) continue;
                var inst = Instanz(m, welt, p, Zufall() * 360f, scale);
                if (inst == null) return;
                inst.isStatic = true;
                belegt.Add((p, r));
                done++;
            }
        }

        /// <summary>Animierte Figur: Prefab-Instanz mit Animator und ClipSpieler (Clips aus der FBX).</summary>
        static GameObject Figur(string group, string name, Vector3 pos, float yaw, Transform parent)
        {
            var m = models.FirstOrDefault(x => x.Group == group && x.Name == name);
            if (m == null) { Debug.LogWarning($"[Landschaft] Sammeltest: Figur {group}/{name} fehlt"); return null; }
            var src = m.Single ?? m.Variants[1];
            var inst = Instanz(m, parent, pos, yaw, 1f);
            if (inst == null) return null;
            inst.isStatic = false;
            var path = AssetDatabase.GetAssetPath(src);
            var clips = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<AnimationClip>().ToArray();
            if (inst.GetComponent<Animator>() == null) inst.AddComponent<Animator>();
            var cs = inst.AddComponent<ClipSpieler>();
            cs.Clips = clips; cs.Start = "Stehen";
            return inst;
        }

        static void Herde(string name, int count, Vector3 mitte, float radius, float tempo, string[] ruhe, float ruheMin = 2f, float ruheMax = 6f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Kreis(mitte, radius * 0.7f * Mathf.Sqrt(Zufall()), Zufall() * 360f);
                var fig = Figur("Tiere", name, p, Zufall() * 360f, tiere);
                if (fig == null) return;
                var s = fig.AddComponent<Streuner>();
                s.Mitte = mitte; s.Radius = radius; s.Tempo = tempo; s.Ruhe = ruhe; s.Gehen = "Laufen";
                s.RuheMin = ruheMin; s.RuheMax = ruheMax; s.Seed = ++seedZaehler;
            }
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

        /// <summary>Korb-Steckteil in die linke Hand hängen.</summary>
        static Transform Korb(GameObject fig)
        {
            var m = models.FirstOrDefault(x => x.Group == "Menschen" && x.Name == "Korb");
            if (m == null) return null;
            Transform hand = null;
            foreach (var t in fig.GetComponentsInChildren<Transform>()) if (t.name == "LeftHand") { hand = t; break; }
            if (hand == null) return null;
            var korb = Instanz(m, hand, hand.position, 0f, 1f);
            if (korb == null) return null;
            korb.name = "Korb";
            korb.transform.localPosition = Vector3.zero;
            return korb.transform;
        }
    }
}
