// Graphics prototype "Lebendiges Diorama" for Jäger und Sammler.
// Renders the real world (shared/worldgen.ts) in Three.js: orthographic
// iso camera, terraced low-poly terrain, real light/shadow, day/night,
// seasons and fog of war as a shader. No server needed.
import * as THREE from "three";
import { spawnsFromSeed, biomeAt } from "../../shared/worldgen";
import type { Season } from "../../shared/protocol";
import { sampleRegion, buildTerrain, topAt, Region, WATER_Y, isWater } from "./terrain";
import { Props } from "./props";
import { FogOfWar } from "./fogOfWar";
import { TribeMember, Campfire, Animal, MatCache, UnitSpec } from "./figures";
import { PLAYER_COLORS } from "./palette";

const params = new URLSearchParams(location.search);
const SEED = Number(params.get("seed") ?? 81);
const R = Number(params.get("r") ?? 46);
let season = (params.get("season") as Season) ?? "summer";
let hour = Number(params.get("hour") ?? 10.5);
let timeRunning = params.get("time") !== "0";
const fogOn = params.get("fog") !== "0";
const showUi = params.get("ui") !== "0";
const SIGHT = 6.5;

// ------------------------------------------------------------- Renderer ---
const container = document.getElementById("app")!;
const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.05;
container.appendChild(renderer.domElement);

const scene = new THREE.Scene();

// ----------------------------------------------------------------- World ---
// Pick the spawn with the most lively surroundings (vegetation + water nearby),
// unless ?spawn= is given.
function pickSpawn() {
  const all = spawnsFromSeed(SEED);
  if (params.has("spawn")) return all[Number(params.get("spawn"))] ?? all[0];
  let best = all[0];
  let bestScore = -1;
  for (const sp of all) {
    let veg = 0, wat = 0, rock = 0;
    for (let dj = -14; dj <= 14; dj += 2) for (let di = -14; di <= 14; di += 2) {
      const b = biomeAt(SEED, sp.cx + di, sp.cy + dj);
      if (b === "wiesen" || b === "wald" || b === "savanne") veg++;
      else if (b === "lake" || b === "river") wat++;
      else if (b === "felsen" || b === "gebirge") rock++;
    }
    const score = veg + Math.min(wat, 25) * 1.5 + Math.min(rock, 12) * 0.5;
    if (score > bestScore) { bestScore = score; best = sp; }
  }
  return best;
}
const spawn = pickSpawn();
const region: Region = sampleRegion(SEED, spawn.cx, spawn.cy, R);
const fow = new FogOfWar(R, SIGHT);
fow.uniforms.uFowOn.value = fogOn ? 1 : 0;

const landMat = fow.patch(new THREE.MeshLambertMaterial({ vertexColors: true, flatShading: true }));
const lavaMat = fow.patch(new THREE.MeshBasicMaterial({ vertexColors: true }));
const waterMat = fow.patch(new THREE.MeshStandardMaterial({
  vertexColors: true, transparent: true, opacity: 0.82, roughness: 0.25, metalness: 0.0,
}));
const land = new THREE.Mesh(new THREE.BufferGeometry(), landMat);
land.castShadow = land.receiveShadow = true;
const lava = new THREE.Mesh(new THREE.BufferGeometry(), lavaMat);
const water = new THREE.Mesh(new THREE.BufferGeometry(), waterMat);
water.receiveShadow = true;
scene.add(land, lava, water);

const props = new Props(region, fow);
scene.add(props.group);

function applySeason(s: Season) {
  season = s;
  const t = buildTerrain(region, s);
  land.geometry.dispose();
  lava.geometry.dispose();
  water.geometry.dispose();
  land.geometry = t.land;
  lava.geometry = t.lava;
  water.geometry = t.water;
  waterMat.opacity = s === "winter" ? 0.96 : 0.82;
  waterMat.roughness = s === "winter" ? 0.6 : 0.25;
  props.setSeason(s);
  document.querySelectorAll<HTMLButtonElement>("[data-season]").forEach((b) =>
    b.classList.toggle("on", b.dataset.season === s));
}

// ----------------------------------------------------------------- Tribe ---
const mats = new MatCache(fow);
const myColor = PLAYER_COLORS[0];
const home = new THREE.Vector3(0.5, topAt(region, 0.5, 0.5), 0.5);
const fire = new Campfire(mats, myColor);
fire.root.position.copy(home);
scene.add(fire.root);

const SPECS: UnitSpec[] = [
  { name: "Arok", female: false, chief: true, weapon: "spear", skin: 0xc98d5c, hair: 0x3a2414 },
  { name: "Lina", female: true, weapon: "basket", skin: 0xd9a272, hair: 0x5a3018 },
  { name: "Brann", female: false, weapon: "club", skin: 0xb27a4a, hair: 0x2a1a10 },
  { name: "Sela", female: true, weapon: "spear", skin: 0xe0b084, hair: 0x8a5a2a },
];
const labels = document.getElementById("labels")!;
const tribe = SPECS.map((s, k) => {
  const m = new TribeMember(s, myColor, mats);
  const a = (k / SPECS.length) * Math.PI * 2 + 0.6;
  m.place(home.x + Math.cos(a) * 1.4, home.z + Math.sin(a) * 1.4, region);
  scene.add(m.root);
  labels.appendChild(m.label);
  return m;
});

// Animals: placed deterministically on suitable tiles near the spawn
const animals: Animal[] = [];
function findSpot(minR: number, maxR: number, ok: (b: string) => boolean, salt: number) {
  for (let tries = 0; tries < 400; tries++) {
    const a = ((tries * 137.5 + salt * 53) % 360) * (Math.PI / 180);
    const rr = minR + ((tries * 7 + salt * 13) % 100) / 100 * (maxR - minR);
    const x = home.x + Math.cos(a) * rr;
    const z = home.z + Math.sin(a) * rr;
    const li = Math.floor(x + R);
    const lj = Math.floor(z + R);
    const b = region.biome[lj * region.N + li];
    if (b && ok(b) && !isWater(b)) return new THREE.Vector3(x, 0, z);
  }
  return null;
}
const grassy = (b: string) => b === "wiesen" || b === "savanne";
const spawnAnimal = (kind: "mammoth" | "deer" | "hare" | "bison", spot: THREE.Vector3 | null) => {
  if (!spot) return;
  const an = new Animal(kind, mats, spot.clone());
  an.place(spot.x, spot.z, region);
  scene.add(an.root);
  animals.push(an);
};
spawnAnimal("mammoth", findSpot(6, 9, grassy, 1));
const deerHome = findSpot(5, 8, (b) => b === "wiesen" || b === "wald", 2);
for (let k = 0; k < 3; k++) spawnAnimal("deer", deerHome && deerHome.clone().add(new THREE.Vector3(k * 0.6, 0, k * 0.4)));
const bisonHome = findSpot(9, 16, grassy, 3);
for (let k = 0; k < 3; k++) spawnAnimal("bison", bisonHome && bisonHome.clone().add(new THREE.Vector3(k * 0.7, 0, -k * 0.5)));
for (let k = 0; k < 3; k++) spawnAnimal("hare", findSpot(3, 7, grassy, 10 + k));

// --------------------------------------------------------------- Lights ---
const hemi = new THREE.HemisphereLight(0xcfe8ff, 0x4a3a28, 0.9);
scene.add(hemi);
const sun = new THREE.DirectionalLight(0xfff1d6, 2.6);
sun.castShadow = true;
sun.shadow.mapSize.set(4096, 4096);
const sc = sun.shadow.camera;
sc.left = -R - 4; sc.right = R + 4; sc.top = R + 4; sc.bottom = -R - 4;
sc.near = 1; sc.far = 260;
sun.shadow.bias = -0.0006;
sun.shadow.normalBias = 0.02;
scene.add(sun, sun.target);

const SKY = {
  night: { top: "#0a1426", bot: "#02060c" },
  dawn: { top: "#2b3a4a", bot: "#0c1418" },
  day: { top: "#1c4a48", bot: "#081a1a" },
};

function nightFactor(h: number) {
  // 6–20 h day, smooth transitions at dawn and dusk
  const up = THREE.MathUtils.smoothstep(h, 5, 7);
  const down = 1 - THREE.MathUtils.smoothstep(h, 19, 21);
  return 1 - Math.min(up, down);
}

function updateLighting(h: number) {
  const night = nightFactor(h);
  const dayT = THREE.MathUtils.clamp((h - 6) / 14, 0, 1);
  const elev = Math.sin(dayT * Math.PI); // 0..1..0
  const az = Math.PI * 0.15 + dayT * Math.PI; // east → west
  const dist = 120;
  const el = THREE.MathUtils.lerp(0.25, 1.15, elev);
  sun.position.set(Math.cos(az) * Math.cos(el) * dist, Math.sin(el) * dist, Math.sin(az) * Math.cos(el) * dist);
  const warm = new THREE.Color(0xff9a52);
  const noon = new THREE.Color(0xfff3dc);
  const moon = new THREE.Color(0x7d98ff);
  const sunCol = warm.clone().lerp(noon, Math.pow(elev, 0.6)).lerp(moon, night);
  sun.color.copy(sunCol);
  sun.intensity = THREE.MathUtils.lerp(THREE.MathUtils.lerp(1.6, 2.8, elev), 0.75, night);
  if (night > 0.5) {
    // Moonlight from a fixed direction
    sun.position.set(-60, 90, 40);
  }
  hemi.intensity = THREE.MathUtils.lerp(0.95, 0.45, night);
  hemi.color.set(0xcfe8ff).lerp(new THREE.Color(0x3a4a80), night);
  hemi.groundColor.set(0x4a3a28).lerp(new THREE.Color(0x10121c), night);
  renderer.toneMappingExposure = THREE.MathUtils.lerp(1.05, 0.95, night);
  const dawn = Math.max(0, 1 - Math.abs(h - 6.5) / 1.5) + Math.max(0, 1 - Math.abs(h - 19.5) / 1.5);
  const top = new THREE.Color(SKY.day.top).lerp(new THREE.Color(SKY.dawn.top), Math.min(1, dawn)).lerp(new THREE.Color(SKY.night.top), night);
  const bot = new THREE.Color(SKY.day.bot).lerp(new THREE.Color(SKY.dawn.bot), Math.min(1, dawn)).lerp(new THREE.Color(SKY.night.bot), night);
  document.body.style.background = `radial-gradient(ellipse at 50% 40%, #${top.getHexString()} 0%, #${bot.getHexString()} 75%)`;
  return night;
}

// --------------------------------------------------------------- Camera ---
const camera = new THREE.OrthographicCamera(-1, 1, 1, -1, 0.1, 500);
const camTarget = home.clone();
let azimuth = Math.PI / 4; // 45° → tiles appear as diamonds like in the current game
let azimuthGoal = azimuth;
const ELEV = THREE.MathUtils.degToRad(Number(params.get("elev") ?? 38));
let zoom = Number(params.get("zoom") ?? 1.6);
const VIEW = 22;

function updateCamera() {
  const aspect = window.innerWidth / window.innerHeight;
  const h = VIEW / zoom;
  camera.left = (-h * aspect) / 2;
  camera.right = (h * aspect) / 2;
  camera.top = h / 2;
  camera.bottom = -h / 2;
  camera.updateProjectionMatrix();
  const d = 120;
  camera.position.set(
    camTarget.x + Math.cos(azimuth) * Math.cos(ELEV) * d,
    camTarget.y + Math.sin(ELEV) * d,
    camTarget.z + Math.sin(azimuth) * Math.cos(ELEV) * d,
  );
  camera.lookAt(camTarget);
}
window.addEventListener("resize", () => {
  renderer.setSize(window.innerWidth, window.innerHeight);
  updateCamera();
});

// ---------------------------------------------------------------- Input ---
const keys = new Set<string>();
window.addEventListener("keydown", (e) => {
  keys.add(e.key.toLowerCase());
  if (e.key.toLowerCase() === "q") azimuthGoal -= Math.PI / 2;
  if (e.key.toLowerCase() === "e") azimuthGoal += Math.PI / 2;
});
window.addEventListener("keyup", (e) => keys.delete(e.key.toLowerCase()));
renderer.domElement.addEventListener("wheel", (e) => {
  e.preventDefault();
  zoom = THREE.MathUtils.clamp(zoom * (e.deltaY > 0 ? 0.9 : 1.1), 0.45, 4);
}, { passive: false });

const ray = new THREE.Raycaster();
const ndc = new THREE.Vector2();
let drag: { x: number; y: number; moved: boolean; tx: number; tz: number } | null = null;
const marker = new THREE.Mesh(
  new THREE.RingGeometry(0.18, 0.28, 24).rotateX(-Math.PI / 2),
  new THREE.MeshBasicMaterial({ color: myColor, transparent: true, opacity: 0, depthWrite: false }),
);
scene.add(marker);
let markerT = 0;

renderer.domElement.addEventListener("pointerdown", (e) => {
  drag = { x: e.clientX, y: e.clientY, moved: false, tx: camTarget.x, tz: camTarget.z };
  renderer.domElement.setPointerCapture(e.pointerId);
});
renderer.domElement.addEventListener("pointermove", (e) => {
  if (!drag) return;
  const dx = e.clientX - drag.x;
  const dy = e.clientY - drag.y;
  if (Math.hypot(dx, dy) > 6) drag.moved = true;
  if (!drag.moved) return;
  const unitsPerPx = (VIEW / zoom) / window.innerHeight;
  // Screen axes → world (XZ) for the current azimuth
  const rx = Math.sin(azimuth), rz = -Math.cos(azimuth);
  const fx = -Math.cos(azimuth), fz = -Math.sin(azimuth);
  const k = 1 / Math.sin(ELEV);
  camTarget.x = drag.tx - (rx * dx - fx * dy * k) * unitsPerPx;
  camTarget.z = drag.tz - (rz * dx - fz * dy * k) * unitsPerPx;
});
renderer.domElement.addEventListener("pointerup", (e) => {
  if (drag && !drag.moved) {
    ndc.set((e.clientX / window.innerWidth) * 2 - 1, -(e.clientY / window.innerHeight) * 2 + 1);
    ray.setFromCamera(ndc, camera);
    const hit = ray.intersectObjects([land, water], false)[0];
    if (hit) {
      const p = hit.point;
      tribe.forEach((m, k) => {
        const a = (k / tribe.length) * Math.PI * 2;
        m.command(p.x + Math.cos(a) * 0.35, p.z + Math.sin(a) * 0.35, region);
      });
      marker.position.set(p.x, Math.max(p.y, WATER_Y) + 0.02, p.z);
      markerT = 1;
    }
  }
  drag = null;
});

// ------------------------------------------------------------------- UI ---
const hourLabel = document.getElementById("hour-label")!;
const hourInput = document.getElementById("hour") as HTMLInputElement;
const timeToggle = document.getElementById("time-run") as HTMLInputElement;
const fogToggle = document.getElementById("fog") as HTMLInputElement;
hourInput.value = String(hour);
timeToggle.checked = timeRunning;
fogToggle.checked = fogOn;
hourInput.addEventListener("input", () => (hour = Number(hourInput.value)));
timeToggle.addEventListener("change", () => (timeRunning = timeToggle.checked));
fogToggle.addEventListener("change", () => (fow.uniforms.uFowOn.value = fogToggle.checked ? 1 : 0));
document.querySelectorAll<HTMLButtonElement>("[data-season]").forEach((b) =>
  b.addEventListener("click", () => applySeason(b.dataset.season as Season)));
document.getElementById("seed-label")!.textContent = `Seed ${SEED} · Spawn (${spawn.cx}, ${spawn.cy}) · ${region.N}×${region.N} Tiles`;
if (!showUi) document.body.classList.add("no-ui");

function phaseName(h: number) {
  if (h >= 21 || h < 5) return "Nacht";
  if (h < 7) return "Morgengrauen";
  if (h < 11) return "Morgen";
  if (h < 14) return "Mittag";
  if (h < 19) return "Nachmittag";
  return "Abend";
}

// ------------------------------------------------------------------ Loop ---
applySeason(season);
updateCamera();
const clock = new THREE.Clock();
const tmpV = new THREE.Vector3();
let fowTimer = 0;

function frame() {
  const dt = Math.min(clock.getDelta(), 0.05);
  const t = clock.elapsedTime;
  if (timeRunning) hour = (hour + dt * 0.12) % 24;
  hourInput.value = String(hour);
  const hh = Math.floor(hour);
  const mm = Math.floor((hour - hh) * 60);
  hourLabel.textContent = `${String(hh).padStart(2, "0")}:${String(mm).padStart(2, "0")} · ${phaseName(hour)}`;
  const night = updateLighting(hour);

  // Camera: WASD + smooth rotation
  const pan = (dt * 14) / zoom;
  const rx = Math.sin(azimuth), rz = -Math.cos(azimuth);
  const fx = -Math.cos(azimuth), fz = -Math.sin(azimuth);
  if (keys.has("w") || keys.has("arrowup")) { camTarget.x += fx * pan; camTarget.z += fz * pan; }
  if (keys.has("s") || keys.has("arrowdown")) { camTarget.x -= fx * pan; camTarget.z -= fz * pan; }
  if (keys.has("a") || keys.has("arrowleft")) { camTarget.x -= rx * pan; camTarget.z -= rz * pan; }
  if (keys.has("d") || keys.has("arrowright")) { camTarget.x += rx * pan; camTarget.z += rz * pan; }
  azimuth += (azimuthGoal - azimuth) * Math.min(1, dt * 8);
  camTarget.y += (topAt(region, camTarget.x, camTarget.z) * 0.5 - camTarget.y) * Math.min(1, dt * 3);
  updateCamera();

  tribe.forEach((m, k) => m.update(dt, region, home, night > 0.6, k, tribe.length));
  const threats = tribe.map((m) => m.pos);
  animals.forEach((a) => {
    a.update(dt, region, threats);
    a.root.visible = fow.isVisible(a.pos.x, a.pos.z);
  });
  fire.update(dt, t, night);
  props.update(t);

  fowTimer -= dt;
  if (fowTimer <= 0) {
    fow.setCenters(tribe.map((m) => ({ x: m.pos.x, z: m.pos.z })));
    fowTimer = 0.15;
  }

  if (markerT > 0) {
    markerT = Math.max(0, markerT - dt * 1.2);
    (marker.material as THREE.MeshBasicMaterial).opacity = markerT;
    marker.scale.setScalar(1 + (1 - markerT) * 0.6);
  }
  water.position.y = Math.sin(t * 1.3) * 0.008;

  // Name labels (HTML, crisp at any zoom level)
  for (const m of tribe) {
    tmpV.copy(m.pos).add(new THREE.Vector3(0, 0.72, 0)).project(camera);
    m.label.style.transform = `translate(-50%, -100%) translate(${(tmpV.x * 0.5 + 0.5) * window.innerWidth}px, ${(-tmpV.y * 0.5 + 0.5) * window.innerHeight}px)`;
  }

  renderer.render(scene, camera);
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);

// For screenshots/tests
(window as unknown as { proto: unknown }).proto = {
  setHour: (h: number) => { hour = h; },
  setSeason: (s: Season) => applySeason(s),
  setZoom: (z: number) => { zoom = z; },
  setFog: (on: boolean) => { fow.uniforms.uFowOn.value = on ? 1 : 0; fogToggle.checked = on; },
  rotate: (q: number) => { azimuthGoal += (q * Math.PI) / 2; },
  look: (x: number, z: number) => { camTarget.set(x, camTarget.y, z); },
  pause: () => { timeRunning = false; timeToggle.checked = false; },
  info: () => ({
    volcanoes: props.volcanoes.length,
    artifacts: props.artifacts.length,
    drawCalls: renderer.info.render.calls,
    triangles: renderer.info.render.triangles,
    geometries: renderer.info.memory.geometries,
  }),
};
