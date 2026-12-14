using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace JaegerUndSammler
{
    /// <summary>
    /// Loads 16x16-tile chunks around the camera. Generation (terrain voxels,
    /// greedy meshing, prop placement) runs on worker threads; on the main thread only
    /// the Unity meshes are created (budget per frame).
    /// </summary>
    public sealed class WorldStreamer : MonoBehaviour
    {
        public int seed = 81;
        [Tooltip("Additional chunks beyond the visible area.")]
        public int extraChunks = 1;
        public int maxBuildsPerFrame = 2;
        [Tooltip("Above this zoom all chunks use the coarser LOD models.")]
        public float lodZoom = 30f;
        [Tooltip("Chunks further from the focus than this share of the view radius use the LOD models.")]
        [Range(0.2f, 2f)] public float lodDistance = 0.6f;
        public bool decoration = true;

        public TerrainSampler Sampler { get; private set; }
        public IsoCameraRig Rig;
        public event Action<ChunkView> ChunkLoaded;
        public event Action<ChunkView> ChunkUnloaded;

        readonly Dictionary<(int, int), ChunkView> chunks = new Dictionary<(int, int), ChunkView>();
        readonly HashSet<(int, int)> pending = new HashSet<(int, int)>();
        readonly ConcurrentQueue<ChunkResult> done = new ConcurrentQueue<ChunkResult>();
        readonly HashSet<string> removed = new HashSet<string>();
        int running;
        bool useLod;
        int generation;

        sealed class ChunkResult
        {
            public int cx, cz, generation;
            public TerrainChunkData terrain;
            public List<PropInstance> props;
            public ChunkPropsMesh propsMesh;
            public Exception error;
        }

        public IReadOnlyDictionary<(int, int), ChunkView> Chunks => chunks;
        public int PendingCount => pending.Count;

        /// <summary>Umschalter: Low-Poly-FBX-Modelle aus Assets/Landschaft statt der Voxel-Props, je Prop-Art,
        /// sofern der Katalog (Resources/LandschaftModelle) ein Modell dafür hat. Fehlt eines, bleibt es Voxel.</summary>
        public bool fbxModelle = true;
        public Landschaft.LandschaftModelle Katalog { get; private set; }
        public Season Season { get; private set; } = Season.Summer;

        public void Init(int worldSeed)
        {
            Clear();
            seed = worldSeed;
            Sampler = new TerrainSampler(seed);
            if (fbxModelle && Katalog == null) Katalog = Landschaft.LandschaftModelle.Laden();
            generation++;
        }

        void Awake()
        {
            if (Sampler == null) Sampler = new TerrainSampler(seed);
            if (fbxModelle && Katalog == null) Katalog = Landschaft.LandschaftModelle.Laden();
        }

        /// <summary>FBX-Prefab für eine Prop-Art, null wenn Voxel bleiben sollen.</summary>
        public GameObject FbxFuer(PropKind kind, int variant, Season season)
            => fbxModelle ? LandschaftZuordnung.Get(Katalog, kind, variant, season) : null;

        /// <summary>Jahreszeit wechseln: alle FBX-Props werden gegen die Jahreszeiten-Variante getauscht.</summary>
        public void SetSeason(Season s)
        {
            if (s == Season) return;
            Season = s;
            foreach (var c in chunks.Values) c.SetSeason(s);
        }

        public void Clear()
        {
            foreach (var c in chunks.Values)
            {
                ChunkUnloaded?.Invoke(c);
                c.Dispose();
            }
            chunks.Clear();
            pending.Clear();
            removed.Clear();
        }

        void Update()
        {
            if (Rig == null || !VoxelMaterials.Ready) return;
            var f = Rig.Focus;
            float radius = Rig.ViewRadius + extraChunks * TerrainBuilder.ChunkTiles;
            int n = TerrainBuilder.ChunkTiles;
            int ccx = Mathf.FloorToInt(f.x / n), ccz = Mathf.FloorToInt(f.z / n);
            int rc = Mathf.CeilToInt(radius / n);

            // Request: nearest first.
            var wanted = new List<(int, int, float)>();
            for (int dz = -rc; dz <= rc; dz++)
                for (int dx = -rc; dx <= rc; dx++)
                {
                    int cx = ccx + dx, cz = ccz + dz;
                    float mx = (cx + 0.5f) * n - f.x, mz = (cz + 0.5f) * n - f.z;
                    float d = Mathf.Sqrt(mx * mx + mz * mz) - n * 0.7f;
                    if (d > radius) continue;
                    if (chunks.ContainsKey((cx, cz)) || pending.Contains((cx, cz))) continue;
                    wanted.Add((cx, cz, d));
                }
            wanted.Sort((a, b) => a.Item3.CompareTo(b.Item3));
            int maxRunning = Mathf.Max(1, SystemInfo.processorCount - 1);
            foreach (var w in wanted)
            {
                if (System.Threading.Volatile.Read(ref running) >= maxRunning) break;
                Request(w.Item1, w.Item2);
            }

            // Take over results.
            int budget = maxBuildsPerFrame;
            while (budget > 0 && done.TryDequeue(out var r))
            {
                pending.Remove((r.cx, r.cz));
                if (r.generation != generation) continue;
                if (r.error != null) { Debug.LogException(r.error); continue; }
                var view = new ChunkView(this, r.cx, r.cz, r.terrain, r.props, r.propsMesh, transform);
                view.SetLod(WantsLod(r.cx, r.cz, f));
                chunks[(r.cx, r.cz)] = view;
                ChunkLoaded?.Invoke(view);
                budget--;
            }

            // Unload chunks that are far away.
            var drop = new List<(int, int)>();
            foreach (var kv in chunks)
            {
                float mx = (kv.Key.Item1 + 0.5f) * n - f.x, mz = (kv.Key.Item2 + 0.5f) * n - f.z;
                if (Mathf.Sqrt(mx * mx + mz * mz) - n * 0.7f > radius + n * 1.5f) drop.Add(kv.Key);
            }
            foreach (var k in drop)
            {
                ChunkUnloaded?.Invoke(chunks[k]);
                chunks[k].Dispose();
                chunks.Remove(k);
            }

            // LOD by zoom level and by distance of each chunk from the focus.
            useLod = Rig.CurrentZoom > lodZoom;
            foreach (var kv in chunks) kv.Value.SetLod(WantsLod(kv.Key.Item1, kv.Key.Item2, f));
        }

        bool WantsLod(int cx, int cz, Vector3 focus)
        {
            if (useLod) return true;
            int n = TerrainBuilder.ChunkTiles;
            float mx = (cx + 0.5f) * n - focus.x, mz = (cz + 0.5f) * n - focus.z;
            return Mathf.Sqrt(mx * mx + mz * mz) - n * 0.7f > Rig.ViewRadius * lodDistance;
        }

        void Request(int cx, int cz)
        {
            pending.Add((cx, cz));
            var sampler = Sampler;
            int gen = generation;
            bool deco = decoration;
            var removedCopy = new HashSet<string>(removed);
            Func<ChunkResult> job = () =>
            {
                var r = new ChunkResult { cx = cx, cz = cz, generation = gen };
                try
                {
                    r.terrain = TerrainBuilder.Build(sampler, cx, cz);
                    r.props = PropPlacer.ForChunk(sampler, cx, cz, deco);
                    r.propsMesh = PropPlacer.BuildMesh(r.props, removedCopy);
                }
                catch (Exception e) { r.error = e; }
                return r;
            };
#if UNITY_WEBGL && !UNITY_EDITOR
            done.Enqueue(job()); // WebGL: no threads
#else
            System.Threading.Interlocked.Increment(ref running);
            Task.Run(job).ContinueWith(t =>
            {
                done.Enqueue(t.Result);
                System.Threading.Interlocked.Decrement(ref running);
            });
#endif
        }

        /// <summary>Removes a resource from the world (e.g. tree felled) and rebuilds the chunk.</summary>
        public void RemoveResource(string id, int tileI, int tileJ)
        {
            if (string.IsNullOrEmpty(id) || !removed.Add(id)) return;
            int n = TerrainBuilder.ChunkTiles;
            var key = (MathX.FloorDiv(tileI, n), MathX.FloorDiv(tileJ, n));
            if (chunks.TryGetValue(key, out var view)) view.RebuildProps(removed, view.IsLod);
        }

        /// <summary>Nearest resource near a world position.</summary>
        public bool FindResource(Vector3 world, float maxDist, out PropInstance found, out ChunkView chunk)
        {
            found = default; chunk = null;
            float best = maxDist * maxDist;
            int n = TerrainBuilder.ChunkTiles;
            int ccx = Mathf.FloorToInt(world.x / n), ccz = Mathf.FloorToInt(world.z / n);
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (!chunks.TryGetValue((ccx + dx, ccz + dz), out var c)) continue;
                    foreach (var p in c.Props)
                    {
                        if (p.Resource == ResourceType.None || p.Resource == ResourceType.Volcano || p.Resource == ResourceType.Artifact) continue;
                        if (removed.Contains(p.Id)) continue;
                        var wp = c.WorldPos(p);
                        float d = (wp.x - world.x) * (wp.x - world.x) + (wp.z - world.z) * (wp.z - world.z);
                        if (d < best) { best = d; found = p; chunk = c; }
                    }
                }
            return chunk != null;
        }

        public bool IsRemoved(string id) => removed.Contains(id);

        /// <summary>Intersection of a ray with the voxel terrain (ray marching over the height field).</summary>
        public bool Raycast(Ray ray, out Vector3 hit, float maxDist = 400f)
        {
            hit = default;
            if (Sampler == null) return false;
            float step = 0.1f;
            Vector3 prev = ray.origin;
            for (float t = 0; t < maxDist; t += step)
            {
                var p = ray.origin + ray.direction * t;
                float g = Sampler.SurfaceY(p.x, p.z);
                if (p.y <= g)
                {
                    // Refine
                    Vector3 a = prev, b = p;
                    for (int i = 0; i < 8; i++)
                    {
                        var m = (a + b) * 0.5f;
                        if (m.y <= Sampler.SurfaceY(m.x, m.z)) b = m; else a = m;
                    }
                    hit = b;
                    return true;
                }
                prev = p;
                step = Mathf.Clamp((p.y - g) * 0.5f, 0.05f, 2f);
            }
            return false;
        }

        void OnDestroy() => Clear();
    }

    /// <summary>A loaded chunk: ground, water, props (full + LOD).</summary>
    public sealed class ChunkView
    {
        public readonly int CX, CZ;
        public readonly GameObject Root;
        public readonly List<PropInstance> Props;
        readonly MeshFilter propsFilter;
        Mesh groundMesh, waterMesh, propsMesh, propsLodMesh;
        readonly WorldStreamer owner;
        Transform modelle;                 // Elternknoten der FBX-Props
        GameObject[] fbx;                  // je Prop-Index das gesetzte FBX-Prefab (null = Voxel)
        bool fbxAktiv;

        public ChunkView(WorldStreamer owner, int cx, int cz, TerrainChunkData t, List<PropInstance> props, ChunkPropsMesh pm, Transform parent)
        {
            this.owner = owner;
            CX = cx; CZ = cz; Props = props;
            int n = TerrainBuilder.ChunkTiles;
            Root = new GameObject($"Chunk {cx},{cz}");
            Root.transform.SetParent(parent, false);
            Root.transform.localPosition = new Vector3(cx * n, 0, cz * n);
            Root.isStatic = false;

            groundMesh = VoxelMeshUtil.ToMesh(t.Ground, $"Boden {cx},{cz}");
            Add("Boden", groundMesh, new[] { VoxelMaterials.Opaque }, ShadowCastingMode.On);
            if (!t.Water.IsEmpty)
            {
                waterMesh = VoxelMeshUtil.ToMesh(t.Water, $"Wasser {cx},{cz}");
                Add("Wasser", waterMesh, new[] { VoxelMaterials.Water }, ShadowCastingMode.Off);
            }
            // FBX-Umschalter: Props mit Low-Poly-Modell werden als Prefab gesetzt und aus dem Voxel-Mesh gelassen
            fbxAktiv = owner.fbxModelle && owner.Katalog != null && props.Exists(HatFbx);
            if (fbxAktiv) pm = PropPlacer.BuildMesh(props, null, HatFbx);
            propsMesh = VoxelMeshUtil.ToMesh(new[] { pm.Solid, pm.Cutout }, $"Objekte {cx},{cz}");
            propsLodMesh = VoxelMeshUtil.ToMesh(new[] { pm.SolidLod, pm.CutoutLod }, $"Objekte LOD {cx},{cz}");
            propsFilter = Add("Objekte", propsMesh, new[] { VoxelMaterials.Opaque, VoxelMaterials.Cutout }, ShadowCastingMode.On);
            if (fbxAktiv) BuildFbx(null, owner.Season);
        }

        bool HatFbx(PropInstance p) => owner.FbxFuer(p.Kind, p.Variant, owner.Season) != null;

        /// <summary>Setzt die FBX-Prefabs für alle Props mit Modell (außer entfernten) in der Jahreszeit.</summary>
        void BuildFbx(ICollection<string> removedIds, Season season)
        {
            if (modelle != null) UnityEngine.Object.Destroy(modelle.gameObject);
            var mgo = new GameObject("Modelle");
            mgo.transform.SetParent(Root.transform, false);
            modelle = mgo.transform;
            fbx = new GameObject[Props.Count];
            for (int i = 0; i < Props.Count; i++)
            {
                var p = Props[i];
                if (removedIds != null && p.Id != null && removedIds.Contains(p.Id)) continue;
                var prefab = owner.FbxFuer(p.Kind, p.Variant, season);
                if (prefab == null) continue;
                var go = UnityEngine.Object.Instantiate(prefab, modelle);
                go.name = $"{p.Kind} {p.I},{p.J}";
                go.transform.localPosition = new Vector3(p.Local.x, p.Local.y, p.Local.z);
                // Voxel-Props drehen in 90°-Schritten; dazu eine kleine Zufallsdrehung je Kachel gegen Rasteroptik
                float jitter = ((p.I * 7349 + p.J * 1931) & 31) * 1.2f - 18f;
                go.transform.localRotation = Quaternion.Euler(0, p.Rot * 90f + jitter, 0);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                fbx[i] = go;
            }
        }

        ICollection<string> letzteRemoved;

        public void SetSeason(Season s)
        {
            if (!fbxAktiv) return;
            BuildFbx(letzteRemoved, s);
        }

        MeshFilter Add(string name, Mesh mesh, Material[] mats, ShadowCastingMode shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = shadows;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mf;
        }

        public bool IsLod { get; private set; }

        public void SetLod(bool lod)
        {
            if (propsFilter == null || (lod == IsLod && propsFilter.sharedMesh != null)) return;
            IsLod = lod;
            propsFilter.sharedMesh = lod ? propsLodMesh : propsMesh;
        }

        public Vector3 WorldPos(PropInstance p) => Root.transform.position + new Vector3(p.Local.x, p.Local.y, p.Local.z);

        public void RebuildProps(ICollection<string> removedIds, bool lod)
        {
            letzteRemoved = removedIds;
            if (fbxAktiv)
                for (int i = 0; i < Props.Count; i++)
                    if (fbx[i] != null && Props[i].Id != null && removedIds.Contains(Props[i].Id))
                    { UnityEngine.Object.Destroy(fbx[i]); fbx[i] = null; }
            var pm = PropPlacer.BuildMesh(Props, removedIds, fbxAktiv ? HatFbx : (Func<PropInstance, bool>)null);
            VoxelMeshUtil.ToMesh(new[] { pm.Solid, pm.Cutout }, propsMesh.name, propsMesh);
            VoxelMeshUtil.ToMesh(new[] { pm.SolidLod, pm.CutoutLod }, propsLodMesh.name, propsLodMesh);
            IsLod = !lod;
            SetLod(lod);
        }

        public void Dispose()
        {
            if (Root != null) UnityEngine.Object.Destroy(Root);
            if (groundMesh != null) UnityEngine.Object.Destroy(groundMesh);
            if (waterMesh != null) UnityEngine.Object.Destroy(waterMesh);
            if (propsMesh != null) UnityEngine.Object.Destroy(propsMesh);
            if (propsLodMesh != null) UnityEngine.Object.Destroy(propsLodMesh);
        }
    }
}
