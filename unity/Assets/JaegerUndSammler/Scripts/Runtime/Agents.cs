using System;
using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;

namespace JaegerUndSammler
{
    /// <summary>Shared movement on the voxel terrain.</summary>
    public abstract class Walker : MonoBehaviour
    {
        public WorldStreamer World;
        public VoxelFigure Figure;
        public float turnSpeed = 540f;
        protected float y;

        protected bool MoveTowards(Vector3 target, float speed, float arriveDist = 0.15f)
        {
            var p = transform.position;
            var d = new Vector3(target.x - p.x, 0, target.z - p.z);
            float dist = d.magnitude;
            if (dist < arriveDist) { Figure.speed = Mathf.MoveTowards(Figure.speed, 0, Time.deltaTime * 6f); return true; }
            var dir = d / dist;
            Face(dir);
            float sp = Mathf.Min(speed, dist * 4f);
            var next = p + dir * sp * Time.deltaTime;
            if (!CanStand(next.x, next.z))
            {
                // Try sliding along an axis
                var nx = new Vector3(next.x, p.y, p.z);
                var nz = new Vector3(p.x, p.y, next.z);
                if (CanStand(nx.x, nx.z)) next = nx;
                else if (CanStand(nz.x, nz.z)) next = nz;
                else { Figure.speed = 0; return true; }
            }
            Figure.speed = Mathf.MoveTowards(Figure.speed, sp, Time.deltaTime * 8f);
            Place(next);
            return false;
        }

        protected virtual bool CanStand(float x, float z) => World.Sampler.Walkable(x, z);

        protected void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-4f) return;
            var target = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        protected void Place(Vector3 p)
        {
            float g = World.Sampler.SurfaceY(p.x, p.z);
            // Voxel steps: rise/fall softly
            y = Mathf.Abs(g - y) > 1f ? g : Mathf.MoveTowards(y, g, Time.deltaTime * 2.5f);
            transform.position = new Vector3(p.x, y, p.z);
        }

        public void Teleport(Vector3 p)
        {
            y = World.Sampler.SurfaceY(p.x, p.z);
            transform.position = new Vector3(p.x, y, p.z);
        }
    }

    /// <summary>Tribe member: obeys commands, gathers, sits at the fire at night.</summary>
    public sealed class TribeMember : Walker
    {
        public Vector3 Home;
        public int Slot;
        public bool IsChief;
        public DayNightCycle Clock;
        public Action<TribeMember, PropInstance> Harvested;

        Vector3? order;
        PropInstance? job;
        float jobTimer, wanderTimer;
        Vector3 wander;
        GameObject ring;

        public bool Selected
        {
            get => ring != null && ring.activeSelf;
            set { if (ring != null) ring.SetActive(value); }
        }

        public void Init(WorldStreamer world, VoxelFigure fig, Vector3 home, int slot, int player, DayNightCycle clock)
        {
            World = world; Figure = fig; Home = home; Slot = slot; Clock = clock;
            fig.transform.SetParent(transform, false);
            ring = new GameObject("Auswahl");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0, 0.02f, 0);
            ring.AddComponent<MeshFilter>().sharedMesh = SelectionRing(player);
            var mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = VoxelMaterials.Opaque;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.SetActive(false);
            wander = home;
        }

        static readonly Dictionary<int, Mesh> rings = new Dictionary<int, Mesh>();

        static Mesh SelectionRing(int player)
        {
            if (rings.TryGetValue(player, out var m) && m != null) return m;
            var g = new VoxelGrid(22, 1, 22, 1f / 32f);
            byte col = (byte)(P.Player + MathX.Mod(player, 10));
            for (int z = 0; z < 22; z++)
                for (int x = 0; x < 22; x++)
                {
                    float dx = x + 0.5f - 11, dz = z + 0.5f - 11;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > 8.6f && d < 10.4f) g.Set(x, 0, z, col);
                }
            m = VoxelMeshUtil.ToMesh(VoxelMesher.Build(g), "Auswahlring");
            rings[player] = m;
            return m;
        }

        public void Command(Vector3 target, PropInstance? resource = null)
        {
            order = target;
            job = resource;
            jobTimer = 0;
        }

        public bool Busy => job.HasValue;

        void Update()
        {
            if (World == null || Figure == null) return;
            bool night = Clock != null && Clock.IsNight;

            if (order.HasValue)
            {
                Figure.pose = VoxelFigure.Pose.Walk;
                if (MoveTowards(order.Value, Figure.Model.WalkSpeed * 1.2f, job.HasValue ? 0.55f : 0.15f))
                {
                    order = null;
                    if (job.HasValue) jobTimer = 3.5f;
                }
                return;
            }

            if (job.HasValue)
            {
                var j = job.Value;
                if (World.IsRemoved(j.Id)) { job = null; return; }
                Figure.pose = VoxelFigure.Pose.Work;
                Figure.speed = 0;
                jobTimer -= Time.deltaTime;
                if (jobTimer <= 0)
                {
                    job = null;
                    Harvested?.Invoke(this, j);
                }
                return;
            }

            if (night)
            {
                // Sit in a circle around the fire.
                float a = Slot * Mathf.PI * 2f / 8f + 0.4f;
                var seat = Home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.25f;
                if (MoveTowards(seat, Figure.Model.WalkSpeed, 0.12f))
                {
                    Figure.pose = VoxelFigure.Pose.Sit;
                    Face(Home - transform.position);
                }
                else Figure.pose = VoxelFigure.Pose.Walk;
                return;
            }

            // Stroll around the camp during the day.
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0)
            {
                wanderTimer = UnityEngine.Random.Range(3f, 8f);
                var off = UnityEngine.Random.insideUnitCircle * 4.5f;
                wander = Home + new Vector3(off.x, 0, off.y);
            }
            bool arrived = MoveTowards(wander, Figure.Model.WalkSpeed * 0.55f, 0.2f);
            Figure.pose = arrived ? VoxelFigure.Pose.Idle : VoxelFigure.Pose.Walk;
        }
    }

    /// <summary>Animal: grazes, wanders, flees from people. Fish swim in water tiles.</summary>
    public sealed class AnimalAgent : Walker
    {
        public Vector3 Home;
        public float roam = 6f;
        public float fleeRadius = 4f;
        public bool aquatic;
        public Func<Vector3, Vector3?> NearestThreat;

        Vector3 target;
        float timer;
        bool grazing;

        public void Init(WorldStreamer world, VoxelFigure fig, Vector3 home, bool water)
        {
            World = world; Figure = fig; Home = home; aquatic = water;
            fig.transform.SetParent(transform, false);
            target = home;
            timer = UnityEngine.Random.Range(0f, 3f);
            if (aquatic) Figure.pose = VoxelFigure.Pose.Swim;
        }

        protected override bool CanStand(float x, float z)
        {
            var t = World.Sampler.Tile(Mathf.FloorToInt(x), Mathf.FloorToInt(z));
            if (aquatic) return t.IsWater;
            if (Figure.Model.Kind == CreatureKind.Alligator) return t.IsWater || World.Sampler.NearWater(Mathf.FloorToInt(x), Mathf.FloorToInt(z));
            return World.Sampler.Walkable(x, z);
        }

        void Update()
        {
            if (World == null || Figure == null) return;
            float speed = Figure.Model.WalkSpeed;

            var threat = NearestThreat != null && !aquatic ? NearestThreat(transform.position) : null;
            if (threat.HasValue)
            {
                var away = transform.position - threat.Value; away.y = 0;
                if (away.sqrMagnitude < fleeRadius * fleeRadius)
                {
                    var flee = transform.position + away.normalized * 3f;
                    Figure.pose = VoxelFigure.Pose.Walk;
                    MoveTowards(flee, speed * 2.2f, 0.05f);
                    AfterMove();
                    return;
                }
            }

            timer -= Time.deltaTime;
            if (timer <= 0)
            {
                timer = UnityEngine.Random.Range(3f, 9f);
                grazing = !aquatic && UnityEngine.Random.value < 0.45f;
                var off = UnityEngine.Random.insideUnitCircle * roam;
                target = Home + new Vector3(off.x, 0, off.y);
            }
            if (grazing)
            {
                Figure.pose = VoxelFigure.Pose.Work;
                Figure.speed = Mathf.MoveTowards(Figure.speed, 0, Time.deltaTime * 4f);
            }
            else
            {
                bool arrived = MoveTowards(target, speed * (aquatic ? 0.6f : 0.5f), 0.3f);
                Figure.pose = aquatic ? VoxelFigure.Pose.Swim : arrived ? VoxelFigure.Pose.Idle : VoxelFigure.Pose.Walk;
            }
            AfterMove();
        }

        void AfterMove()
        {
            if (!aquatic) return;
            var p = transform.position;
            float bob = Mathf.Sin(Time.time * 2f + Home.x) * 0.02f;
            transform.position = new Vector3(p.x, TerrainSampler.WaterSurfaceY - 0.12f + bob, p.z);
        }
    }
}
