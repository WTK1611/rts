using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JaegerUndSammler
{
    /// <summary>
    /// Single entry point: one component in an empty scene is enough.
    /// Builds the camera, light, world, camp, tribe, animals and HUD.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("World")]
        public int seed = 81;
        [Tooltip("-1 = pick the spawn point with the liveliest surroundings automatically.")]
        public int spawnIndex = -1;
        [Range(0, 9)] public int playerColor = 0;
        [Range(1, 12)] public int tribeSize = 5;
        public bool wildlife = true;

        [Header("Time")]
        public Season startSeason = Season.Summer;
        [Range(0, 24)] public float startHour = 9.5f;
        public float timeScale = 1f;

        [Header("Display")]
        public bool gallery = false;
        public VoxelWorldAssets assets;
        public Light sun;

        public WorldStreamer World { get; private set; }
        public IsoCameraRig Rig { get; private set; }
        public DayNightCycle Clock { get; private set; }
        public readonly List<TribeMember> Tribe = new List<TribeMember>();
        public readonly Dictionary<string, int> Stock = new Dictionary<string, int>
        {
            { "Holz", 0 }, { "Beeren", 0 }, { "Stein", 0 }, { "Kräuter", 0 }, { "Pilze", 0 }, { "Kaktus", 0 },
        };
        public Vector3 CampPosition { get; private set; }
        public string LastMessage { get; private set; } = "";
        public float MessageTime { get; private set; }

        GameObject worldRoot;
        AmbientLife life;
        HudView hud;
        Vector2 pressPos;
        float pressTime;
        bool pressValid;

        void Start()
        {
            Application.targetFrameRate = 60;
            VoxelMaterials.Init(assets);
            LoadVoxOverrides();

            Rig = FindFirstObjectByType<IsoCameraRig>();
            if (Rig == null)
            {
                var cam = Camera.main;
                var rigGo = new GameObject("Kamera-Rig");
                Rig = rigGo.AddComponent<IsoCameraRig>();
                if (cam != null) cam.transform.SetParent(rigGo.transform, false);
            }
            if (sun == null) sun = FindSun();

            var clockGo = new GameObject("Tageszeit");
            Clock = clockGo.AddComponent<DayNightCycle>();
            Clock.timeScale = timeScale;
            Clock.Setup(sun);
            Clock.gameTime = GameClock.SeasonStart(startSeason) + 0.1;
            Clock.SetClockHours(startHour);

            hud = HudView.Create(this);

            if (gallery) BuildGallery();
            else StartWorld(seed);
        }

        static Light FindSun()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return l;
            return null;
        }

        void LoadVoxOverrides()
        {
            if (assets == null || assets.voxModels == null) return;
            foreach (var ta in assets.voxModels)
            {
                if (ta == null) continue;
                var parts = ta.name.Split('_');
                if (parts.Length < 2 || !System.Enum.TryParse(parts[0], out PropKind kind) || !int.TryParse(parts[1], out int v)) continue;
                try
                {
                    var proc = VoxelModels.BuildGrid(kind, v);
                    var g = VoxLoader.Load(ta.bytes, proc.VoxelSize);
                    // Take over the pivot proportionally (e.g. volcano sunk into the ground).
                    g.Pivot = new Vec3(proc.Pivot.x / proc.SX * g.SX, proc.Pivot.y / proc.SY * g.SY, proc.Pivot.z / proc.SZ * g.SZ);
                    lock (VoxelModels.Overrides) VoxelModels.Overrides[(kind, v)] = g;
                }
                catch (System.Exception e) { Debug.LogWarning($"[Jäger & Sammler] {ta.name}: {e.Message}"); }
            }
            VoxelModels.ClearCache();
        }

        // ------------------------------------------------------------ world

        [Tooltip("Nebel des Krieges auf Chunk-Ebene: Unerkundetes bleibt unsichtbar, Erkundetes ohne Sicht wird abgedunkelt.")]
        public bool nebelDesKrieges = true;
        public NebelDesKrieges Nebel { get; private set; }

        IEnumerable<Vector3> Sichtquellen()
        {
            yield return CampPosition;
            foreach (var m in Tribe) if (m != null) yield return m.transform.position;
        }

        public void StartWorld(int worldSeed)
        {
            seed = worldSeed;
            if (worldRoot != null) Destroy(worldRoot);
            Tribe.Clear();
            foreach (var k in new List<string>(Stock.Keys)) Stock[k] = 0;
            worldRoot = new GameObject("Welt");

            var wgo = new GameObject("Chunks");
            wgo.transform.SetParent(worldRoot.transform, false);
            World = wgo.AddComponent<WorldStreamer>();
            World.Init(seed);
            World.Rig = Rig;
            Rig.GroundHeight = (x, z) => World.Sampler.SurfaceY(x, z);

            if (wildlife)
            {
                var lgo = new GameObject("Tierwelt");
                lgo.transform.SetParent(worldRoot.transform, false);
                life = lgo.AddComponent<AmbientLife>();
                life.NearestThreat = NearestMember;
                life.Attach(World);
            }

            var spawns = WorldGen.SpawnsFromSeed(seed);
            var sp = spawnIndex >= 0 && spawnIndex < spawns.Length ? spawns[spawnIndex] : PickLivelySpawn(spawns);
            var camp = new Vector3(sp.cx + 0.5f, 0, sp.cy + 0.5f);
            camp.y = World.Sampler.SurfaceY(camp.x, camp.z);
            CampPosition = camp;
            CampfireView.Create(worldRoot.transform, World, camp, playerColor, Clock);
            if (Clock != null) World.SetSeason(Clock.Season);
            Landschaft.WetterEffekte.Create(worldRoot.transform,
                () => Clock != null ? (int)Clock.Season : 1, () => Rig != null ? Rig.Focus : Vector3.zero);   // Schnee, Laub, Blüten
            if (nebelDesKrieges)
                Nebel = NebelDesKrieges.Create(worldRoot.transform, World, Sichtquellen);

            for (int i = 0; i < tribeSize; i++)
            {
                var look = HumanLook.FromSeed(seed * 31 + i, playerColor, i == 0);
                if (i == 1) look.Tool = ToolKind.Basket;
                var go = new GameObject(i == 0 ? "Häuptling" : $"Stammesmitglied {i}");
                go.transform.SetParent(worldRoot.transform, false);
                var m = go.AddComponent<TribeMember>();
                var fig = VoxelFigure.Create(VoxelCreatures.Human(look), go.transform, "Figur");
                m.Init(World, fig, camp, i, playerColor, Clock);
                m.IsChief = i == 0;
                float a = i * Mathf.PI * 2f / tribeSize;
                m.Teleport(camp + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.8f);
                m.Harvested = OnHarvested;
                Tribe.Add(m);
            }
            Rig.SetFocus(camp, true);
            Message($"Neue Welt – Seed {seed}. Klicke auf Bäume, Büsche oder Steine zum Sammeln.");
        }

        Vector3? NearestMember(Vector3 p)
        {
            Vector3? best = null;
            float bd = float.MaxValue;
            foreach (var m in Tribe)
            {
                if (m == null) continue;
                float d = (m.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = m.transform.position; }
            }
            return best;
        }

        SpawnArea PickLivelySpawn(SpawnArea[] spawns)
        {
            var ts = new TerrainSampler(seed);
            SpawnArea best = spawns[0];
            float bestScore = float.MinValue;
            foreach (var s in spawns)
            {
                var biomes = new HashSet<Biome>();
                int trees = 0, water = 0, rough = 0;
                for (int dj = -12; dj <= 12; dj += 2)
                    for (int di = -12; di <= 12; di += 2)
                    {
                        int i = s.cx + di, j = s.cy + dj;
                        var t = ts.Tile(i, j);
                        biomes.Add(t.biome);
                        if (t.IsWater) water++;
                        if (t.biome == Biome.Felsen || t.biome == Biome.Gebirge) rough++;
                        if (WorldGen.HasTreeAt(seed, i, j)) trees++;
                    }
                float score = biomes.Count * 2f + Mathf.Min(trees, 40) * 0.12f + (water > 0 ? 3f : 0) + Mathf.Min(rough, 10) * 0.15f - Mathf.Max(0, water - 40) * 0.1f;
                if (score > bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        void OnHarvested(TribeMember m, PropInstance p)
        {
            string res; int amount;
            switch (p.Resource)
            {
                case ResourceType.Tree: res = "Holz"; amount = WorldGen.TreeWoodAt(seed, p.I, p.J); break;
                case ResourceType.Sequoia: res = "Holz"; amount = 60; break;
                case ResourceType.Bush: res = "Beeren"; amount = WorldGen.BushBerriesAt(seed, p.I, p.J); break;
                case ResourceType.Stone: res = "Stein"; amount = WorldGen.StoneAmountAt(seed, p.I, p.J); break;
                case ResourceType.Herb: res = "Kräuter"; amount = WorldGen.KreuterAmountAt(seed, p.I, p.J); break;
                case ResourceType.Mushroom: res = "Pilze"; amount = WorldGen.MushroomAmountAt(seed, p.I, p.J); break;
                case ResourceType.Cactus: res = "Kaktus"; amount = WorldGen.CactusYieldAt(seed, p.I, p.J); break;
                default: return;
            }
            Stock[res] += amount;
            World.RemoveResource(p.Id, p.I, p.J);
            Message($"+{amount} {res}");
        }

        public void Message(string text) { LastMessage = text; MessageTime = Time.time; }

        // ------------------------------------------------------------ input

        void Update()
        {
            if (Clock != null) Clock.timeScale = timeScale;
            if (Clock != null && World != null && World.Season != Clock.Season) { World.SetSeason(Clock.Season); Nebel?.Auffrischen(); }
            if (InputShim.KeyDown(KeyId.Digit1)) Clock.JumpToSeason(Season.Spring);
            if (InputShim.KeyDown(KeyId.Digit2)) Clock.JumpToSeason(Season.Summer);
            if (InputShim.KeyDown(KeyId.Digit3)) Clock.JumpToSeason(Season.Autumn);
            if (InputShim.KeyDown(KeyId.Digit4)) Clock.JumpToSeason(Season.Winter);
            if (InputShim.KeyDown(KeyId.T)) CycleTimeScale();
            if (InputShim.KeyDown(KeyId.N)) SetNight(!Clock.IsNight);
            if (InputShim.KeyDown(KeyId.Space)) Clock.paused = !Clock.paused;
            if (InputShim.KeyDown(KeyId.F) && !gallery) Rig.SetFocus(CampPosition);
            if (InputShim.KeyDown(KeyId.H)) hud.ToggleHelp();
            if (InputShim.KeyDown(KeyId.Tab)) SelectAll(!AnySelected());

            if (gallery || World == null) return;
            HandleClick();
        }

        public void CycleTimeScale()
        {
            timeScale = timeScale < 1.5f ? 8f : timeScale < 20f ? 40f : 1f;
            Message($"Zeit ×{timeScale:0}");
        }

        public void SetNight(bool night) => Clock.SetClockHours(night ? 22f : 9.5f);

        bool AnySelected()
        {
            foreach (var m in Tribe) if (m.Selected) return true;
            return false;
        }

        void SelectAll(bool on) { foreach (var m in Tribe) m.Selected = on; }

        void HandleClick()
        {
            // A click is a short press without movement: mouse, pen or a single finger (pinch cancels it).
            if (InputShim.PrimaryDown)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                pressValid = !overUi;
                pressPos = InputShim.PrimaryPosition;
                pressTime = Time.unscaledTime;
            }
            if (InputShim.TouchCount > 1) pressValid = false;
            if (!InputShim.PrimaryUp || !pressValid) return;
            pressValid = false;
            var pointer = InputShim.PrimaryPosition;
            if ((pointer - pressPos).magnitude > 12f || Time.unscaledTime - pressTime > 0.6f) return;

            var ray = Rig.ScreenRay(pointer);
            if (!World.Raycast(ray, out var hit)) return;

            // Click on a tribe member: select it.
            TribeMember clicked = null;
            foreach (var m in Tribe)
            {
                var p = m.transform.position;
                if (new Vector2(p.x - hit.x, p.z - hit.z).magnitude < 0.45f) { clicked = m; break; }
            }
            if (clicked != null)
            {
                bool add = InputShim.Key(KeyId.Shift);
                if (!add) SelectAll(false);
                clicked.Selected = true;
                return;
            }

            var selected = Tribe.FindAll(m => m.Selected);
            if (selected.Count == 0) selected = new List<TribeMember>(Tribe);

            if (World.FindResource(hit, 0.75f, out var res, out var chunk))
            {
                var rp = chunk.WorldPos(res);
                // The nearest free member gathers; the others come along.
                TribeMember worker = null;
                float bd = float.MaxValue;
                foreach (var m in selected)
                {
                    if (m.Busy) continue;
                    float d = (m.transform.position - rp).sqrMagnitude;
                    if (d < bd) { bd = d; worker = m; }
                }
                if (worker == null) worker = selected[0];
                var dir = (worker.transform.position - rp); dir.y = 0;
                var stand = rp + (dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back) * 0.55f;
                worker.Command(stand, res);
                Message($"{worker.name} sammelt: {Name(res.Resource)}");
                return;
            }

            // Move in formation.
            for (int i = 0; i < selected.Count; i++)
            {
                float a = i * 2.399f;
                float r = i == 0 ? 0 : 0.45f * Mathf.Sqrt(i);
                selected[i].Command(hit + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
            }
        }

        static string Name(ResourceType r)
        {
            switch (r)
            {
                case ResourceType.Tree: return "Baum";
                case ResourceType.Sequoia: return "Mammutbaum";
                case ResourceType.Bush: return "Beerenbusch";
                case ResourceType.Stone: return "Stein";
                case ResourceType.Herb: return "Kräuter";
                case ResourceType.Mushroom: return "Pilze";
                case ResourceType.Cactus: return "Kaktus";
                default: return r.ToString();
            }
        }

        // ------------------------------------------------------------ gallery

        void BuildGallery()
        {
            worldRoot = new GameObject("Galerie");
            const int W = 44, D = 30;
            var ground = new VoxelGrid(W * 8, 3, D * 8, 1f / 8f) { Pivot = new Vec3(0, 0, 0) };
            for (int gz = 0; gz < D * 8; gz++)
                for (int gx = 0; gx < W * 8; gx++)
                {
                    uint h = WorldGen.Hash3(5, gx / 2, gz / 2);
                    byte top = (byte)(P.Wiesen + h % 3);
                    if ((gx / 8 + gz / 8) % 2 == 0 && h % 7 == 0) top = (byte)(P.Wiesen + 2);
                    ground.Set(gx, 0, gz, P.Bedrock); ground.Set(gx, 1, gz, P.SoilMeadow); ground.Set(gx, 2, gz, top);
                }
            var gm = new GameObject("Boden");
            gm.transform.SetParent(worldRoot.transform, false);
            gm.AddComponent<MeshFilter>().sharedMesh = VoxelMeshUtil.ToMesh(VoxelMesher.Build(ground), "Galerieboden");
            gm.AddComponent<MeshRenderer>().sharedMaterial = VoxelMaterials.Opaque;
            float gy = 3f / 8f;

            // Row 1-2: flora and objects
            var kinds = (PropKind[])System.Enum.GetValues(typeof(PropKind));
            float x0 = 2.5f, z = 4f;
            float x = x0;
            foreach (var k in kinds)
            {
                if (k == PropKind.Volcano) continue;
                int vars = Mathf.Min(VoxelModels.Variants(k), k == PropKind.Totem ? 2 : 3);
                float w = k == PropKind.Sequoia ? 3f : k == PropKind.Stonehenge ? 3.6f : k == PropKind.Steinkreis ? 2.8f : 1.6f;
                for (int v = 0; v < vars; v++)
                {
                    if (x + w > W - 1) { x = x0; z += 4.5f; }
                    var go = new GameObject($"{k} {v}");
                    go.transform.SetParent(worldRoot.transform, false);
                    go.transform.position = new Vector3(x + w * 0.5f, gy, z);
                    go.AddComponent<MeshFilter>().sharedMesh = VoxelMeshUtil.Shared(VoxelModels.Get(k, v), $"{k}-{v}");
                    go.AddComponent<MeshRenderer>().sharedMaterials = new[] { VoxelMaterials.Opaque, VoxelMaterials.Cutout };
                    x += w;
                }
            }
            // Volcano at the edge
            var vol = new GameObject("Volcano");
            vol.transform.SetParent(worldRoot.transform, false);
            vol.transform.position = new Vector3(W - 4f, gy, D - 4.5f);
            vol.AddComponent<MeshFilter>().sharedMesh = VoxelMeshUtil.Shared(VoxelModels.Get(PropKind.Volcano, 0), "Volcano-0");
            vol.AddComponent<MeshRenderer>().sharedMaterials = new[] { VoxelMaterials.Opaque, VoxelMaterials.Cutout };

            // Animals and people walking on the spot
            z += 5f; x = x0;
            foreach (CreatureKind k in System.Enum.GetValues(typeof(CreatureKind)))
            {
                var model = k == CreatureKind.Human ? VoxelCreatures.Human(HumanLook.FromSeed(3, 0, true)) : VoxelCreatures.Get(k, 0);
                float w = Mathf.Max(1.2f, model.Length + 0.8f);
                if (x + w > W - 8) { x = x0; z += 3.2f; }
                var fig = VoxelFigure.Create(model, worldRoot.transform, k.ToString());
                fig.transform.position = new Vector3(x + w * 0.5f, k == CreatureKind.Fish ? gy + 0.3f : gy, z);
                fig.transform.rotation = Quaternion.Euler(0, 200f, 0);
                fig.pose = VoxelFigure.Pose.Walk;
                fig.speed = model.WalkSpeed * 0.5f;
                x += w;
            }
            for (int i = 0; i < 6; i++)
            {
                var look = HumanLook.FromSeed(i * 17 + 2, i, i == 0);
                var fig = VoxelFigure.Create(VoxelCreatures.Human(look), worldRoot.transform, $"Mensch {i}");
                fig.transform.position = new Vector3(x0 + i * 0.9f, gy, z + 3f);
                fig.transform.rotation = Quaternion.Euler(0, 190f, 0);
                fig.pose = i % 3 == 1 ? VoxelFigure.Pose.Work : i % 3 == 2 ? VoxelFigure.Pose.Sit : VoxelFigure.Pose.Idle;
            }
            CampPosition = new Vector3(W * 0.5f, gy, D * 0.5f);
            Rig.GroundHeight = null;
            Rig.SetZoom(26f, true);
            Rig.SetFocus(new Vector3(W * 0.4f, gy, D * 0.45f), true);
            Message("Modell-Galerie: alle Voxel-Modelle. Q/E dreht, 1–4 wechselt die Jahreszeit.");
        }
    }
}
