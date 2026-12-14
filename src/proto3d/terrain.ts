// Diorama terrain: each tile is a terraced block with flat-shaded tops
// and visible "earth clod" side faces. Data comes 1:1 from
// shared/worldgen.ts – same seed, same world as the server.
import * as THREE from "three";
import { biomeAt, heightAt, rand01, type Biome } from "../../shared/worldgen";
import type { Season } from "../../shared/protocol";
import {
  C, TOP, SIDE, SAND, SNOW, STRATA_TOP, STRATA_BOTTOM,
  WATER_SHALLOW, WATER_DEEP, ICE, seasonTint,
} from "./palette";

export const LAND_BASE = 0.25;
export const WATER_Y = 0.1;
export const WATER_BED = -0.32;
export const FLOOR_Y = -1.6;
const HEIGHT_SCALE = 1 / 30;
const TERRACE = 0.2;

export interface Region {
  seed: number;
  cx: number;
  cy: number;
  R: number;
  N: number;
  biome: Biome[];
  top: Float32Array;
  shoreDist: Uint8Array;
}

export const isWater = (b: Biome) => b === "lake" || b === "river";

export function sampleRegion(seed: number, cx: number, cy: number, R: number): Region {
  const N = 2 * R + 1;
  const biome: Biome[] = new Array(N * N);
  const top = new Float32Array(N * N);
  for (let lj = 0; lj < N; lj++) {
    for (let li = 0; li < N; li++) {
      const i = cx - R + li;
      const j = cy - R + lj;
      const b = biomeAt(seed, i, j);
      biome[lj * N + li] = b;
      if (isWater(b)) {
        top[lj * N + li] = WATER_BED;
      } else {
        const h = heightAt(seed, i, j) * HEIGHT_SCALE;
        top[lj * N + li] = LAND_BASE + Math.round(h / TERRACE) * TERRACE;
      }
    }
  }
  // Distance to shore (water tiles only, BFS up to 4) for the depth gradient.
  const shoreDist = new Uint8Array(N * N).fill(255);
  let frontier: number[] = [];
  for (let k = 0; k < N * N; k++) {
    if (!isWater(biome[k])) continue;
    const li = k % N;
    const lj = (k / N) | 0;
    for (const [di, dj] of DIRS) {
      const ni = li + di;
      const nj = lj + dj;
      if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue;
      if (!isWater(biome[nj * N + ni])) {
        shoreDist[k] = 1;
        frontier.push(k);
        break;
      }
    }
  }
  for (let d = 2; d <= 5 && frontier.length; d++) {
    const next: number[] = [];
    for (const k of frontier) {
      const li = k % N;
      const lj = (k / N) | 0;
      for (const [di, dj] of DIRS) {
        const ni = li + di;
        const nj = lj + dj;
        if (ni < 0 || nj < 0 || ni >= N || nj >= N) continue;
        const nk = nj * N + ni;
        if (isWater(biome[nk]) && shoreDist[nk] === 255) {
          shoreDist[nk] = d;
          next.push(nk);
        }
      }
    }
    frontier = next;
  }
  return { seed, cx, cy, R, N, biome, top, shoreDist };
}

const DIRS: [number, number][] = [[1, 0], [-1, 0], [0, 1], [0, -1]];

/** Tile -> world: tile (li,lj) occupies x∈[li-R, li-R+1], z∈[lj-R, lj-R+1]. */
export function tileCenter(r: Region, li: number, lj: number) {
  return { x: li - r.R + 0.5, z: lj - r.R + 0.5 };
}

export function worldToTile(r: Region, x: number, z: number) {
  return { li: Math.floor(x + r.R), lj: Math.floor(z + r.R) };
}

export function inRegion(r: Region, li: number, lj: number) {
  return li >= 0 && lj >= 0 && li < r.N && lj < r.N;
}

export function topAt(r: Region, x: number, z: number): number {
  const { li, lj } = worldToTile(r, x, z);
  if (!inRegion(r, li, lj)) return FLOOR_Y;
  const k = lj * r.N + li;
  return isWater(r.biome[k]) ? WATER_Y : r.top[k];
}

export function biomeAtWorld(r: Region, x: number, z: number): Biome | null {
  const { li, lj } = worldToTile(r, x, z);
  if (!inRegion(r, li, lj)) return null;
  return r.biome[lj * r.N + li];
}

class GeoBuilder {
  pos: number[] = [];
  col: number[] = [];
  private tmpA = new THREE.Vector3();
  private tmpB = new THREE.Vector3();

  /** Adds a quad with outward-facing winding (checked against `out`). */
  quad(
    p: [number, number, number][],
    colors: THREE.Color[],
    out: [number, number, number],
  ) {
    const [a, b, c, d] = p;
    this.tmpA.set(b[0] - a[0], b[1] - a[1], b[2] - a[2]);
    this.tmpB.set(c[0] - a[0], c[1] - a[1], c[2] - a[2]);
    const n = this.tmpA.cross(this.tmpB);
    const flip = n.x * out[0] + n.y * out[1] + n.z * out[2] < 0;
    const order = flip ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3];
    for (const o of order) {
      this.pos.push(p[o][0], p[o][1], p[o][2]);
      const cc = colors[o] ?? colors[0];
      this.col.push(cc.r, cc.g, cc.b);
    }
  }

  build(): THREE.BufferGeometry {
    const g = new THREE.BufferGeometry();
    g.setAttribute("position", new THREE.Float32BufferAttribute(this.pos, 3));
    g.setAttribute("color", new THREE.Float32BufferAttribute(this.col, 3));
    g.computeVertexNormals();
    return g;
  }
}

const VEGETATED = new Set<Biome>(["wiesen", "wald", "savanne"]);

function topColor(r: Region, k: number, season: Season): THREE.Color {
  const b = r.biome[k];
  const li = k % r.N;
  const lj = (k / r.N) | 0;
  const i = r.cx - r.R + li;
  const j = r.cy - r.R + lj;
  const pal = TOP[b];
  const c = C(pal[Math.floor(rand01(r.seed ^ 0x7a1e, i, j) * pal.length)]);
  // Coast: sand rim
  if (!isWater(b) && b !== "felsen" && b !== "gebirge" && b !== "lava") {
    for (const [di, dj] of DIRS) {
      const ni = li + di;
      const nj = lj + dj;
      if (inRegion(r, ni, nj) && isWater(r.biome[nj * r.N + ni])) {
        c.lerp(C(SAND), 0.75);
        break;
      }
    }
  }
  if (b === "lava") return c;
  const t = seasonTint(season);
  if (season === "winter") {
    if (b !== "wueste" && b !== "canyon") c.lerp(C(t.color), b === "felsen" ? 0.6 : t.amount);
  } else if (VEGETATED.has(b) && t.amount > 0) {
    c.lerp(C(t.color), t.amount);
  }
  if (b === "gebirge" && r.top[k] > 2.2) c.lerp(C(SNOW), 0.8);
  return c;
}

export interface TerrainMeshes {
  land: THREE.Mesh;
  lava: THREE.Mesh;
  water: THREE.Mesh;
}

export function buildTerrain(r: Region, season: Season): {
  land: THREE.BufferGeometry;
  lava: THREE.BufferGeometry;
  water: THREE.BufferGeometry;
} {
  const land = new GeoBuilder();
  const lava = new GeoBuilder();
  const water = new GeoBuilder();
  const { N } = r;
  const shallow = C(WATER_SHALLOW);
  const deep = C(WATER_DEEP);
  const ice = C(ICE);

  for (let lj = 0; lj < N; lj++) {
    for (let li = 0; li < N; li++) {
      const k = lj * N + li;
      const b = r.biome[k];
      const x0 = li - r.R;
      const z0 = lj - r.R;
      const x1 = x0 + 1;
      const z1 = z0 + 1;
      const y = r.top[k];
      const tc = topColor(r, k, season);
      // Two triangles with slightly different brightness → faceted low-poly look.
      const tA = tc.clone().multiplyScalar(1.03);
      const tB = tc.clone().multiplyScalar(0.96);
      const target = b === "lava" ? lava : land;
      target.quad(
        [[x0, y, z0], [x0, y, z1], [x1, y, z1], [x1, y, z0]],
        [tA, tA, tB, tB],
        [0, 1, 0],
      );

      if (isWater(b)) {
        const d = r.shoreDist[k];
        const t = Math.min(1, (d - 1) / 3);
        const wc = season === "winter" ? ice.clone() : shallow.clone().lerp(deep, t);
        water.quad(
          [[x0, WATER_Y, z0], [x0, WATER_Y, z1], [x1, WATER_Y, z1], [x1, WATER_Y, z0]],
          [wc],
          [0, 1, 0],
        );
      }

      // Side faces toward lower neighbors (or region border → soil strata)
      const [lipHex, soilHex] = SIDE[b];
      for (const [di, dj] of DIRS) {
        const ni = li + di;
        const nj = lj + dj;
        const border = !inRegion(r, ni, nj);
        const ny = border ? FLOOR_Y : r.top[nj * N + ni];
        if (ny >= y - 1e-4) continue;
        let p: [number, number, number][];
        if (di === 1) p = [[x1, y, z0], [x1, y, z1], [x1, ny, z1], [x1, ny, z0]];
        else if (di === -1) p = [[x0, y, z0], [x0, y, z1], [x0, ny, z1], [x0, ny, z0]];
        else if (dj === 1) p = [[x0, y, z1], [x1, y, z1], [x1, ny, z1], [x0, ny, z1]];
        else p = [[x0, y, z0], [x1, y, z0], [x1, ny, z0], [x0, ny, z0]];
        const h = y - ny;
        const lip = C(lipHex);
        if (season === "winter" && b !== "wueste" && b !== "canyon" && b !== "lava") lip.lerp(C(SNOW), 0.55);
        const soil = border ? C(STRATA_TOP) : C(soilHex);
        if (h > 0.6) soil.multiplyScalar(0.85);
        if (border && h > 0.5) {
          // Diorama cut: lip → strata → dark base
          const mid = y - 0.12;
          const pTop: [number, number, number][] = [p[0], p[1], [p[1][0], mid, p[1][2]], [p[0][0], mid, p[0][2]]];
          const pBot: [number, number, number][] = [[p[0][0], mid, p[0][2]], [p[1][0], mid, p[1][2]], p[2], p[3]];
          target.quad(pTop, [lip, lip, soil, soil], [di, 0, dj]);
          target.quad(pBot, [soil, soil, C(STRATA_BOTTOM), C(STRATA_BOTTOM)], [di, 0, dj]);
        } else {
          const lipC = h > 0.3 ? lip.clone().lerp(soil, 0.35) : lip;
          target.quad(p, [lip, lip, h > 0.3 ? soil : lipC, h > 0.3 ? soil : lipC], [di, 0, dj]);
        }
        // Water body at the diorama border: visible water column
        if (border && isWater(b)) {
          const wc = season === "winter" ? ice : deep;
          let wp: [number, number, number][];
          if (di === 1) wp = [[x1, WATER_Y, z0], [x1, WATER_Y, z1], [x1, WATER_BED, z1], [x1, WATER_BED, z0]];
          else if (di === -1) wp = [[x0, WATER_Y, z0], [x0, WATER_Y, z1], [x0, WATER_BED, z1], [x0, WATER_BED, z0]];
          else if (dj === 1) wp = [[x0, WATER_Y, z1], [x1, WATER_Y, z1], [x1, WATER_BED, z1], [x0, WATER_BED, z1]];
          else wp = [[x0, WATER_Y, z0], [x1, WATER_Y, z0], [x1, WATER_BED, z0], [x0, WATER_BED, z0]];
          water.quad(wp, [wc], [di, 0, dj]);
        }
      }
    }
  }
  return { land: land.build(), lava: lava.build(), water: water.build() };
}
