using System.Collections.Generic;
using System.IO;
using JaegerUndSammler.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace JaegerUndSammler.EditorTools
{
    /// <summary>
    /// One-click setup: materials, palette textures, scenes, build settings.
    /// Runs automatically on the first opening of the project.
    /// </summary>
    [InitializeOnLoad]
    public static class JaegerSetup
    {
        const string Root = "Assets/JaegerUndSammler";
        const string MatDir = Root + "/Materials";
        const string TexDir = Root + "/Textures";
        const string SceneDir = Root + "/Scenes";
        const string VoxDir = Root + "/Vox";
        public const string WorldScene = SceneDir + "/Welt.unity";
        public const string GalleryScene = SceneDir + "/Galerie.unity";
        const string AssetsPath = Root + "/VoxelWorldAssets.asset";
        /// <summary>Folder for editable .vox files (outside Assets, next to the project).</summary>
        static string VoxWorkDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "VoxModels"));

        static JaegerSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(WorldScene) || SessionState.GetBool("JuS.setupRan", false)) return;
                SessionState.SetBool("JuS.setupRan", true);
                Debug.Log("[Jäger & Sammler] First start: creating materials and scenes ...");
                CreateAll(true);
            };
        }

        [MenuItem("Jäger & Sammler/Demo-Szene erstellen (alles neu)", priority = 1)]
        public static void CreateAllMenu() => CreateAll(true);

        [MenuItem("Jäger & Sammler/Welt öffnen", priority = 20)]
        public static void OpenWorld() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(WorldScene); }

        [MenuItem("Jäger & Sammler/Modell-Galerie öffnen", priority = 21)]
        public static void OpenGallery() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(GalleryScene); }

        public static void CreateAll(bool openScene)
        {
            Folder(Root); Folder(MatDir); Folder(TexDir); Folder(SceneDir); Folder(VoxDir);
            EnsurePipeline();

            var pal = WritePalette(TexDir + "/VoxelPalette.png", VoxelPalette.Build(Season.Summer));
            var emi = WritePalette(TexDir + "/VoxelEmission.png", VoxelPalette.BuildEmission());

            var assets = AssetDatabase.LoadAssetAtPath<VoxelWorldAssets>(AssetsPath);
            if (assets == null)
            {
                assets = ScriptableObject.CreateInstance<VoxelWorldAssets>();
                AssetDatabase.CreateAsset(assets, AssetsPath);
            }
            assets.opaque = Mat(MatDir + "/VoxelOpaque.mat", VoxelMaterials.Mode.Opaque, pal, emi);
            assets.cutout = Mat(MatDir + "/VoxelCutout.mat", VoxelMaterials.Mode.Cutout, pal, emi);
            assets.water = Mat(MatDir + "/VoxelWater.mat", VoxelMaterials.Mode.Water, pal, null);
            assets.voxModels = LoadVoxAssets();
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();

            MakeScene(GalleryScene, assets, true);
            MakeScene(WorldScene, assets, false);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(WorldScene, true),
                new EditorBuildSettingsScene(GalleryScene, true),
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (openScene) EditorSceneManager.OpenScene(WorldScene);
            Debug.Log("[Jäger & Sammler] Done. Start Play mode in the scene 'Welt' (or 'Galerie').");
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void EnsurePipeline()
        {
            if (GraphicsSettings.defaultRenderPipeline != null || QualitySettings.renderPipeline != null) return;
            var rp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rp != null)
            {
                GraphicsSettings.defaultRenderPipeline = rp;
                Debug.Log("[Jäger & Sammler] URP set as the render pipeline.");
            }
            else Debug.LogWarning("[Jäger & Sammler] No URP asset found (Assets/Settings/PC_RPAsset.asset).");
        }

        static Texture2D WritePalette(string path, Rgba[] colors)
        {
            var tex = VoxelMaterials.MakeTexture(Path.GetFileNameWithoutExtension(path));
            VoxelMaterials.Write(tex, colors);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.sRGBTexture = true;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string path, VoxelMaterials.Mode mode, Texture2D pal, Texture2D emi)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(VoxelMaterials.LitShader);
            if (shader == null)
            {
                Debug.LogError("[Jäger & Sammler] Shader 'Universal Render Pipeline/Lit' missing – is URP installed?");
                return m;
            }
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = shader;
            VoxelMaterials.Configure(m, mode, pal, emi);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakeScene(string path, VoxelWorldAssets assets, bool gallery)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var rigGo = new GameObject("Kamera-Rig");
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigGo.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.63f, 0.77f, 0.87f);
            camGo.AddComponent<AudioListener>();
            rigGo.AddComponent<IsoCameraRig>();

            var sunGo = new GameObject("Sonne");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.3f;
            sunGo.transform.rotation = Quaternion.Euler(45, 60, 0);

            var game = new GameObject(gallery ? "Galerie" : "Spiel");
            var boot = game.AddComponent<GameBootstrap>();
            boot.assets = assets;
            boot.sun = sun;
            boot.gallery = gallery;

            EditorSceneManager.SaveScene(scene, path);
        }

        // ------------------------------------------------------------ MagicaVoxel workflow

        [MenuItem("Jäger & Sammler/Voxel-Modelle nach MagicaVoxel exportieren", priority = 40)]
        public static void ExportVox()
        {
            Directory.CreateDirectory(VoxWorkDir);
            int n = 0;
            foreach (PropKind k in System.Enum.GetValues(typeof(PropKind)))
                for (int v = 0; v < VoxelModels.Variants(k); v++)
                {
                    File.WriteAllBytes(Path.Combine(VoxWorkDir, $"{k}_{v}.vox"), VoxLoader.Save(VoxelModels.BuildGrid(k, v)));
                    n++;
                }
            EditorUtility.RevealInFinder(VoxWorkDir);
            Debug.Log($"[Jäger & Sammler] {n} models exported to {VoxWorkDir}. Edit them in MagicaVoxel, then use 'Vox-Modelle importieren'.");
        }

        [MenuItem("Jäger & Sammler/Vox-Modelle importieren", priority = 41)]
        public static void ImportVox()
        {
            if (!Directory.Exists(VoxWorkDir)) { Debug.LogWarning("[Jäger & Sammler] Folder missing: " + VoxWorkDir); return; }
            Folder(VoxDir);
            int n = 0;
            foreach (var file in Directory.GetFiles(VoxWorkDir, "*.vox"))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var target = $"{VoxDir}/{name}.bytes";
                var src = File.ReadAllBytes(file);
                // Only take over models that differ from the procedural version.
                var parts = name.Split('_');
                if (parts.Length == 2 && System.Enum.TryParse(parts[0], out PropKind k) && int.TryParse(parts[1], out int v))
                {
                    var proc = VoxLoader.Save(VoxelModels.BuildGrid(k, v));
                    if (Same(proc, src)) { if (File.Exists(target)) AssetDatabase.DeleteAsset(target); continue; }
                }
                File.WriteAllBytes(target, src);
                n++;
            }
            AssetDatabase.Refresh();
            var assets = AssetDatabase.LoadAssetAtPath<VoxelWorldAssets>(AssetsPath);
            if (assets != null)
            {
                assets.voxModels = LoadVoxAssets();
                EditorUtility.SetDirty(assets);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[Jäger & Sammler] {n} edited models imported (Assets/JaegerUndSammler/Vox). Active from the next Play mode.");
        }

        static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static TextAsset[] LoadVoxAssets()
        {
            var list = new List<TextAsset>();
            if (!AssetDatabase.IsValidFolder(VoxDir)) return list.ToArray();
            foreach (var guid in AssetDatabase.FindAssets("t:TextAsset", new[] { VoxDir }))
            {
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (ta != null) list.Add(ta);
            }
            return list.ToArray();
        }
    }
}
