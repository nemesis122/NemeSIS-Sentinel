import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { bubblesIn, fillLathe, spherePts } from './comp4.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const metal = (c = 0xd4d9df, r = .22) => M.metal(c, r);
const ledRing = (st, g, r, y, col, k = 3) => { const m = mesh(new THREE.TorusGeometry(r, .014, 6, 56), M.led(col, k), 0, y, 0, false); m.rotation.x = Math.PI / 2; g.add(m); st.ups.push(t => m.material.emissiveIntensity = k * (.85 + .15 * Math.sin(t * 2 + r))); return m; };
const latheBubbles = (st, g, rAt, y0, top, n, k) => bubblesIn(st, g, n, (t, i, d) => { const u = (t * (.12 + rnd(i + k) * .12) + rnd(i * 3 + k)) % 1, y = y0 + .04 + u * Math.max(.01, top - y0 - .06), rr = Math.max(0, rAt(y) - .03) * .85 * Math.sqrt(rnd(i * 7 + k)), a = rnd(i * 11 + k) * 6.28; d.position.set(Math.cos(a) * rr, y, Math.sin(a) * rr); d.scale.setScalar(.011 + .016 * rnd(i * 5 + k)); });
function vesselFromProfile(st, g, prof, rAt, y0, y1, pct, col, k, nb = 12) {
  g.add(shell(new THREE.LatheGeometry(prof, 56), 1.1, .6, 2.1));
  const lv = y0 + .02 + (y1 - y0 - .04) * pct; g.add(fillLathe(st, y => Math.max(.001, rAt(y) - .025), y0 + .015, y1, lv, col));
  latheBubbles(st, g, rAt, y0, lv, nb, k); return lv;
}
// tube liquid along part of a curve
function curveFill(st, g, cu, from, to, r, col, k, nb = 10) {
  const pts = cu.getSpacedPoints(300), a = Math.round(300 * Math.max(0, from)), b = Math.max(a + 3, Math.round(300 * Math.min(1, to)));
  const part = new THREE.CatmullRomCurve3(pts.slice(a, b)); g.add(mesh(new THREE.TubeGeometry(part, Math.max(8, b - a), r, 10), M.liquid(col, { transmission: .4, emissiveIntensity: .35 })));
  bubblesIn(st, g, nb, (t, i, d) => { const u = from + ((t * .05 + i / nb) % 1) * (to - from); d.position.copy(cu.getPointAt(Math.min(.999, Math.max(0, u)))); d.position.z += r * .5; d.scale.setScalar(r * (.25 + .2 * rnd(i + k))); });
}

// 1 thick glass beaker on a light pad
export function crystal(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .42, H = 1.5, w = .07, y0 = .16;
  g.add(box(1.15, .14, 1.0, M.black(.3), 0, .07, 0, .04), box(.95, .02, .02, M.led(col, 3.5), 0, .1, .5)); g.add(glow(col, 2.2, 1.2, 0, .3, -.2, .45));
  const pl = new THREE.PointLight(col, 2, 2, 1.4); pl.position.set(0, .3, .2); g.add(pl);
  const prof = [V2(0, y0), V2(R - .04, y0), V2(R, y0 + .04), V2(R, y0 + H), V2(R - w * .5, y0 + H + .015), V2(R - w, y0 + H), V2(R - w, y0 + w), V2(0, y0 + w)];
  vesselFromProfile(st, g, prof, y => R - w, y0 + w, y0 + H, pct, col, k, 14);
  return g;
}
// 2 hardline loop: serpentine of 4 hardline tubes with 90° bends, each row a value
export function hardline(st, vals, W) {
  const g = new THREE.Group(), n = vals.length, gap = .52, r = .085, x0 = -W / 2, x1 = W / 2;
  vals.forEach((v, i) => {
    v = Object.assign({}, v, { pct: F(v.pct) }); const y = -i * gap;
    const cu = new THREE.LineCurve3(V3(x0 + .2, y, 0), V3(x1 - .2, y, 0));
    g.add(shell(new THREE.TubeGeometry(cu, 40, r, 16), 1, .55, 2.2));
    const lq = new THREE.Group(); lq.userData.slot = v.slot; g.add(lq);
    const lx = (x1 - x0 - .4) * v.pct; lq.add(mesh(new THREE.CapsuleGeometry(r * .72, Math.max(.01, lx - r * 1.4), 6, 14), M.liquid(v.col, { transmission: .35, emissiveIntensity: .35 }), x0 + .2 + lx / 2, y, 0).rotateZ(Math.PI / 2));
    bubblesIn(st, g, 8, (t, j, d) => { const u = (t * .2 + j / 8) % 1; d.position.set(x0 + .25 + u * Math.max(.01, lx - .1), y + (rnd(j + i) - .5) * r * .8, r * .5); d.scale.setScalar(.012 + .008 * rnd(j)); });
    [x0 + .2, x1 - .2].forEach(x => g.add(cyl(r + .03, .1, metal(), x, y, 0, 'x'), cyl(r + .036, .02, M.black(.3), x + (x < 0 ? -.05 : .05), y, 0, 'x')));
    if (i < n - 1) { const side = i % 2 ? x0 + .2 : x1 - .2, s = i % 2 ? -1 : 1; const bend = new THREE.CatmullRomCurve3([V3(side, y, 0), V3(side + s * .16, y - .04, 0), V3(side + s * .22, y - gap / 2, 0), V3(side + s * .16, y - gap + .04, 0), V3(side, y - gap, 0)]); g.add(shell(new THREE.TubeGeometry(bend, 30, r, 14), 1, .5, 2.2)); }
  });
  return g;
}
// 3 edge-lit acrylic panel in a base
export function edgelit(st, col) {
  const g = new THREE.Group(), W = 1.45, H = 1.2;
  g.add(box(W + .2, .2, .36, M.black(.3), 0, .1, 0, .04), box(W, .025, .06, M.led(col, 4), 0, .21, 0));
  g.add(mesh(new THREE.BoxGeometry(W, H, .05), new THREE.MeshPhysicalMaterial({ color: 0xffffff, transmission: 1, thickness: .05, roughness: .02, ior: 1.49, envMapIntensity: 1.4, clearcoat: 1 }), 0, .21 + H / 2, 0, false));
  g.add(shell(new THREE.BoxGeometry(W, H, .05), 1.7, 1.1, 1.3).translateY(.21 + H / 2));
  const e = box(W, .012, .052, M.led(col, 2.6), 0, .21 + H, 0); g.add(e); g.add(box(.012, H, .052, M.led(col, 1.2), -W / 2, .21 + H / 2, 0), box(.012, H, .052, M.led(col, 1.2), W / 2, .21 + H / 2, 0));
  g.add(glow(col, W * 1.3, H * .7, 0, .21 + H * .22, .03, .32), glow(col, W * 1.7, H * 1.3, 0, .21 + H / 2, -.1, .22));
  for (let i = 0; i < 9; i++) g.add(mesh(new THREE.PlaneGeometry(.005, H * .9), new THREE.MeshBasicMaterial({ color: col, transparent: true, opacity: .07, blending: THREE.AdditiveBlending, depthWrite: false }), -W / 2 + .1 + i * (W - .2) / 8, .21 + H / 2, .027));
  return g;
}
// 4 flow meter: metal ring, glass window, impeller spins with the load
export function flowmeter(st, R, load, col, k = 0) {
  const g = new THREE.Group(); g.add(cyl(R + .12, .14, metal(0xb9c0c8, .25), 0, 0, -.06, 'z', 64), cyl(R, .02, M.plastic(0x05070a), 0, 0, .02, 'z', 64));
  { const disc = mesh(new THREE.CircleGeometry(R * .98, 56), M.liquid(col, { transmission: .2, emissiveIntensity: .35 }), 0, 0, .035, false); disc.userData.fixed = true; g.add(disc); }
  const rot = new THREE.Group(); rot.userData.role = 'rot'; rot.position.z = .07; g.add(rot);
  for (let i = 0; i < 6; i++) { const b = box(R * .9, .05, .03, metal(0xeef1f4, .2), 0, 0, 0); b.geometry.translate(R * .45, 0, 0); b.rotation.z = i * Math.PI / 3; rot.add(b); }
  rot.add(cyl(.09, .05, metal(), 0, 0, 0, 'z'));
  st.ups.push(t => rot.rotation.z = -t * (1 + load * 8) - k);
  g.add(shell(new THREE.CylinderGeometry(R, R, .06, 56).rotateX(Math.PI / 2).translate(0, 0, .11), 1.4, .4, 2.5));
  for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2; g.add(cyl(.03, .03, metal(0x9aa3ad, .3), Math.cos(a) * (R + .06), Math.sin(a) * (R + .06), .02, 'z', 12)); }
  [-1, 1].forEach(s => g.add(cyl(.08, .16, metal(), s * (R + .16), 0, -.04, 'x')));
  bubblesIn(st, g, 10, (t, i, d) => { const a = -t * (1 + load * 6) + i * .9, rr = R * (.3 + .6 * rnd(i + k)); d.position.set(Math.cos(a) * rr, Math.sin(a) * rr, .06); d.scale.setScalar(.014 + .012 * rnd(i * 3)); });
  return g;
}
// 5 round flask with long neck on a cork ring
export function roundflask(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .5, cy = .12 + R, neck = .1, top = cy + R + .62;
  const ring = mesh(new THREE.TorusGeometry(R * .55, .07, 10, 40), new THREE.MeshStandardMaterial({ color: 0x8a6a42, roughness: .85 }), 0, .07, 0); ring.rotation.x = Math.PI / 2; g.add(ring);
  const a0 = Math.asin(neck / R), prof = spherePts(R, cy, 0, Math.PI - a0, 34); prof.push(V2(neck, top), V2(neck + .02, top + .01), V2(neck + .02, top + .04), V2(neck - .015, top + .04));
  const ri = R - .025, rAt = y => y < cy + Math.sqrt(ri * ri - (neck - .02) ** 2) ? Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)) : neck - .02;
  const lv = cy - ri + (2 * ri) * pct; g.add(shell(new THREE.LatheGeometry(prof, 56), 1.15, .6, 2.1)); g.add(fillLathe(st, y => Math.max(.001, rAt(y)), cy - ri, top, lv, col)); latheBubbles(st, g, rAt, cy - ri, lv, 14, k);
  g.add(glow(col, R * 3.5, R * 3.5, 0, cy, -R - .1, .3)); return g;
}
// 6 hexagonal glass prism
export function hexprism(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .38, H = 1.7, y0 = .1;
  g.add(shell(new THREE.CylinderGeometry(R, R, H, 6).translate(0, y0 + H / 2, 0), 1.2, .7, 1.8));
  const top = mesh(new THREE.CylinderGeometry(R + .03, R + .03, .05, 6), metal(), 0, y0 + H + .02, 0); g.add(top); g.add(mesh(new THREE.CylinderGeometry(R + .05, R + .05, .1, 6), M.black(.3), 0, .05, 0));
  const lh = Math.max(.02, (H - .08) * pct), lq = mesh(new THREE.CylinderGeometry(R - .04, R - .04, lh, 6), M.liquid(col, { transmission: .5, emissiveIntensity: .3 }), 0, y0 + .02 + lh / 2, 0); g.add(lq);
  bubblesIn(st, g, 12, (t, i, d) => { const u = (t * (.12 + rnd(i + k) * .1) + rnd(i * 3 + k)) % 1, a = rnd(i * 7) * 6.28, rr = (R - .1) * Math.sqrt(rnd(i * 5)); d.position.set(Math.cos(a) * rr, y0 + .05 + u * (lh - .06), Math.sin(a) * rr); d.scale.setScalar(.012 + .014 * rnd(i * 9)); });
  g.add(glow(col, 1.4, 2.4, 0, y0 + H / 2, -R - .1, .3)); return g;
}
// 7 glass V8: two banks of four glass cylinders with moving pistons
export function v8(st, cpuPct, gpuPct, load) {
  const g = new THREE.Group(); g.add(box(2.9, .34, 1.0, metal(0x8f98a3, .3), 0, .17, 0, .05), box(2.6, .05, .9, M.black(.3), 0, .36, 0, .02));
  const belt = box(2.4, .05, .06, M.led(COL.clock, 3), 0, .2, .51); g.add(belt);
  for (let b = 0; b < 2; b++) for (let i = 0; i < 4; i++) {
    const pct = F(b ? gpuPct : cpuPct), col = b ? COL.gpu : COL.cpu, x = -1.05 + i * .7, z = b ? -.2 : .2;
    const c = new THREE.Group(); c.position.set(x, .4, z); c.rotation.z = (b ? -1 : 1) * .42; g.add(c);
    const r = .14, H = 1.1; c.add(shell(new THREE.CylinderGeometry(r, r, H, 28).translate(0, H / 2, 0), 1, .6, 2.2));
    c.add(cyl(r + .03, .06, metal(), 0, H, 0), cyl(r + .03, .06, metal(), 0, .03, 0));
    const lq = new THREE.Group(); lq.userData.slot = b ? 'gpu.temp' : 'cpu.temp'; c.add(lq); const lh = Math.max(.02, (H - .1) * pct); lq.add(mesh(new THREE.CylinderGeometry(r - .025, r - .025, lh, 24), M.liquid(col, { transmission: .4, emissiveIntensity: .35 }), 0, .05 + lh / 2, 0));
    const pr = new THREE.Group(); pr.userData.role = 'slider'; pr.userData.phase = i * Math.PI / 2 + b * Math.PI / 4; pr.userData.amp = .25; pr.userData.slot = b ? 'gpu.load' : 'cpu.load'; c.add(pr);
    pr.add(cyl(r - .03, .1, metal(0xeef1f4, .18), 0, .3, 0), cyl(.025, .5, metal(0x9aa3ad, .3), 0, .05, 0));
    st.ups.push(t => { pr.position.y = .25 * (.5 + .5 * Math.sin(t * (2 + load * 6) + pr.userData.phase)); });
  }
  return g;
}
// polygon clip below a horizontal level
function clipBelow(pts, L) { const out = []; for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length], ai = a.y <= L, bi = b.y <= L; if (ai) out.push(a); if (ai !== bi) { const t = (L - a.y) / (b.y - a.y); out.push(V2(a.x + (b.x - a.x) * t, L)); } } return out; }
// 8 glass leaf, veins fill with the value
export function leaf(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), H = 1.7, W = .62, pts = [];
  for (let i = 0; i <= 40; i++) { const u = i / 40, y = u * H, w = W * Math.pow(Math.sin(Math.PI * Math.pow(u, .85)), .9); pts.push(V2(w * .5, y)); }
  for (let i = 40; i >= 0; i--) { const u = i / 40, y = u * H, w = W * Math.pow(Math.sin(Math.PI * Math.pow(u, .85)), .9); pts.push(V2(-w * .5, y)); }
  const ex = { depth: .08, bevelEnabled: true, bevelThickness: .05, bevelSize: .04, bevelSegments: 4 };
  const gg = new THREE.ExtrudeGeometry(new THREE.Shape(pts), ex); gg.translate(0, .12, -.04); g.add(shell(gg, 1.2, .6, 2));
  const lpts = clipBelow(pts.map(p => V2(p.x * .9, p.y * .97 + .02)), Math.max(.05, H * pct));
  if (lpts.length > 2) { const lg = new THREE.ExtrudeGeometry(new THREE.Shape(lpts), { depth: .06, bevelEnabled: false }); lg.translate(0, .12, -.03); g.add(mesh(lg, M.liquid(col, { transmission: .4, emissiveIntensity: .35 }))); }
  const vm = new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: .35, depthWrite: false });
  g.add(mesh(new THREE.CylinderGeometry(.012, .016, H * .95, 6), vm, 0, .12 + H * .48, .07, false));
  for (let i = 1; i < 7; i++) { const y = .12 + i * H / 7.5, l = W * .38 * Math.sin(Math.PI * i / 7.5); [-1, 1].forEach(s => { const v = mesh(new THREE.CylinderGeometry(.007, .007, l, 4), vm, s * l * .42, y + l * .25, .07, false); v.rotation.z = -s * 1.0; g.add(v); }); }
  g.add(cyl(.03, .3, new THREE.MeshStandardMaterial({ color: 0x3a6a3a, roughness: .6 }), 0, .02, 0));
  bubblesIn(st, g, 10, (t, i, d) => { const u = (t * (.1 + rnd(i + k) * .1) + rnd(i * 3 + k)) % 1, y = .15 + u * Math.max(.05, H * pct - .1), w = W * .4 * Math.sin(Math.PI * Math.min(1, y / H)); d.position.set((rnd(i * 7 + k) - .5) * w, .12 + y, .07); d.scale.setScalar(.012 + .012 * rnd(i * 5)); });
  g.add(glow(col, 1.6, 2.2, 0, .9, -.2, .3)); return g;
}
// 9 mountain lake in a glass cube
export function lake(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), S = 1.15, H = 1.45, y0 = .08;
  g.add(box(S + .1, .08, S * .8 + .1, M.black(.3), 0, .04, 0, .02));
  const rock = new THREE.MeshStandardMaterial({ color: 0x5c6570, roughness: .9, flatShading: true }), snow = new THREE.MeshStandardMaterial({ color: 0xf4f7fa, roughness: .6, flatShading: true });
  [[-.18, .95, .42, 0], [.25, 1.15, .38, .2], [.05, .7, .3, -.15]].forEach(([x, h, r, z]) => { const c = mesh(new THREE.ConeGeometry(r, h, 7), rock, x, y0 + h / 2, z); g.add(c); const s = mesh(new THREE.ConeGeometry(r * .32, h * .32, 7), snow, x, y0 + h * .84, z); g.add(s); });
  const lh = Math.max(.02, (H - .1) * pct); g.add(box(S - .04, lh, S * .8 - .04, M.liquid(col, { transmission: .82, emissiveIntensity: .1, attenuationDistance: .9, thickness: .6, roughness: .03 }), 0, y0 + lh / 2, 0));
  const D = S * .8, T = .035;
  [[0, D / 2, S, T], [0, -D / 2, S, T], [S / 2, 0, T, D], [-S / 2, 0, T, D]].forEach(([x, z, w, d]) => { const sh = shell(new THREE.BoxGeometry(w, H, d), 1.25, .75, 1.7); sh.position.set(x, y0 + H / 2, z); g.add(sh); });
  g.add(shell(new THREE.BoxGeometry(S, .03, D), 1, .5, 2).translateY(y0 + .015));
  const surf = mesh(new THREE.PlaneGeometry(S - .05, D - .05), M.paint(col, { emissiveIntensity: .7, roughness: .05, transparent: true, opacity: .85 }), 0, y0 + lh + .002, 0, false); surf.rotation.x = -Math.PI / 2; g.add(surf);
  bubblesIn(st, g, 10, (t, i, d) => { const u = (t * (.1 + rnd(i + k) * .1) + rnd(i * 3 + k)) % 1; d.position.set((rnd(i * 7 + k) - .5) * (S - .15), y0 + .03 + u * (lh - .05), S * .35); d.scale.setScalar(.012 + .012 * rnd(i * 5)); });
  return g;
}
// 10 flower vase
export function vase(st, pct, col, petal, k = 0) {
  pct = F(pct); const g = new THREE.Group(), y0 = .05, rAt = y => { const u = (y - y0) / .95; return u < 0 ? .3 : .12 + .3 * Math.sin(Math.PI * Math.min(1, u * .9 + .08)) * (1 - u * .35); };
  const prof = [V2(0, y0)]; for (let i = 0; i <= 30; i++) { const y = y0 + i / 30 * .95; prof.push(V2(rAt(y), y)); } prof.push(V2(rAt(y0 + .95) + .02, y0 + .97), V2(rAt(y0 + .95) - .01, y0 + .97));
  vesselFromProfile(st, g, prof, rAt, y0, y0 + .9, pct, col, k, 10);
  const stem = new THREE.CatmullRomCurve3([V3(0, .2, 0), V3(.03, .9, 0), V3(-.02, 1.4, 0), V3(.02, 1.75, 0)]); g.add(mesh(new THREE.TubeGeometry(stem, 30, .018, 6), new THREE.MeshStandardMaterial({ color: 0x2fae5a, roughness: .5 })));
  const lf = mesh(new THREE.SphereGeometry(.12, 12, 8), new THREE.MeshStandardMaterial({ color: 0x2fae5a, roughness: .5 }), .1, 1.2, 0); lf.scale.set(1.2, .35, .5); lf.rotation.z = .5; g.add(lf);
  const fl = new THREE.Group(); fl.position.set(.02, 1.78, .05); g.add(fl);
  for (let i = 0; i < 7; i++) { const p = mesh(new THREE.SphereGeometry(.11, 14, 10), new THREE.MeshPhysicalMaterial({ color: petal, roughness: .4, emissive: petal, emissiveIntensity: .25, clearcoat: .6 }), Math.cos(i / 7 * 6.28) * .12, Math.sin(i / 7 * 6.28) * .12, 0); p.scale.set(1.2, .55, .3); p.rotation.z = i / 7 * 6.28; fl.add(p); }
  fl.add(mesh(new THREE.SphereGeometry(.06, 12, 8), new THREE.MeshStandardMaterial({ color: 0xffc53d, emissive: 0xffa020, emissiveIntensity: .4 }), 0, 0, .03));
  st.ups.push(t => fl.rotation.z = Math.sin(t * .8 + k) * .08);
  return g;
}
// 11 big water drop
export function drop(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .55, cy = .1 + R, tip = cy + R * 2.1, prof = [];
  for (let i = 0; i <= 40; i++) { const a = i / 40 * Math.PI; const y = cy - Math.cos(a) * R; let r = Math.sin(a) * R; if (y > cy) { const u = (y - cy) / (tip - cy); r = Math.min(r, R * Math.pow(1 - Math.min(1, u), 1.35)); } prof.push(V2(r, y)); }
  for (let i = 1; i <= 20; i++) { const u = i / 20, y = cy + R + (tip - cy - R) * u; const uu = (y - cy) / (tip - cy); prof.push(V2(R * Math.pow(1 - uu, 1.35), y)); }
  const rAt = y => { if (y <= cy) return Math.sqrt(Math.max(0, R * R - (y - cy) ** 2)); const u = (y - cy) / (tip - cy); return Math.min(Math.sqrt(Math.max(0, R * R - (y - cy) ** 2)) || 0, R * Math.pow(1 - Math.min(1, u), 1.35)) || R * Math.pow(1 - Math.min(1, u), 1.35); };
  vesselFromProfile(st, g, prof, rAt, cy - R, tip, pct * .75, col, k, 14);
  g.add(glow(col, R * 3.6, R * 4, 0, cy + .3, -R - .1, .3)); return g;
}
// 12 wine bottle with cork
export function bottle(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, y0 = .02, body = 1.05, rAt = y => y < y0 + body ? R : y < y0 + body + .35 ? R - (R - .085) * Math.sin(Math.PI / 2 * (y - y0 - body) / .35) : .085;
  const prof = [V2(0, y0), V2(R - .04, y0), V2(R, y0 + .04)]; for (let i = 0; i <= 30; i++) { const y = y0 + .04 + i / 30 * (body + .75); prof.push(V2(rAt(y), y)); } const top = y0 + body + .8; prof.push(V2(.1, top), V2(.1, top + .05), V2(.07, top + .05));
  vesselFromProfile(st, g, prof, rAt, y0 + .02, top, pct * .62, col, k, 12);
  g.add(cyl(.075, .2, new THREE.MeshStandardMaterial({ color: 0xb08850, roughness: .85 }), 0, top + .06, 0));
  const lab = mesh(new THREE.CylinderGeometry(R + .004, R + .004, .4, 40, 1, true, -.9, 1.8), new THREE.MeshStandardMaterial({ color: 0xe9e2cf, roughness: .9, side: THREE.DoubleSide }), 0, y0 + .5, 0, false); g.add(lab);
  return g;
}
// 13 capsule pro
export function capsulePro(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .32, H = 1.85, y0 = .1, rAt = y => { const yy = y - y0; if (yy < R) return Math.sqrt(Math.max(0, R * R - (R - yy) ** 2)); if (yy > H - R) return Math.sqrt(Math.max(0, R * R - (yy - H + R) ** 2)); return R; };
  const prof = []; for (let i = 0; i <= 60; i++) { const y = y0 + i / 60 * H; prof.push(V2(rAt(y), y)); }
  vesselFromProfile(st, g, prof, y => rAt(y) - .01, y0 + .03, y0 + H - .03, pct, col, k, 12);
  g.add(cyl(R * .7, .06, M.black(.3), 0, .03, 0)); ledRing(st, g, R * .7, .065, col); g.add(glow(col, 1.4, 2.4, 0, 1, -R - .1, .3)); return g;
}
// 14 U-tube manometer: the difference of the two legs shows the value
export function utube(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), w = .34, H = 1.6, r = .08, y0 = .45;
  const pts = []; pts.push(V3(-w, y0 + H, 0)); for (let i = 0; i <= 20; i++) { const a = Math.PI + i / 20 * Math.PI; pts.push(V3(Math.cos(a) * w, y0 + Math.sin(a) * w, 0)); } pts.push(V3(w, y0 + H, 0));
  const path = new THREE.CurvePath(); path.add(new THREE.LineCurve3(V3(-w, y0 + H, 0), V3(-w, y0, 0))); const arc = new THREE.CatmullRomCurve3(pts.slice(1, -1)); path.add(arc); path.add(new THREE.LineCurve3(V3(w, y0, 0), V3(w, y0 + H, 0)));
  const cu = new THREE.CatmullRomCurve3(path.getSpacedPoints(400));
  g.add(shell(new THREE.TubeGeometry(cu, 300, r, 14), 1, .55, 2.2));
  const legLen = H, arcLen = Math.PI * w, total = 2 * legLen + arcLen, d = (pct - .5) * H * .8;
  const left = H * .5 + d, right = H * .5 - d; curveFill(st, g, cu, (legLen - left) / total, (legLen + arcLen + right) / total, r * .7, col, k, 12);
  g.add(box(w * 2 + .5, .1, .3, M.black(.3), 0, y0 - w - .15, 0, .03)); g.add(box(.06, H + w + .3, .06, metal(0x9aa3ad, .3), 0, y0 + H / 2 - .1, -.15));
  return g;
}
// 15 double wall: CPU in the inner tube, GPU in the outer ring
export function doublewall(st, cpuPct, gpuPct) {
  const g = new THREE.Group(), Ro = .78, Ri = .4, H = 1.85, y0 = .12;
  g.add(shell(new THREE.CylinderGeometry(Ro, Ro, H, 64, 1, true).translate(0, y0 + H / 2, 0), 1, .6, 2.1)); g.add(shell(new THREE.CylinderGeometry(Ri, Ri, H, 48, 1, true).translate(0, y0 + H / 2 + .05, 0), 1, .5, 2.2));
  g.add(cyl(Ro + .06, .12, M.black(.3), 0, .06, 0, 'y', 64)); ledRing(st, g, Ro + .02, .13, COL.gpu);
  const o = new THREE.Group(); o.userData.slot = 'gpu.temp'; g.add(o); const oh = Math.max(.02, (H - .1) * F(gpuPct)); const ring = new THREE.LatheGeometry([V2(Ri + .03, 0), V2(Ro - .03, 0), V2(Ro - .03, oh), V2(Ri + .03, oh)], 64); o.add(mesh(ring, M.liquid(COL.gpu, { transmission: .9, emissiveIntensity: .12, attenuationDistance: 1.6, thickness: .2 }), 0, y0 + .02, 0));
  const ii = new THREE.Group(); ii.userData.slot = 'cpu.temp'; g.add(ii); const ih = Math.max(.02, (H - .1) * F(cpuPct)); ii.add(mesh(new THREE.CylinderGeometry(Ri - .03, Ri - .03, ih, 48), M.liquid(COL.cpu, { transmission: 0, emissiveIntensity: .45, roughness: .15 }), 0, y0 + .02 + ih / 2, 0));
  bubblesIn(st, g, 18, (t, i, d) => { const u = (t * (.1 + rnd(i) * .12) + rnd(i * 3)) % 1, inner = i % 2, a = rnd(i * 7) * 6.28, rr = inner ? (Ri - .08) * Math.sqrt(rnd(i * 5)) : Ri + .08 + (Ro - Ri - .16) * rnd(i * 5), top = inner ? ih : oh; d.position.set(Math.cos(a) * rr, y0 + .04 + u * (top - .05), Math.sin(a) * rr); d.scale.setScalar(.012 + .014 * rnd(i * 9)); });
  return g;
}
// 16 helix pair: CPU and GPU spirals wound around each other
export function helixPair(st, cpuPct, gpuPct, H, R) {
  const g = new THREE.Group(), N = 220, turns = 3.2;
  [[0, F(cpuPct), COL.cpu, 'cpu.temp'], [Math.PI, F(gpuPct), COL.gpu, 'gpu.temp']].forEach(([ph, pct, col, sl], k) => {
    const pts = []; for (let i = 0; i <= N; i++) { const u = i / N, a = ph + u * turns * Math.PI * 2; pts.push(V3(Math.cos(a) * R, .25 + u * (H - .5), Math.sin(a) * R)); }
    const cu = new THREE.CatmullRomCurve3(pts); g.add(shell(new THREE.TubeGeometry(cu, 400, .07, 12), 1, .55, 2.2));
    const lq = new THREE.Group(); lq.userData.slot = sl; g.add(lq); curveFill(st, lq, cu, 0, Math.max(.02, pct), .05, col, k, 10);
  });
  g.add(cyl(R + .16, .14, M.black(.3), 0, .07, 0), cyl(.04, H, metal(0x9aa3ad, .35), 0, H / 2, 0), cyl(.1, .06, metal(), 0, H, 0));
  return g;
}
// 17 ampoule
export function ampoule(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, y0 = .1, rAt = y => { const yy = y - y0; if (yy < .14) return R * Math.sqrt(Math.max(0, 1 - ((.14 - yy) / .14) ** 2)); if (yy < 1.1) return R; if (yy < 1.35) return R - (R - .07) * Math.sin(Math.PI / 2 * (yy - 1.1) / .25); if (yy < 1.45) return .07 - .025 * Math.sin(Math.PI * (yy - 1.35) / .1); if (yy < 1.6) return .07 + .03 * Math.sin(Math.PI * (yy - 1.45) / .15); return Math.max(.004, .07 * (1 - (yy - 1.6) / .4)); };
  const prof = []; for (let i = 0; i <= 70; i++) { const y = y0 + i / 70 * 2.0; prof.push(V2(rAt(y), y)); }
  vesselFromProfile(st, g, prof, rAt, y0 + .02, y0 + 1.25, pct, col, k, 12);
  const ring = mesh(new THREE.TorusGeometry(.055, .008, 6, 24), M.led(col, 2.5), 0, y0 + 1.4, 0, false); ring.rotation.x = Math.PI / 2; g.add(ring);
  g.add(glow(col, 1.3, 2.4, 0, 1, -R - .1, .3)); return g;
}
// 18 liquid light: glowing liquid in a glass tube on a light base
export function liquidLight(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .28, H = 1.85, y0 = .14, rAt = y => { const yy = y - y0; if (yy > H - R) return Math.sqrt(Math.max(0, R * R - (yy - H + R) ** 2)); return R; };
  g.add(cyl(R + .12, .14, metal(0x2a2f36, .3), 0, .07, 0, 'y', 48)); ledRing(st, g, R + .06, .145, col, 4);
  const prof = [V2(0, y0)]; for (let i = 0; i <= 50; i++) { const y = y0 + i / 50 * H; prof.push(V2(rAt(y), y)); }
  g.add(shell(new THREE.LatheGeometry(prof, 48), 1, .6, 2.1));
  const lv = y0 + .02 + (H - .1) * pct; g.add(fillLathe(st, y => Math.max(.001, rAt(y) - .025), y0 + .01, y0 + H, lv, col, { mat: { emissiveIntensity: 1.1, transmission: .2 } }));
  latheBubbles(st, g, rAt, y0, lv, 10, k);
  const pl = new THREE.PointLight(col, 3, 3, 1.3); pl.position.y = lv - .4; g.add(pl); g.add(glow(col, 2, 3, 0, 1, -R - .1, .55));
  return g;
}
// 19 floating spheres: glass balls float in water; how many are lit shows the value
export function floating(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .32, H = 1.9, y0 = .1, rAt = y => { const yy = y - y0; if (yy < R) return Math.sqrt(Math.max(0, R * R - (R - yy) ** 2)); if (yy > H - R) return Math.sqrt(Math.max(0, R * R - (yy - H + R) ** 2)); return R; };
  const prof = []; for (let i = 0; i <= 60; i++) { const y = y0 + i / 60 * H; prof.push(V2(rAt(y), y)); }
  g.add(shell(new THREE.LatheGeometry(prof, 48), 1, .6, 2.1)); { const w = fillLathe(st, y => Math.max(.001, rAt(y) - .025), y0 + .02, y0 + H, y0 + H - .12, 0x6fd8ff, { mat: { transmission: .95, emissiveIntensity: .03, attenuationDistance: 3, thickness: .2 } }); w.userData.fixed = true; g.add(w); }
  const n = 4, lit = Math.round(pct * n), balls = [];
  const onM = new THREE.MeshPhysicalMaterial({ color: col, emissive: col, emissiveIntensity: .9, roughness: .12, clearcoat: 1, envMapIntensity: 1.2, transparent: true }), offM = new THREE.MeshPhysicalMaterial({ color: 0x3a414b, roughness: .15, metalness: .5, clearcoat: 1, transparent: true });
  for (let i = 0; i < n; i++) { const on = i < lit, b = mesh(new THREE.SphereGeometry(.17, 28, 18), on ? onM : offM, 0, 0, 0); b.userData.role = 'ball'; b.userData.index = i; b.userData.count = n; b.userData.onM = onM; b.userData.offM = offM; g.add(b); balls.push(b); }
  st.ups.push(t => balls.forEach((b, i) => b.position.set(Math.sin(t * .7 + i) * .05, y0 + .3 + i * .38 + Math.sin(t * 1.3 + i * 1.7) * .04, Math.cos(t * .6 + i) * .04 + .02)));
  bubblesIn(st, g, 10, (t, i, d) => { const u = (t * (.12 + rnd(i + k) * .1) + rnd(i * 3 + k)) % 1; d.position.set((rnd(i * 7 + k) - .5) * R, y0 + .05 + u * (H - .25), R * .5); d.scale.setScalar(.01 + .01 * rnd(i * 5)); });
  return g;
}
// 20 glass radiator: serpentine glass tube, liquid runs through it
export function radiatorGlass(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = .9, rows = 6, gap = .3, r = .06, pts = [];
  for (let i = 0; i < rows; i++) { const y = .3 + i * gap, a = i % 2 ? W / 2 : -W / 2, b = -a; pts.push(V3(a, y, 0), V3(b, y, 0)); }
  const path = new THREE.CurvePath(); for (let i = 0; i < pts.length - 1; i++) { if (i % 2 === 1) { const p = pts[i], q = pts[i + 1], s = Math.sign(p.x), arc = []; for (let j = 0; j <= 12; j++) { const aa = -Math.PI / 2 + j / 12 * Math.PI; arc.push(V3(p.x + s * Math.cos(aa) * gap / 2, p.y + gap / 2 + Math.sin(aa) * gap / 2, 0)); } path.add(new THREE.CatmullRomCurve3(arc)); } else path.add(new THREE.LineCurve3(pts[i], pts[i + 1])); }
  const cu = new THREE.CatmullRomCurve3(path.getSpacedPoints(600)); g.add(shell(new THREE.TubeGeometry(cu, 600, r, 12), 1, .5, 2.2));
  curveFill(st, g, cu, 0, Math.max(.02, pct), r * .72, col, k, 14);
  [[-W / 2 - .1, .3], [rows % 2 ? W / 2 + .1 : -W / 2 - .1, .3 + (rows - 1) * gap]].forEach(([x, y]) => g.add(cyl(r + .03, .14, metal(), x, y, 0, 'x')));
  g.add(box(.05, rows * gap + .3, .05, metal(0x9aa3ad, .3), -W / 2 - .25, .2 + rows * gap / 2, -.1), box(.05, rows * gap + .3, .05, metal(0x9aa3ad, .3), W / 2 + .25, .2 + rows * gap / 2, -.1));
  return g;
}
