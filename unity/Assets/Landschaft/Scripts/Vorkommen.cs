using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Erschöpfbarer Vorrat an einem Weltobjekt (Beeren am Strauch): jeder Sammelgang nimmt Beeren, der Strauch
    /// zeigt nur noch so viele Beeren, wie übrig sind (Dreiecke des Beeren-Teilnetzes werden anteilig weggelassen),
    /// und wächst in Sommer und Herbst langsam nach. Gilt für alle vier Jahreszeiten-Varianten des Objekts.
    /// Außer Sicht des Stammes (<see cref="Sichtfeld.Gesehen"/>) bleibt der zuletzt gesehene Vorrat stehen; erst wenn
    /// wieder jemand hinsieht, zeigt der Strauch, was inzwischen nachgewachsen ist.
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
        float uhr; int gezeigt = -1, versatz = -1;   // versatz: Prüftakt verteilt über die Sträucher
        public static readonly List<Vorkommen> Alle = new List<Vorkommen>();

        void OnEnable() { Alle.Add(this); Sammle(); Zeige(); }
        void OnDisable()
        {
            Alle.Remove(this);
            foreach (var t in teile) if (t.Filter != null && t.Original != null) t.Filter.sharedMesh = t.Original;
            foreach (var k in kopien) if (k != null) Entsorge(k);
            teile.Clear(); kopien.Clear(); gezeigt = -1;
        }

        readonly List<Mesh> kopien = new List<Mesh>();
        static void Entsorge(Mesh m) { if (Application.isPlaying) UnityEngine.Object.Destroy(m); else UnityEngine.Object.DestroyImmediate(m); }

        /// <summary>Teilnetze mit dem Vorratsmaterial in allen Kind-Renderern (alle Jahreszeiten) finden. Je Mesh genau eine Kopie,
        /// auch wenn mehrere Teilnetze Beeren tragen (Frühling: Blüten und Beeren); gelesen wird immer aus dem Original.</summary>
        void Sammle()
        {
            teile.Clear(); kopien.Clear();
            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var original = mf.sharedMesh; var mats = mr.sharedMaterials; Mesh kopie = null;
                for (int i = 0; i < mats.Length && i < original.subMeshCount; i++)
                {
                    if (mats[i] == null || !mats[i].name.Contains(Materialteil)) continue;
                    if (!original.isReadable) { Debug.LogWarning($"[Vorkommen] {name}: Mesh {original.name} ist nicht lesbar (Read/Write im Import aktivieren), Vorrat wird nicht am Modell gezeigt."); break; }
                    if (kopie == null) { kopie = Instantiate(original); kopie.name = original.name + " (Vorrat)"; kopien.Add(kopie); }
                    teile.Add(new Teil { Filter = mf, Original = original, Kopie = kopie, Index = i, Dreiecke = original.GetTriangles(i) });
                }
                if (kopie != null) mf.sharedMesh = kopie;
            }
        }

        public bool Leer => Vorrat <= 0;

        /// <summary>Nimmt bis zu menge Einheiten; gibt zurück, wie viele es wirklich waren.</summary>
        public int Nimm(int menge)
        {
            int n = Mathf.Clamp(menge, 0, Vorrat); Vorrat -= n; Zeige(true); return n;   // wer nimmt, steht daneben und sieht es
        }

        /// <summary>Vorrat, den der Spieler gerade am Modell sieht (zuletzt gesehener Stand).</summary>
        public int Gezeigt => gezeigt;

        void Update()
        {
            if (versatz < 0) versatz = Random.Range(0, 15);
            if (gezeigt != Vorrat && (Time.frameCount + versatz) % 15 == 0) Zeige();   // nachholen, sobald jemand hinsieht
            if (Vorrat >= Max || Nachwuchs <= 0f) return;
            var j = Jahresverlauf.Aktiv; if (j == null || (j.Jahreszeit != 1 && j.Jahreszeit != 2)) return;   // nur Sommer und Herbst
            if ((uhr += Time.deltaTime) >= Nachwuchs) { uhr -= Nachwuchs; Vorrat++; Zeige(); }
        }

        /// <summary>Beeren-Dreiecke anteilig zeigen: bei vollem Vorrat alle, bei leerem keine.</summary>
        void Zeige(bool sicher = false)
        {
            if (Vorrat == gezeigt) return;
            if (!sicher && gezeigt >= 0 && Application.isPlaying && !Sichtfeld.Gesehen(transform.position)) return;   // außer Sicht: Stand bleibt
            gezeigt = Vorrat;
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
