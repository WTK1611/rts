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
    /// Baut die Schauszene "Landschaft": alle Low-Poly-Modelle aus Assets/Landschaft,
    /// je Modell eine Reihe, je Jahreszeit eine Spalte, dazu Boden, Sonne, Kamera,
    /// ein Mensch-Platzhalter (0,68) für den Maßstab und eine gemischte Probelandschaft.
    /// Läuft beim ersten Öffnen des Projekts von selbst, danach über das Menü "Landschaft".
    /// </summary>
    [InitializeOnLoad]
    public static class LandschaftSzene
    {
        const string Root = "Assets/Landschaft";
        const string SceneDir = Root + "/Szenen";
        const string MatDir = Root + "/Materialien";
        public const string ScenePath = SceneDir + "/Landschaft.unity";
        const string ListPath = SceneDir + "/Landschaft.modelle.txt";   // womit die Szene gebaut wurde

        static readonly string[] Seasons = { "Fruehling", "Sommer", "Herbst", "Winter" };
        static readonly string[] SeasonLabels = { "Frühling", "Sommer", "Herbst", "Winter" };
        static readonly Color[] Ground =
        {
            new Color(0.62f, 0.78f, 0.40f), new Color(0.70f, 0.78f, 0.46f),
            new Color(0.72f, 0.64f, 0.32f), new Color(0.93f, 0.95f, 0.97f),
        };

        /// <summary>Menschen: je Altersklasse eine Reihe, Mann (Junge) links, Frau (Mädchen) rechts.</summary>
        static readonly (string label, string m, string w)[] Ages =
        {
            ("Baby", "Baby_M", "Baby_W"), ("Kleinkind", "Kleinkind_M", "Kleinkind_W"), ("Kind", "Kind_M", "Kind_W"),
            ("Teen", "Teen_M", "Teen_W"), ("Erwachsen", "Mann_01", "Frau_01"), ("Mittleres Alter", "Mann_02", "Frau_02"),
            ("Reif", "Mann_03", "Frau_03"), ("Alt", "Alt_M", "Alt_W"),
        };

        const float ColumnGap = 1.0f;   // Abstand zwischen den Jahreszeiten (zusätzlich zur Modellbreite)
        const float RowGap = 1.5f;      // Abstand zwischen den Reihen
        const float GroupGap = 2.0f;    // Abstand zwischen den Gruppen (Platz für die Überschrift)

        /// <summary>Reihenfolge der Gruppen in der Szene; unbekannte Ordner kommen ans Ende.</summary>
        static int GroupOrder(string group)
        {
            switch (group)
            {
                case "Baeume": return 0;
                case "Totholz": return 1;
                case "Pflanzen": return 2;
                case "Steine": return 3;
                case "Wasser": return 4;
                case "Lager": return 5;
                case "Tiere": return 6;
                case "Menschen": return 7;
                case "Gegenstaende": return 8;
                case "Heilig": return 9;
                case "Boden": return 10;
                default: return 50;
            }
        }

        static string GroupTitle(string group)
        {
            switch (group)
            {
                case "Baeume": return "Bäume";
                case "Totholz": return "Totholz";
                case "Pflanzen": return "Pflanzen";
                case "Steine": return "Steine und Felsen";
                case "Wasser": return "Wasser, Fische, Geysir";
                case "Lager": return "Lager und Bauten";
                case "Tiere": return "Tiere";
                case "Menschen": return "Menschen (nach Alter, Mann und Frau nebeneinander) und Steckteile";
                case "Gegenstaende": return "Gegenstände: Werkzeuge, Waffen, Rohstoffe";
                case "Heilig": return "Heilige Orte";
                case "Boden": return "Bodenplatten (1 × 1 Kachel, nahtlos)";
                default: return group;
            }
        }

        static LandschaftSzene()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (SessionState.GetBool("Landschaft.szeneGeprueft", false)) return;
                SessionState.SetBool("Landschaft.szeneGeprueft", true);
                var models = FindModels();
                if (models.Count == 0) return;
                if (File.Exists(ScenePath) && File.Exists(ListPath) && File.ReadAllText(ListPath) == ModelList(models)) return;
                Debug.Log(File.Exists(ScenePath)
                    ? "[Landschaft] Modelle haben sich geändert: Schauszene wird neu gebaut ..."
                    : "[Landschaft] Erstes Öffnen: Schauszene wird erzeugt ...");
                Build(true);
            };
        }

        /// <summary>
        /// Neue oder geänderte FBX unter Assets/Landschaft: Schauszene nach dem Import neu bauen,
        /// damit frisch kopierte Modelle (sync-landschaft.sh) ohne Menüklick erscheinen.
        /// </summary>
        class ModelWatcher : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                bool hit = false;
                foreach (var p in imported)
                    if (p.StartsWith(Root + "/") && p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) { hit = true; break; }
                if (!hit) foreach (var p in deleted)
                    if (p.StartsWith(Root + "/") && p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) { hit = true; break; }
                if (!hit || Application.isBatchMode || !File.Exists(ScenePath)) return;
                if (SessionState.GetBool("Landschaft.rebuildPending", false)) return;
                SessionState.SetBool("Landschaft.rebuildPending", true);
                EditorApplication.delayCall += () =>
                {
                    SessionState.SetBool("Landschaft.rebuildPending", false);
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    Debug.Log("[Landschaft] Neue Modelle importiert: Schauszene wird neu gebaut ...");
                    Build(true);
                };
            }
        }

        [MenuItem("Landschaft/Schauszene erzeugen (neu)", priority = 1)]
        public static void BuildMenu() => Build(true);

        [MenuItem("Landschaft/Schauszene öffnen", priority = 2)]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) { Build(true); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        // ------------------------------------------------------------------ Modelle finden
        /// <summary>Ein Modell mit seinen Jahreszeiten-Varianten, z. B. Baeume/Nadelbaum_01.</summary>
        internal class Model
        {
            public string Group;                       // Unterordner, z. B. "Baeume"
            public string Name;                        // z. B. "Nadelbaum_01"
            public readonly GameObject[] Variants = new GameObject[4];
            public GameObject Single;                  // Modell ohne Jahreszeiten
            public float Width, Height;
        }

        internal static List<Model> FindModels()
        {
            var byKey = new Dictionary<string, Model>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) continue;
                var file = Path.GetFileNameWithoutExtension(path);
                var group = Path.GetFileName(Path.GetDirectoryName(path));
                int season = -1; var name = file;
                for (int s = 0; s < Seasons.Length; s++)
                    if (file.EndsWith("_" + Seasons[s])) { season = s; name = file.Substring(0, file.Length - Seasons[s].Length - 1); }
                var key = group + "/" + name;
                if (!byKey.TryGetValue(key, out var m)) byKey[key] = m = new Model { Group = group, Name = name };
                if (season >= 0) m.Variants[season] = go; else m.Single = go;
                var b = Bounds(go);
                m.Width = Mathf.Max(m.Width, Mathf.Max(b.size.x, b.size.z));
                m.Height = Mathf.Max(m.Height, b.size.y);
            }
            return byKey.Values.OrderBy(m => m.Group).ThenBy(m => m.Height).ToList();
        }

        /// <summary>Alle Varianten-Namen, sortiert: so merkt sich die Szene, womit sie gebaut wurde.</summary>
        static string ModelList(List<Model> models)
        {
            var names = new List<string>();
            foreach (var m in models)
            {
                if (m.Single != null) names.Add(m.Group + "/" + m.Single.name);
                foreach (var v in m.Variants) if (v != null) names.Add(m.Group + "/" + v.name);
            }
            names.Sort(StringComparer.Ordinal);
            return string.Join("\n", names);
        }

        /// <summary>Ausdehnung des Prefabs im Raum des Wurzelobjekts, über alle Meshes, auch die
        /// geskinnten (Tiere, Menschen) – sonst zählten die als 0 m breit und ihre Felder wurden zu schmal.</summary>
        internal static Bounds Bounds(GameObject go)
        {
            var toRoot = go.transform.worldToLocalMatrix;
            var b = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
            void Add(Mesh mesh, Transform t)
            {
                if (mesh == null) return;
                var mb = mesh.bounds; var m = toRoot * t.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
                    var p = m.MultiplyPoint3x4(c);
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) Add(mf.sharedMesh, mf.transform);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) Add(smr.sharedMesh, smr.transform);
            return b;
        }

        // ------------------------------------------------------------------ Szene bauen
        public static void Build(bool openScene)
        {
            var models = FindModels();
            if (models.Count == 0) { Debug.LogWarning("[Landschaft] Keine FBX-Modelle unter " + Root + " gefunden."); return; }
            Folder(Root); Folder(SceneDir); Folder(MatDir);
            var active = SceneManager.GetActiveScene();
            bool ownScene = active.path == ScenePath;
            if (!ownScene && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rootGo = new GameObject("Landschaft");

            // Reihen: je Modell eine Reihe (nach Gruppe, dann Höhe), vier Spalten für die Jahreszeiten.
            // Die Spaltenbreite richtet sich nach der breitesten Reihe der jeweiligen Gruppe,
            // damit Pilze und Gras nicht so weit auseinanderstehen wie Mammutbäume.
            float colWidth = models.Max(m => m.Width) + ColumnGap;        // breiteste Spalte (Boden, Kamera)
            float z = 0f; float totalDepth = 0f;
            var groups = models.GroupBy(m => m.Group).OrderBy(g => GroupOrder(g.Key)).ThenBy(g => g.Key);
            var rowsGo = new GameObject("Reihen"); rowsGo.transform.SetParent(rootGo.transform);
            foreach (var g in groups)
            {
                float gw = Mathf.Max(1.2f, g.Max(m => m.Width) + ColumnGap);
                var groupGo = new GameObject(g.Key); groupGo.transform.SetParent(rowsGo.transform);
                z += GroupGap * 0.5f; totalDepth += GroupGap * 0.5f;
                Label(groupGo.transform, GroupTitle(g.Key), new Vector3(-gw * 2f, 0.02f, z), 0.7f, new Color(0.15f, 0.12f, 0.08f), TextAnchor.MiddleLeft);
                z += GroupGap * 0.5f; totalDepth += GroupGap * 0.5f;
                var rest = g.ToList();
                if (g.Key == "Menschen")
                {
                    // Altersreihen: Mann in Spalte 2, Frau in Spalte 3; die Steckteile folgen als Raster
                    foreach (var age in Ages)
                    {
                        var mm = rest.FirstOrDefault(m => m.Name == age.m); var mw = age.w == null ? null : rest.FirstOrDefault(m => m.Name == age.w);
                        if (mm == null && mw == null) continue;
                        float depth = 1.2f;
                        var rowGo = new GameObject(age.label); rowGo.transform.SetParent(groupGo.transform);
                        rowGo.transform.position = new Vector3(0, 0, z);
                        Label(rowGo.transform, age.label, new Vector3(-gw * 2.1f, 0.02f, z), 0.45f, Color.black, TextAnchor.MiddleRight);
                        if (mm != null) { Place(mm, rowGo.transform, new Vector3(-0.5f * gw, 0, z)); Tile(rowGo.transform, new Vector3(-0.5f * gw, 0, z), gw, depth, Ground[1], mm.Name); rest.Remove(mm); }
                        if (mw != null) { Place(mw, rowGo.transform, new Vector3(0.5f * gw, 0, z)); Tile(rowGo.transform, new Vector3(0.5f * gw, 0, z), gw, depth, Ground[1], mw.Name); rest.Remove(mw); }
                        z += depth; totalDepth += depth;
                    }
                }
                bool singleOnly = rest.All(m => m.Single != null && m.Variants.All(v => v == null));
                if (singleOnly && rest.Count > 0)
                {
                    // Modelle ohne Jahreszeiten (Tiere, Steckteile, Gegenstände): Raster, vier je Reihe, Name unter jedem
                    for (int i = 0; i < rest.Count; i += 4)
                    {
                        var chunk = rest.Skip(i).Take(4).ToList();
                        float depth = Mathf.Max(0.8f, chunk.Max(m => m.Width) + RowGap);
                        var rowGo = new GameObject(chunk[0].Name + " ..."); rowGo.transform.SetParent(groupGo.transform);
                        rowGo.transform.position = new Vector3(0, 0, z);
                        for (int s = 0; s < chunk.Count; s++)
                        {
                            float x = (s - 1.5f) * gw;
                            Place(chunk[s], rowGo.transform, new Vector3(x, 0, z));
                            Tile(rowGo.transform, new Vector3(x, 0, z), gw, depth, Ground[1], chunk[s].Name);
                            Label(rowGo.transform, chunk[s].Name, new Vector3(x, 0.02f, z - depth * 0.42f), 0.3f, Color.black, TextAnchor.MiddleCenter, gw * 0.92f);
                        }
                        z += depth; totalDepth += depth;
                    }
                    continue;
                }
                foreach (var m in rest)
                {
                    float depth = Mathf.Max(0.8f, m.Width + RowGap);
                    var rowGo = new GameObject(m.Name); rowGo.transform.SetParent(groupGo.transform);
                    rowGo.transform.position = new Vector3(0, 0, z);
                    Label(rowGo.transform, m.Name, new Vector3(-gw * 2.1f, 0.02f, z), 0.45f, Color.black, TextAnchor.MiddleRight);
                    for (int s = 0; s < 4; s++)
                    {
                        float x = (s - 1.5f) * gw;
                        var src = m.Variants[s] ?? m.Single;
                        if (src == null) continue;
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                        inst.name = src.name;
                        inst.transform.SetParent(rowGo.transform);
                        inst.transform.position = new Vector3(x, 0, z);
                        inst.isStatic = true;
                        Tile(rowGo.transform, new Vector3(x, 0, z), gw, depth, Ground[s], m.Name + "_" + Seasons[s]);
                    }
                    z += depth; totalDepth += depth;
                }
            }

            // Spaltentitel vor der ersten Reihe
            for (int s = 0; s < 4; s++)
                Label(rootGo.transform, SeasonLabels[s], new Vector3((s - 1.5f) * colWidth, 0.02f, -RowGap * 0.9f), 0.55f, new Color(0.15f, 0.12f, 0.08f), TextAnchor.MiddleCenter);

            // Boden unter allem
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Boden"; ground.transform.SetParent(rootGo.transform);
            float groundW = colWidth * 2.6f + 16f + colWidth * 4f + 8f, groundD = Mathf.Max(16f, totalDepth) + 16f;
            ground.transform.position = new Vector3((colWidth * 2.6f + 16f - colWidth * 3f) * 0.5f, -0.01f, groundD * 0.5f - 8f);
            ground.transform.localScale = new Vector3(groundW / 10f, 1, groundD / 10f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = Mat("Boden", new Color(0.45f, 0.58f, 0.30f));
            ground.isStatic = true;

            // Mensch-Platzhalter: 0,68 Einheiten hoch (Maßstab); entfällt, sobald die Menschen-Modelle da sind
            if (!models.Any(m => m.Group == "Menschen" && m.Name == "Mann_01"))
            {
            var man = new GameObject("Mensch_0.68"); man.transform.SetParent(rootGo.transform);
            man.transform.position = new Vector3(colWidth * 2.2f, 0, 0);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.transform.SetParent(man.transform); body.transform.localPosition = new Vector3(0, 0.29f, 0);
            body.transform.localScale = new Vector3(0.18f, 0.29f, 0.18f);
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.transform.SetParent(man.transform); head.transform.localPosition = new Vector3(0, 0.62f, 0);
            head.transform.localScale = Vector3.one * 0.14f;
            var skin = Mat("Mensch", new Color(0.85f, 0.55f, 0.35f));
            body.GetComponent<MeshRenderer>().sharedMaterial = skin; head.GetComponent<MeshRenderer>().sharedMaterial = skin;
            Label(man.transform, "Mensch 0,68", new Vector3(0, 0.02f, -0.5f), 0.3f, Color.black, TextAnchor.MiddleCenter);
            }

            // Probelandschaft: alle Elemente gemischt auf einer Fläche rechts der Reihen,
            // jeweils die Sommer-Variante. Große Dinge zuerst, Kleines füllt die Lücken.
            {
                var land = new GameObject("Probelandschaft"); land.transform.SetParent(rootGo.transform);
                float fx = colWidth * 2.6f, fz = 0f, fw = 16f, fd = Mathf.Max(16f, totalDepth);
                var rng = new System.Random(1);
                var placed = new List<(Vector3 p, float r)>();
                // (Gruppe, Namensanfang, Anzahl, Radiusfaktor für den Mindestabstand)
                var wants = new (string group, string prefix, int count, float rf)[]
                {
                    ("Steine",   "Vulkan",     1, 0.50f),
                    ("Baeume",  "Mammutbaum", 3,  0.45f),
                    ("Baeume",  "Nadelbaum", 22, 0.45f),
                    ("Baeume",  "Laubbaum",  18, 0.45f),
                    ("Totholz", "Totbaum",    3, 0.40f),
                    ("Totholz", "Totholz",    6, 0.35f),
                    ("Totholz", "Baumstumpf", 8, 0.45f),
                    ("Pflanzen", "Beerenstrauch", 10, 0.45f),
                    ("Pflanzen", "Busch",      8, 0.45f),
                    ("Pflanzen", "Kraut",     14, 0.35f),
                    ("Pflanzen", "Pilze",     12, 0.30f),
                    ("Pflanzen", "Gras",      70, 0.25f),
                    ("Steine",   "Felsplateau", 2, 0.45f),
                    ("Steine",   "Fels",       4, 0.45f),
                    ("Steine",   "Feuerstein", 1, 0.45f),
                    ("Steine",   "Stein",     12, 0.40f),
                    ("Steine",   "Kiesel",    10, 0.30f),
                    ("Wasser",   "Wasserflaeche_04", 1, 0.50f),
                    ("Wasser",   "Geysir_01",  1, 0.50f),
                    ("Wasser",   "Wasserfall", 1, 0.50f),
                    ("Lager",    "Lagerfeuer", 1, 0.50f),
                    ("Lager",    "Zelt",       3, 0.50f),
                    ("Lager",    "Totem_02",   1, 0.50f),
                    ("Lager",    "Holzstapel", 1, 0.50f),
                    ("Lager",    "Trockengestell", 1, 0.50f),
                    ("Heilig",   "Steinkreis", 1, 0.50f),
                    ("Heilig",   "Monolith",   1, 0.50f),
                    ("Tiere",    "Mammut",     2, 0.50f),
                    ("Tiere",    "Rentier",    4, 0.50f),
                    ("Tiere",    "Hase",       3, 0.50f),
                    ("Tiere",    "Wolf",       2, 0.50f),
                    ("Tiere",    "Steinadler", 1, 0.50f),
                    ("Menschen", "Mann_01",    2, 0.50f),
                    ("Menschen", "Frau_01",    2, 0.50f),
                    ("Menschen", "Kind_",      2, 0.50f),
                    ("Menschen", "Alt_",       1, 0.50f),
                    ("Gegenstaende", "Beerenkorb", 1, 0.50f),
                    ("Gegenstaende", "Fellbuendel", 1, 0.50f),
                    ("Pflanzen", "Trockengras", 10, 0.25f),
                    ("Pflanzen", "Schilf",     6, 0.30f),
                    ("Pflanzen", "Farn",       6, 0.30f),
                };
                foreach (var w in wants)
                {
                    var pool = models.Where(m => m.Group == w.group && m.Name.StartsWith(w.prefix)).ToList();
                    if (pool.Count == 0) continue;
                    int done = 0, tries = 0;
                    while (done < w.count && tries++ < 400)
                    {
                        var m = pool[rng.Next(pool.Count)];
                        var src = m.Variants[1] ?? m.Single; if (src == null) continue;
                        var p = new Vector3(fx + (float)rng.NextDouble() * fw, 0, fz + (float)rng.NextDouble() * fd);
                        float r = Mathf.Max(0.12f, m.Width * w.rf);
                        if (placed.Any(q => Vector3.Distance(q.p, p) < q.r + r)) continue;
                        placed.Add((p, r));
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                        inst.name = src.name;
                        inst.transform.SetParent(land.transform);
                        inst.transform.position = p;
                        inst.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                        inst.transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.2f);
                        inst.isStatic = true;
                        done++;
                    }
                }
                // Für Gruppen, die oben gar nicht genannt sind (neue Ordner): je zwei Stück verteilen
                foreach (var m in models.Where(m => !wants.Any(w => w.group == m.Group)))
                {
                    var src = m.Variants[1] ?? m.Single; if (src == null) continue;
                    for (int k = 0, tries = 0; k < 2 && tries < 200; tries++)
                    {
                        var p = new Vector3(fx + (float)rng.NextDouble() * fw, 0, fz + (float)rng.NextDouble() * fd);
                        float r = Mathf.Max(0.12f, m.Width * 0.45f);
                        if (placed.Any(q => Vector3.Distance(q.p, p) < q.r + r)) continue;
                        placed.Add((p, r));
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                        inst.name = src.name;
                        inst.transform.SetParent(land.transform);
                        inst.transform.position = p;
                        inst.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                        inst.isStatic = true;
                        k++;
                    }
                }
                Label(land.transform, "Probelandschaft", new Vector3(fx + fw * 0.5f, 0.02f, fz - RowGap * 0.9f), 0.55f, new Color(0.15f, 0.12f, 0.08f), TextAnchor.MiddleCenter);
            }

            // Sonne
            var sun = new GameObject("Sonne").AddComponent<Light>();
            sun.transform.SetParent(rootGo.transform);
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.70f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.35f, 0.22f);

            // Kamera: schräg von vorn auf alle Reihen
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.70f, 0.90f);
            float maxH = models.Max(m => m.Height);
            var center = new Vector3(colWidth * 0.8f, maxH * 0.35f, totalDepth * 0.45f);
            float dist = Mathf.Max(colWidth * 6f, totalDepth) * 0.9f + maxH;
            cam.transform.position = center + new Vector3(-0.55f, 0.6f, -0.75f).normalized * dist;
            cam.transform.LookAt(center);
            cam.fieldOfView = 45f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 500f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            LandschaftModelleBauer.Build();   // Katalog für den FBX-Umschalter im Spiel mitführen
            File.WriteAllText(ListPath, ModelList(models));
            AssetDatabase.ImportAsset(ListPath);
            AssetDatabase.SaveAssets();
            var perGroup = string.Join(", ", models.GroupBy(m => m.Group).OrderBy(g => GroupOrder(g.Key)).Select(g => g.Key + " " + g.Count()));
            Debug.Log($"[Landschaft] Schauszene erzeugt: {ScenePath} ({models.Count} Modelle: {perGroup}; {models.Sum(m => m.Variants.Count(v => v != null) + (m.Single ? 1 : 0))} Varianten)");
            if (openScene) Selection.activeGameObject = rootGo;
        }

        // ------------------------------------------------------------------ Helfer
        /// <summary>Sommer-Variante (sonst das einzige Mesh) als Prefab-Instanz an pos setzen.</summary>
        static GameObject Place(Model m, Transform parent, Vector3 pos)
        {
            var src = m.Variants[1] ?? m.Single ?? m.Variants.FirstOrDefault(v => v != null);
            if (src == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.name = src.name;
            inst.transform.SetParent(parent);
            inst.transform.position = pos;
            inst.isStatic = inst.GetComponentInChildren<SkinnedMeshRenderer>() == null;   // animierte Figuren nicht statisch
            return inst;
        }

        static void Tile(Transform parent, Vector3 pos, float w, float d, Color c, string name)
        {
            var t = GameObject.CreatePrimitive(PrimitiveType.Quad);
            t.name = "Feld_" + name; t.transform.SetParent(parent);
            t.transform.position = pos + new Vector3(0, 0.0f, 0);
            t.transform.rotation = Quaternion.Euler(90f, 0, 0);
            t.transform.localScale = new Vector3(w - 0.05f, d - 0.05f, 1);
            t.GetComponent<MeshRenderer>().sharedMaterial = Mat("Feld_" + ColorUtility.ToHtmlStringRGB(c), c);
            t.isStatic = true;
            UnityEngine.Object.DestroyImmediate(t.GetComponent<Collider>());
        }

        /// <summary>Bodenbeschriftung. Mit maxWidth wird der Text auf die Feldbreite eingepasst:
        /// erst Umbruch an einem Unterstrich (bei sehr langen Namen), dann verkleinern.</summary>
        static void Label(Transform parent, string text, Vector3 pos, float size, Color c, TextAnchor anchor, float maxWidth = 0f)
        {
            var go = new GameObject("Text_" + text); go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90f, 0, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.characterSize = 0.1f; tm.fontSize = Mathf.RoundToInt(size * 100f);
            tm.anchor = anchor; tm.alignment = anchor == TextAnchor.MiddleRight ? TextAlignment.Right : TextAlignment.Center;
            tm.color = c;
            if (maxWidth <= 0f) return;
            var mr = go.GetComponent<MeshRenderer>();
            float w = mr.bounds.size.x;
            if (w <= maxWidth) return;
            if (w > maxWidth * 1.6f)
            {
                // Zu lang zum bloßen Verkleinern: am mittleren Unterstrich umbrechen (Feuerstein_Knolle_01 → zwei Zeilen)
                int best = -1; float bestDist = float.MaxValue;
                for (int i = 1; i < text.Length - 1; i++)
                    if (text[i] == '_' && Mathf.Abs(i - text.Length * 0.5f) < bestDist) { best = i; bestDist = Mathf.Abs(i - text.Length * 0.5f); }
                if (best > 0) { tm.text = text.Substring(0, best) + "\n" + text.Substring(best + 1); w = mr.bounds.size.x; }
            }
            if (w > maxWidth) go.transform.localScale = Vector3.one * (maxWidth / w);
        }

        internal static Material Mat(string name, Color c)
        {
            var path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var pipe = GraphicsSettings.currentRenderPipeline;
            Shader sh = pipe != null ? pipe.defaultShader : Shader.Find("Standard");
            m = new Material(sh) { name = name, color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
