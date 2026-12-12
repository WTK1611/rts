using System;
using System.Collections.Generic;
using JaegerUndSammler.Core;
using UnityEngine;

namespace Landschaft
{
    /// <summary>
    /// Katalog der Low-Poly-FBX-Modelle (Assets/Landschaft) für das Spiel: je Modellname die vier
    /// Jahreszeiten-Prefabs oder ein einzelnes Prefab. Wird vom Editor-Skript (Menü "Landschaft")
    /// unter Assets/Landschaft/Resources/LandschaftModelle.asset erzeugt und zur Laufzeit per
    /// Resources.Load geladen. <see cref="Get(PropKind,int,Season)"/> liefert das Prefab für
    /// eine Prop-Art des Spiels (Umschalter Voxel → FBX, Plan Schritt 8).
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

            public GameObject Fuer(Season s)
            {
                var g = Jahreszeiten != null && Jahreszeiten.Length == 4 ? Jahreszeiten[(int)s] : null;
                return g != null ? g : Einzeln;
            }
        }

        public List<Eintrag> Eintraege = new List<Eintrag>();

        /// <summary>Welche FBX-Modelle eine Prop-Art des Spiels vertreten; die Variante wählt daraus.</summary>
        public static readonly Dictionary<PropKind, string[]> Zuordnung = new Dictionary<PropKind, string[]>
        {
            { PropKind.TreeDeciduous, new[] { "Laubbaum_01", "Laubbaum_02", "Laubbaum_03" } },
            { PropKind.TreeConifer,   new[] { "Nadelbaum_01", "Nadelbaum_02", "Nadelbaum_03" } },
            { PropKind.Sequoia,       new[] { "Mammutbaum_01" } },
            { PropKind.Bush,          new[] { "Beerenstrauch_01", "Beerenstrauch_02", "Busch_01" } },
            { PropKind.Stone,         new[] { "Stein_01", "Stein_02", "Stein_03", "Fels_01" } },
            { PropKind.Mushroom,      new[] { "Pilze_01", "Pilze_02", "Pilze_03" } },
            { PropKind.Herb,          new[] { "Kraut_01" } },
            { PropKind.Cactus,        new[] { "Kaktus_01", "Kaktus_02" } },
            { PropKind.GrassTuft,     new[] { "Gras_01" } },
            { PropKind.Flowers,       new[] { "Gras_02" } },
            { PropKind.DryGrass,      new[] { "Trockengras_01" } },
            { PropKind.Reeds,         new[] { "Schilf_01" } },
            { PropKind.Pebbles,       new[] { "Kiesel_01" } },
            { PropKind.Volcano,       new[] { "Vulkan_01" } },
            { PropKind.Stonehenge,    new[] { "Stonehenge_01" } },
            { PropKind.Steinkreis,    new[] { "Steinkreis_01" } },
            { PropKind.Monolith,      new[] { "Monolith_01" } },
            { PropKind.Campfire,      new[] { "Lagerfeuer_01" } },
            { PropKind.Totem,         new[] { "Totem_02" } },
            { PropKind.Tent,          new[] { "Zelt_01" } },
            { PropKind.LogPile,       new[] { "Holzstapel_01" } },
            { PropKind.FlameSmall,    new[] { "Flamme_Klein" } },
            { PropKind.FlameMid,      new[] { "Flamme_Mittel" } },
            { PropKind.FlameBig,      new[] { "Flamme_Gross" } },
        };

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

        /// <summary>Prefab für eine Prop-Art, Variante und Jahreszeit; null, wenn kein Modell dafür da ist.</summary>
        public GameObject Get(PropKind kind, int variant, Season season)
        {
            if (!Zuordnung.TryGetValue(kind, out var names) || names.Length == 0) return null;
            // Zuerst die gewünschte Variante, dann die anderen, damit fehlende Dateien nicht ins Leere laufen
            for (int k = 0; k < names.Length; k++)
            {
                var e = Finde(names[(Math.Abs(variant) + k) % names.Length]);
                var go = e?.Fuer(season);
                if (go != null) return go;
            }
            return null;
        }

        public bool Hat(PropKind kind) => Get(kind, 0, Season.Summer) != null;
    }
}
