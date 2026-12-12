// Vegetation & objects as InstancedMeshes (one draw call per type).
// Placement comes from the same worldgen functions as on the server,
// so every tree in the prototype is the tree in the multiplayer game.
import * as THREE from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import {
  hasTreeAt, treeSpeciesAt, hasSequoiaAt, hasBushAt, hasMushroomAt,
  hasKreuterAt, hasStoneAt, hasCactusAt, hasVolcanoAt, rand01,
  artifactsFromSeed,
} from "../../shared/worldgen";
import type { Season } from "../../shared/protocol";
import { Region, isWater } from "./terrain";
import { C, LEAF, CONIFER } from "./palette";
import type { FogOfWar } from "./fogOfWar";

type Mat = THREE.MeshLambertMaterial;

interface Inst {
  m: THREE.Matrix4;
  c: THREE.Color;
}

function lowpoly(g: THREE.BufferGeometry): THREE.BufferGeometry {
  const ng = g.index ? g.toNonIndexed() : g;
  ng.computeVertexNormals();
  return ng;
}

function stripUv(g: THREE.BufferGeometry): THREE.BufferGeometry {
  g.deleteAttribute("uv");
  return g;
}

function merge(parts: THREE.BufferGeometry[]): THREE.BufferGeometry {
  const m = mergeGeometries(parts.map((p) => stripUv(lowpoly(p))), false);
  if (!m) throw new Error("merge failed");
  return m;
}

const tmpQ = new THREE.Quaternion();
const tmpE = new THREE.Euler();
function mtx(x: number, y: number, z: number, s: number, rotY = 0, sy = s, tilt = 0) {
  tmpE.set(tilt, rotY, tilt * 0.6);
  tmpQ.setFromEuler(tmpE);
  return new THREE.Matrix4().compose(
    new THREE.Vector3(x, y, z),
    tmpQ,
    new THREE.Vector3(s, sy, s),
  );
}

export class Props {
  group = new THREE.Group();
  private region: Region;
  private fow: FogOfWar;
  private mat: Mat;
  // Data for season changes
  private crowns: { mesh: THREE.InstancedMesh; base: THREE.Matrix4[]; seeds: number[] } | null = null;
  private conifers: { mesh: THREE.InstancedMesh; seeds: number[] } | null = null;
  private berries: THREE.InstancedMesh | null = null;
  private grass: { mesh: THREE.InstancedMesh; seeds: number[]; base: THREE.Matrix4[] } | null = null;
  private flowers: { mesh: THREE.InstancedMesh; base: THREE.Matrix4[] } | null = null;
  private mushrooms: THREE.Group | null = null;
  volcanoes: { x: number; y: number; z: number }[] = [];
  artifacts: { x: number; y: number; z: number; glow: THREE.Mesh }[] = [];
  fires: THREE.PointLight[] = [];

  constructor(region: Region, fow: FogOfWar) {
    this.region = region;
    this.fow = fow;
    this.mat = fow.patch(new THREE.MeshLambertMaterial({ flatShading: true }));
    this.build();
  }

  private addInstanced(geo: THREE.BufferGeometry, list: Inst[], opts: { cast?: boolean; mat?: THREE.Material } = {}) {
    if (!list.length) return null;
    const mesh = new THREE.InstancedMesh(geo, opts.mat ?? this.mat, list.length);
    list.forEach((it, k) => {
      mesh.setMatrixAt(k, it.m);
      mesh.setColorAt(k, it.c);
    });
    mesh.instanceMatrix.needsUpdate = true;
    if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    mesh.castShadow = opts.cast ?? true;
    mesh.receiveShadow = true;
    this.group.add(mesh);
    return mesh;
  }

  private build() {
    const r = this.region;
    const { seed, N } = r;
    const trunks: Inst[] = [];
    const crowns: Inst[] = [];
    const crownSeeds: number[] = [];
    const conif: Inst[] = [];
    const conifSeeds: number[] = [];
    const bushes: Inst[] = [];
    const berries: Inst[] = [];
    const stones: Inst[] = [];
    const cacti: Inst[] = [];
    const herbs: Inst[] = [];
    const grass: Inst[] = [];
    const grassSeeds: number[] = [];
    const flowers: Inst[] = [];
    const mushroomStems: Inst[] = [];
    const mushroomCaps: Inst[] = [];

    for (let lj = 0; lj < N; lj++) {
      for (let li = 0; li < N; li++) {
        const k = lj * N + li;
        const b = r.biome[k];
        if (isWater(b)) continue;
        const i = r.cx - r.R + li;
        const j = r.cy - r.R + lj;
        const x = li - r.R + 0.5 + (rand01(seed ^ 0x11, i, j) - 0.5) * 0.3;
        const z = lj - r.R + 0.5 + (rand01(seed ^ 0x12, i, j) - 0.5) * 0.3;
        const y = r.top[k];
        const rot = rand01(seed ^ 0x13, i, j) * Math.PI * 2;
        const jit = 0.85 + rand01(seed ^ 0x14, i, j) * 0.35;

        if (hasSequoiaAt(seed, i, j)) {
          trunks.push({ m: mtx(x, y, z, 2.4 * jit, rot, 2.6 * jit), c: C(0x6e3b22) });
          conif.push({ m: mtx(x, y + 0.5, z, 2.3 * jit, rot, 2.4 * jit), c: C(0x2a5a36) });
          conifSeeds.push(rand01(seed ^ 0x15, i, j));
          continue;
        }
        if (hasTreeAt(seed, i, j)) {
          const sp = treeSpeciesAt(seed, i, j);
          if (sp === "conifer") {
            trunks.push({ m: mtx(x, y, z, jit, rot, jit * 0.8), c: C(0x5a3a22) });
            conif.push({ m: mtx(x, y + 0.14 * jit, z, jit, rot, jit * (1 + rand01(seed, i, j) * 0.3)), c: C(0x25583a) });
            conifSeeds.push(rand01(seed ^ 0x15, i, j));
          } else {
            trunks.push({ m: mtx(x, y, z, jit, rot, jit * 1.1), c: C(0x6b4426) });
            const cm = mtx(x, y + 0.5 * jit, z, jit * 1.05, rot, jit * (0.9 + rand01(seed ^ 0x16, i, j) * 0.3));
            crowns.push({ m: cm, c: C(0x3f8f3a) });
            crownSeeds.push(rand01(seed ^ 0x15, i, j));
          }
          continue;
        }
        if (hasBushAt(seed, i, j)) {
          bushes.push({ m: mtx(x, y, z, jit, rot, jit * 0.75), c: C(0x3e7d34).multiplyScalar(0.9 + jit * 0.1) });
          for (let q = 0; q < 6; q++) {
            const a = rot + q * 1.05;
            const rr = 0.13 + (q % 2) * 0.04;
            berries.push({
              m: mtx(x + Math.cos(a) * rr * jit, y + (0.1 + (q % 3) * 0.05) * jit, z + Math.sin(a) * rr * jit, 1),
              c: C(q % 3 === 0 ? 0x6b2fb8 : 0xd8283a),
            });
          }
          continue;
        }
        if (hasMushroomAt(seed, i, j)) {
          for (let q = 0; q < 3; q++) {
            const ox = (rand01(seed ^ (0x20 + q), i, j) - 0.5) * 0.4;
            const oz = (rand01(seed ^ (0x30 + q), i, j) - 0.5) * 0.4;
            const s = (0.6 + rand01(seed ^ (0x40 + q), i, j) * 0.6) * (q === 0 ? 1.3 : 0.9);
            mushroomStems.push({ m: mtx(x + ox, y, z + oz, s), c: C(0xf1e6cc) });
            mushroomCaps.push({ m: mtx(x + ox, y + 0.09 * s, z + oz, s), c: C(q === 2 ? 0xc98a4a : 0xd8322a) });
          }
          continue;
        }
        if (hasKreuterAt(seed, i, j)) {
          herbs.push({ m: mtx(x, y, z, jit * 1.2, rot), c: C(0x5fbf6a) });
          continue;
        }
        if (hasCactusAt(seed, i, j)) {
          cacti.push({ m: mtx(x, y, z, jit, rot, jit * 1.15), c: C(0x4f9a4a) });
          continue;
        }
        if (hasStoneAt(seed, i, j)) {
          const g = 0x8f8a84;
          stones.push({ m: mtx(x, y, z, jit * 1.1, rot, jit * 0.75), c: C(g).multiplyScalar(0.85 + jit * 0.15) });
          if (jit > 1) stones.push({ m: mtx(x + 0.2, y, z + 0.12, jit * 0.55, rot + 1, jit * 0.45), c: C(0x7c776f) });
          continue;
        }
        if (hasVolcanoAt(seed, i, j)) {
          this.volcanoes.push({ x: li - r.R + 0.5, y, z: lj - r.R + 0.5 });
          continue;
        }
        // Ground cover: grass tufts & flowers make the meadow lively
        if (b === "wiesen" || b === "savanne" || b === "wald") {
          const n = b === "wald" ? 1 : 3;
          for (let q = 0; q < n; q++) {
            if (rand01(seed ^ (0x50 + q), i, j) > (b === "savanne" ? 0.5 : 0.62)) continue;
            const gx = li - r.R + 0.15 + rand01(seed ^ (0x60 + q), i, j) * 0.7;
            const gz = lj - r.R + 0.15 + rand01(seed ^ (0x70 + q), i, j) * 0.7;
            const s = 0.7 + rand01(seed ^ (0x80 + q), i, j) * 0.6;
            grass.push({ m: mtx(gx, y, gz, s, rot + q), c: C(0x6aa83a) });
            grassSeeds.push(b === "savanne" ? 1 : 0);
          }
          if (b === "wiesen" && rand01(seed ^ 0x90, i, j) < 0.16) {
            const fx = li - r.R + 0.2 + rand01(seed ^ 0x91, i, j) * 0.6;
            const fz = lj - r.R + 0.2 + rand01(seed ^ 0x92, i, j) * 0.6;
            const fc = [0xfff2a8, 0xffffff, 0xf29ad0, 0xa8c8ff][Math.floor(rand01(seed ^ 0x93, i, j) * 4)];
            flowers.push({ m: mtx(fx, y + 0.05, fz, 1), c: C(fc) });
          }
        }
      }
    }

    // --- Geometries ---
    const trunkGeo = merge([new THREE.CylinderGeometry(0.045, 0.075, 0.42, 5).translate(0, 0.21, 0)]);
    const crownGeo = merge([
      new THREE.IcosahedronGeometry(0.3, 0).scale(1, 0.85, 1),
      new THREE.IcosahedronGeometry(0.2, 0).translate(0.16, 0.12, 0.05),
      new THREE.IcosahedronGeometry(0.18, 0).translate(-0.14, 0.08, -0.08),
    ]);
    const conGeo = merge([
      new THREE.ConeGeometry(0.3, 0.42, 6).translate(0, 0.21, 0),
      new THREE.ConeGeometry(0.24, 0.36, 6).translate(0, 0.42, 0),
      new THREE.ConeGeometry(0.16, 0.3, 6).translate(0, 0.62, 0),
    ]);
    const bushGeo = merge([
      new THREE.IcosahedronGeometry(0.2, 0).translate(0, 0.14, 0),
      new THREE.IcosahedronGeometry(0.14, 0).translate(0.12, 0.1, 0.06),
      new THREE.IcosahedronGeometry(0.13, 0).translate(-0.1, 0.09, -0.07),
    ]);
    const berryGeo = merge([new THREE.IcosahedronGeometry(0.032, 0)]);
    const stoneGeo = merge([new THREE.DodecahedronGeometry(0.17, 0).translate(0, 0.08, 0)]);
    const cactusGeo = merge([
      new THREE.CylinderGeometry(0.06, 0.07, 0.5, 6).translate(0, 0.25, 0),
      new THREE.CylinderGeometry(0.035, 0.04, 0.18, 6).translate(0.11, 0.3, 0),
      new THREE.CylinderGeometry(0.035, 0.035, 0.1, 6).rotateZ(Math.PI / 2).translate(0.07, 0.22, 0),
      new THREE.CylinderGeometry(0.035, 0.04, 0.14, 6).translate(-0.1, 0.24, 0),
      new THREE.CylinderGeometry(0.035, 0.035, 0.08, 6).rotateZ(Math.PI / 2).translate(-0.06, 0.18, 0),
    ]);
    const herbGeo = merge([
      new THREE.ConeGeometry(0.03, 0.18, 4).rotateZ(0.4).translate(0.04, 0.08, 0),
      new THREE.ConeGeometry(0.03, 0.2, 4).rotateZ(-0.4).translate(-0.04, 0.09, 0),
      new THREE.ConeGeometry(0.03, 0.16, 4).rotateX(0.4).translate(0, 0.07, 0.04),
      new THREE.IcosahedronGeometry(0.035, 0).translate(0, 0.18, 0),
    ]);
    const grassGeo = merge([
      new THREE.ConeGeometry(0.018, 0.16, 3).rotateZ(0.25).translate(0.02, 0.07, 0),
      new THREE.ConeGeometry(0.018, 0.2, 3).translate(0, 0.09, 0),
      new THREE.ConeGeometry(0.018, 0.14, 3).rotateZ(-0.3).translate(-0.025, 0.06, 0.01),
    ]);
    const flowerGeo = merge([new THREE.IcosahedronGeometry(0.03, 0)]);
    const stemGeo = merge([new THREE.CylinderGeometry(0.018, 0.024, 0.1, 5).translate(0, 0.05, 0)]);
    const capGeo = merge([new THREE.SphereGeometry(0.06, 6, 3, 0, Math.PI * 2, 0, Math.PI / 2).scale(1, 0.75, 1)]);

    this.addInstanced(trunkGeo, trunks);
    const cm = this.addInstanced(crownGeo, crowns);
    if (cm) this.crowns = { mesh: cm, base: crowns.map((c) => c.m.clone()), seeds: crownSeeds };
    const co = this.addInstanced(conGeo, conif);
    if (co) this.conifers = { mesh: co, seeds: conifSeeds };
    this.addInstanced(bushGeo, bushes);
    this.berries = this.addInstanced(berryGeo, berries, { cast: false });
    this.addInstanced(stoneGeo, stones);
    this.addInstanced(cactusGeo, cacti);
    this.addInstanced(herbGeo, herbs, { cast: false });
    const gm = this.addInstanced(grassGeo, grass, { cast: false });
    if (gm) this.grass = { mesh: gm, seeds: grassSeeds, base: grass.map((g) => g.m.clone()) };
    const fm = this.addInstanced(flowerGeo, flowers, { cast: false });
    if (fm) this.flowers = { mesh: fm, base: flowers.map((f) => f.m.clone()) };
    const g = new THREE.Group();
    const stems = this.addInstanced(stemGeo, mushroomStems, { cast: false });
    const caps = this.addInstanced(capGeo, mushroomCaps, { cast: false });
    if (stems) g.add(stems);
    if (caps) g.add(caps);
    this.group.add(g);
    this.mushrooms = g;

    this.buildVolcanoes();
    this.buildArtifacts();
  }

  private buildVolcanoes() {
    for (const v of this.volcanoes) {
      const cone = new THREE.Mesh(
        merge([new THREE.CylinderGeometry(0.55, 2.3, 2.1, 9, 2).translate(0, 1.05, 0)]),
        this.fow.patch(new THREE.MeshLambertMaterial({ color: 0x4a3f3a, flatShading: true })),
      );
      cone.position.set(v.x, v.y - 0.05, v.z);
      cone.castShadow = cone.receiveShadow = true;
      const lava = new THREE.Mesh(
        new THREE.CircleGeometry(0.45, 9).rotateX(-Math.PI / 2),
        this.fow.patch(new THREE.MeshBasicMaterial({ color: 0xff7a1e })),
      );
      lava.position.set(v.x, v.y + 2.0, v.z);
      const glow = new THREE.PointLight(0xff6a1a, 6, 6, 1.6);
      glow.position.set(v.x, v.y + 2.4, v.z);
      this.fires.push(glow);
      this.group.add(cone, lava, glow);
    }
  }

  private buildArtifacts() {
    const r = this.region;
    const stoneMat = this.fow.patch(new THREE.MeshLambertMaterial({ color: 0xa8a294, flatShading: true }));
    for (const a of artifactsFromSeed(r.seed)) {
      const li = a.i - (r.cx - r.R);
      const lj = a.j - (r.cy - r.R);
      if (li < 2 || lj < 2 || li >= r.N - 2 || lj >= r.N - 2) continue;
      const x = li - r.R + 0.5;
      const z = lj - r.R + 0.5;
      const y = r.top[lj * r.N + li];
      const grp = new THREE.Group();
      const box = (w: number, h: number, d: number, px: number, py: number, pz: number, ry = 0) => {
        const m = new THREE.Mesh(merge([new THREE.BoxGeometry(w, h, d)]), stoneMat);
        m.position.set(px, py, pz);
        m.rotation.y = ry;
        m.castShadow = m.receiveShadow = true;
        grp.add(m);
      };
      if (a.kindIdx === 0) {
        // Stonehenge: trilithon ring
        for (let q = 0; q < 6; q++) {
          const ang = (q / 6) * Math.PI * 2;
          const px = Math.cos(ang) * 0.95;
          const pz = Math.sin(ang) * 0.95;
          box(0.16, 0.6, 0.12, px, 0.3, pz, -ang);
          if (q % 2 === 0) {
            const ang2 = ((q + 1) / 6) * Math.PI * 2;
            box(0.12, 0.1, 0.62, (px + Math.cos(ang2) * 0.95) / 2, 0.65, (pz + Math.sin(ang2) * 0.95) / 2, -(ang + ang2) / 2);
          }
        }
      } else if (a.kindIdx === 1) {
        for (let q = 0; q < 9; q++) {
          const ang = (q / 9) * Math.PI * 2;
          box(0.13, 0.32 + (q % 3) * 0.06, 0.11, Math.cos(ang) * 0.8, 0.17, Math.sin(ang) * 0.8, -ang);
        }
      } else {
        const m = new THREE.Mesh(merge([new THREE.BoxGeometry(0.28, 1.3, 0.12)]),
          this.fow.patch(new THREE.MeshLambertMaterial({ color: 0x2b2b30, flatShading: true })));
        m.position.set(0, 0.65, 0);
        m.castShadow = true;
        grp.add(m);
      }
      const glow = new THREE.Mesh(
        new THREE.RingGeometry(0.9, 1.45, 32).rotateX(-Math.PI / 2),
        new THREE.MeshBasicMaterial({ color: 0xffd35a, transparent: true, opacity: 0.5, blending: THREE.AdditiveBlending, depthWrite: false }),
      );
      glow.position.y = 0.03;
      grp.add(glow);
      grp.position.set(x, y, z);
      this.group.add(grp);
      this.artifacts.push({ x, y, z, glow });
    }
  }

  setSeason(season: Season) {
    const hide = new THREE.Matrix4().makeScale(0, 0, 0);
    const tmp = new THREE.Color();
    if (this.crowns) {
      const pal = LEAF[season];
      const { mesh, base, seeds } = this.crowns;
      for (let k = 0; k < base.length; k++) {
        // Winter: deciduous trees lose leaves (a few brown leaves remain)
        if (season === "winter" && seeds[k] > 0.25) mesh.setMatrixAt(k, hide);
        else mesh.setMatrixAt(k, base[k]);
        tmp.setHex(pal[Math.floor(seeds[k] * pal.length) % pal.length]);
        if (season === "spring" && seeds[k] > 0.9) tmp.setHex(0xf6c2d8); // Blüten
        mesh.setColorAt(k, tmp);
      }
      mesh.instanceMatrix.needsUpdate = true;
      if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    }
    if (this.conifers) {
      const pal = CONIFER[season];
      const { mesh, seeds } = this.conifers;
      for (let k = 0; k < seeds.length; k++) {
        tmp.setHex(pal[Math.floor(seeds[k] * pal.length) % pal.length]);
        mesh.setColorAt(k, tmp);
      }
      if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    }
    if (this.berries) this.berries.visible = season === "summer" || season === "autumn";
    if (this.mushrooms) this.mushrooms.visible = season === "summer" || season === "autumn";
    if (this.flowers) this.flowers.mesh.visible = season === "spring" || season === "summer";
    if (this.grass) {
      const { mesh, seeds, base } = this.grass;
      const gc =
        season === "spring" ? 0x8fd05a :
        season === "summer" ? 0x6aa83a :
        season === "autumn" ? 0xb59a48 : 0xc9d6c8;
      for (let k = 0; k < seeds.length; k++) {
        tmp.setHex(seeds[k] ? (season === "winter" ? 0xd8dccb : 0xd8c070) : gc);
        mesh.setColorAt(k, tmp);
        mesh.setMatrixAt(k, season === "winter" && k % 3 !== 0 ? hide : base[k]);
      }
      mesh.instanceMatrix.needsUpdate = true;
      if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
    }
  }

  update(t: number) {
    for (const a of this.artifacts) {
      const s = 1 + Math.sin(t * 2.2) * 0.08;
      a.glow.scale.set(s, 1, s);
      (a.glow.material as THREE.MeshBasicMaterial).opacity = 0.35 + Math.sin(t * 2.2) * 0.15;
    }
    for (const f of this.fires) f.intensity = 5 + Math.sin(t * 7) * 0.8 + Math.sin(t * 13) * 0.4;
  }
}
