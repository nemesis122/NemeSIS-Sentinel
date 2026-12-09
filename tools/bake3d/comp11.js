import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { bubblesIn, fillLathe } from './comp4.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false });
const chrome = () => M.metal(0xdfe4ea, .14), dark = () => M.metal(0x23272d, .35), steel = () => M.metal(0x9aa3ad, .3);
const cylShell = (R, y0, y1, k = 1.15) => shell(new THREE.LatheGeometry([V2(R * .97, y0), V2(R, y0 + .02), V2(R, y1 - .02), V2(R * .97, y1)], 64), k, .6, 2.1);
function bub(st, g, n, R, y0, lv, k, sp = 1) { bubblesIn(st, g, n, (t, i, d) => { const u = (t * (.1 + rnd(i) * .12) * sp + rnd(i * 3 + k)) % 1, a = rnd(i * 11) * 6.28, r = R * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * r, y0 + .03 + u * Math.max(.01, lv - y0 - .05), Math.sin(a) * r); d.scale.setScalar(.01 + .02 * rnd(i * 5)); }); }

// 1 Caged cylinder: glass reservoir in a steel cage with bolts
export function caged(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .34, y0 = .14, y1 = 1.95, lv = y0 + .08 + (y1 - y0 - .2) * pct;
  [y0 - .07, y1 + .05].forEach(y => { g.add(cyl(R + .1, .12, dark(), 0, y, 0, 'y', 48)); for (let i = 0; i < 8; i++) { const a = i / 8 * 6.28; g.add(cyl(.025, .04, chrome(), Math.cos(a) * (R + .06), y + .07, Math.sin(a) * (R + .06), 'y', 8)); } });
  for (let i = 0; i < 4; i++) { const a = i / 4 * 6.28 + .78; g.add(cyl(.022, y1 - y0, steel(), Math.cos(a) * (R + .07), (y0 + y1) / 2, Math.sin(a) * (R + .07), 'y', 10)); }
  [.7, 1.35].forEach(y => g.add(mesh(new THREE.TorusGeometry(R + .07, .018, 8, 48), steel(), 0, y, 0).rotateX(Math.PI / 2)));
  g.add(cylShell(R, y0, y1)); g.add(fillLathe(st, () => R - .025, y0 + .01, y1, lv, col)); bub(st, g, 14, R - .06, y0, lv, k);
  g.add(glow(col, 1.5, 2.4, 0, 1.0, -R - .1, .3)); return g;
}
// 2 Horizontal tank: a glass cylinder lying in a cradle, waves on the surface
export function horizontal(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .36, L = 1.25, cy = .62;
  g.add(box(1.4, .06, .6, dark(), 0, .03, 0, .02)); [-.4, .4].forEach(x => g.add(box(.1, cy - R + .02, .5, M.metal(0x3a4048, .3), x, (cy - R) / 2 + .03, 0, .02)));
  const body = new THREE.Group(); body.position.y = cy; body.rotation.z = Math.PI / 2; g.add(body);
  body.add(shell(new THREE.CylinderGeometry(R, R, L, 48), 1.2, .6, 2));
  [-1, 1].forEach(s => body.add(cyl(R + .03, .06, chrome(), 0, s * (L / 2 + .02), 0, 'y', 48)));
  const lv = -R + .02 + 2 * (R - .02) * pct, h = Math.acos(Math.max(-1, Math.min(1, -lv / (R - .02))));
  const sh = new THREE.Shape(); sh.absarc(0, 0, R - .02, -Math.PI / 2 - h, -Math.PI / 2 + h, false); sh.closePath();
  const liq = mesh(new THREE.ExtrudeGeometry(sh, { depth: L - .04, bevelEnabled: false, curveSegments: 40 }).translate(0, 0, -(L - .04) / 2), M.liquid(col, { emissiveIntensity: .4 }), 0, cy, 0, false);
  liq.rotation.y = Math.PI / 2; g.add(liq); st.ups.push(t => liq.rotation.x = Math.sin(t * 1.6 + k) * .03);
  bubblesIn(st, g, 12, (t, i, d) => { const u = (t * (.15 + rnd(i) * .1) + rnd(i * 3 + k)) % 1; d.position.set((rnd(i * 5) - .5) * (L - .2), cy - R + .05 + u * (lv + R - .08), (rnd(i * 7) - .5) * .4); d.scale.setScalar(.01 + .018 * rnd(i * 9)); });
  g.add(glow(col, 1.8, 1.2, 0, cy, -R - .2, .3)); return g;
}
// 3 Stacked cells: three glass segments with chrome rings; the water fills them from the bottom up
export function stacked(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, seg = .52, y0 = .12;
  g.add(cyl(R + .06, .1, dark(), 0, .05, 0, 'y', 48));
  const total = 3 * seg, lv = y0 + total * pct;
  for (let i = 0; i < 3; i++) { const a = y0 + i * seg, b = a + seg - .04; g.add(cylShell(R, a, b)); g.add(cyl(R + .035, .04, chrome(), 0, b + .02, 0, 'y', 48)); if (lv > a) g.add(fillLathe(st, () => R - .025, a + .01, b, Math.min(lv, b - .01), col)); { const led = mesh(new THREE.TorusGeometry(R + .03, .008, 6, 48), M.led(col, lv > b ? 3 : .4), 0, b + .045, 0, false); led.rotateX(Math.PI / 2); led.userData.role = 'liq'; g.add(led); } }
  bub(st, g, 16, R - .06, y0, lv, k);
  g.add(glow(col, 1.5, 2.4, 0, 1.0, -R - .1, .3)); return g;
}
// 4 Float gauge: a float rides on the water and moves a pointer along a scale
export function floatgauge(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, y0 = .12, y1 = 1.95, lv = y0 + .1 + (y1 - y0 - .25) * pct;
  g.add(cyl(R + .06, .1, dark(), 0, .05, 0, 'y', 48), cyl(R + .06, .08, dark(), 0, y1 + .04, 0, 'y', 48));
  g.add(cylShell(R, y0, y1)); g.add(fillLathe(st, () => R - .025, y0 + .01, y1, lv, col)); bub(st, g, 10, R - .06, y0, lv, k);
  const fl = new THREE.Group(); fl.userData.role = 'liq'; g.add(fl); fl.add(mesh(new THREE.SphereGeometry(.12, 24, 16), new THREE.MeshPhysicalMaterial({ color: 0xff3b30, roughness: .3, clearcoat: 1 }), 0, 0, 0, false));
  fl.add(cyl(.012, y1 - lv, chrome(), 0, (y1 - lv) / 2 + .05, 0, 'y', 8));
  st.ups.push(t => fl.position.y = lv + .02 + Math.sin(t * 1.5 + k) * .012);
  g.add(box(.1, y1 - y0 - .1, .02, new THREE.MeshStandardMaterial({ color: 0x14171c, roughness: .6 }), R + .2, (y0 + y1) / 2, 0, .01));
  for (let i = 0; i <= 10; i++) g.add(box(i % 5 ? .04 : .08, .008, .005, hot(0xffffff, i % 5 ? .8 : 1.3), R + .18 + (i % 5 ? .02 : 0), y0 + .1 + (y1 - y0 - .25) * i / 10, .012));
  const pt = mesh(new THREE.ConeGeometry(.035, .09, 3), hot(col, 2.4), R + .1, lv, .02, false); pt.rotation.z = -Math.PI / 2; pt.userData.role = 'liq'; g.add(pt);
  g.add(glow(col, 1.6, 2.4, 0, 1.0, -R - .1, .3)); return g;
}
// 5 Glass drum: a wide, low cylinder with a wavy surface
export function drum(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .62, y0 = .25, y1 = 1.15, lv = y0 + .06 + (y1 - y0 - .12) * pct;
  g.add(cyl(R + .05, .12, dark(), 0, .14, 0, 'y', 64), mesh(new THREE.TorusGeometry(R + .03, .012, 6, 64), M.led(col, 2.5), 0, .2, 0, false).rotateX(Math.PI / 2));
  g.add(cylShell(R, y0, y1, 1.2)); g.add(fillLathe(st, () => R - .03, y0 + .01, y1, lv, col));
  const wg = new THREE.RingGeometry(.001, R - .04, 64, 24), wp = wg.attributes.position; const base = wp.array.slice();
  const wave = mesh(wg, M.paint(col, { emissiveIntensity: .8, transparent: true, opacity: .5 }), 0, lv + .005, 0, false); wave.rotation.x = -Math.PI / 2; g.add(wave);
  st.ups.push(t => { for (let i = 0; i < wp.count; i++) { const x = base[i * 3], y = base[i * 3 + 1], r = Math.hypot(x, y); wp.setZ(i, Math.sin(r * 18 - t * 3) * .012 * (1 - r / R)); } wp.needsUpdate = true; });
  bub(st, g, 18, R - .1, y0, lv, k);
  g.add(glow(col, 2.2, 1.6, 0, .7, -R - .1, .3)); return g;
}
// 6 Etched cylinder: frosted bands on the glass, the water glows through
export function etched(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .33, y0 = .12, y1 = 1.95, lv = y0 + .08 + (y1 - y0 - .2) * pct;
  g.add(cyl(R + .04, .1, M.metal(0xc9a24a, .22), 0, .05, 0, 'y', 48), cyl(R + .04, .06, M.metal(0xc9a24a, .22), 0, y1 + .03, 0, 'y', 48));
  g.add(cylShell(R, y0, y1)); g.add(fillLathe(st, () => R - .025, y0 + .01, y1, lv, col)); bub(st, g, 14, R - .06, y0, lv, k);
  const bands = new THREE.Group(); bands.userData.role = 'glass'; g.add(bands);
  for (let i = 0; i < 7; i++) { const y = y0 + .12 + i * .25; bands.add(mesh(new THREE.CylinderGeometry(R + .004, R + .004, .07, 64, 1, true), new THREE.MeshPhysicalMaterial({ color: 0xffffff, roughness: .9, transparent: true, opacity: .28, side: THREE.DoubleSide, depthWrite: false }), 0, y, 0, false)); }
  for (let i = 0; i < 24; i++) { const a = i / 24 * 6.28; bands.add(box(.008, .06, .004, new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: .35 }), Math.cos(a) * (R + .005), y1 - .2, Math.sin(a) * (R + .005)).rotateY(-a)); }
  g.add(glow(col, 1.5, 2.4, 0, 1.0, -R - .1, .3)); return g;
}
// 7 Nested cylinders: an inner glass cylinder in an outer one; inner = value, outer slowly circulates
export function nested(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .4, r = .2, y0 = .12, y1 = 1.95, lv = y0 + .08 + (y1 - y0 - .2) * pct;
  g.add(cyl(R + .05, .1, dark(), 0, .05, 0, 'y', 48), cyl(R + .05, .06, dark(), 0, y1 + .03, 0, 'y', 48));
  g.add(cylShell(R, y0, y1, 1.0)); g.add(cylShell(r, y0, y1 - .05, 1.2));
  const outer = mesh(new THREE.LatheGeometry([V2(r + .02, y0 + .01), V2(R - .03, y0 + .01), V2(R - .03, y1 - .1), V2(r + .02, y1 - .1)], 48), new THREE.MeshPhysicalMaterial({ color: 0xcfe8ff, emissive: 0x335577, emissiveIntensity: .15, transparent: true, opacity: .07, depthWrite: false }), 0, 0, 0, false); g.add(outer);
  g.add(fillLathe(st, () => r - .02, y0 + .01, y1 - .05, lv, col, { mat: { emissiveIntensity: .8, transmission: 0 } }));
  bubblesIn(st, g, 18, (t, i, d) => { const u = (t * .12 + rnd(i * 3 + k)) % 1, a = rnd(i) * 6.28 + t * .5, rr = r + .05 + (R - r - .1) * rnd(i * 7); d.position.set(Math.cos(a) * rr, y0 + .05 + u * (y1 - y0 - .2), Math.sin(a) * rr); d.scale.setScalar(.01 + .015 * rnd(i * 5)); });
  bub(st, g, 8, r - .05, y0, lv, k + 3);
  g.add(glow(col, 1.6, 2.4, 0, 1.0, -R - .1, .3)); return g;
}
// 8 Fluted cylinder: twisted, ribbed glass that throws light
export function fluted(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .34, y0 = .12, y1 = 1.95, lv = y0 + .08 + (y1 - y0 - .2) * pct;
  g.add(cyl(R + .05, .1, chrome(), 0, .05, 0, 'y', 48), cyl(R + .05, .06, chrome(), 0, y1 + .03, 0, 'y', 48));
  const geo = new THREE.CylinderGeometry(R, R, y1 - y0, 96, 60, true), p = geo.attributes.position;
  for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), a = Math.atan2(z, x) + y * 1.2, rr = R * (1 + .045 * Math.cos(a * 12)); const a0 = Math.atan2(z, x); p.setXYZ(i, Math.cos(a0) * rr, y, Math.sin(a0) * rr); }
  geo.computeVertexNormals(); geo.translate(0, (y0 + y1) / 2, 0); g.add(shell(geo, 1.4, .6, 2));
  g.add(fillLathe(st, () => R - .03, y0 + .01, y1, lv, col)); bub(st, g, 14, R - .07, y0, lv, k);
  g.add(glow(col, 1.6, 2.4, 0, 1.0, -R - .1, .35)); return g;
}
