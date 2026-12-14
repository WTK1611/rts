using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die Szene „Erdball (Eiszeit)“ (Wiki: Erdball): die Erde vor 21 000 Jahren als drehbare Kugel mit Radius 64
    /// (1 Einheit = 100 km), dazu Sonne mit Achsneigung, Mond, Sterne, Lufthülle, Wolken und Wetter. Die Farben kommen aus
    /// den Bodenplatten (Boden_*.farben.json), je Klimazone und Jahreszeit.
    /// </summary>
    public static class ErdballSzene
    {
        const string Root = "Assets/Landschaft";
        const string Erde = Root + "/Erde";
        const string MatDir = Root + "/Materialien";
        const string MeshDir = Root + "/Szenen/Erdball";
        public const string ScenePath = Root + "/Szenen/Erdball_Eiszeit.unity";
        static readonly string[] Jz = { "Fruehling", "Sommer", "Herbst", "Winter" };
        static readonly string[] Stufen = { "Dunkel", "Mittel", "Hell" };
        static System.Random rng;
        static float Z() => (float)rng.NextDouble();

        [MenuItem("Landschaft/Erdball (Eiszeit) bauen")]
        public static void BuildMenu() => Build();

        public static void Build(float radius = 64f, int aufloesung = 256)
        {
            rng = new System.Random(21000);
            Ordner(MeshDir); Ordner(MatDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null; RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.045f, 0.05f, 0.075f);

            // Sonne
            var sonneGo = new GameObject("Sonne"); var sonne = sonneGo.AddComponent<Light>();
            sonne.type = LightType.Directional; sonne.intensity = 1.3f; sonne.color = new Color(1f, 0.97f, 0.9f); sonne.shadows = LightShadows.None;
            RenderSettings.sun = sonne;

            // Jahreszeiten (vorhandener Jahresverlauf als Uhr)
            var jahrGo = new GameObject("Jahresverlauf"); var jahr = jahrGo.AddComponent<Jahresverlauf>();
            jahr.JahreszeitDauer = 45f; jahr.Jahreszeit = 0;

            // Erdball
            var erdeGo = new GameObject("Erdball"); var erde = erdeGo.AddComponent<Erdball>();
            erdeGo.SetActive(false);
            erde.Daten = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Erde_Eiszeit.bytes");
            erde.Fluesse = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Erde_Eiszeit_Fluesse.json");
            erde.Seen = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Erde_Eiszeit_Seen.json");
            erde.Namen = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Erde_Eiszeit_Namen.json");
            // Flicken: die Wanderkarte Frankreich (2,5 km je Feld) liegt fein auf der Kugel
            erde.FlickenDaten = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Erdball_Flicken_Frankreich.bytes");
            erde.FlickenInfo = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Erdball_Flicken_Frankreich.json");
            erde.Radius = radius; erde.Aufloesung = aufloesung; erde.Jahr = jahr;
            erde.Farben = Palette();
            erde.Boden = Mat("Erdball_Boden", "Landschaft/Vertexfarbe", Color.white);
            erde.Meer = MeerMat();
            erde.Lufthuelle = Mat("Erdball_Lufthuelle", "Landschaft/Atmosphaere", new Color(0.35f, 0.62f, 1f));
            erde.Markierung = Mat("Erdball_Feuer", "Landschaft/Himmel", new Color(1f, 0.55f, 0.15f));
            erde.Stein = Lit("Erdball_Steinmal", new Color(0.62f, 0.60f, 0.66f));
            erde.KuestenLinie = Mat("Erdball_Kueste", "Landschaft/Himmel", new Color(0.96f, 0.95f, 0.88f));

            // Himmel: Sonnenscheibe, Mond, Sterne
            var himmelGo = new GameObject("Himmel"); var himmel = himmelGo.AddComponent<ErdballHimmel>();
            himmel.Erde = erde; himmel.Jahr = jahr; himmel.Sonne = sonne;
            himmel.SonnenScheibe = Objekt("Sonne_Scheibe", Scheibe("Erdball_Sonne", 34f, 16), Mat("Erdball_Sonne", "Landschaft/Himmel", new Color(1f, 0.95f, 0.75f)), himmelGo.transform).transform;
            himmel.Mond = Objekt("Mond", MondMesh(radius * 0.27f), Lit("Erdball_Mond", new Color(0.70f, 0.70f, 0.68f)), himmelGo.transform).transform;
            himmel.MondAbstand = radius * 4.2f; himmel.SonnenAbstand = 1500f;
            var sterne = Objekt("Sterne", SterneMesh(1900f, 2600, false), Mat("Erdball_Stern", "Landschaft/Himmel", new Color(0.95f, 0.95f, 1f)), himmelGo.transform);
            Objekt("Milchstrasse", SterneMesh(1950f, 5000, true), Mat("Erdball_Milchstrasse", "Landschaft/Himmel", new Color(0.42f, 0.45f, 0.58f)), sterne.transform);
            himmel.Sterne = sterne.transform;

            // Wetter (dreht mit der Erde)
            var wetterGo = new GameObject("Wetter"); wetterGo.transform.SetParent(erdeGo.transform, false);
            var wetter = wetterGo.AddComponent<ErdballWetter>();
            wetter.Erde = erde; wetter.Himmel = himmel;
            wetter.Formen = WolkenFormen(4);
            wetter.Regen = Striche("Erdball_Regen", 16, false); wetter.Schnee = Striche("Erdball_Schnee", 40, true); wetter.Blitz = BlitzMesh();
            wetter.Hell = LandschaftSzene.Mat("Wolke", new Color(0.97f, 0.97f, 0.99f));
            wetter.Dunkel = Lit("Erdball_Wolke_Dunkel", new Color(0.70f, 0.72f, 0.76f));
            wetter.RegenMat = Mat("Erdball_Regen", "Landschaft/Himmel", new Color(0.62f, 0.72f, 0.86f));
            wetter.SchneeMat = Mat("Erdball_Schnee", "Landschaft/Himmel", new Color(0.96f, 0.97f, 1f));
            wetter.BlitzMat = Mat("Erdball_Blitz", "Landschaft/Himmel", new Color(1f, 1f, 0.88f));
            var blitzGo = new GameObject("Blitzlicht"); blitzGo.transform.SetParent(wetterGo.transform, false);
            var bl = blitzGo.AddComponent<Light>(); bl.type = LightType.Point; bl.range = radius * 0.2f; bl.intensity = 0f; bl.color = new Color(0.85f, 0.9f, 1f);
            wetter.Blitzlicht = bl;
            erdeGo.SetActive(true);

            // Kamera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.004f, 0.006f, 0.018f);
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 4200f; cam.fieldOfView = 40f;
            camGo.AddComponent<AudioListener>();
            var k = camGo.AddComponent<ErdballKamera>(); k.Erde = erde; k.Himmel = himmel; k.Wetter = wetter; k.Jahr = jahr;
            k.Abstand = radius * 1.3f; k.MinAbstand = radius * 1.09f; k.MaxAbstand = radius * 8f; k.Breite = 47f; k.Laenge = 1.5f;   // Start über Frankreich (Flicken)
            himmel.Stelle(); k.Stelle();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ZoomketteEditor.InBuildListe();
            AssetDatabase.SaveAssets();
            Debug.Log($"Erdball-Szene erzeugt: {ScenePath}, Flüsse {erde.AnzahlFluesse}, Seen {erde.AnzahlSeen}, Orte {erde.Orte.Count}");
        }

        // ------------------------------------------------------------------ Farben aus den Bodenplatten
        public static Color[] Palette()
        {
            var meta = File.ReadAllText(Erde + "/Erde_Eiszeit.json");
            var farben = new Color[Erdball.Zonen * 12];
            foreach (Match m in Regex.Matches(meta, "\"code\":\\s*(\\d+),\\s*\"name\":\\s*\"[^\"]*\",\\s*\"platte\":\\s*\"(\\w+)\""))
            {
                int code = int.Parse(m.Groups[1].Value); string platte = m.Groups[2].Value;
                for (int s = 0; s < 4; s++)
                {
                    var pfad = $"{Root}/Boden/Boden_{platte}_{Jz[s]}.farben.json";
                    var text = File.Exists(pfad) ? File.ReadAllText(pfad) : "";
                    for (int st = 0; st < 3; st++)
                    {
                        var f = Regex.Match(text, $"\"Boden_{platte}_{Stufen[st]}\"\\s*:\\s*\\{{\\s*\"srgb\"\\s*:\\s*\\[\\s*([\\d.]+),\\s*([\\d.]+),\\s*([\\d.]+)");
                        var c = f.Success ? new Color(F(f.Groups[1].Value), F(f.Groups[2].Value), F(f.Groups[3].Value)) : Color.magenta;
                        if (!f.Success) Debug.LogWarning($"Erdball: Farbe fehlt {pfad} {Stufen[st]}");
                        farben[code * 12 + s * 3 + st] = c;
                    }
                }
            }
            // Meeresgrund: Wasserplatte im Sommer, nach Tiefe abgedunkelt (Dunkel = Tiefsee, Hell = Schelf)
            for (int s = 0; s < 4; s++)
            {
                farben[s * 3 + 0] = farben[1 * 3 + 0] * 0.45f; farben[s * 3 + 1] = farben[1 * 3 + 1] * 0.62f; farben[s * 3 + 2] = farben[1 * 3 + 2] * 0.85f;
                for (int st = 0; st < 3; st++) farben[s * 3 + st].a = 1f;
            }
            return farben;
        }
        static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ Materialien
        internal static Material Mat(string name, string shader, Color c)
        {
            var path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find(shader) ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null) { m = new Material(sh) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.shader = sh; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Material Lit(string name, Color c)
        {
            var m = LandschaftSzene.Mat(name, c);
            m.SetColor("_BaseColor", c); m.color = c; EditorUtility.SetDirty(m);
            return m;
        }

        static Material MeerMat()
        {
            var c = new Color(0.07f, 0.36f, 0.60f, 0.62f);
            var m = Lit("Erdball_Meer", c);
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.82f);
            m.SetColor("_BaseColor", c); m.color = c; EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ Meshes
        static Mesh Speichere(Mesh m, string name)
        {
            string path = MeshDir + "/" + name + ".asset";
            var alt = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (alt != null) { alt.Clear(); EditorUtility.CopySerialized(m, alt); EditorUtility.SetDirty(alt); return alt; }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameObject Objekt(string name, Mesh mesh, Material mat, Transform eltern)
        {
            var go = new GameObject(name); go.transform.SetParent(eltern, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go;
        }

        static Mesh Scheibe(string name, float radius, int ecken)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int s = 0; s < ecken; s++)
            {
                float a0 = s * Mathf.PI * 2f / ecken, a1 = (s + 1) * Mathf.PI * 2f / ecken; int k = v.Count;
                v.Add(Vector3.zero); v.Add(new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * radius); v.Add(new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius);
                t.Add(k); t.Add(k + 2); t.Add(k + 1);   // Vorderseite nach −z
            }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return Speichere(m, name);
        }

        /// <summary>Low-Poly-Mond: Icosphere mit Dellen (Krater), flach schattiert.</summary>
        static Mesh MondMesh(float radius)
        {
            var v = new List<Vector3>(); var t = new List<int>(); Erdball.Kugel(v, t, 2);
            var krater = new List<Vector3>(); for (int i = 0; i < 14; i++) krater.Add(Random3().normalized);
            for (int i = 0; i < v.Count; i++)
            {
                float r = 1f + (Z() - 0.5f) * 0.05f;
                foreach (var k in krater) { float d = Vector3.Angle(v[i], k); if (d < 16f) r -= 0.05f * (1f - d / 16f); }
                v[i] *= radius * r;
            }
            var fv = new List<Vector3>(); var ft = new List<int>();
            for (int i = 0; i < t.Count; i++) { fv.Add(v[t[i]]); ft.Add(i); }
            var m = new Mesh { name = "Erdball_Mond" }; m.SetVertices(fv); m.SetTriangles(ft, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return Speichere(m, "Erdball_Mond");
        }
        static Vector3 Random3() => new Vector3(Z() * 2f - 1f, Z() * 2f - 1f, Z() * 2f - 1f);

        /// <summary>Sterne als kleine Dreiecke an einer fernen Schale (nach innen gewandt); Milchstraße als Band schwacher Sterne.</summary>
        static Mesh SterneMesh(float radius, int anzahl, bool band)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            var bandAchse = Quaternion.Euler(62f, 0f, 30f) * Vector3.up;
            for (int i = 0; i < anzahl; i++)
            {
                Vector3 d;
                if (band)
                {
                    var q = Random3(); d = (q - bandAchse * Vector3.Dot(q, bandAchse)).normalized;
                    float abw = (Z() + Z() + Z() - 1.5f) * 0.22f; d = (d + bandAchse * abw).normalized;
                }
                else { do d = Random3(); while (d.sqrMagnitude > 1f || d.sqrMagnitude < 0.01f); d.Normalize(); }
                var u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(d, u);
                float g = band ? 1.2f + 1.4f * Z() : (Z() < 0.06f ? 4.5f + 3f * Z() : 1.4f + 2f * Z() * Z());
                Vector3 c = d * radius, p0 = c + u * g, p1 = c + (u * -0.5f + w * 0.87f) * g, p2 = c + (u * -0.5f - w * 0.87f) * g;
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), c) > 0f) { var x = p1; p1 = p2; p2 = x; }
                int k = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
            string name = band ? "Erdball_Milchstrasse" : "Erdball_Sterne";
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, Vector3.one * radius * 2.2f);
            return Speichere(m, name);
        }

        /// <summary>Wolkenformen wie in der Sammel-Testszene: abgeflachte Icosphere-Klumpen mit flacher Unterseite.</summary>
        static Mesh[] WolkenFormen(int anzahl)
        {
            var formen = new Mesh[anzahl];
            for (int f = 0; f < anzahl; f++)
            {
                var verts = new List<Vector3>(); var tris = new List<int>();
                var iv = new List<Vector3>(); var it = new List<int>(); Erdball.Kugel(iv, it, 1);
                int klumpen = 6 + rng.Next(5);
                for (int k = 0; k < klumpen; k++)
                {
                    float r = 0.5f + 0.55f * Z();
                    var c = new Vector3((Z() - 0.5f) * 3.6f, r * 0.12f, (Z() - 0.5f) * 2.6f);
                    var s = new Vector3(r, r * 0.32f, r * 0.9f);
                    for (int i = 0; i < it.Count; i += 3)
                    {
                        Vector3 p0 = c + Vector3.Scale(iv[it[i]], s), p1 = c + Vector3.Scale(iv[it[i + 1]], s), p2 = c + Vector3.Scale(iv[it[i + 2]], s);
                        p0.y = Mathf.Max(p0.y, 0f); p1.y = Mathf.Max(p1.y, 0f); p2.y = Mathf.Max(p2.y, 0f);
                        if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), (p0 + p1 + p2) / 3f - c) < 0f) { var q = p1; p1 = p2; p2 = q; }
                        int n = verts.Count; verts.Add(p0); verts.Add(p1); verts.Add(p2); tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
                    }
                }
                var mesh = new Mesh { name = "Erdball_Wolke_" + f, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                formen[f] = Speichere(mesh, "Erdball_Wolke_" + f);
            }
            return formen;
        }

        /// <summary>Regenstriche (oder Schneeflocken) unter der Wolke, von y = 0 bis y = −1 (das Wetter streckt sie bis zum Boden).</summary>
        static Mesh Striche(string name, int anzahl, bool schnee)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k, k + 2, k + 1, k, k + 3, k + 2 });   // beidseitig
            }
            for (int i = 0; i < anzahl; i++)
            {
                var p = new Vector3((Z() - 0.5f) * 3f, 0f, (Z() - 0.5f) * 2f);
                if (schnee)
                {
                    float y = -Z(), g = 0.07f;
                    Quad(p + new Vector3(-g, y, 0), p + new Vector3(0, y + g, 0), p + new Vector3(g, y, 0), p + new Vector3(0, y - g, 0));
                    Quad(p + new Vector3(0, y, -g), p + new Vector3(0, y + g, 0), p + new Vector3(0, y, g), p + new Vector3(0, y - g, 0));
                }
                else
                {
                    float b = 0.012f, oben = -Z() * 0.3f, unten = -1f;
                    Quad(p + new Vector3(-b, oben, 0), p + new Vector3(b, oben, 0), p + new Vector3(b, unten, 0), p + new Vector3(-b, unten, 0));
                    Quad(p + new Vector3(0, oben, -b), p + new Vector3(0, oben, b), p + new Vector3(0, unten, b), p + new Vector3(0, unten, -b));
                }
            }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return Speichere(m, name);
        }

        static Mesh BlitzMesh()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            var p = new Vector3(0.3f, 0f, 0f); float b = 0.05f;
            for (int i = 0; i < 6; i++)
            {
                var q = new Vector3(p.x + (Z() - 0.5f) * 0.5f, -(i + 1) / 6f, p.z + (Z() - 0.5f) * 0.3f);
                int k = v.Count; v.Add(p + Vector3.left * b); v.Add(p + Vector3.right * b); v.Add(q + Vector3.right * b); v.Add(q + Vector3.left * b);
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3, k, k + 2, k + 1, k, k + 3, k + 2 });
                p = q;
            }
            var m = new Mesh { name = "Erdball_Blitz" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return Speichere(m, "Erdball_Blitz");
        }

        static void Ordner(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Ordner(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
