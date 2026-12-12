using System.Collections.Generic;
using JaegerUndSammler.Core;
using Landschaft;
using UnityEngine;

namespace JaegerUndSammler
{
    /// <summary>
    /// Welche Low-Poly-FBX-Modelle (Assets/Landschaft, Katalog <see cref="LandschaftModelle"/>) eine
    /// Prop-Art des Spiels vertreten; die Prop-Variante wählt daraus (Umschalter Voxel → FBX, Plan Schritt 8).
    /// </summary>
    public static class LandschaftZuordnung
    {
        public static readonly Dictionary<PropKind, string[]> Modelle = new Dictionary<PropKind, string[]>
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

        /// <summary>Prefab für eine Prop-Art, Variante und Jahreszeit; null, wenn kein Modell dafür da ist (bleibt Voxel).</summary>
        public static GameObject Get(this LandschaftModelle katalog, PropKind kind, int variant, Season season)
            => katalog != null && Modelle.TryGetValue(kind, out var namen) ? katalog.Get(namen, variant, (int)season) : null;
    }
}
