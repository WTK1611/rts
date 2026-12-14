using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Baut die Szene „Wanderkarte Frankreich“: Karte (1 Einheit = 2,5 km), Sonne, Himmel mit Dunst, Jahresverlauf
    /// (ein Jahr = 364 Tage zu je 2,5 s), Stamm im Vézère-Tal und die Spielkamera, eingestellt auf 10 Bildschirmseiten
    /// von Dünkirchen bis zu den Pyrenäen. Das Gelände selbst baut die Komponente <see cref="Wanderkarte"/> beim Laden.
    /// </summary>
    public static class WanderkarteSzene
    {
        const string Root = "Assets/Landschaft";
        const string Erde = Root + "/Erde";
        public const string ScenePath = Root + "/Szenen/Wanderkarte_Frankreich.unity";
        static readonly string[] Jz = { "Fruehling", "Sommer", "Herbst", "Winter" };
        public const float Neigung = 50f, Sichtwinkel = 40f;
        static readonly string[] Leute = { "Mann_01", "Frau_01", "Kind_M", "Frau_02", "Mann_02", "Teen_W", "Alt_W" };

        [MenuItem("Landschaft/Wanderkarte Frankreich bauen")]
        public static void BauenMenue() => Build();

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sonne = new GameObject("Sonne").AddComponent<Light>();
            sonne.type = LightType.Directional; sonne.intensity = 1.15f; sonne.color = new Color(1f, 0.96f, 0.88f);
            sonne.shadows = LightShadows.Soft; sonne.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sonne;
            var himmel = new Material(Shader.Find("Skybox/Procedural")) { name = "Wanderkarte_Himmel" };
            var himmelPfad = Root + "/Materialien/Wanderkarte_Himmel.mat";
            var alt = AssetDatabase.LoadAssetAtPath<Material>(himmelPfad);
            if (alt == null) AssetDatabase.CreateAsset(himmel, himmelPfad); else { alt.shader = himmel.shader; himmel = alt; }
            himmel.SetFloat("_AtmosphereThickness", 0.9f); himmel.SetFloat("_Exposure", 1.2f);
            RenderSettings.skybox = himmel;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.56f, 0.59f, 0.64f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.74f, 0.80f, 0.87f);
            RenderSettings.fogStartDistance = 110f; RenderSettings.fogEndDistance = 420f;

            var jahr = new GameObject("Jahresverlauf").AddComponent<Jahresverlauf>();
            jahr.JahreszeitDauer = 91f * 2.5f; jahr.Jahreszeit = 1; jahr.Laufen = true;

            var karteGo = new GameObject("Wanderkarte");
            karteGo.SetActive(false);
            var karte = karteGo.AddComponent<Wanderkarte>();
            karte.Daten = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Wanderkarte_Frankreich.bytes");
            karte.Info = AssetDatabase.LoadAssetAtPath<TextAsset>(Erde + "/Wanderkarte_Frankreich.json");
            karte.Farben = ErdballSzene.Palette();
            karte.Boden = ErdballSzene.Mat("Wanderkarte_Boden", "Landschaft/Vertexfarbe", Color.white);
            karte.Boden.SetFloat("_Nacht", 0.36f); EditorUtility.SetDirty(karte.Boden);
            karte.Meer = MeerMat();
            karte.Fluss = ErdballSzene.Lit("Wanderkarte_Fluss", new Color(0.24f, 0.55f, 0.82f));
            karte.Fluss.SetFloat("_Smoothness", 0.7f);
            karte.Markierung = ErdballSzene.Mat("Wanderkarte_Feuer", "Landschaft/Himmel", new Color(1f, 0.55f, 0.15f));
            karte.Stein = ErdballSzene.Lit("Wanderkarte_Steinmal", new Color(0.62f, 0.60f, 0.66f));
            karte.KuestenLinie = ErdballSzene.Mat("Wanderkarte_Kueste", "Landschaft/Himmel", new Color(0.96f, 0.95f, 0.88f));
            for (int s = 0; s < 4; s++)
            {
                // die Bäume werden im Spiel je Kachel zusammengefasst (CombineMeshes): das geht nur mit lesbaren Meshes
                foreach (var pfad in new[] { $"{Root}/Baeume/Nadelbaum_01_{Jz[s]}.fbx", $"{Root}/Baeume/Laubbaum_02_{Jz[s]}.fbx" })
                    if (AssetImporter.GetAtPath(pfad) is ModelImporter imp && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
                karte.Nadelbaum[s] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Baeume/Nadelbaum_01_{Jz[s]}.fbx");
                karte.Laubbaum[s] = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Baeume/Laubbaum_02_{Jz[s]}.fbx");
            }
            karteGo.SetActive(true);   // baut Gelände, Flüsse, Bäume, Namen

            // Kamera: 50 Bildschirmseiten von Nord nach Süd (bis 1300 Einheiten = 650 km heraus)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = Sichtwinkel; cam.nearClipPlane = 0.3f; cam.farClipPlane = 6000f; cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            var k = camGo.AddComponent<Spielkamera>();
            var start = new Vector3(karte.Start.x, 0, karte.Start.z); start.y = karte.OberflaecheBei(start);
            var stammGo = new GameObject("Stamm");
            var stamm = stammGo.AddComponent<Wanderstamm>();
            float seite = stamm.NordSuedKm / karte.Km / stamm.Seiten;
            k.Mitte = new Vector3(karte.Breite / 2f, 0, karte.Tiefe / 2f); k.Grenze = Mathf.Max(karte.Breite, karte.Tiefe) / 2f;
            k.Neigung = Neigung; k.Abstand = Wanderstamm.AbstandFuerSeite(seite, Neigung, Sichtwinkel);
            k.MinAbstand = 6f; k.MaxAbstand = 1300f; k.Tempo = 550f; k.MinHoehe = 1.5f; k.Ziel = start; k.Zoomstufe = Zoomkette.Stufe.Wanderkarte;
            camGo.transform.rotation = Quaternion.Euler(Neigung, 0, 0); camGo.transform.position = start - camGo.transform.forward * k.Abstand;

            // Stamm: vergrößerte Figuren im Kreis, Lagerfeuer in der Mitte
            stamm.Karte = karte; stamm.Kamera = k; stamm.Jahr = jahr;
            stammGo.transform.position = start;
            for (int i = 0; i < Leute.Length; i++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Menschen_LowPoly/{Leute[i]}.fbx");
                if (pf == null) continue;
                var f = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                f.name = "Figur_" + Leute[i];
                f.transform.SetParent(stammGo.transform, false);
                float hoch = 1f; var r = f.GetComponentsInChildren<Renderer>();
                if (r.Length > 0) { var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); hoch = Mathf.Max(0.01f, b.size.y); }
                float zielHoehe = Leute[i].StartsWith("Kind") || Leute[i].StartsWith("Teen") ? 1.1f : 1.5f;   // Sinnbild, gut zu sehen
                f.transform.localScale = Vector3.one * (zielHoehe / hoch);
                float a = i * Mathf.PI * 2f / Leute.Length;
                f.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.9f, 0, Mathf.Sin(a) * 0.9f);
            }
            var feuer = new GameObject("Lagerfeuer");
            feuer.transform.SetParent(stammGo.transform, false);
            var fm = new Mesh { name = "Lagerfeuer_Stamm" };
            fm.SetVertices(new[] { new Vector3(-0.2f, 0, -0.2f), new Vector3(0.2f, 0, -0.2f), new Vector3(0.2f, 0, 0.2f), new Vector3(-0.2f, 0, 0.2f), new Vector3(0, 0.45f, 0) });
            fm.SetTriangles(new[] { 0, 4, 1, 1, 4, 2, 2, 4, 3, 3, 4, 0 }, 0); fm.RecalculateNormals();
            Directory.CreateDirectory(Root + "/Szenen/Wanderkarte");
            var fmPfad = Root + "/Szenen/Wanderkarte/Lagerfeuer_Stamm.asset";
            AssetDatabase.DeleteAsset(fmPfad); AssetDatabase.CreateAsset(fm, fmPfad);
            feuer.AddComponent<MeshFilter>().sharedMesh = fm;
            feuer.AddComponent<MeshRenderer>().sharedMaterial = karte.Markierung;
            var licht = new GameObject("Licht").AddComponent<Light>();
            licht.transform.SetParent(feuer.transform, false); licht.transform.localPosition = new Vector3(0, 0.6f, 0);
            licht.type = LightType.Point; licht.color = new Color(1f, 0.6f, 0.25f); licht.range = 3f; licht.intensity = 2f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            ZoomketteEditor.InBuildListe();
            AssetDatabase.SaveAssets();
            Debug.Log($"Wanderkarte gebaut: {karte.Breite} × {karte.Tiefe} Felder, Flüsse {karte.AnzahlFluesse}, Bäume {karte.AnzahlBaeume}, Orte {karte.Orte.Count}, Kameraabstand {k.Abstand:0.0}");
        }

        static Material MeerMat()
        {
            var c = new Color(0.10f, 0.36f, 0.56f, 0.78f);
            var m = ErdballSzene.Lit("Wanderkarte_Meer", c);
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);
            m.SetColor("_BaseColor", c); m.color = c; EditorUtility.SetDirty(m);
            return m;
        }
    }
}
