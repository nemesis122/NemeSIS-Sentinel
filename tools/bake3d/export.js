// Exports one 3D hero as glTF for path tracing in Blender (tools/bake-cycles/convert.py):
// the whole scene (every mesh tagged with its bake role and slot) plus the liquid of every fill step, and the camera.
import { THREE, cfg } from './kit.js';
import { sidebar } from './scenes.js';
import { GLTFExporter } from 'three/addons/exporters/GLTFExporter.js';
const DPR = 2, STEPS = 20;
const roleOf = o => { for (let p = o; p; p = p.parent) { if (p.userData.fixed) return null; if (p.userData.role) return p.userData.role; } return o.material?.userData?.role || null; };
const slotOf = o => { for (let p = o; p; p = p.parent) if (p.userData.slot) return p.userData.slot; return null; };
function tag(scene) {
  scene.updateMatrixWorld(true); let n = 0;
  scene.traverse(o => {
    if (!o.isMesh && !o.isInstancedMesh) return;
    let r = roleOf(o), s = slotOf(o);
    if (r === 'liq' && !s) { const b = new THREE.Box3().setFromObject(o), c = b.getCenter(new THREE.Vector3()); s = c.x < 0 ? 'cpu.temp' : 'gpu.temp'; }
    o.userData = Object.assign({}, o.userData, { bakeRole: r || '', bakeSlot: s || '', bakeVisible: o.visible, bakeId: n++ });
    if (r === 'rot') { let g = o; while (g && g.userData.role !== 'rot') g = g.parent; o.userData.rotGroup = g; }
    if (o.material && !Array.isArray(o.material)) o.material.userData = Object.assign({}, o.material.userData, { blend: o.material.blending, transparent: o.material.transparent, opacity: o.material.opacity, isShader: !!o.material.isShaderMaterial });
  });
}
// rotors in the same order as bake.js numbers them (rot0, rot1, ...)
function tagRotors(scene) {
  const groups = []; scene.traverse(o => { const g = o.userData && o.userData.rotGroup; if (g && !groups.includes(g)) groups.push(g); });
  scene.traverse(o => { if (o.userData && o.userData.rotGroup) { o.userData.bakeRot = groups.indexOf(o.userData.rotGroup); delete o.userData.rotGroup; } });
}
function glb(obj) {
  return new Promise((res, rej) => new GLTFExporter().parse(obj, r => {
    const b = new Uint8Array(r); let s = ''; for (let i = 0; i < b.length; i += 0x8000) s += String.fromCharCode.apply(null, b.subarray(i, i + 0x8000)); res(btoa(s)); },
    rej, { binary: true, onlyVisible: false, includeCustomExtensions: false }));
}
window.exportHero = async function (hero) {
  cfg.fill = null;
  const st = sidebar(hero, DPR, { heroOnly: true }); st.ups.forEach(f => f(1.3)); tag(st.scene); tagRotors(st.scene);
  const c = st.camera; c.updateMatrixWorld(true);
  const cam = { type: c.type, left: c.left, right: c.right, top: c.top, bottom: c.bottom, zoom: c.zoom, fov: c.fov, near: c.near, far: c.far,
                matrix: c.matrixWorld.elements, w: st.w, h: st.h, dpr: DPR };
  // light effects stay as three.js draws them: additive glows and mist plus the bloom halo round glowing parts,
  // one picture added on top of the path-traced base (fx = bloom render minus the plain glowing parts)
  const all = []; st.scene.traverse(o => { if ((o.isMesh || o.isInstancedMesh || o.isLine || o.isPoints || o.isSprite)) all.push({ o, v0: o.visible }); });
  const mov = new Set(['liq', 'bub', 'glass', 'rot', 'digit', 'fil', 'bolt', 'blob', 'bar', 'slider', 'ball', 'pulse']);
  const add = e => e.o.material && !Array.isArray(e.o.material) && e.o.material.blending === THREE.AdditiveBlending && e.o.userData.bakeRole !== 'glass' && !mov.has(e.o.userData.bakeRole);
  const glow = e => { const m = e.o.material; return m && !Array.isArray(m) && m.emissive && m.emissiveIntensity > 0 && (m.emissive.r + m.emissive.g + m.emissive.b) > .05 && !mov.has(e.o.userData.bakeRole); };
  const vis = f => all.forEach(e => e.o.visible = e.v0 && f(e));
  const shot = (bloom) => { const r = st.renderer, bg = st.scene.background; st.scene.background = new THREE.Color(0); r.setClearColor(0, 1);
    if (bloom) st.composer.render(); else r.render(st.scene, st.camera); st.scene.background = bg;
    const c = document.createElement('canvas'); c.width = r.domElement.width; c.height = r.domElement.height; const x = c.getContext('2d'); x.drawImage(r.domElement, 0, 0); return x.getImageData(0, 0, c.width, c.height); };
  // others stay in the scene as black occluders so a glow behind a part is hidden like in the bake
  const occl = []; all.forEach(e => { if (!add(e) && !glow(e) && e.o.material && !Array.isArray(e.o.material) && e.o.userData.bakeRole !== 'glass' && !mov.has(e.o.userData.bakeRole)) { occl.push([e.o, e.o.material]); e.o.material = new THREE.MeshBasicMaterial({ color: 0 }); } });
  vis(e => add(e) || glow(e) || occl.some(p => p[0] === e.o)); const A = shot(true);
  vis(e => glow(e) || occl.some(p => p[0] === e.o)); const B = shot(false);
  occl.forEach(([o, m]) => o.material = m); all.forEach(e => e.o.visible = e.v0);
  for (let i = 0; i < A.data.length; i += 4) { for (let k = 0; k < 3; k++) A.data[i + k] = Math.max(0, A.data[i + k] - B.data[i + k]); A.data[i + 3] = 255; }
  const fc = document.createElement('canvas'); fc.width = A.width; fc.height = A.height; fc.getContext('2d').putImageData(A, 0, 0);
  const fx = fc.toDataURL('image/png').split(',')[1];
  const out = { cam, scene: await glb(st.scene), steps: [], fx };
  const hasSlots = (() => { let y = false; st.scene.traverse(o => { if (o.userData.bakeRole === 'liq' && o.userData.bakeSlot) y = true; }); return y; })();
  if (hasSlots) for (let k = 0; k <= STEPS; k++) {
    cfg.fill = k / STEPS; const s2 = sidebar(hero, DPR, { heroOnly: true }); s2.ups.forEach(f => f(1.3)); tag(s2.scene);
    const g = new THREE.Group(); const keep = [];
    s2.scene.traverse(o => { if ((o.isMesh || o.isInstancedMesh) && o.userData.bakeRole === 'liq' && o.userData.bakeSlot) keep.push(o); });
    keep.forEach(o => { const m = o.clone(); m.matrixAutoUpdate = false; m.matrix.copy(o.matrixWorld); m.applyMatrix4 ? null : null; g.add(m); m.matrix.decompose(m.position, m.quaternion, m.scale); m.matrixAutoUpdate = true; });
    out.steps.push(await glb(g));
  }
  cfg.fill = null;
  return out;
};
window.exportReady = true;
