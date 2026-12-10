// Tribe, campfire, totem and animals as small low-poly models.
// Built from primitives on purpose (no external asset pipeline) – later
// they can be swapped 1:1 for glTF models.
import * as THREE from "three";
import { mergeGeometries } from "three/examples/jsm/utils/BufferGeometryUtils.js";
import { Region, topAt, biomeAtWorld, isWater } from "./terrain";
import type { FogOfWar } from "./fogOfWar";

function geo(parts: THREE.BufferGeometry[]): THREE.BufferGeometry {
  const prepared = parts.map((p) => {
    const g = p.index ? p.toNonIndexed() : p;
    g.deleteAttribute("uv");
    g.computeVertexNormals();
    return g;
  });
  const m = mergeGeometries(prepared, false);
  if (!m) throw new Error("merge failed");
  return m;
}

export class MatCache {
  private cache = new Map<number, THREE.MeshLambertMaterial>();
  constructor(private fow: FogOfWar) {}
  get(color: number) {
    let m = this.cache.get(color);
    if (!m) {
      m = this.fow.patch(new THREE.MeshLambertMaterial({ color, flatShading: true }));
      this.cache.set(color, m);
    }
    return m;
  }
}

function mesh(g: THREE.BufferGeometry, m: THREE.Material, shadow = true) {
  const x = new THREE.Mesh(g, m);
  x.castShadow = shadow;
  x.receiveShadow = true;
  return x;
}

const walkable = (r: Region, x: number, z: number) => {
  const b = biomeAtWorld(r, x, z);
  return b !== null && !isWater(b) && b !== "gebirge" && b !== "lava";
};

function pathClear(r: Region, x0: number, z0: number, x1: number, z1: number) {
  const steps = Math.ceil(Math.hypot(x1 - x0, z1 - z0) * 2);
  for (let s = 1; s <= steps; s++) {
    const t = s / steps;
    if (!walkable(r, x0 + (x1 - x0) * t, z0 + (z1 - z0) * t)) return false;
  }
  return true;
}

// ---------------------------------------------------------------- Tribe ---

export interface UnitSpec {
  name: string;
  female: boolean;
  chief?: boolean;
  weapon?: "spear" | "club" | "basket";
  skin: number;
  hair: number;
}

export class TribeMember {
  root = new THREE.Group();
  private body = new THREE.Group();
  private legL: THREE.Mesh;
  private legR: THREE.Mesh;
  private armL: THREE.Group;
  private armR: THREE.Group;
  pos = new THREE.Vector3();
  target: THREE.Vector3 | null = null;
  private idleTimer = Math.random() * 3;
  private nightBound = false;
  private phase = Math.random() * 10;
  label: HTMLDivElement;
  ring: THREE.Mesh;

  constructor(public spec: UnitSpec, private color: number, mats: MatCache) {
    const s = 1;
    const legGeo = geo([new THREE.CylinderGeometry(0.028, 0.024, 0.16, 5).translate(0, -0.08, 0)]);
    this.legL = mesh(legGeo, mats.get(spec.skin));
    this.legR = mesh(legGeo, mats.get(spec.skin));
    this.legL.position.set(-0.045, 0.16, 0);
    this.legR.position.set(0.045, 0.16, 0);
    // Fur tunic + belt in the player color
    const torso = mesh(geo([new THREE.CylinderGeometry(0.075, 0.11, 0.22, 6).translate(0, 0.11, 0)]), mats.get(0x8b5a2b));
    torso.position.y = 0.13;
    const fringe = mesh(geo([new THREE.CylinderGeometry(0.112, 0.118, 0.05, 6).translate(0, 0, 0)]), mats.get(0x6e4420));
    fringe.position.y = 0.14;
    const belt = mesh(geo([new THREE.CylinderGeometry(0.098, 0.1, 0.035, 6)]), mats.get(color));
    belt.position.y = 0.21;
    const head = mesh(geo([new THREE.IcosahedronGeometry(0.075, 1)]), mats.get(spec.skin));
    head.position.y = 0.43;
    const hairParts: THREE.BufferGeometry[] = [new THREE.SphereGeometry(0.083, 7, 4, 0, Math.PI * 2, 0, Math.PI * 0.55).translate(0, 0.005, -0.008)];
    if (spec.female) hairParts.push(new THREE.CylinderGeometry(0.06, 0.035, 0.16, 6).translate(0, -0.07, -0.05));
    else hairParts.push(new THREE.IcosahedronGeometry(0.05, 0).scale(1, 0.8, 0.6).translate(0, -0.06, 0.06)); // beard
    const hair = mesh(geo(hairParts), mats.get(spec.hair));
    hair.position.y = 0.43;
    const armGeo = geo([new THREE.CylinderGeometry(0.022, 0.02, 0.17, 5).translate(0, -0.085, 0)]);
    this.armL = new THREE.Group();
    this.armR = new THREE.Group();
    this.armL.add(mesh(armGeo, mats.get(spec.skin)));
    this.armR.add(mesh(armGeo, mats.get(spec.skin)));
    this.armL.position.set(-0.1, 0.33, 0);
    this.armR.position.set(0.1, 0.33, 0);
    if (spec.weapon === "spear") {
      const spear = mesh(geo([
        new THREE.CylinderGeometry(0.008, 0.008, 0.62, 4).translate(0, 0, 0),
        new THREE.ConeGeometry(0.02, 0.07, 4).translate(0, 0.34, 0),
      ]), mats.get(0x9a7a52));
      spear.position.set(0, -0.15, 0.03);
      spear.rotation.x = -0.25;
      this.armR.add(spear);
    } else if (spec.weapon === "club") {
      const club = mesh(geo([new THREE.CylinderGeometry(0.03, 0.014, 0.24, 5).translate(0, 0.12, 0)]), mats.get(0x6b4426));
      club.position.set(0, -0.17, 0.02);
      club.rotation.x = 0.5;
      this.armR.add(club);
    } else if (spec.weapon === "basket") {
      const basket = mesh(geo([new THREE.CylinderGeometry(0.06, 0.045, 0.07, 7)]), mats.get(0xc8a060));
      basket.position.set(0, -0.18, 0.02);
      this.armL.add(basket);
      const fill = mesh(geo([new THREE.IcosahedronGeometry(0.045, 0).scale(1, 0.5, 1)]), mats.get(0xc0283a));
      fill.position.set(0, -0.14, 0.02);
      this.armL.add(fill);
    }
    this.body.add(this.legL, this.legR, torso, fringe, belt, head, hair, this.armL, this.armR);
    if (spec.chief) {
      // Feather headband instead of a crown
      const band = mesh(geo([new THREE.TorusGeometry(0.078, 0.012, 4, 10).rotateX(Math.PI / 2)]), mats.get(color));
      band.position.y = 0.45;
      this.body.add(band);
      [-0.5, 0, 0.5].forEach((a, idx) => {
        const f = mesh(geo([new THREE.ConeGeometry(0.018, 0.14, 4).translate(0, 0.07, 0)]), mats.get(idx === 1 ? 0xf2f2f2 : 0xd8322a));
        f.position.set(Math.sin(a) * 0.05, 0.48, -0.05);
        f.rotation.z = -a * 0.6;
        f.rotation.x = -0.35;
        this.body.add(f);
      });
    }
    this.body.scale.setScalar(s * 1.15);
    this.ring = new THREE.Mesh(
      new THREE.RingGeometry(0.15, 0.19, 24).rotateX(-Math.PI / 2),
      new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.85, depthWrite: false }),
    );
    this.ring.position.y = 0.015;
    this.root.add(this.body, this.ring);

    this.label = document.createElement("div");
    this.label.className = "unit-label";
    this.label.innerHTML = `${spec.chief ? '<span class="chief">◆</span>' : ""}${spec.name}<i style="--c:#${color.toString(16).padStart(6, "0")}"></i>`;
  }

  place(x: number, z: number, r: Region) {
    this.pos.set(x, topAt(r, x, z), z);
    this.root.position.copy(this.pos);
  }

  update(dt: number, r: Region, home: THREE.Vector3, night: boolean, slot: number, total: number) {
    this.phase += dt;
    let moving = false;
    if (night && this.target && !this.nightBound) this.target = null;
    this.nightBound = night;
    if (night && !this.target) {
      // At night the tribe gathers around the fire
      const a = (slot / total) * Math.PI * 2 + 0.3;
      const sx = home.x + Math.cos(a) * 0.75;
      const sz = home.z + Math.sin(a) * 0.75;
      if (Math.hypot(sx - this.pos.x, sz - this.pos.z) > 0.08) this.target = new THREE.Vector3(sx, 0, sz);
    }
    if (this.target) {
      const dx = this.target.x - this.pos.x;
      const dz = this.target.z - this.pos.z;
      const d = Math.hypot(dx, dz);
      if (d < 0.05) {
        this.target = null;
        this.idleTimer = 1.5 + Math.random() * 4;
        if (night) this.root.rotation.y = Math.atan2(home.x - this.pos.x, home.z - this.pos.z);
      } else {
        const sp = Math.min(d, dt * 1.25);
        this.pos.x += (dx / d) * sp;
        this.pos.z += (dz / d) * sp;
        this.root.rotation.y = Math.atan2(dx, dz);
        moving = true;
      }
    } else if (!night) {
      this.idleTimer -= dt;
      if (this.idleTimer <= 0) {
        for (let tries = 0; tries < 12; tries++) {
          const a = Math.random() * Math.PI * 2;
          const rr = 1 + Math.random() * 5;
          const tx = home.x + Math.cos(a) * rr;
          const tz = home.z + Math.sin(a) * rr;
          if (walkable(r, tx, tz) && pathClear(r, this.pos.x, this.pos.z, tx, tz)) {
            this.target = new THREE.Vector3(tx, 0, tz);
            break;
          }
        }
        this.idleTimer = 2;
      }
    }
    // Follow the terrain softly (terrace steps)
    const gy = topAt(r, this.pos.x, this.pos.z);
    this.pos.y += (gy - this.pos.y) * Math.min(1, dt * 14);
    this.root.position.copy(this.pos);
    const sw = moving ? Math.sin(this.phase * 11) : 0;
    this.legL.rotation.x = sw * 0.6;
    this.legR.rotation.x = -sw * 0.6;
    this.armL.rotation.x = -sw * 0.5;
    this.armR.rotation.x = sw * 0.5 - (night && !moving ? 0.9 : 0);
    this.body.position.y = moving ? Math.abs(Math.sin(this.phase * 11)) * 0.025 : Math.sin(this.phase * 2) * 0.004;
  }

  command(x: number, z: number, r: Region) {
    if (walkable(r, x, z)) this.target = new THREE.Vector3(x, 0, z);
  }
}

// -------------------------------------------------------------- Campfire ---

export class Campfire {
  root = new THREE.Group();
  light: THREE.PointLight;
  private flames: THREE.Mesh[] = [];
  private embers: THREE.Points;
  private emberData: { v: THREE.Vector3; life: number }[] = [];

  constructor(mats: MatCache, color: number) {
    for (let q = 0; q < 9; q++) {
      const a = (q / 9) * Math.PI * 2;
      const s = mesh(geo([new THREE.DodecahedronGeometry(0.06, 0).scale(1, 0.7, 1)]), mats.get(q % 2 ? 0x8a857c : 0x9c968c));
      s.position.set(Math.cos(a) * 0.22, 0.03, Math.sin(a) * 0.22);
      this.root.add(s);
    }
    for (let q = 0; q < 3; q++) {
      const log = mesh(geo([new THREE.CylinderGeometry(0.03, 0.03, 0.34, 5).rotateZ(Math.PI / 2)]), mats.get(0x5a3a22));
      log.rotation.y = (q / 3) * Math.PI;
      log.position.y = 0.04;
      this.root.add(log);
    }
    const flameCols = [0xff5a14, 0xff9a2a, 0xffd860];
    flameCols.forEach((c, k) => {
      const f = new THREE.Mesh(
        geo([new THREE.ConeGeometry(0.11 - k * 0.025, 0.34 - k * 0.06, 6).translate(0, (0.34 - k * 0.06) / 2, 0)]),
        new THREE.MeshBasicMaterial({ color: c, transparent: true, opacity: 0.9 }),
      );
      f.position.y = 0.04;
      this.flames.push(f);
      this.root.add(f);
    });
    this.light = new THREE.PointLight(0xff9a3c, 3, 7, 1.4);
    this.light.position.y = 0.5;
    this.light.castShadow = true;
    this.light.shadow.mapSize.set(512, 512);
    this.light.shadow.bias = -0.002;
    this.root.add(this.light);

    const n = 40;
    const pos = new Float32Array(n * 3);
    for (let k = 0; k < n; k++) this.emberData.push({ v: new THREE.Vector3(), life: Math.random() });
    const g = new THREE.BufferGeometry();
    g.setAttribute("position", new THREE.BufferAttribute(pos, 3));
    this.embers = new THREE.Points(g, new THREE.PointsMaterial({
      color: 0xffb04a, size: 0.05, transparent: true, opacity: 0.9,
      blending: THREE.AdditiveBlending, depthWrite: false,
    }));
    this.root.add(this.embers);

    // Tribe totem in the player color (motif from the lobby art)
    const totem = new THREE.Group();
    const seg = [0x7a4a2a, 0x8f5a32, 0x6e4224];
    seg.forEach((c, k) => {
      const b = mesh(geo([new THREE.BoxGeometry(0.16, 0.2, 0.16)]), mats.get(c));
      b.position.y = 0.1 + k * 0.2;
      totem.add(b);
      const eye = mesh(geo([new THREE.BoxGeometry(0.1, 0.03, 0.02)]), mats.get(k === 1 ? color : 0x2a1a10));
      eye.position.set(0, 0.14 + k * 0.2, 0.085);
      totem.add(eye);
    });
    const horns = mesh(geo([
      new THREE.ConeGeometry(0.03, 0.18, 5).rotateZ(-0.9).translate(0.14, 0.66, 0),
      new THREE.ConeGeometry(0.03, 0.18, 5).rotateZ(0.9).translate(-0.14, 0.66, 0),
    ]), mats.get(0xeee2c8));
    totem.add(horns);
    const banner = mesh(geo([new THREE.BoxGeometry(0.02, 0.18, 0.14).translate(0, 0, 0.07)]), mats.get(color));
    banner.position.set(0.09, 0.5, 0);
    totem.add(banner);
    totem.position.set(-0.55, 0, -0.45);
    // Shadow only from the sun, not from the fire (otherwise a long light wedge)
    totem.traverse((o) => { if ((o as THREE.Mesh).isMesh) o.castShadow = false; });
    this.root.add(totem);
  }

  update(dt: number, t: number, night: number) {
    this.flames.forEach((f, k) => {
      const s = 1 + Math.sin(t * (9 + k * 3) + k) * 0.12 + Math.sin(t * 23 + k) * 0.05;
      f.scale.set(1 + Math.sin(t * 6 + k) * 0.06, s, 1 + Math.cos(t * 7 + k) * 0.06);
      f.rotation.y = t * (0.5 + k * 0.3);
    });
    this.light.intensity = (1.2 + night * 5.5) * (1 + Math.sin(t * 11) * 0.08 + Math.sin(t * 27) * 0.05);
    const pos = this.embers.geometry.getAttribute("position") as THREE.BufferAttribute;
    this.emberData.forEach((e, k) => {
      e.life += dt * (0.5 + (k % 5) * 0.08);
      if (e.life > 1) {
        e.life = 0;
        e.v.set((Math.random() - 0.5) * 0.12, 0.15, (Math.random() - 0.5) * 0.12);
      }
      pos.setXYZ(k, e.v.x + Math.sin(t * 3 + k) * 0.05 * e.life, e.v.y + e.life * 1.1, e.v.z + Math.cos(t * 2 + k) * 0.05 * e.life);
    });
    pos.needsUpdate = true;
    (this.embers.material as THREE.PointsMaterial).opacity = 0.4 + night * 0.6;
  }
}

// --------------------------------------------------------------- Animals ---

type AnimalKind = "mammoth" | "deer" | "hare" | "bison";

export class Animal {
  root = new THREE.Group();
  private legs: THREE.Mesh[] = [];
  pos = new THREE.Vector3();
  private target: THREE.Vector3 | null = null;
  private wait = Math.random() * 4;
  private phase = Math.random() * 10;
  private speed: number;
  private wanderR: number;

  constructor(public kind: AnimalKind, mats: MatCache, private home: THREE.Vector3) {
    const B = (g: THREE.BufferGeometry, c: number) => {
      const m = mesh(geo([g]), mats.get(c));
      this.root.add(m);
      return m;
    };
    const leg = (x: number, z: number, h: number, w: number, c: number) => {
      const l = mesh(geo([new THREE.CylinderGeometry(w, w * 0.85, h, 5).translate(0, -h / 2, 0)]), mats.get(c));
      l.position.set(x, h, z);
      this.root.add(l);
      this.legs.push(l);
    };
    if (kind === "mammoth") {
      const fur = 0x6b4226;
      B(new THREE.IcosahedronGeometry(0.42, 1).scale(0.85, 0.8, 1.15).translate(0, 0.62, 0), fur);
      B(new THREE.IcosahedronGeometry(0.26, 1).translate(0, 0.78, 0.5), 0x5e3a20);
      B(new THREE.IcosahedronGeometry(0.14, 0).translate(0, 1.0, 0.4), 0x5e3a20); // Kopfbuckel
      B(new THREE.CylinderGeometry(0.06, 0.035, 0.5, 6).rotateX(0.35).translate(0, 0.45, 0.72), 0x5e3a20);
      B(new THREE.TorusGeometry(0.2, 0.025, 4, 10, Math.PI * 0.9).rotateY(Math.PI / 2).rotateX(Math.PI).translate(0.13, 0.62, 0.72), 0xf2ead8);
      B(new THREE.TorusGeometry(0.2, 0.025, 4, 10, Math.PI * 0.9).rotateY(Math.PI / 2).rotateX(Math.PI).translate(-0.13, 0.62, 0.72), 0xf2ead8);
      for (const [x, z] of [[-0.2, 0.3], [0.2, 0.3], [-0.2, -0.32], [0.2, -0.32]]) leg(x, z, 0.38, 0.09, 0x553219);
      this.speed = 0.5;
      this.wanderR = 7;
    } else if (kind === "bison") {
      B(new THREE.IcosahedronGeometry(0.28, 1).scale(0.8, 0.85, 1.2).translate(0, 0.4, 0), 0x4a2e1c);
      B(new THREE.IcosahedronGeometry(0.22, 0).scale(1, 1.1, 0.9).translate(0, 0.5, 0.18), 0x3a2214);
      B(new THREE.IcosahedronGeometry(0.13, 0).translate(0, 0.35, 0.42), 0x3a2214);
      B(new THREE.ConeGeometry(0.025, 0.1, 4).rotateZ(-1.2).translate(0.12, 0.46, 0.44), 0xe8dcc0);
      B(new THREE.ConeGeometry(0.025, 0.1, 4).rotateZ(1.2).translate(-0.12, 0.46, 0.44), 0xe8dcc0);
      for (const [x, z] of [[-0.12, 0.18], [0.12, 0.18], [-0.12, -0.2], [0.12, -0.2]]) leg(x, z, 0.24, 0.045, 0x2e1c10);
      this.speed = 0.8;
      this.wanderR = 6;
    } else if (kind === "deer") {
      const c = 0xb8763e;
      B(new THREE.CylinderGeometry(0.09, 0.1, 0.42, 6).rotateX(Math.PI / 2).translate(0, 0.38, 0), c);
      B(new THREE.CylinderGeometry(0.04, 0.05, 0.2, 5).rotateX(-0.6).translate(0, 0.5, 0.22), c);
      B(new THREE.ConeGeometry(0.06, 0.15, 5).rotateX(Math.PI / 2 + 0.3).translate(0, 0.6, 0.33), c);
      B(new THREE.IcosahedronGeometry(0.04, 0).translate(0, 0.42, -0.22), 0xf2ead8);
      const ant = 0xd8c8a0;
      for (const sx of [-1, 1]) {
        B(new THREE.CylinderGeometry(0.008, 0.01, 0.2, 3).rotateZ(sx * 0.5).translate(sx * 0.05, 0.72, 0.28), ant);
        B(new THREE.CylinderGeometry(0.007, 0.008, 0.1, 3).rotateZ(sx * -0.3).rotateX(0.5).translate(sx * 0.08, 0.76, 0.32), ant);
      }
      for (const [x, z] of [[-0.06, 0.15], [0.06, 0.15], [-0.06, -0.15], [0.06, -0.15]]) leg(x, z, 0.3, 0.02, 0x8a5a30);
      this.speed = 1.3;
      this.wanderR = 6;
    } else {
      B(new THREE.IcosahedronGeometry(0.08, 0).scale(0.9, 0.8, 1.2).translate(0, 0.09, 0), 0xb09a7a);
      B(new THREE.IcosahedronGeometry(0.05, 0).translate(0, 0.15, 0.08), 0xb09a7a);
      B(new THREE.ConeGeometry(0.015, 0.1, 3).translate(0.02, 0.23, 0.07), 0xa08a6a);
      B(new THREE.ConeGeometry(0.015, 0.1, 3).translate(-0.02, 0.23, 0.07), 0xa08a6a);
      B(new THREE.IcosahedronGeometry(0.025, 0).translate(0, 0.1, -0.1), 0xf5f0e6);
      this.speed = 1.8;
      this.wanderR = 4;
    }
  }

  place(x: number, z: number, r: Region) {
    this.pos.set(x, topAt(r, x, z), z);
    this.root.position.copy(this.pos);
  }

  update(dt: number, r: Region, threats: THREE.Vector3[]) {
    this.phase += dt;
    // Flight from the tribe (except the mammoth)
    if (this.kind !== "mammoth") {
      for (const th of threats) {
        const dx = this.pos.x - th.x;
        const dz = this.pos.z - th.z;
        const d = Math.hypot(dx, dz);
        if (d < 2.2 && (!this.target || this.wait > -1)) {
          const tx = this.pos.x + (dx / d) * 3;
          const tz = this.pos.z + (dz / d) * 3;
          if (walkable(r, tx, tz)) {
            this.target = new THREE.Vector3(tx, 0, tz);
            this.wait = -2;
          }
        }
      }
    }
    let moving = false;
    if (this.target) {
      const dx = this.target.x - this.pos.x;
      const dz = this.target.z - this.pos.z;
      const d = Math.hypot(dx, dz);
      const sp = this.speed * (this.wait < 0 ? 2.2 : 1);
      if (d < 0.05) {
        this.target = null;
        this.wait = 2 + Math.random() * 5;
      } else {
        const st = Math.min(d, dt * sp);
        const nx = this.pos.x + (dx / d) * st;
        const nz = this.pos.z + (dz / d) * st;
        if (walkable(r, nx, nz)) {
          this.pos.x = nx;
          this.pos.z = nz;
        } else this.target = null;
        const want = Math.atan2(dx, dz);
        let dr = want - this.root.rotation.y;
        while (dr > Math.PI) dr -= Math.PI * 2;
        while (dr < -Math.PI) dr += Math.PI * 2;
        this.root.rotation.y += dr * Math.min(1, dt * 6);
        moving = true;
      }
    } else {
      this.wait -= dt;
      if (this.wait <= 0) {
        const a = Math.random() * Math.PI * 2;
        const rr = Math.random() * this.wanderR;
        const tx = this.home.x + Math.cos(a) * rr;
        const tz = this.home.z + Math.sin(a) * rr;
        if (walkable(r, tx, tz)) this.target = new THREE.Vector3(tx, 0, tz);
        this.wait = 1;
      }
    }
    const gy = topAt(r, this.pos.x, this.pos.z);
    this.pos.y += (gy - this.pos.y) * Math.min(1, dt * 10);
    this.root.position.copy(this.pos);
    const f = this.kind === "mammoth" ? 5 : this.kind === "hare" ? 16 : 10;
    const sw = moving ? Math.sin(this.phase * f) : 0;
    this.legs.forEach((l, k) => (l.rotation.x = (k === 0 || k === 3 ? sw : -sw) * 0.5));
    if (this.kind === "hare") this.root.position.y += moving ? Math.abs(Math.sin(this.phase * 8)) * 0.08 : 0;
  }
}
