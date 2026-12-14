using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Landschaft;
using UnityEngine.Rendering.Universal;

namespace Landschaft.EditorTools
{
    /// <summary>
    /// Rendert kleine Bilder (Sprites) aus den Landschaftsmodellen für die Statusanzeige: ein Modell wird weit
    /// außerhalb der Szene auf eine eigene Ebene gestellt, von schräg vorn mit einer Orthokamera zweimal
    /// aufgenommen (vor Schwarz und vor Weiß) und daraus ein freigestelltes PNG mit Alpha berechnet.
    /// Die Dateien landen in Assets/Landschaft/UI/Icons und werden nur neu gerendert, wenn sie fehlen.
    /// </summary>
    public static class SymbolBilder
    {
        public const string Ordner = "Assets/Landschaft/UI/Icons";
        const int Ebene = 31;
        static readonly Vector3 Weit = new Vector3(0f, 1000f, 0f);

        /// <summary>Sprite für ein Modell (Gruppe + Namensanfang); null, wenn es fehlt.</summary>
        internal static Sprite Symbol(List<LandschaftSzene.Model> models, string group, string prefix, int groesse = 128, bool neu = false)
        {
            string datei = $"{Ordner}/{prefix}.png";
            if (!neu) { var alt = AssetDatabase.LoadAssetAtPath<Sprite>(datei); if (alt != null) return alt; }
            var m = models.FirstOrDefault(x => x.Group == group && x.Name == prefix) ?? models.FirstOrDefault(x => x.Group == group && x.Name.StartsWith(prefix));
            if (m == null) { Debug.LogWarning($"[Landschaft] Symbol: Modell {group}/{prefix} fehlt"); return null; }
            var src = m.Single ?? m.Variants[1] ?? m.Variants.FirstOrDefault(v => v != null);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            if (inst == null) inst = Object.Instantiate(src);
            inst.name = prefix;
            // Figuren in Ruhepose statt Bindepose
            var clips = AssetDatabase.LoadAllAssetRepresentationsAtPath(AssetDatabase.GetAssetPath(src)).OfType<AnimationClip>().ToArray();
            var ruhe = clips.FirstOrDefault(c => c.name == "Stehen") ?? clips.FirstOrDefault();
            return Rendern(inst, prefix, groesse, ruhe);
        }

        /// <summary>Sprite aus einem fertigen Objekt (wird danach gelöscht).</summary>
        public static Sprite Rendern(GameObject inst, string name, int groesse = 128, AnimationClip pose = null)
        {
            Directory.CreateDirectory(Ordner);
            inst.transform.position = Weit; inst.transform.rotation = Quaternion.identity;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Ebene;
            if (pose != null)
            {   // Ruhepose der Figur statt Bindepose (Arme seitlich statt ausgestreckt)
                AnimationMode.StartAnimationMode();
                AnimationMode.BeginSampling(); AnimationMode.SampleAnimationClip(inst, pose, 0.3f); AnimationMode.EndSampling();
            }
            var rend = inst.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if (rend.Length == 0) { Object.DestroyImmediate(inst); return null; }
            var b = rend[0].bounds; foreach (var r in rend) b.Encapsulate(r.bounds);

            var camGo = new GameObject("Symbolkamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.cullingMask = 1 << Ebene; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f; cam.allowHDR = false; cam.allowMSAA = false;
            var daten = camGo.AddComponent<UniversalAdditionalCameraData>();
            daten.renderPostProcessing = false; daten.antialiasing = AntialiasingMode.None; daten.renderShadows = true;
            var richtung = new Vector3(-0.62f, 0.48f, -0.62f).normalized;
            cam.transform.position = b.center + richtung * 20f; cam.transform.LookAt(b.center, Vector3.up);
            // Orthogröße aus den Eckpunkten im Kameraraum, damit nichts abgeschnitten wird
            float groesste = 0.01f;
            for (int i = 0; i < 8; i++)
            {
                var e = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var l = cam.transform.InverseTransformPoint(e);
                groesste = Mathf.Max(groesste, Mathf.Abs(l.x), Mathf.Abs(l.y));
            }
            cam.orthographicSize = groesste * 1.12f;

            var lichtGo = new GameObject("Symbollicht") { hideFlags = HideFlags.HideAndDontSave };
            var licht = lichtGo.AddComponent<Light>();
            licht.type = LightType.Directional; licht.intensity = 0.95f; licht.color = new Color(1f, 0.97f, 0.9f);
            licht.cullingMask = 1 << Ebene; licht.shadows = LightShadows.Soft;
            lichtGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            // Nur das eigene Licht: Szenenlichter aus, Umgebungslicht neutral, kein Nebel
            bool nebel = RenderSettings.fog; RenderSettings.fog = false;
            var andere = Object.FindObjectsByType<Light>().Where(l => l != licht && l.enabled).ToArray();
            foreach (var l in andere) l.enabled = false;
            var umgebung = RenderSettings.ambientMode; var umgebungFarbe = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.5f);
            var rt = new RenderTexture(groesse, groesse, 24, RenderTextureFormat.ARGB32);
            var schwarz = Aufnahme(cam, rt, Color.black); var weiss = Aufnahme(cam, rt, Color.white);
            RenderSettings.fog = nebel; RenderSettings.ambientMode = umgebung; RenderSettings.ambientLight = umgebungFarbe;
            foreach (var l in andere) l.enabled = true;
            if (pose != null) AnimationMode.StopAnimationMode();

            // Differenzfreistellung: alpha = 1 - (weiß - schwarz), Farbe = schwarz / alpha
            var px = new Color32[groesse * groesse];
            var ps = schwarz.GetPixels(); var pw = weiss.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                float a = 1f - Mathf.Clamp01(((pw[i].r - ps[i].r) + (pw[i].g - ps[i].g) + (pw[i].b - ps[i].b)) / 3f);
                var c = a > 0.002f ? new Color(Mathf.Clamp01(ps[i].r / a), Mathf.Clamp01(ps[i].g / a), Mathf.Clamp01(ps[i].b / a), a) : Color.clear;
                px[i] = c;
            }
            var tex = new Texture2D(groesse, groesse, TextureFormat.RGBA32, false);
            tex.SetPixels32(px); tex.Apply();
            string datei = $"{Ordner}/{name}.png";
            File.WriteAllBytes(datei, tex.EncodeToPNG());

            rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(schwarz); Object.DestroyImmediate(weiss); Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(lichtGo); Object.DestroyImmediate(inst);

            AssetDatabase.ImportAsset(datei, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(datei);
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled))
            {
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed; imp.maxTextureSize = 256;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(datei);
        }

        static Texture2D Aufnahme(Camera cam, RenderTexture rt, Color hintergrund)
        {
            cam.backgroundColor = hintergrund; cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            return tex;
        }

        // ------------------------------------------------------------------ gedrehte Formen für Symbole ohne Modell

        /// <summary>Wassertropfen: Drehkörper aus einem Profil, blau, leicht glänzend.</summary>
        public static GameObject Tropfen()
        {
            var profil = new List<Vector2>();
            const int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;                         // 0 unten … 1 Spitze
                float r = t < 0.45f ? Mathf.Sin(t / 0.45f * Mathf.PI * 0.5f) : Mathf.Cos((t - 0.45f) / 0.55f * Mathf.PI * 0.5f);
                profil.Add(new Vector2(r * 0.5f, t * 1.3f));
            }
            var go = new GameObject("Wasser");
            go.AddComponent<MeshFilter>().sharedMesh = Drehkoerper(profil, 20);
            var mat = LandschaftSzene.Mat("Symbol_Wasser", new Color(0.26f, 0.58f, 0.95f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.7f);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Knochen: zwei Kugelpaare an den Enden eines Stabs.</summary>
        public static GameObject Knochen()
        {
            var go = new GameObject("Knochen");
            var mat = LandschaftSzene.Mat("Symbol_Knochen", new Color(0.93f, 0.9f, 0.8f));
            System.Action<PrimitiveType, Vector3, Vector3> teil = (typ, pos, skala) =>
            {
                var p = GameObject.CreatePrimitive(typ); Object.DestroyImmediate(p.GetComponent<Collider>());
                p.transform.SetParent(go.transform, false); p.transform.localPosition = pos; p.transform.localScale = skala;
                p.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); p.GetComponent<MeshRenderer>().sharedMaterial = mat;
            };
            teil(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.22f, 0.55f, 0.22f));
            foreach (float s in new[] { -1f, 1f })
            {
                teil(PrimitiveType.Sphere, new Vector3(s * 0.55f, 0.13f, 0f), Vector3.one * 0.3f);
                teil(PrimitiveType.Sphere, new Vector3(s * 0.55f, -0.13f, 0f), Vector3.one * 0.3f);
            }
            go.transform.rotation = Quaternion.Euler(0f, 0f, -25f);
            return go;
        }

        static Mesh Drehkoerper(List<Vector2> profil, int segmente)
        {
            var v = new List<Vector3>(); var tri = new List<int>();
            for (int i = 0; i < profil.Count; i++)
                for (int s = 0; s <= segmente; s++)
                {
                    float a = s / (float)segmente * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(a) * profil[i].x, profil[i].y, Mathf.Sin(a) * profil[i].x));
                }
            for (int i = 0; i < profil.Count - 1; i++)
                for (int s = 0; s < segmente; s++)
                {
                    int a = i * (segmente + 1) + s, b = a + 1, c = a + segmente + 1, d = c + 1;
                    tri.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = "Drehkoerper" };
            m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
