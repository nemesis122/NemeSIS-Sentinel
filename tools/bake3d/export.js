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
    if (o.material && !Array.isArray(o.material)) o.material.userData = Object.assign({}, o.material.userData, { blend: o.material.blending, transparent: o.material.transparent, opacity: o.material.opacity, isShader: !!o.material.isShaderMaterial });
  });
}
function glb(obj) {
  return new Promise((res, rej) => new GLTFExporter().parse(obj, r => {
    const b = new Uint8Array(r); let s = ''; for (let i = 0; i < b.length; i += 0x8000) s += String.fromCharCode.apply(null, b.subarray(i, i + 0x8000)); res(btoa(s)); },
    rej, { binary: true, onlyVisible: false, includeCustomExtensions: false }));
}
window.exportHero = async function (hero) {
  cfg.fill = null;
  const st = sidebar(hero, DPR, { heroOnly: true }); st.ups.forEach(f => f(1.3)); tag(st.scene);
  const c = st.camera; c.updateMatrixWorld(true);
  const cam = { type: c.type, left: c.left, right: c.right, top: c.top, bottom: c.bottom, zoom: c.zoom, fov: c.fov, near: c.near, far: c.far,
                matrix: c.matrixWorld.elements, w: st.w, h: st.h, dpr: DPR };
  const out = { cam, scene: await glb(st.scene), steps: [] };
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
