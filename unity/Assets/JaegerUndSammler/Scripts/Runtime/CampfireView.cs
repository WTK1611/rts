using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace JaegerUndSammler
{
    /// <summary>
    /// Camp: fire with animated voxel flames, sparks and flickering light,
    /// plus totem (player colour), hide tent and log pile.
    /// </summary>
    public sealed class CampfireView : MonoBehaviour
    {
        public DayNightCycle Clock;
        Light fireLight;
        readonly List<(Transform t, PropKind kind, float seed)> flames = new List<(Transform, PropKind, float)>();
        readonly List<MeshFilter> flameFilters = new List<MeshFilter>();
        readonly List<(Transform t, float life, float speed, Vector3 drift)> sparks = new List<(Transform, float, float, Vector3)>();
        Mesh[,] flameMeshes;
        Mesh sparkMesh;
        float swapTimer;

        public static CampfireView Create(Transform parent, WorldStreamer world, Vector3 pos, int player, DayNightCycle clock)
        {
            var go = new GameObject("Lager");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var cv = go.AddComponent<CampfireView>();
            cv.Clock = clock;
            cv.Build(world, player);
            return cv;
        }

        GameObject Prop(PropKind kind, int variant, Vector3 local, float yaw, WorldStreamer world)
        {
            var wp = transform.position + local;
            wp.y = world.Sampler.SurfaceY(wp.x, wp.z);
            var season = Clock != null ? Clock.Season : Season.Summer;
            var prefab = world.FbxFuer(kind, variant, season);
            GameObject go;
            if (prefab != null)
            {
                // Low-Poly-FBX aus Assets/Landschaft (Umschalter), Jahreszeiten-Variante
                go = Instantiate(prefab, transform);
                go.name = kind.ToString();
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = kind == PropKind.Totem ? ShadowCastingMode.Off : ShadowCastingMode.On;
                fbxProps.Add((go, kind, variant, local, yaw));
            }
            else
            {
                go = new GameObject(kind.ToString());
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = VoxelMeshUtil.Shared(VoxelModels.Get(kind, variant), $"{kind}-{variant}");
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { VoxelMaterials.Opaque, VoxelMaterials.Cutout };
                mr.shadowCastingMode = kind == PropKind.Totem ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            go.transform.position = wp;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        readonly List<(GameObject go, PropKind kind, int variant, Vector3 local, float yaw)> fbxProps =
            new List<(GameObject, PropKind, int, Vector3, float)>();
        WorldStreamer worldRef;
        Season? fbxSeason;

        /// <summary>Jahreszeit der FBX-Lagerobjekte nachziehen (Zelt mit Schnee usw.).</summary>
        void UpdateSeason()
        {
            if (worldRef == null || Clock == null || fbxProps.Count == 0) return;
            var s = Clock.Season;
            if (fbxSeason == s) return;
            fbxSeason = s;
            var alt = new List<(GameObject go, PropKind kind, int variant, Vector3 local, float yaw)>(fbxProps);
            fbxProps.Clear();
            foreach (var e in alt) { Destroy(e.go); Prop(e.kind, e.variant, e.local, e.yaw, worldRef); }
        }

        void Build(WorldStreamer world, int player)
        {
            worldRef = world;
            fbxSeason = Clock != null ? Clock.Season : Season.Summer;
            Prop(PropKind.Campfire, 0, Vector3.zero, 0, world);
            Prop(PropKind.Totem, player, new Vector3(2.1f, 0, 1.1f), 225f, world);
            Prop(PropKind.Tent, 0, new Vector3(-2.6f, 0, -1.6f), 30f, world);
            Prop(PropKind.LogPile, 0, new Vector3(1.6f, 0, -2.3f), 15f, world);

            flameMeshes = new Mesh[3, 3];
            PropKind[] sizes = { PropKind.FlameSmall, PropKind.FlameMid, PropKind.FlameBig };
            for (int s = 0; s < 3; s++)
                for (int v = 0; v < 3; v++)
                    flameMeshes[s, v] = VoxelMeshUtil.Shared(VoxelModels.Get(sizes[s], v), $"{sizes[s]}-{v}");

            var basePos = transform.position;
            basePos.y = world.Sampler.SurfaceY(basePos.x, basePos.z);
            transform.position = basePos;
            AddFlame(PropKind.FlameBig, new Vector3(0, 0.08f, 0));
            AddFlame(PropKind.FlameMid, new Vector3(0.12f, 0.07f, 0.1f));
            AddFlame(PropKind.FlameSmall, new Vector3(-0.13f, 0.07f, -0.06f));
            AddFlame(PropKind.FlameSmall, new Vector3(0.05f, 0.07f, -0.15f));
            Landschaft.Partikel.Rauch(transform, new Vector3(0, 0.35f, 0));   // Rauchsäule (Plan Abschnitt 11)

            var lgo = new GameObject("Feuerschein");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0, 0.7f, 0);
            fireLight = lgo.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.58f, 0.25f);
            fireLight.range = 9f;
            fireLight.shadows = LightShadows.Soft;
            fireLight.shadowStrength = 0.7f;

            var sg = new VoxelGrid(1, 1, 1, 1f / 22f);
            sg.Set(0, 0, 0, P.Ember);
            sparkMesh = VoxelMeshUtil.ToMesh(VoxelMesher.Build(sg), "Funke");
            for (int i = 0; i < 14; i++)
            {
                var go = new GameObject("Funke");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = sparkMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = VoxelMaterials.Opaque;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                sparks.Add((go.transform, Random.Range(0f, 1.5f), Random.Range(0.5f, 1.1f), Vector3.zero));
            }
        }

        void AddFlame(PropKind kind, Vector3 local)
        {
            var prefab = worldRef != null ? worldRef.FbxFuer(kind, 0, Season.Summer) : null;
            GameObject go;
            MeshFilter mf = null;
            if (prefab != null)
            {
                // Low-Poly-Flamme aus Assets/Landschaft/Lager: kein Mesh-Tausch, nur Flackern über Skalierung/Drehung
                go = Instantiate(prefab, transform);
                go.name = kind.ToString();
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                go = new GameObject(kind.ToString());
                go.transform.SetParent(transform, false);
                mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = flameMeshes[Size(kind), 0];
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = VoxelMaterials.Opaque;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            go.transform.localPosition = local;
            flames.Add((go.transform, kind, Random.value * 10f));
            flameFilters.Add(mf);   // null bei FBX-Flammen
        }

        static int Size(PropKind k) => k == PropKind.FlameSmall ? 0 : k == PropKind.FlameMid ? 1 : 2;

        void Update()
        {
            UpdateSeason();
            float t = Time.time;
            float night = Clock != null ? 1f - Clock.Daylight : 0f;

            swapTimer -= Time.deltaTime;
            bool swap = swapTimer <= 0;
            if (swap) swapTimer = 0.11f;
            for (int i = 0; i < flames.Count; i++)
            {
                var (tr, kind, seed) = flames[i];
                float f = Mathf.PerlinNoise(t * 3.1f, seed);
                tr.localScale = new Vector3(0.85f + f * 0.3f, 0.75f + f * 0.55f, 0.85f + f * 0.3f);
                tr.localRotation = Quaternion.Euler(0, t * 40f + seed * 30f, 0);
                if (swap && flameFilters[i] != null) flameFilters[i].sharedMesh = flameMeshes[Size(kind), Random.Range(0, 3)];
            }

            float flicker = 0.82f + Mathf.PerlinNoise(t * 7f, 3.3f) * 0.36f;
            fireLight.intensity = Mathf.Lerp(0.8f, 4.2f, night) * flicker;
            fireLight.range = Mathf.Lerp(5f, 10f, night);
            fireLight.shadows = night > 0.4f ? LightShadows.Soft : LightShadows.None;

            for (int i = 0; i < sparks.Count; i++)
            {
                var (tr, life, speed, drift) = sparks[i];
                life -= Time.deltaTime;
                if (life <= 0)
                {
                    life = Random.Range(0.8f, 1.8f);
                    speed = Random.Range(0.5f, 1.2f);
                    drift = new Vector3(Random.Range(-0.25f, 0.25f), 0, Random.Range(-0.25f, 0.25f));
                    tr.localPosition = new Vector3(Random.Range(-0.12f, 0.12f), 0.2f, Random.Range(-0.12f, 0.12f));
                }
                tr.localPosition += (Vector3.up * speed + drift + new Vector3(Mathf.Sin(t * 3 + i), 0, 0) * 0.1f) * Time.deltaTime;
                tr.localScale = Vector3.one * Mathf.Clamp01(life);
                sparks[i] = (tr, life, speed, drift);
            }
        }
    }
}
