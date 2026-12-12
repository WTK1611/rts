// Fog of war as a shader patch: soft sight circles around your own units,
// explored land stays visible desaturated (DataTexture), the unknown stays dark.
// One patch for all materials (terrain, instances, figures).
import * as THREE from "three";

export const MAX_SIGHT = 8;

export class FogOfWar {
  readonly N: number;
  readonly R: number;
  private data: Uint8Array<ArrayBuffer>;
  readonly tex: THREE.DataTexture;
  readonly uniforms: {
    uFowTex: { value: THREE.DataTexture };
    uFowN: { value: number };
    uFowR: { value: number };
    uFowCenters: { value: THREE.Vector2[] };
    uFowCount: { value: number };
    uFowSight: { value: number };
    uFowOn: { value: number };
  };

  constructor(R: number, sight: number) {
    this.R = R;
    this.N = 2 * R + 1;
    this.data = new Uint8Array(this.N * this.N * 4);
    this.tex = new THREE.DataTexture(this.data, this.N, this.N, THREE.RGBAFormat);
    this.tex.magFilter = THREE.LinearFilter;
    this.tex.minFilter = THREE.LinearFilter;
    this.tex.needsUpdate = true;
    this.uniforms = {
      uFowTex: { value: this.tex },
      uFowN: { value: this.N },
      uFowR: { value: R },
      uFowCenters: { value: Array.from({ length: MAX_SIGHT }, () => new THREE.Vector2(1e5, 1e5)) },
      uFowCount: { value: 0 },
      uFowSight: { value: sight },
      uFowOn: { value: 1 },
    };
  }

  setCenters(pts: { x: number; z: number }[]) {
    const n = Math.min(MAX_SIGHT, pts.length);
    for (let k = 0; k < n; k++) this.uniforms.uFowCenters.value[k].set(pts[k].x, pts[k].z);
    this.uniforms.uFowCount.value = n;
    // Mark explored tiles
    const s = this.uniforms.uFowSight.value;
    let dirty = false;
    for (let k = 0; k < n; k++) {
      const cx = pts[k].x + this.R;
      const cz = pts[k].z + this.R;
      for (let dz = -Math.ceil(s); dz <= Math.ceil(s); dz++) {
        for (let dx = -Math.ceil(s); dx <= Math.ceil(s); dx++) {
          const tx = Math.floor(cx + dx);
          const tz = Math.floor(cz + dz);
          if (tx < 0 || tz < 0 || tx >= this.N || tz >= this.N) continue;
          const ddx = tx + 0.5 - cx;
          const ddz = tz + 0.5 - cz;
          if (ddx * ddx + ddz * ddz > s * s) continue;
          const idx = (tz * this.N + tx) * 4;
          if (this.data[idx] !== 255) {
            this.data[idx] = 255;
            dirty = true;
          }
        }
      }
    }
    if (dirty) this.tex.needsUpdate = true;
  }

  isVisible(x: number, z: number): boolean {
    if (!this.uniforms.uFowOn.value) return true;
    const s = this.uniforms.uFowSight.value;
    for (let k = 0; k < this.uniforms.uFowCount.value; k++) {
      const c = this.uniforms.uFowCenters.value[k];
      const dx = c.x - x;
      const dz = c.y - z;
      if (dx * dx + dz * dz < s * s) return true;
    }
    return false;
  }

  patch<T extends THREE.Material>(mat: T): T {
    const u = this.uniforms;
    mat.onBeforeCompile = (shader) => {
      Object.assign(shader.uniforms, u);
      shader.vertexShader = shader.vertexShader
        .replace("#include <common>", "#include <common>\nvarying vec2 vFowXZ;")
        .replace(
          "#include <project_vertex>",
          `#include <project_vertex>
          vec4 fowWp = vec4(transformed, 1.0);
          #ifdef USE_INSTANCING
            fowWp = instanceMatrix * fowWp;
          #endif
          fowWp = modelMatrix * fowWp;
          vFowXZ = fowWp.xz;`,
        );
      shader.fragmentShader = shader.fragmentShader
        .replace(
          "#include <common>",
          `#include <common>
          varying vec2 vFowXZ;
          uniform sampler2D uFowTex;
          uniform float uFowN;
          uniform float uFowR;
          uniform vec2 uFowCenters[${MAX_SIGHT}];
          uniform int uFowCount;
          uniform float uFowSight;
          uniform float uFowOn;`,
        )
        .replace(
          "#include <fog_fragment>",
          `#include <fog_fragment>
          {
            float vis = 0.0;
            for (int k = 0; k < ${MAX_SIGHT}; k++) {
              if (k >= uFowCount) break;
              float d = distance(vFowXZ, uFowCenters[k]);
              vis = max(vis, 1.0 - smoothstep(uFowSight - 2.0, uFowSight, d));
            }
            vec2 fuv = (vFowXZ + vec2(uFowR)) / uFowN;
            float expl = texture2D(uFowTex, fuv).r;
            float lum = dot(gl_FragColor.rgb, vec3(0.299, 0.587, 0.114));
            vec3 explCol = mix(vec3(lum), gl_FragColor.rgb, 0.3) * 0.42 + vec3(0.0, 0.012, 0.035);
            vec3 unk = vec3(0.035, 0.05, 0.06) + lum * 0.07;
            vec3 dimmed = mix(unk, explCol, expl);
            gl_FragColor.rgb = mix(gl_FragColor.rgb, mix(dimmed, gl_FragColor.rgb, vis), uFowOn);
          }`,
        );
    };
    mat.customProgramCacheKey = () => "fow";
    return mat;
  }
}
