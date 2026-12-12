// Art direction "Lebendiges Diorama": warm, saturated low-poly colors,
// derived from the existing card art (lobby, event cards).
import * as THREE from "three";
import type { Biome } from "../../shared/worldgen";
import type { Season } from "../../shared/protocol";

export const C = (hex: number) => new THREE.Color(hex);

/** Top surface per biome (summer). */
export const TOP: Record<Biome, number[]> = {
  wiesen: [0x86b94a, 0x7cb043, 0x8fc052, 0x76a93f],
  wald: [0x4f8b38, 0x4a8234, 0x56933c, 0x447a30],
  savanne: [0xc4b25c, 0xbba954, 0xccba66, 0xb3a24e],
  wueste: [0xe6cc8e, 0xdfc483, 0xecd399, 0xd8bc7a],
  felsen: [0x9c968c, 0x928c83, 0xa59f95, 0x8a847c],
  gebirge: [0x7f7a74, 0x77726c, 0x88837c, 0x6f6a65],
  canyon: [0xc8703f, 0xbf6838, 0xd07a47, 0xb56033],
  lava: [0xff7a1e, 0xff8c2a, 0xf26614, 0xff9a3a],
  lake: [0x3f6f69],
  river: [0x3f6f69],
};

/** Side faces: [upper lip, lower soil]. */
export const SIDE: Record<Biome, [number, number]> = {
  wiesen: [0x5f8f34, 0x7a4e2c],
  wald: [0x3f6f2c, 0x6a4326],
  savanne: [0x9a8a40, 0x8a6236],
  wueste: [0xc9a464, 0xa8834a],
  felsen: [0x7d7871, 0x5f5b57],
  gebirge: [0x66615c, 0x4a4643],
  canyon: [0xa85a32, 0x7e3f22],
  lava: [0x4a3530, 0x2e2220],
  lake: [0x6b4528, 0x4a2f1b],
  river: [0x6b4528, 0x4a2f1b],
};

export const SAND = 0xe8d49a;
export const SNOW = 0xeef4f8;
export const STRATA_TOP = 0x6b4528;
export const STRATA_BOTTOM = 0x2f1d12;

export const WATER_SHALLOW = 0x55c9c2;
export const WATER_DEEP = 0x1d6a96;
export const ICE = 0x9fcfe6;

/** How strongly the season tints vegetated tops. */
export function seasonTint(season: Season): { color: number; amount: number } {
  switch (season) {
    case "spring":
      return { color: 0xa6d860, amount: 0.3 };
    case "autumn":
      return { color: 0xc99a44, amount: 0.38 };
    case "winter":
      return { color: SNOW, amount: 0.8 };
    default:
      return { color: 0xffffff, amount: 0 };
  }
}

export const LEAF: Record<Season, number[]> = {
  spring: [0x9bdc6c, 0x8fd35f, 0xb4e88a, 0xf0b7d0],
  summer: [0x3f8f3a, 0x4a9a3e, 0x357f33, 0x56a646],
  autumn: [0xc8401c, 0xdd7e1c, 0xe8b528, 0xa8743f, 0xd0921e],
  winter: [0x6b5a42],
};

export const CONIFER: Record<Season, number[]> = {
  spring: [0x2f6b3a, 0x2a6234],
  summer: [0x25583a, 0x2c6340],
  autumn: [0x2a5a36, 0x31633a],
  winter: [0x9fb8b0, 0xb5cbc4],
};

export const PLAYER_COLORS = [
  0x4aa3ff, 0xff5a4a, 0x55d06a, 0xffc93c, 0xc77dff, 0xff8fd0, 0x3fe0d0,
  0xff9b3d, 0xa0a0ff, 0xe0e0e0,
];
