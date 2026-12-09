import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { bubblesIn, fillLathe, spherePts } from './comp4.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false });
const chrome = () => M.metal(0xdfe4ea, .14), dark = () => M.metal(0x23272d, .35), steel = () => M.metal(0x9aa3ad, .3);
function soft(a) { const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d'), g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, `rgba(255,255,255,${a})`); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64); return new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), transparent: true, depthWrite: false }); }
function rise(st, g, n, x0, y0, y1, spread, a, sizeK, speed) { const ps = []; for (let i = 0; i < n; i++) { const s = new THREE.Sprite(soft(a)); g.add(s); ps.push(s); } st.ups.push(t => ps.forEach((s, i) => { const u = (t * speed + i / n) % 1; s.position.set(x0 + Math.sin(t * .6 + i) * spread * u + (rnd(i) - .5) * spread * .5, y0 + u * (y1 - y0), 0); const sc = sizeK * (.4 + u); s.scale.set(sc, sc, 1); s.material.opacity = a * Math.sin(Math.PI * u); })); }

// 1 Coffee siphon: the hotter, the more water is pushed up into the top glass
export function siphon(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  g.add(cyl(.28, .06, dark(), 0, .03, 0, 'y', 32), cyl(.03, .5, steel(), .3, .28, 0, 'y', 10), box(.32, .03, .04, steel(), .15, .52, 0));
  const fl = mesh(new THREE.ConeGeometry(.07, .2, 16), hot(0x4fa0ff, 2), 0, .16, 0, false); g.add(fl); st.ups.push(t => fl.scale.y = .8 + .3 * Math.sin(t * 11) * (.5 + pct));
  const R = .27, cy = .5; const low = spherePts(R, cy, .25, Math.PI - .5); low.push(V2(.05, cy + R + .02));
  g.add(shell(new THREE.LatheGeometry(low, 48), 1.2, .6, 2));
  const ri = R - .02, lvL = cy - ri + 2 * ri * Math.max(.08, .9 - .8 * pct);
  g.add(fillLathe(st, y => Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)), cy - ri, cy + ri, lvL, col, { mat: { emissiveIntensity: .45 } }));
  const up = [V2(.03, .78), V2(.06, .86), V2(.22, 1.08), V2(.24, 1.55), V2(.26, 1.58)]; g.add(shell(new THREE.LatheGeometry(up, 48), 1.2, .6, 2));
  g.add(shell(new THREE.CylinderGeometry(.025, .025, .5, 12).translate(0, .78, 0), 1, .6, 2));
  const rAt = y => y < .86 ? .03 : y < 1.08 ? .06 + (y - .86) / .22 * .16 : .22;
  const lvU = .82 + .7 * pct; g.add(fillLathe(st, y => rAt(y) - .02, .8, 1.55, lvU, col, { mat: { emissiveIntensity: .55 } }));
  bubblesIn(st, g, 14, (t, i, d) => { const u = (t * (.4 + pct) + rnd(i * 3 + k)) % 1, y = .8 + u * (lvU - .8), r = Math.max(.01, rAt(y) - .05) * Math.sqrt(rnd(i * 7)), a = rnd(i) * 6.28; d.position.set(Math.cos(a) * r, y, Math.sin(a) * r); d.scale.setScalar(.01 + .015 * rnd(i * 5)); });
  g.add(glow(col, 1.2, 2.2, 0, 1.0, -.4, .3)); return g;
}
// 2 Water tower: a glass sphere tank on steel legs, level = value
export function watertower(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .5, cy = 1.45;
  for (let i = 0; i < 4; i++) { const a = i / 4 * 6.28 + .4, l = mesh(new THREE.CylinderGeometry(.025, .03, 1.15, 8), steel(), Math.cos(a) * .32, .55, Math.sin(a) * .32); l.rotation.z = Math.cos(a) * .12; l.rotation.x = -Math.sin(a) * .12; g.add(l); }
  [.35, .7].forEach(y => g.add(mesh(new THREE.TorusGeometry(.3 - y * .08, .012, 6, 32), steel(), 0, y, 0).rotateX(Math.PI / 2)));
  g.add(shell(new THREE.CylinderGeometry(.04, .04, 1.0, 12).translate(0, .5, 0), 1, .6, 2), cyl(.03, (cy - R) * pct, M.liquid(col, { emissiveIntensity: .7 }), 0, (cy - R) * pct / 2, 0));
  g.add(shell(new THREE.SphereGeometry(R, 64, 40).translate(0, cy, 0), 1.2, .7, 2));
  const ri = R - .025, lv = cy - ri + 2 * ri * pct; g.add(fillLathe(st, y => Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)), cy - ri, cy + ri, lv, col));
  bubblesIn(st, g, 10, (t, i, d) => { const u = (t * .12 + rnd(i * 3 + k)) % 1, y = cy - ri * .9 + u * (lv - cy + ri * .9), rr = Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)) * .7 * Math.sqrt(rnd(i * 7)), a = rnd(i * 11) * 6.28; d.position.set(Math.cos(a) * rr, y, Math.sin(a) * rr); d.scale.setScalar(.012 + .018 * rnd(i * 5)); });
  g.add(cyl(.05, .1, steel(), 0, cy + R + .04, 0), mesh(new THREE.SphereGeometry(.035, 12, 8), M.led(0xff3030, 3), 0, cy + R + .12, 0, false));
  g.add(glow(col, 1.8, 1.8, 0, cy, -.6, .3)); return g;
}
// 3 Gear pump: two gears turn in a glass housing (with the load), the outlet glass fills to the value
export function gearpump(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  function gear(r, n) { const s = new THREE.Shape(); for (let i = 0; i < n * 2; i++) { const a = i / (n * 2) * Math.PI * 2, rr = i % 2 ? r * .84 : r; s.lineTo(Math.cos(a) * rr, Math.sin(a) * rr); } s.closePath(); const hole = new THREE.Path(); hole.absarc(0, 0, r * .25, 0, Math.PI * 2, true); s.holes.push(hole); return new THREE.ExtrudeGeometry(s, { depth: .12, bevelEnabled: false }).translate(0, 0, -.06); }
  g.add(box(1.3, .9, .3, new THREE.MeshPhysicalMaterial({ color: 0x0c0f14, roughness: .5 }), 0, .55, -.2, .06));
  const g1 = mesh(gear(.28, 10), M.metal(0xc9a24a, .25), -.24, .55, 0), g2 = mesh(gear(.28, 10), chrome(), .25, .55, 0); g2.rotation.z = Math.PI / 10; g.add(g1, g2);
  st.ups.push(t => { const a = t * (1 + load * 5); g1.rotation.z = a; g2.rotation.z = -a + Math.PI / 10; });
  { const lq = mesh(new THREE.PlaneGeometry(1.2, .8), new THREE.MeshStandardMaterial({ color: col, emissive: col, emissiveIntensity: .5, roughness: .3 }), 0, .55, -.035, false); lq.material.userData.role = 'liq'; g.add(lq); }
  g.add(shell(new RoundedBoxGeometry(1.3, .9, .26, 4, .06).translate(0, .55, 0), 1.2, .55, 2.2));
  for (let i = 0; i < 8; i++) { const a = i / 8 * 6.28; g.add(cyl(.025, .04, chrome(), Math.cos(a) * .58, .55 + Math.sin(a) * .38, .14, 'z', 10)); }
  g.add(shell(new THREE.CylinderGeometry(.05, .05, .55, 14).translate(0, 1.27, 0), 1, .6, 2), cyl(.04, .55 * Math.max(.1, pct), M.liquid(col, { emissiveIntensity: .8 }), 0, 1.0 + .55 * Math.max(.1, pct) / 2, 0));
  const tk = [V2(0, 1.55), V2(.3, 1.55), V2(.32, 1.57), V2(.32, 2.05), V2(.34, 2.08)]; g.add(shell(new THREE.LatheGeometry(tk, 48), 1.1, .6, 2));
  g.add(fillLathe(st, () => .3, 1.56, 2.05, 1.58 + .45 * pct, col, { mat: { emissiveIntensity: .45 } }));
  g.add(glow(col, 1.8, 2.2, 0, 1.1, -.5, .3)); return g;
}
// 4 Peristaltic pump: rollers squeeze a glass hose, drops run into the bottle, bottle level = value
export function peristaltic(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), cy = 1.45, R = .36;
  g.add(box(1.1, .95, .35, new THREE.MeshPhysicalMaterial({ color: 0xe9edf2, roughness: .35, clearcoat: .8 }), 0, cy, -.22, .08));
  g.add(box(.36, .1, .01, M.led(col, 2.6), 0, cy - .38, -.04));
  const arc = Array.from({ length: 15 }, (_, i) => { const a = Math.PI - i / 14 * Math.PI; return V3(Math.cos(a) * (R + .06), cy + Math.sin(a) * (R + .06), 0); });
  const hose = new THREE.CatmullRomCurve3([V3(-.5, cy - .55, 0), V3(-R - .06, cy - .15, 0), ...arc, V3(R + .06, cy - .15, 0), V3(.38, cy - .45, 0), V3(.3, .98, 0)]);
  g.add(shell(new THREE.TubeGeometry(hose, 120, .045, 10), 1, .6, 2));
  g.add(mesh(new THREE.TubeGeometry(hose, 120, .03, 8), M.liquid(col, { emissiveIntensity: .7, transmission: .3 }), 0, 0, 0, false));
  const rot = new THREE.Group(); rot.position.set(0, cy, .02); g.add(rot); rot.add(cyl(.08, .08, chrome(), 0, 0, 0, 'z', 24));
  for (let i = 0; i < 3; i++) { const a = i / 3 * 6.28; rot.add(box(.03, R, .04, steel(), Math.cos(a) * R / 2, Math.sin(a) * R / 2, 0).rotateZ(a - Math.PI / 2)); rot.add(cyl(.07, .1, chrome(), Math.cos(a) * R, Math.sin(a) * R, 0, 'z', 20)); }
  st.ups.push(t => rot.rotation.z = -t * (1 + load * 4));
  const bt = [V2(0, .02), V2(.3, .02), V2(.32, .05), V2(.32, .7), V2(.2, .85), V2(.08, .9), V2(.08, 1.0)]; const b = shell(new THREE.LatheGeometry(bt, 48), 1.1, .6, 2); b.position.x = .3; g.add(b);
  const liq = fillLathe(st, y => (y < .7 ? .3 : .3 - (y - .7) / .15 * .1), .03, .85, .05 + .62 * pct, col); liq.position.x = .3; g.add(liq);
  const drop = mesh(new THREE.SphereGeometry(.025, 10, 8), M.liquid(col, { emissiveIntensity: 1 }), .3, .9, 0, false); g.add(drop); st.ups.push(t => { const u = (t * (.8 + load * 2)) % 1; drop.position.y = .92 - u * u * (.92 - (.05 + .62 * pct)); });
  g.add(glow(col, 1.8, 2.2, 0, 1.0, -.5, .3)); return g;
}
// 5 Rain box: a cloud rains into a glass box; the rain gets heavier with the load, the pool is the value
export function rainbox(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = 1.25, H = 1.9, D = .55;
  g.add(box(W + .06, .08, D + .06, dark(), 0, .04, 0, .02));
  g.add(shell(new RoundedBoxGeometry(W, H, D, 3, .03).translate(0, .08 + H / 2, 0), 1.2, .55, 2.2));
  const lv = .1 + .7 * pct; g.add(box(W - .04, lv - .08, D - .04, M.liquid(col, { emissiveIntensity: .5 }), 0, .09 + (lv - .08) / 2, 0));
  for (let i = 0; i < 7; i++) { const s = mesh(new THREE.SphereGeometry(.16 + rnd(i) * .1, 24, 16), new THREE.MeshStandardMaterial({ color: 0xdfe6ef, emissive: col, emissiveIntensity: .12, roughness: .9 }), -.38 + i * .13, 1.65 + rnd(i * 3) * .12, (rnd(i * 5) - .5) * .15); s.scale.y = .7; g.add(s); }
  const n = 50, rain = new THREE.InstancedMesh(new THREE.CylinderGeometry(.006, .006, .09, 4), hot(0xbfe6ff, 1.6), n), d = new THREE.Object3D(); g.add(rain);
  st.ups.push(t => { const on = Math.round(12 + 38 * load); for (let i = 0; i < n; i++) { const u = (t * 1.6 + rnd(i * 3)) % 1; d.position.set(-.5 + rnd(i) * 1.0, 1.55 - u * (1.55 - lv), (rnd(i * 7) - .5) * .4); d.scale.setScalar(i < on ? 1 : 0); d.updateMatrix(); rain.setMatrixAt(i, d.matrix); } rain.instanceMatrix.needsUpdate = true; });
  const fl = mesh(new THREE.PlaneGeometry(.06, .5), hot(0xfff3c0, 3), .3, 1.45, .1, false); fl.rotation.z = .3; g.add(fl); st.ups.push(t => fl.visible = load > .7 && Math.sin(t * 3.7) > .93);
  g.add(glow(col, 1.8, 2.2, 0, .9, -.5, .3)); return g;
}
// 6 Cryo dewar: a silvered glass flask, cold vapour flows over the rim, level = value
export function dewar(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  const out = [V2(0, .02), V2(.36, .02), V2(.4, .08), V2(.4, 1.5), V2(.33, 1.62), V2(.2, 1.68), V2(.2, 1.82)];
  g.add(shell(new THREE.LatheGeometry(out, 64), 1.3, .6, 2));
  g.add(mesh(new THREE.LatheGeometry([V2(.34, .1), V2(.34, 1.48), V2(.3, 1.56)], 64), new THREE.MeshPhysicalMaterial({ color: 0xe6edf5, metalness: 1, roughness: .08, side: THREE.DoubleSide, transparent: true, opacity: .25 }), 0, 0, 0, false));
  g.add(fillLathe(st, y => (y < 1.48 ? .31 : .27), .1, 1.6, .12 + 1.36 * pct, col, { mat: { emissiveIntensity: .55 } }));
  bubblesIn(st, g, 18, (t, i, d) => { const u = (t * (.4 + load) + rnd(i * 3 + k)) % 1, a = rnd(i) * 6.28, r = .25 * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * r, .12 + u * 1.36 * pct, Math.sin(a) * r); d.scale.setScalar(.01 + .02 * rnd(i * 5)); });
  g.add(cyl(.22, .04, M.black(.3), 0, 1.84, 0));
  rise(st, g, 10, 0, 1.86, 2.15, .25, .3, .22, .22);
  g.add(glow(col, 1.6, 2.2, 0, 1.0, -.5, .3)); return g;
}
// 7 Hydraulic press: a glass cylinder, the fluid pushes the piston up with the value
export function hydraulic(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .32, y0 = .25, y1 = 1.85;
  g.add(box(1.0, .2, .6, M.metal(0x2b3038, .35), 0, .1, 0, .03), box(1.0, .12, .6, M.metal(0x2b3038, .35), 0, 2.0, 0, .03));
  [-.42, .42].forEach(x => g.add(cyl(.04, 1.9, chrome(), x, 1.05, 0, 'y', 16)));
  g.add(shell(new THREE.CylinderGeometry(R, R, y1 - y0, 48).translate(0, (y0 + y1) / 2, 0), 1.2, .6, 2));
  const py = y0 + .1 + (y1 - y0 - .35) * pct;
  g.add(fillLathe(st, () => R - .02, y0 + .01, y1, py, col, { mat: { emissiveIntensity: .5 } }));
  g.add(cyl(R - .025, .14, M.metal(0xb9c0c8, .2), 0, py + .07, 0, 'y', 40), cyl(.07, y1 - py - .1, chrome(), 0, (py + .14 + y1 + .1) / 2, 0, 'y', 20));
  bubblesIn(st, g, 10, (t, i, d) => { const u = (t * .2 + rnd(i * 3 + k)) % 1, a = rnd(i) * 6.28, r = (R - .06) * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * r, y0 + .03 + u * (py - y0 - .05), Math.sin(a) * r); d.scale.setScalar(.01 + .015 * rnd(i * 5)); });
  g.add(cyl(.12, .06, M.black(.3), .42, .22, .28, 'z'), mesh(new THREE.CircleGeometry(.1, 32), new THREE.MeshBasicMaterial({ color: 0xf2f2f2 }), .42, .22, .312, false));
  const nd = box(.01, .08, .005, M.black(.3), .42, .22, .315); g.add(nd); nd.geometry.translate(0, .04, 0); nd.rotation.z = -(pct * 1.5 - .75) * Math.PI;
  g.add(glow(col, 1.6, 2.4, 0, 1.0, -.5, .3)); return g;
}
// 8 Tiered fountain: water flows over three glass bowls; the flow grows with the load, the basin is the value
export function fountain(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  const bowl = (r, y) => { const p = [V2(.03, y), V2(r * .6, y + .02), V2(r, y + .12), V2(r + .02, y + .15)]; g.add(shell(new THREE.LatheGeometry(p, 48), 1.1, .6, 2)); g.add(fillLathe(st, yy => .03 + (r - .02) * Math.min(1, (yy - y) / .13), y + .01, y + .13, y + .11, col, { mat: { emissiveIntensity: .5 } })); };
  g.add(shell(new THREE.CylinderGeometry(.04, .05, 1.5, 12).translate(0, .8, 0), 1, .6, 2));
  const by = [.55, 1.05, 1.45], br = [.6, .42, .26]; by.forEach((y, i) => bowl(br[i], y));
  const base = [V2(0, .02), V2(.72, .02), V2(.74, .05), V2(.74, .3), V2(.76, .32)]; g.add(shell(new THREE.LatheGeometry(base, 64), 1.1, .6, 2));
  g.add(fillLathe(st, () => .72, .03, .3, .05 + .24 * pct, col, { mat: { emissiveIntensity: .45 } }));
  const n = 72, dr = new THREE.InstancedMesh(new THREE.SphereGeometry(.018, 8, 6), M.liquid(col, { emissiveIntensity: .9 }), n), d = new THREE.Object3D(); g.add(dr);
  st.ups.push(t => { const on = Math.round(24 + 48 * load); for (let i = 0; i < n; i++) { const lvl = i % 3, a = rnd(i) * 6.28, u = (t * 1.2 + rnd(i * 5)) % 1, r = br[lvl] + .02, y = by[lvl] + .14 - u * u * (by[lvl] + .14 - (lvl === 0 ? .05 + .24 * pct : by[lvl - 1] + .12)); d.position.set(Math.cos(a) * (r + u * .05), y, Math.sin(a) * (r + u * .05)); d.scale.setScalar(i < on ? 1 : 0); d.updateMatrix(); dr.setMatrixAt(i, d.matrix); } dr.instanceMatrix.needsUpdate = true; });
  g.add(glow(col, 2.0, 2.2, 0, .9, -.6, .3)); return g;
}
