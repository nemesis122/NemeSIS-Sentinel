// Bakes one 3D hero into layers for the app. Called from Playwright: await window.bakeHero(name)
import { THREE, cfg } from './kit.js';
import { sidebar } from './scenes.js';
import { tubeH, fan, reservoir } from './comp.js';
import { THREE as T3 } from './kit.js';

const HW = 356, HH = 300, DPR = 2, STEPS = 20;
const roleOf = o => { for (let p = o; p; p = p.parent) { if (p.userData.fixed) return null; if (p.userData.role) return p.userData.role; } return o.material?.userData?.role || null; };
const slotOf = o => { for (let p = o; p; p = p.parent) if (p.userData.slot) return p.userData.slot; return null; };
const nobOf = o => { for (let p = o; p; p = p.parent) if (p.userData.nobub) return true; return !!o.material?.userData?.nobub; };
function classify(scene) {
  scene.updateMatrixWorld(true);
  const list = [];
  scene.traverse(o => { if (!o.isMesh && !o.isInstancedMesh && !o.isLine) return; let r = roleOf(o), s = slotOf(o); list.push({ o, r, s, v0: o.visible }); });
  // liquid without explicit slot: by side (left = CPU, right = GPU); a liquid that never changes stays in the base
  for (const e of list) if (e.r === 'liq' && !e.s) { const b = new THREE.Box3().setFromObject(e.o), c = b.getCenter(new THREE.Vector3()); e.s = c.x < 0 ? 'cpu.temp' : 'gpu.temp'; }
  return list;
}
function only(list, f) { for (const e of list) e.o.visible = e.v0 && f(e); }
function grab(st, bg) {
  const c = st.renderer.domElement, out = document.createElement('canvas'); out.width = c.width; out.height = c.height;
  const x = out.getContext('2d'); if (bg) { x.fillStyle = bg; x.fillRect(0, 0, out.width, out.height); } x.drawImage(c, 0, 0); return out;
}
function crop(cv, r) { const o = document.createElement('canvas'); o.width = Math.max(1, Math.round(r.w * DPR)); o.height = Math.max(1, Math.round(r.h * DPR)); o.getContext('2d').drawImage(cv, Math.round(r.x * DPR), Math.round(r.y * DPR), o.width, o.height, 0, 0, o.width, o.height); return o; }
function bboxPx(st, objs, pad = 4) {
  let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
  for (const o of objs) { const b = new THREE.Box3().setFromObject(o); if (b.isEmpty()) continue; for (const xx of [b.min.x, b.max.x]) for (const yy of [b.min.y, b.max.y]) for (const zz of [b.min.z, b.max.z]) { const p = st.px(new THREE.Vector3(xx, yy, zz)); x0 = Math.min(x0, p[0]); y0 = Math.min(y0, p[1]); x1 = Math.max(x1, p[0]); y1 = Math.max(y1, p[1]); } }
  x0 = Math.max(0, Math.floor(x0 - pad)); y0 = Math.max(0, Math.floor(y0 - pad)); x1 = Math.min(st.w, Math.ceil(x1 + pad)); y1 = Math.min(st.h, Math.ceil(y1 + pad));
  return { x: x0, y: y0, w: Math.max(1, x1 - x0), h: Math.max(1, y1 - y0) };
}
function plain(st, transparent) { // render without bloom
  const r = st.renderer, bg = st.scene.background; st.scene.background = transparent ? null : new THREE.Color(0); r.setClearColor(0x000000, transparent ? 0 : 1); r.render(st.scene, st.camera); r.setClearColor(0x000000, 1); st.scene.background = bg;
}
function texts(st) {
  const p = st.parts(), out = [];
  const add = (svg, dx, dy) => { const d = new DOMParser().parseFromString(`<svg xmlns="http://www.w3.org/2000/svg">${svg}</svg>`, 'image/svg+xml'); const glowAt = new Set([...d.querySelectorAll('g[filter] text')].map(t => t.getAttribute('x') + ',' + t.getAttribute('y'))); d.querySelectorAll('text').forEach(t => { if (t.closest('g[filter]')) return; const glow = glowAt.has(t.getAttribute('x') + ',' + t.getAttribute('y')); const x = +t.getAttribute('x') - dx, y = +t.getAttribute('y') - dy; if (y < 0 || y > HH + 4) return; out.push({ text: t.textContent, x, y, size: +t.getAttribute('font-size'), font: t.getAttribute('font-family'), weight: +t.getAttribute('font-weight'), anchor: t.getAttribute('text-anchor'), fill: t.getAttribute('fill'), halo: (t.getAttribute('style') || '').includes('paint-order'), glow }); }); };
  add(p.s, 12, 52); add(p.d, 0, 0); return out;
}
const url = cv => cv.toDataURL('image/png');

window.bakeHero = async function (hero) {
  const img = {}, man = { hero, w: HW, h: HH, scale: DPR, slots: [], rotors: [], digits: [], filaments: [], bars: [], plasma: [], lava: [], zones: [], texts: [], sliders: [], balls: [], pulses: [] };
  cfg.fill = null;
  let st = sidebar(hero, DPR, { heroOnly: true }); st.ups.forEach(f => f(1.3));
  let list = classify(st.scene);
  // base: everything that does not move or change, with bloom
  only(list, e => !['liq', 'bub', 'glass', 'rot', 'digit', 'fil', 'bolt', 'blob', 'bar', 'slider', 'ball', 'pulse'].includes(e.r) || (e.r === 'liq' && !e.s));
  st.composer.render(); img.base = url(grab(st, '#000'));
  // glass: additive highlights on black
  only(list, e => e.r === 'glass'); plain(st, false); img.glass = url(grab(st, '#000'));
  man.texts = texts(st);
  // rotors
  list.filter(e => e.r === 'rot').map(e => { let g = e.o; while (g && g.userData.role !== 'rot') g = g.parent; return g; }).filter((g, i, a) => a.indexOf(g) === i).forEach((g, i) => {
    only(list, e => { let p = e.o; while (p) { if (p === g) return true; p = p.parent; } return false; }); plain(st, true);
    const c = st.px(g.getWorldPosition(new THREE.Vector3())), b = bboxPx(st, [g], 3), R = Math.max(c[0] - b.x, b.x + b.w - c[0], c[1] - b.y, b.y + b.h - c[1]);
    const r = { x: Math.max(0, c[0] - R), y: Math.max(0, c[1] - R), w: 2 * R, h: 2 * R };
    img['rot' + i] = url(crop(grab(st), r)); man.rotors.push({ img: 'rot' + i, cx: c[0], cy: c[1], x: r.x, y: r.y, w: r.w, h: r.h, slot: c[0] < HW / 2 ? 'cpu.load' : 'gpu.load' });
  });
  // sliders (V8 pistons): drawn at the bottom of their stroke, moved live along the screen axis
  const sliders = []; st.scene.traverse(o => { if (o.userData.role === 'slider') sliders.push(o); });
  sliders.forEach((g, i) => { const y0 = g.position.y; g.position.y = 0; g.updateMatrixWorld(true);
    only(list, e => { let p = e.o; while (p) { if (p === g) return true; p = p.parent; } return false; }); plain(st, true);
    const b = bboxPx(st, [g], 3); img['sl' + i] = url(crop(grab(st), b));
    const a = st.px(g.parent.localToWorld(new THREE.Vector3(0, 0, 0))), c = st.px(g.parent.localToWorld(new THREE.Vector3(0, g.userData.amp, 0)));
    man.sliders.push(Object.assign({ img: 'sl' + i, dx: c[0] - a[0], dy: c[1] - a[1], phase: g.userData.phase, slot: g.userData.slot }, b)); g.position.y = y0; });
  // floating balls: lit and dark picture of every ball
  const balls = list.filter(e => e.r === 'ball');
  balls.forEach((e, i) => { const o = e.o; ['on', 'off'].forEach(v => { o.material = v === 'on' ? o.userData.onM : o.userData.offM; only(list, x => x === e); plain(st, true); const b = bboxPx(st, [o], 4); img['ball' + i + v] = url(crop(grab(st), b)); if (v === 'on') man.balls.push(Object.assign({ img: 'ball' + i, index: o.userData.index, count: o.userData.count, still: !!o.userData.still, slot: st.px(o.getWorldPosition(new THREE.Vector3()))[0] < HW / 2 ? 'cpu.temp' : 'gpu.temp' }, b)); }); });
  // pulsing LED rings (speaker): bloom picture per side, brightness pulses live with the load
  const pul = list.filter(e => e.r === 'pulse');
  [0, 1].forEach(k => { const mine = pul.filter(e => (st.px(e.o.getWorldPosition(new THREE.Vector3()))[0] < HW / 2) === (k === 0)); if (!mine.length) return; only(list, e => mine.includes(e)); st.composer.render(); const b = bboxPx(st, mine.map(e => e.o), 10); img['pul' + k] = url(crop(grab(st, '#000'), b)); man.pulses.push(Object.assign({ img: 'pul' + k, slot: k ? 'gpu.load' : 'cpu.load' }, b)); });
  // filaments (Edison)
  const fils = list.filter(e => e.r === 'fil');
  if (fils.length) { [0, 1].forEach(k => { const mine = fils.filter(e => (st.px(e.o.getWorldPosition(new THREE.Vector3()))[0] < HW / 2) === (k === 0)); if (!mine.length) return; only(list, e => mine.includes(e)); mine.forEach(e => e.o.material.color.setRGB(1, .55, .18).multiplyScalar(4.8)); plain(st, false); const b = bboxPx(st, mine.map(e => e.o), 8); img['fil' + k] = url(crop(grab(st, '#000'), b)); man.filaments.push(Object.assign({ img: 'fil' + k, slot: k ? 'gpu.load' : 'cpu.load' }, b)); }); }
  // rack LED bars: all segments lit, revealed by load
  const bars = list.filter(e => e.r === 'bar');
  for (const sl of [...new Set(bars.map(e => e.o.userData.slot))]) { const mine = bars.filter(e => e.o.userData.slot === sl); mine.forEach(e => e.o.visible = true); only(list, e => mine.includes(e)); mine.forEach(e => e.o.visible = true); st.composer.render(); const b = bboxPx(st, mine.map(e => e.o), 6); img['bar_' + sl] = url(crop(grab(st, '#000'), b)); man.bars.push(Object.assign({ img: 'bar_' + sl, slot: sl, segments: mine.length }, b)); }
  // plasma spheres and lava lamps: live effects need their position
  st.scene.traverse(o => { if (o.userData.sphere) { const s = o.userData.sphere, c = st.px(o.localToWorld(new THREE.Vector3(0, s.cy, 0))), e = st.px(o.localToWorld(new THREE.Vector3(s.R, s.cy, 0))); man.plasma.push({ cx: c[0], cy: c[1], r: Math.abs(e[0] - c[0]), slot: c[0] < HW / 2 ? 'cpu.temp' : 'gpu.temp', color: c[0] < HW / 2 ? '#ff6a2a' : '#2f7dff' }); }
    if (o.userData.lava) { const l = o.userData.lava, a = st.px(o.localToWorld(new THREE.Vector3(0, l.y0, 0))), b = st.px(o.localToWorld(new THREE.Vector3(0, l.y1, 0))), ra = st.px(o.localToWorld(new THREE.Vector3(l.r0, l.y0, 0))), rb = st.px(o.localToWorld(new THREE.Vector3(l.r1, l.y1, 0))); man.lava.push({ cx: a[0], y0: a[1], y1: b[1], r0: Math.abs(ra[0] - a[0]), r1: Math.abs(rb[0] - b[0]), wax: '#' + new THREE.Color(l.wax).getHexString(), slot: a[0] < HW / 2 ? 'cpu.temp' : 'gpu.temp' }); } });
  // tank: bubble zones per blade
  st.scene.traverse(o => { if (o.userData.anchors && hero === 'tank') { const keys = ['cpu.temp', 'gpu.temp', 'ram', 'drive0']; o.userData.anchors.forEach((a, i) => { const top = st.px(o.localToWorld(new THREE.Vector3(a.x, 2.12 * .86, a.z - .2))), bot = st.px(o.localToWorld(new THREE.Vector3(a.x, 2.12 * .4, a.z - .2))), side = st.px(o.localToWorld(new THREE.Vector3(a.x + .3, 1, a.z - .2))); const hw = Math.abs(side[0] - top[0]); man.zones.push({ x: top[0] - hw, y: top[1], w: hw * 2, h: bot[1] - top[1], slot: keys[i] }); }); } });
  // nixie digits: every tube, every character
  const digs = list.filter(e => e.r === 'digit');
  if (digs.length) {
    const tubes = digs.map(e => e.o).sort((a, b) => a.userData.tube - b.userData.tube), boxes = tubes.map(o => bboxPx(st, [o], 10));
    const strips = tubes.map(() => []);
    for (const ch of '0123456789-') {
      tubes.forEach(o => { const c = document.createElement('canvas'); c.width = 160; c.height = 240; const x = c.getContext('2d'); x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = '300 200px Inter'; x.lineJoin = 'round'; x.lineWidth = 7; x.strokeStyle = '#fff'; x.shadowColor = '#fff'; x.shadowBlur = 14; x.strokeText(ch, 80, 124); x.lineWidth = 3; x.strokeText(ch, 80, 124); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; o.material.map = t; o.material.needsUpdate = true; o.material.color.setRGB(1, .48, .16).multiplyScalar(3.4); });
      only(list, e => e.r === 'digit'); st.composer.render(); const cv = grab(st, '#000'); tubes.forEach((o, i) => strips[i].push(crop(cv, boxes[i])));
    }
    strips.forEach((s, i) => { const w = s[0].width, h = s[0].height, c = document.createElement('canvas'); c.width = w; c.height = h * s.length; s.forEach((p, k) => c.getContext('2d').drawImage(p, 0, k * h)); img['dig' + i] = url(c); man.digits.push(Object.assign({ img: 'dig' + i, chars: '0123456789-', slot: i < 2 ? 'cpu.temp' : 'gpu.temp', place: i % 2 ? 'ones' : 'tens' }, boxes[i])); });
  }
  // liquid levels: rebuild at every step, render each slot's liquid alone
  const slots = [...new Set(list.filter(e => e.r === 'liq' && e.s).map(e => e.s))];
  if (slots.length) {
    cfg.fill = 1; let full = sidebar(hero, DPR, { heroOnly: true }); full.ups.forEach(f => f(1.3)); const fl = classify(full.scene);
    const boxes = {}; slots.forEach(sl => boxes[sl] = bboxPx(full, fl.filter(e => e.r === 'liq' && e.s === sl).map(e => e.o), 6));
    for (const f0 of [0, .5]) { cfg.fill = f0; const s0 = sidebar(hero, DPR, { heroOnly: true }); s0.ups.forEach(f => f(1.3)); const l0 = classify(s0.scene);
      slots.forEach(sl => { const q = bboxPx(s0, l0.filter(e => e.r === 'liq' && e.s === sl).map(e => e.o), 6), p = boxes[sl], x0 = Math.min(p.x, q.x), y0 = Math.min(p.y, q.y); boxes[sl] = { x: x0, y: y0, w: Math.max(p.x + p.w, q.x + q.w) - x0, h: Math.max(p.y + p.h, q.y + q.h) - y0 }; }); }
    const strips = {}; slots.forEach(sl => strips[sl] = []);
    for (let k = 0; k <= STEPS; k++) {
      cfg.fill = k / STEPS; const s2 = sidebar(hero, DPR, { heroOnly: true }); s2.ups.forEach(f => f(1.3)); const l2 = classify(s2.scene);
      for (const sl of slots) { only(l2, e => e.r === 'liq' && e.s === sl); plain(s2, true); strips[sl].push(crop(grab(s2), boxes[sl])); }
      s2.scene.traverse(o => { if (o.geometry) o.geometry.dispose(); });
    }
    slots.forEach((sl, i) => { const s = strips[sl], w = s[0].width, h = s[0].height, c = document.createElement('canvas'); c.width = w; c.height = h * s.length; s.forEach((p, k) => c.getContext('2d').drawImage(p, 0, k * h)); img['liq' + i] = url(c);
      const fl2 = fl.filter(e => e.r === 'liq' && e.s === sl)[0], col = fl2 ? '#' + fl2.o.material.color.getHexString() : '#ffffff';
      const nd = fl.filter(e => e.r === 'liq' && e.s === sl).map(e => { for (let p = e.o; p; p = p.parent) if (p.userData.sweep) return p; return null; }).find(Boolean); const piv = nd ? full.px(nd.getWorldPosition(new THREE.Vector3())) : null;
      man.slots.push(Object.assign({ img: 'liq' + i, key: sl, steps: STEPS + 1, color: col, nobub: fl.some(e => e.r === 'liq' && e.s === sl && nobOf(e.o)), sweep: nd ? nd.userData.sweep : 0, px: piv ? piv[0] : 0, py: piv ? piv[1] : 0 }, boxes[sl])); });
    cfg.fill = null;
  }
  return { man, img };
};

// ---------------------------------------------------------------- lower-part parts
window.bakeParts = async function () {
  const { makeStage, M, glow } = await import('./kit.js');
  const img = {}, man = {};
  const P = 4; // pixels per css px
  function stageFor(wu, hu) { // world units visible -> css px at 100 px per unit
    cfg.ortho = 1; const st = makeStage(wu * 100, hu * 100, P), p = .24; const cam = new THREE.OrthographicCamera(-wu / 2, wu / 2, hu / 2, -hu / 2, .1, 60);
    cam.position.set(0, 20 * Math.sin(p), 20 * Math.cos(p)); cam.lookAt(0, 0, 0); cam.updateMatrixWorld(); st.camera = cam;
    const key = new THREE.DirectionalLight(0xffffff, 2.4); key.position.set(-2.2, 5, 11); st.scene.add(key, new THREE.HemisphereLight(0xbfd4ff, 0x0a0c10, .35)); return st;
  }
  const lists = new Map(); const snap = (st, f, bg) => { if (!lists.has(st)) lists.set(st, classify(st.scene)); const list = lists.get(st); only(list, f); plain(st, !bg); const cv = grab(st, bg); return cv; };
  const big = cv => cv.toDataURL('image/png');
  // horizontal tube: 1.6 x .2 units, radius .066 (row tube); glass and metal separately
  { const st = stageFor(1.8, .24), t = tubeH(st, 1.6, .066, 0, 0xffffff); t.position.set(-.8, 0, 0); st.scene.add(t); st.ups.forEach(f => f(1));
    img.tube_glass = big(snap(st, e => e.r === 'glass', '#000')); img.tube_metal = big(snap(st, e => e.r !== 'glass' && e.r !== 'liq' && e.r !== 'bub'));
    const a = st.px(new THREE.Vector3(-.8, 0, 0)), b = st.px(new THREE.Vector3(.8, 0, 0)), r = st.px(new THREE.Vector3(-.8 + .066, .066, 0));
    man.tube = { w: st.w, h: st.h, x0: a[0], x1: b[0], cy: a[1], r: Math.abs(a[1] - r[1]), cap: Math.abs(r[0] - a[0]) }; }
  // vertical core vial: capsule .07 x .4
  { const st = stageFor(.24, .6); const { shell } = await import('./kit.js'); const v = shell(new THREE.CapsuleGeometry(.07, .26, 6, 14), 1, .5, 2.2); st.scene.add(v);
    img.vial_glass = big(snap(st, e => e.r === 'glass', '#000')); const a = st.px(new THREE.Vector3(0, .2, 0)), b = st.px(new THREE.Vector3(0, -.2, 0)), r = st.px(new THREE.Vector3(.07, 0, 0)); man.vial = { w: st.w, h: st.h, top: a[1], bottom: b[1], cx: a[0], r: Math.abs(r[0] - a[0]) }; }
  // fan: frame, LED ring (white, tinted live) and rotor
  { const st = stageFor(.56, .56), f = fan(st, .215, 0, 0xffffff, 0); st.scene.add(f); st.ups.forEach(fn => fn(0));
    const ringOf = e => e.o.material && e.o.material.emissive && e.o.material.emissiveIntensity >= 2 && e.o.geometry.type === 'TorusGeometry';
    img.fan_frame = big(snap(st, e => e.r !== 'rot' && !ringOf(e))); img.fan_ring = big(snap(st, e => ringOf(e), '#000')); img.fan_rotor = big(snap(st, e => e.r === 'rot'));
    const c = st.px(new THREE.Vector3(0, 0, 0)), r = st.px(new THREE.Vector3(.215, 0, 0)); man.fan = { w: st.w, h: st.h, cx: c[0], cy: c[1], r: Math.abs(r[0] - c[0]) }; }
  // drive reservoir: glass and metal parts separately, empty
  { const st = stageFor(.56, 1.0), r = reservoir(st, .2, .62, 0, 0x101010, { baseH: .1, bubbles: 0, fixed: true }); r.position.set(0, -.3, 0); st.scene.add(r); st.ups.forEach(fn => fn(1));
    img.res_glass = big(snap(st, e => e.r === 'glass', '#000')); img.res_metal = big(snap(st, e => e.r !== 'glass' && e.r !== 'liq' && e.r !== 'bub'));
    const top = st.px(new THREE.Vector3(0, -.3 + .62, 0)), bot = st.px(new THREE.Vector3(0, -.3 + .026, 0)), rr = st.px(new THREE.Vector3(.2 - .026, -.3, 0)), b0 = st.px(new THREE.Vector3(0, -.3, 0));
    man.res = { w: st.w, h: st.h, cx: b0[0], top: top[1], bottom: bot[1], ri: Math.abs(rr[0] - b0[0]) }; }
  man.scale = P; return { man, img };
};
window.bakeReady = true;
