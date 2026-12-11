using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace JaegerUndSammler
{
    /// <summary>
    /// Assembles a CreatureModel from parts and animates it procedurally:
    /// walk cycle (diagonal pairs for four-legged animals), work, sit, idle.
    /// </summary>
    public sealed class VoxelFigure : MonoBehaviour
    {
        public enum Pose { Idle, Walk, Work, Sit, Swim }

        public CreatureModel Model { get; private set; }
        public Pose pose = Pose.Idle;
        /// <summary>Current speed in m/s (controls the walk animation).</summary>
        public float speed;

        readonly Dictionary<PartRole, Transform> parts = new Dictionary<PartRole, Transform>();
        readonly Dictionary<PartRole, Vector3> basePos = new Dictionary<PartRole, Vector3>();
        float phase, idleSeed, sitBlend, workBlend;

        public static VoxelFigure Create(CreatureModel model, Transform parent, string name)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var f = go.AddComponent<VoxelFigure>();
            f.Build(model);
            return f;
        }

        void Build(CreatureModel model)
        {
            Model = model;
            idleSeed = Random.value * 100f;
            var body = model.Find(PartRole.Body);
            var bodyJoint = body != null ? VoxelMeshUtil.V(body.Joint) : Vector3.zero;
            // Body first, then the rest (head before trunk).
            var order = new List<CreaturePart>(model.Parts);
            order.Sort((a, b) => Rank(a.Role).CompareTo(Rank(b.Role)));
            foreach (var p in order)
            {
                var go = new GameObject(p.Role.ToString());
                Transform parent = transform;
                Vector3 parentJoint = Vector3.zero;
                if (!p.IsRoot)
                {
                    var pr = p.Parent;
                    if (parts.TryGetValue(pr, out var pt))
                    {
                        parent = pt;
                        var pp = model.Find(pr);
                        parentJoint = pp != null ? VoxelMeshUtil.V(pp.Joint) : bodyJoint;
                    }
                }
                go.transform.SetParent(parent, false);
                var lp = VoxelMeshUtil.V(p.Joint) - parentJoint;
                go.transform.localPosition = lp;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = VoxelMeshUtil.Shared(p.Mesh, $"{model.Kind}-{p.Role}");
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = VoxelMaterials.Opaque;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.lightProbeUsage = LightProbeUsage.Off;
                parts[p.Role] = go.transform;
                basePos[p.Role] = lp;
            }
        }

        static int Rank(PartRole r) => r == PartRole.Body ? 0 : r == PartRole.Head ? 1 : r == PartRole.ArmR ? 2 : 3;

        public Transform Part(PartRole r) => parts.TryGetValue(r, out var t) ? t : null;

        void Rot(PartRole r, Quaternion q) { if (parts.TryGetValue(r, out var t)) t.localRotation = q; }
        void Pos(PartRole r, Vector3 offset) { if (parts.TryGetValue(r, out var t)) t.localPosition = basePos[r] + offset; }

        void LateUpdate()
        {
            if (Model == null) return;
            float dt = Time.deltaTime;
            float t = Time.time + idleSeed;
            float ws = Mathf.Max(0.1f, Model.WalkSpeed);
            float move = Mathf.Clamp01(speed / ws);
            bool human = Model.Kind == CreatureKind.Human;
            float stride = human ? Model.Height * 0.55f : Mathf.Max(0.25f, Model.Length * 0.45f);
            phase += speed / stride * Mathf.PI * dt;
            if (pose == Pose.Idle && move < 0.05f) phase = Mathf.Lerp(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, dt * 6f);

            sitBlend = Mathf.MoveTowards(sitBlend, pose == Pose.Sit ? 1f : 0f, dt * 2.5f);
            workBlend = Mathf.MoveTowards(workBlend, pose == Pose.Work ? 1f : 0f, dt * 4f);

            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float amp = 34f * move;
            float bob = Mathf.Abs(s) * Model.Height * 0.035f * move;
            float breathe = Mathf.Sin(t * 2.1f) * Model.Height * 0.006f;

            if (Model.Kind == CreatureKind.Fish)
            {
                Rot(PartRole.Tail, Quaternion.Euler(0, Mathf.Sin(t * (6f + speed * 6f)) * 32f, 0));
                Rot(PartRole.Body, Quaternion.Euler(0, Mathf.Sin(t * (6f + speed * 6f) - 1f) * 6f, 0));
                return;
            }

            if (human)
            {
                float sit = sitBlend;
                float legL = s * amp, legR = -s * amp;
                Rot(PartRole.LegL, Quaternion.Euler(Mathf.Lerp(legL, -85f, sit), 0, Mathf.Lerp(0, -6f, sit)));
                Rot(PartRole.LegR, Quaternion.Euler(Mathf.Lerp(legR, -85f, sit), 0, Mathf.Lerp(0, 6f, sit)));
                float sitDrop = -Model.Height * 0.3f * sit;
                Pos(PartRole.Body, new Vector3(0, bob + breathe + sitDrop, 0));
                Pos(PartRole.LegL, new Vector3(0, sitDrop, 0));
                Pos(PartRole.LegR, new Vector3(0, sitDrop, 0));
                float armSwing = -s * amp * 0.8f;
                float chop = workBlend * (-70f + Mathf.Sin(t * 9f) * 55f);
                Rot(PartRole.ArmL, Quaternion.Euler(Mathf.Lerp(-s * -amp * 0.8f, -40f, sit) + workBlend * -30f, 0, -4f));
                Rot(PartRole.ArmR, Quaternion.Euler(Mathf.Lerp(armSwing, -40f, sit) + chop, 0, 4f));
                Rot(PartRole.Body, Quaternion.Euler(workBlend * (8f + Mathf.Sin(t * 9f) * 4f) + sit * 4f, 0, 0));
                float look = (Mathf.PerlinNoise(t * 0.25f, idleSeed) - 0.5f) * 70f * (1f - move);
                Rot(PartRole.Head, Quaternion.Euler(Mathf.Sin(t * 1.3f) * 2f, look, 0));
                return;
            }

            // Four-legged: FL+BR together, FR+BL opposite.
            Rot(PartRole.LegFL, Quaternion.Euler(s * amp, 0, 0));
            Rot(PartRole.LegBR, Quaternion.Euler(s * amp, 0, 0));
            Rot(PartRole.LegFR, Quaternion.Euler(-s * amp, 0, 0));
            Rot(PartRole.LegBL, Quaternion.Euler(-s * amp, 0, 0));
            Pos(PartRole.Body, new Vector3(0, bob + breathe, 0));
            float graze = pose == Pose.Work ? 1f : 0f;
            float headPitch = Mathf.Sin(phase * 2f) * 4f * move + graze * (35f + Mathf.Sin(t * 3f) * 6f);
            float headYaw = (Mathf.PerlinNoise(t * 0.2f, idleSeed) - 0.5f) * 40f * (1f - move);
            Rot(PartRole.Head, Quaternion.Euler(headPitch, headYaw, 0));
            Rot(PartRole.Tail, Quaternion.Euler(10f + Mathf.Sin(t * 2.4f) * 6f, Mathf.Sin(t * (3f + move * 6f)) * 22f, 0));
            Rot(PartRole.Trunk, Quaternion.Euler(Mathf.Sin(t * 1.4f) * 12f - move * 10f, Mathf.Sin(t * 0.9f) * 10f, 0));
        }
    }
}
