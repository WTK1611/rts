using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Erschöpfbarer Vorrat an einem Weltobjekt (Beeren am Strauch): jeder Sammelgang nimmt Beeren, der Strauch
    /// zeigt nur noch so viele Beeren, wie übrig sind (Dreiecke des Beeren-Teilnetzes werden anteilig weggelassen),
    /// und wächst in Sommer und Herbst langsam nach. Gilt für alle vier Jahreszeiten-Varianten des Objekts.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Vorkommen : MonoBehaviour
    {
        public string Schluessel = "Beeren";
        [Tooltip("Höchstvorrat; ein Gang nimmt die Ertragsmenge des Sammlers (2)")] public int Max = 8;
        public int Vorrat = 8;
        [Tooltip("Sekunden je nachgewachsener Einheit (nur Sommer und Herbst)")] public float Nachwuchs = 40f;
        [Tooltip("Teil des Materialnamens, der das Teilnetz mit dem Vorrat kennzeichnet")] public string Materialteil = "Beere";

        sealed class Teil { public MeshFilter Filter; public Mesh Original; public Mesh Kopie; public int Index; public int[] Dreiecke; }
        readonly List<Teil> teile = new List<Teil>();
        float uhr; int gezeigt = -1;
        public static readonly List<Vorkommen> Alle = new List<Vorkommen>();

        void OnEnable() { Alle.Add(this); Sammle(); Zeige(); }
        void OnDisable() { Alle.Remove(this); foreach (var t in teile) if (t.Filter != null && t.Original != null) t.Filter.sharedMesh = t.Original; teile.Clear(); gezeigt = -1; }

        /// <summary>Teilnetze mit dem Vorratsmaterial in allen Kind-Renderern (alle Jahreszeiten) finden.</summary>
        void Sammle()
        {
            teile.Clear();
            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mats = mr.sharedMaterials;
                for (int i = 0; i < mats.Length && i < mf.sharedMesh.subMeshCount; i++)
                {
                    if (mats[i] == null || !mats[i].name.Contains(Materialteil)) continue;
                    var kopie = Instantiate(mf.sharedMesh); kopie.name = mf.sharedMesh.name + " (Vorrat)";
                    teile.Add(new Teil { Filter = mf, Original = mf.sharedMesh, Kopie = kopie, Index = i, Dreiecke = mf.sharedMesh.GetTriangles(i) });
                    mf.sharedMesh = kopie;
                }
            }
        }

        public bool Leer => Vorrat <= 0;

        /// <summary>Nimmt bis zu menge Einheiten; gibt zurück, wie viele es wirklich waren.</summary>
        public int Nimm(int menge)
        {
            int n = Mathf.Clamp(menge, 0, Vorrat); Vorrat -= n; Zeige(); return n;
        }

        void Update()
        {
            if (Vorrat >= Max || Nachwuchs <= 0f) return;
            var j = Jahresverlauf.Aktiv; if (j == null || (j.Jahreszeit != 1 && j.Jahreszeit != 2)) return;   // nur Sommer und Herbst
            if ((uhr += Time.deltaTime) >= Nachwuchs) { uhr -= Nachwuchs; Vorrat++; Zeige(); }
        }

        /// <summary>Beeren-Dreiecke anteilig zeigen: bei vollem Vorrat alle, bei leerem keine.</summary>
        void Zeige()
        {
            if (Vorrat == gezeigt) return; gezeigt = Vorrat;
            float anteil = Max > 0 ? Mathf.Clamp01((float)Vorrat / Max) : 1f;
            foreach (var t in teile)
            {
                if (t.Kopie == null) continue;
                int n = Mathf.RoundToInt(t.Dreiecke.Length / 3 * anteil) * 3;
                var sub = new int[n]; System.Array.Copy(t.Dreiecke, sub, n);
                t.Kopie.SetTriangles(sub, t.Index, false);
            }
        }
    }
}
