// NemeSIS Sentinel – real 3D draft renderer (three.js). Deterministic for time t.
import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
export { THREE, RoundedBoxGeometry };

export const COL = { cpu: 0xff6a2a, gpu: 0x2f7dff, load: 0x22e08f, clock: 0xffbe2e, power: 0x9a5cff, fan: 0x2ad0d0, hot: 0xff3d62, vram: 0xc05cff, ram: 0x22d0bc, c: 0x3fb0ff, d: 0x8fe030, dl: 0x22e08f, up: 0xff9a30 };
export const cfg = { ortho: 0, fill: null };
export const F = p => cfg.fill ?? p;
const role = (m, r) => { m.userData.role = r; return m; };
export const hex = c => '#' + new THREE.Color(c).getHexString();
export const rnd = i => { const x = Math.sin(i * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };

let R0 = null, ENV = null;
export function makeStage(w, h, dpr) {
  const fresh = !R0; const renderer = R0 || (R0 = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true, alpha: true, powerPreference: 'high-performance' }));
  renderer.setPixelRatio(dpr); renderer.setSize(w, h);
  renderer.toneMapping = THREE.ACESFilmicToneMapping; renderer.toneMappingExposure = 1.05;
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  if (fresh) document.getElementById('gl').appendChild(renderer.domElement);
  const scene = new THREE.Scene(); scene.background = new THREE.Color(0x040507);
  scene.environment = ENV || (ENV = studioEnv(renderer)); scene.environmentIntensity = 1;
  const rt = new THREE.WebGLRenderTarget(w * dpr, h * dpr, { type: THREE.HalfFloatType, samples: 4 });
  const composer = new EffectComposer(renderer, rt); composer.setPixelRatio(dpr); composer.setSize(w, h);
  const st = { renderer, scene, composer, w, h, ups: [], camera: null, texts: [] };
  st.finish = (camera, bloom = [0.55, 0.7, 0.92]) => {
    st.camera = camera; composer.addPass(new RenderPass(scene, camera));
    composer.addPass(new UnrealBloomPass(new THREE.Vector2(w, h), bloom[0], bloom[1], bloom[2])); composer.addPass(new OutputPass());
  };
  st.render = t => { st.ups.forEach(f => f(t)); composer.render(); const gl = renderer.getContext(); gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(4)); };
  // project a world point to css px
  st.px = v => { const p = v.clone().project(st.camera); return [(p.x + 1) / 2 * w, (1 - p.y) / 2 * h]; };
  return st;
}

function studioEnv(renderer) {
  const s = new THREE.Scene(); s.background = new THREE.Color(0x010203);
  const add = (w, h, x, y, z, col, k) => { const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ color: new THREE.Color(col).multiplyScalar(k), side: THREE.DoubleSide, toneMapped: false })); m.position.set(x, y, z); m.lookAt(0, 0, 0); s.add(m); };
  add(1.3, 12, -7, 2, 5, 0xffffff, 5);    // tall strip left
  add(0.8, 12, 7, 1, 4, 0xbcd6ff, 3.5);     // tall strip right
  add(9, 3, 0, 9, 3, 0xffffff, 3.2);        // top softbox
  add(3, 3, 0, 1, 10, 0xffffff, 0.5);     // weak front fill
  add(12, 1, 0, -6, 6, 0x35465a, 2);      // low cool kicker
  const pm = new THREE.PMREMGenerator(renderer); const tex = pm.fromScene(s, 0.015).texture; pm.dispose(); return tex;
}

export const M = {
  glass: (o = {}) => new THREE.MeshPhysicalMaterial(Object.assign({ color: 0xffffff, transmission: 1, thickness: 0.25, ior: 1.5, roughness: 0.03, metalness: 0, envMapIntensity: 1.5, clearcoat: 1, clearcoatRoughness: 0.02 }, o)),
  // clear, softly glowing coolant: refracts what is behind/inside it
  liquid: (c, o = {}) => role(new THREE.MeshPhysicalMaterial(Object.assign({ color: c, transmission: 0.55, thickness: 0.35, ior: 1.33, roughness: 0.1, metalness: 0, attenuationColor: new THREE.Color(c), attenuationDistance: 0.7, emissive: c, emissiveIntensity: 0.2, clearcoat: 0.5, clearcoatRoughness: 0.1, envMapIntensity: 0.5 }, o)), 'liq'),
  // opaque coolant for use inside acrylic blocks
  paint: (c, o = {}) => role(new THREE.MeshPhysicalMaterial(Object.assign({ color: c, roughness: 0.3, metalness: 0, emissive: c, emissiveIntensity: 0.22, envMapIntensity: 0.4 }, o)), 'liq'),
  surf: (c, o = {}) => new THREE.MeshPhysicalMaterial(Object.assign({ color: c, roughness: 0.3, metalness: 0, emissive: c, emissiveIntensity: 0.22, envMapIntensity: 0.4 }, o)),
  // glass as a pure reflection layer (fresnel reflections of the studio lights, added on top)
  shine: (k = 1) => new THREE.MeshPhysicalMaterial({ color: 0x000000, roughness: 0.03, metalness: 0, envMapIntensity: 2.4 * k, clearcoat: 1, clearcoatRoughness: 0.02, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide }),
  rim: (k = 0.5, p = 3, col = 0xffffff) => new THREE.ShaderMaterial({ uniforms: { k: { value: k }, p: { value: p }, c: { value: new THREE.Color(col) }, ortho: { value: cfg.ortho } },
    vertexShader: 'varying vec3 n; varying vec3 v; uniform float ortho; void main(){ vec4 mv=modelViewMatrix*vec4(position,1.); n=normalize(normalMatrix*normal); v=mix(normalize(-mv.xyz), vec3(0.,0.,1.), ortho); gl_Position=projectionMatrix*mv; }',
    fragmentShader: 'varying vec3 n; varying vec3 v; uniform float k,p; uniform vec3 c; void main(){ float f=pow(1.-abs(dot(normalize(n),normalize(v))),p); gl_FragColor=vec4(c*f*k,1.); }', transparent: true, blending: THREE.AdditiveBlending, depthWrite: false }),
  metal: (c = 0xcdd3da, r = 0.26) => new THREE.MeshStandardMaterial({ color: c, metalness: 1, roughness: r + 0.08, envMapIntensity: 1.0 }),
  black: (r = 0.42) => new THREE.MeshStandardMaterial({ color: 0x14161a, metalness: 0.9, roughness: r }),
  plate: () => new THREE.MeshStandardMaterial({ color: 0x0c0e12, metalness: 0.55, roughness: 0.5 }),
  plastic: (c = 0x0b0d10, r = 0.5) => new THREE.MeshStandardMaterial({ color: c, metalness: 0, roughness: r }),
  led: (c, k = 3) => new THREE.MeshStandardMaterial({ color: 0x000000, emissive: c, emissiveIntensity: k }),
  bubble: () => role(new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xffffff, emissiveIntensity: 0.35, roughness: 0.15 }), 'bub'),
};

let pcbTex = null;
export function pcb() {
  if (!pcbTex) {
    const c = document.createElement('canvas'); c.width = c.height = 512; const g = c.getContext('2d');
    g.fillStyle = '#0a1210'; g.fillRect(0, 0, 512, 512); g.lineWidth = 2;
    for (let i = 0; i < 90; i++) { g.strokeStyle = `rgba(40,${90 + rnd(i) * 60 | 0},${70 + rnd(i + 5) * 40 | 0},.55)`; let x = rnd(i * 3) * 512, y = rnd(i * 7) * 512; g.beginPath(); g.moveTo(x, y); for (let k = 0; k < 4; k++) { const d = 20 + rnd(i * 11 + k) * 80; if (k % 2) y += (rnd(i + k) > .5 ? d : -d); else x += (rnd(i * 2 + k) > .5 ? d : -d); g.lineTo(x, y); } g.stroke(); }
    for (let i = 0; i < 140; i++) { g.fillStyle = rnd(i * 13) > .6 ? '#c9a24a' : '#1d2a26'; const x = rnd(i * 5 + 1) * 512, y = rnd(i * 9 + 2) * 512, s = 3 + rnd(i) * 7; g.fillRect(x, y, s, s * (rnd(i * 4) > .5 ? 1 : 2)); }
    pcbTex = new THREE.CanvasTexture(c); pcbTex.colorSpace = THREE.SRGBColorSpace; pcbTex.wrapS = pcbTex.wrapT = THREE.RepeatWrapping; pcbTex.anisotropy = 4;
  }
  return new THREE.MeshStandardMaterial({ map: pcbTex, metalness: 0.2, roughness: 0.55 });
}

export const mesh = (geo, mat, x = 0, y = 0, z = 0, sh = true) => { const m = new THREE.Mesh(geo, mat); m.position.set(x, y, z); m.castShadow = sh; m.receiveShadow = true; return m; };
export const box = (w, h, d, mat, x, y, z, r = 0) => mesh(r ? new RoundedBoxGeometry(w, h, d, 3, r) : new THREE.BoxGeometry(w, h, d), mat, x, y, z);
export const cyl = (r, h, mat, x, y, z, axis = 'y', seg = 40) => { const m = mesh(new THREE.CylinderGeometry(r, r, h, seg), mat, x, y, z); if (axis === 'x') m.rotation.z = Math.PI / 2; if (axis === 'z') m.rotation.x = Math.PI / 2; return m; };

// soft coloured glow blob (additive), lying in the xy plane
let glowTex = null;
export function glow(col, w, h, x, y, z, op = 0.6) {
  if (!glowTex) { const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d'); const gr = g.createRadialGradient(64, 64, 0, 64, 64, 64); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(.4, 'rgba(255,255,255,.35)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(0, 0, 128, 128); glowTex = new THREE.CanvasTexture(c); }
  const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ map: glowTex, color: col, transparent: true, opacity: op, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false })); m.position.set(x, y, z); return m;
}

export function shell(geo, k = 1, rimK = 0.45, rimP = 2.6) { const g = new THREE.Group(); const a = new THREE.Mesh(geo, M.shine(k)); a.renderOrder = 5; const b = new THREE.Mesh(geo, M.rim(rimK, rimP)); b.renderOrder = 6; g.userData.role = 'glass'; g.add(a, b); return g; }
