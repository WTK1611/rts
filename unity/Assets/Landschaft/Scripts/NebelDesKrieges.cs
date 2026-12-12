using System;
using System.Collections.Generic;
using JaegerUndSammler;
using JaegerUndSammler.Core;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Nebel des Krieges, einfache Fassung ohne eigenen Shader (Plan Abschnitt 11): Chunks, die noch kein
    /// Stammesmitglied gesehen hat, bleiben unsichtbar; schon erkundete, aber gerade nicht gesehene Chunks
    /// werden über MaterialPropertyBlocks abgedunkelt und entsättigt; Chunks in Sichtweite sind normal.
    /// Arbeitet auf Chunk-Ebene (16 × 16 Kacheln). Eine feinere Fassung je Kachel kommt mit der
    /// Server-Anbindung als Shader, dort liefert der Server die Sichtkreise.
    /// </summary>
    public sealed class NebelDesKrieges : MonoBehaviour
    {
        public WorldStreamer World;
        /// <summary>Liefert die Positionen, von denen aus gesehen wird (Stamm, Lager).</summary>
        public Func<IEnumerable<Vector3>> Sichtquellen;
        public float sichtweite = 9f;
        public Color erkundet = new Color(0.42f, 0.44f, 0.5f);
        public float intervall = 0.25f;

        readonly HashSet<(int, int)> bekannt = new HashSet<(int, int)>();
        readonly Dictionary<(int, int), int> zustand = new Dictionary<(int, int), int>(); // 0 unbekannt, 1 erkundet, 2 sichtbar
        readonly List<Vector3> quellen = new List<Vector3>();
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");
        MaterialPropertyBlock mpb;
        float timer;

        public static NebelDesKrieges Create(Transform parent, WorldStreamer world, Func<IEnumerable<Vector3>> quellen)
        {
            var go = new GameObject("Nebel des Krieges");
            go.transform.SetParent(parent, false);
            var n = go.AddComponent<NebelDesKrieges>();
            n.World = world; n.Sichtquellen = quellen;
            return n;
        }

        void OnEnable()
        {
            mpb = new MaterialPropertyBlock();
            if (World != null) { World.ChunkLoaded += OnChunk; World.ChunkUnloaded += OnChunkWeg; }
        }

        void OnDisable()
        {
            if (World != null) { World.ChunkLoaded -= OnChunk; World.ChunkUnloaded -= OnChunkWeg; }
        }

        void OnChunk(ChunkView c) { zustand[(c.CX, c.CZ)] = -1; Anwenden(c, Zustand(c)); }
        void OnChunkWeg(ChunkView c) => zustand.Remove((c.CX, c.CZ));

        void Update()
        {
            if (World == null) return;
            timer -= Time.deltaTime;
            if (timer > 0) return;
            timer = intervall;
            quellen.Clear();
            if (Sichtquellen != null) quellen.AddRange(Sichtquellen());
            foreach (var kv in World.Chunks) Anwenden(kv.Value, Zustand(kv.Value));
        }

        int Zustand(ChunkView c)
        {
            int n = TerrainBuilder.ChunkTiles;
            float x0 = c.CX * n, z0 = c.CZ * n, x1 = x0 + n, z1 = z0 + n;
            bool sicht = false;
            foreach (var q in quellen)
            {
                // Abstand Punkt → Chunk-Rechteck
                float dx = Mathf.Max(x0 - q.x, 0, q.x - x1), dz = Mathf.Max(z0 - q.z, 0, q.z - z1);
                if (dx * dx + dz * dz <= sichtweite * sichtweite) { sicht = true; break; }
            }
            var key = (c.CX, c.CZ);
            if (sicht) { bekannt.Add(key); return 2; }
            return bekannt.Contains(key) ? 1 : 0;
        }

        void Anwenden(ChunkView c, int z)
        {
            var key = (c.CX, c.CZ);
            if (zustand.TryGetValue(key, out var alt) && alt == z) return;
            zustand[key] = z;
            if (c.Root == null) return;
            c.Root.SetActive(z > 0);
            if (z == 0) return;
            foreach (var r in c.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (z == 2) { r.SetPropertyBlock(null); continue; }
                mpb.Clear();
                mpb.SetColor(BaseColor, erkundet);
                mpb.SetColor(ColorId, erkundet);
                r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>Nach einem Jahreszeiten- oder Prop-Wechsel die Abdunklung neu setzen.</summary>
        public void Auffrischen() { foreach (var k in new List<(int, int)>(zustand.Keys)) zustand[k] = -1; timer = 0; }
    }
}
