using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Katalog der Low-Poly-FBX-Modelle (Assets/Landschaft) für das Spiel: je Modellname die vier
    /// Jahreszeiten-Prefabs oder ein einzelnes Prefab. Wird vom Editor-Skript (Menü "Landschaft")
    /// unter Assets/Landschaft/Resources/LandschaftModelle.asset erzeugt und zur Laufzeit per
    /// Resources.Load geladen. Eigenständig, ohne Spielcode: das Spiel ordnet seine Prop-Arten in
    /// JaegerUndSammler/Scripts/Runtime/LandschaftZuordnung.cs den Modellnamen zu (Umschalter, Plan Schritt 8).
    /// Jahreszeit: 0 Frühling, 1 Sommer, 2 Herbst, 3 Winter.
    /// </summary>
    public sealed class LandschaftModelle : ScriptableObject
    {
        public const string ResourceName = "LandschaftModelle";

        [Serializable]
        public sealed class Eintrag
        {
            public string Gruppe;          // Unterordner, z. B. "Baeume"
            public string Name;            // z. B. "Nadelbaum_01"
            public GameObject[] Jahreszeiten = new GameObject[4];   // Frühling, Sommer, Herbst, Winter
            public GameObject Einzeln;     // Modell ohne Jahreszeiten
            public float Hoehe;

            public GameObject Fuer(int jahreszeit)
            {
                var g = Jahreszeiten != null && Jahreszeiten.Length == 4 ? Jahreszeiten[Mathf.Clamp(jahreszeit, 0, 3)] : null;
                return g != null ? g : Einzeln;
            }
        }

        public List<Eintrag> Eintraege = new List<Eintrag>();

        Dictionary<string, Eintrag> byName;
        static LandschaftModelle geladen; static bool gesucht;

        /// <summary>Katalog aus Resources, null wenn das Projekt (noch) keinen hat.</summary>
        public static LandschaftModelle Laden()
        {
            if (!gesucht) { gesucht = true; geladen = Resources.Load<LandschaftModelle>(ResourceName); }
            return geladen;
        }

        public Eintrag Finde(string name)
        {
            if (byName == null)
            {
                byName = new Dictionary<string, Eintrag>();
                foreach (var e in Eintraege) if (e != null && !string.IsNullOrEmpty(e.Name)) byName[e.Name] = e;
            }
            return byName.TryGetValue(name, out var r) ? r : null;
        }

        /// <summary>Prefab eines Modells in der Jahreszeit (0–3); null, wenn es das Modell nicht gibt.</summary>
        public GameObject Get(string name, int jahreszeit = 1) => Finde(name)?.Fuer(jahreszeit);

        /// <summary>Erstes vorhandene Modell aus einer Namensliste, ab Index <paramref name="start"/> (Variante).</summary>
        public GameObject Get(string[] namen, int start, int jahreszeit)
        {
            if (namen == null || namen.Length == 0) return null;
            for (int k = 0; k < namen.Length; k++)
            {
                var go = Get(namen[(Math.Abs(start) + k) % namen.Length], jahreszeit);
                if (go != null) return go;
            }
            return null;
        }
    }
}
