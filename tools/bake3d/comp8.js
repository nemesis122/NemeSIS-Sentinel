import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { bubblesIn, fillLathe } from './comp4.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false });
const chrome = () => M.metal(0xdfe4ea, .12);
const cylShell = (R, y0, y1, k = 1.1) => shell(new THREE.LatheGeometry([V2(R * .96, y0), V2(R, y0 + .02), V2(R, y1 - .02), V2(R * .96, y1)], 64), k, .6, 2.1);
function base(g, R, col, h = .16) { g.add(cyl(R + .06, h, M.metal(0x23272d, .35), 0, h / 2, 0, 'y', 56)); const r = mesh(new THREE.TorusGeometry(R + .02, .012, 8, 64), M.led(col, 3), 0, h + .002, 0, false); r.rotation.x = Math.PI / 2; g.add(r); return h; }
function cap(g, R, y) { g.add(cyl(R + .05, .1, chrome(), 0, y + .05, 0, 'y', 56)); for (let i = 0; i < 24; i++) { const a = i / 24 * 6.28; g.add(box(.012, .09, .012, M.metal(0x9aa3ad, .3), Math.cos(a) * (R + .052), y + .05, Math.sin(a) * (R + .052))); } }

// 1 Galileo thermometer: floating glass bulbs with tags; the more bulbs float up, the hotter
export function galileo(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, y0 = base(g, R, col), y1 = 2.05, n = 8, up = Math.round(pct * n);
  g.add(cylShell(R, y0, y1)); cap(g, R, y1);
  { const w = mesh(new THREE.CylinderGeometry(R - .02, R - .02, y1 - y0 - .06, 48), new THREE.MeshPhysicalMaterial({ color: 0xcfe6ff, emissive: 0x9fc8ff, emissiveIntensity: .15, transparent: true, opacity: .16, roughness: .1, depthWrite: false }), 0, (y0 + y1) / 2 - .03, 0, false); w.material.userData.role = 'liq'; g.add(w); }
  for (let i = 0; i < n; i++) { const c = new THREE.Color(col).lerp(new THREE.Color(0xffffff), i / n * .7), floats = i >= n - up, bg = new THREE.Group(); g.add(bg);
    const slot = floats ? n - 1 - i : i - 0, y = floats ? y1 - .2 - slot * .2 : y0 + .14 + (n - up - 1 - i) * .2, x = (i % 2 ? .07 : -.07);
    bg.add(mesh(new THREE.SphereGeometry(.085, 28, 18), new THREE.MeshPhysicalMaterial({ color: c, emissive: c, emissiveIntensity: floats ? .9 : .3, roughness: .08, clearcoat: 1 }), 0, 0, 0, false));
    bg.add(mesh(new THREE.SphereGeometry(.025, 12, 8), hot(0xffffff, 1.4), -.035, .035, .065, false));
    bg.add(cyl(.004, .06, chrome(), 0, -.11, 0), mesh(new THREE.CylinderGeometry(.05, .05, .008, 6), M.metal(i % 2 ? 0xc9a24a : 0xd4d9df, .2), 0, -.15, 0, false).rotateX(Math.PI / 2));
    bg.userData.role = 'liq'; bg.position.set(x, y, 0); st.ups.push(t => bg.position.y = y + (floats ? Math.sin(t * 1.3 + i) * .012 : 0)); }
  bubblesIn(st, g, 8, (t, i, d) => { const u = (t * .08 + rnd(i * 3 + k)) % 1; d.position.set((rnd(i) - .5) * .4, y0 + u * (y1 - y0 - .2), (rnd(i * 5) - .5) * .3); d.scale.setScalar(.008 + .01 * rnd(i * 7)); });
  g.add(glow(col, 1.4, 2.6, 0, 1.1, -R - .1, .25)); return g;
}
// 2 bubble column: tall lit acrylic tube, level = value, bubble streams
export function bubbleColumn(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, y0 = base(g, R, col, .2), y1 = 2.1, lv = y0 + .1 + (y1 - y0 - .2) * pct;
  g.add(cylShell(R, y0, y1)); cap(g, R, y1);
  g.add(fillLathe(st, () => R - .02, y0 + .01, y1, lv, col, { mat: { emissiveIntensity: .45 } }));
  for (let s = 0; s < 3; s++) { const sx = (s - 1) * .11; g.add(cyl(.02, .02, chrome(), sx, y0 + .02, 0, 'y', 10));
    bubblesIn(st, g, 16, (t, i, d) => { const u = (t * (.22 + s * .03) + i / 16) % 1, y = y0 + .03 + u * (lv - y0 - .05); d.position.set(sx + Math.sin(t * 5 + i * 1.7 + s) * .025 * u, y, Math.cos(t * 4 + i) * .02 * u); d.scale.setScalar(.014 + .03 * u * (.6 + .4 * rnd(i + s * 9))); }); }
  const pl = new THREE.PointLight(col, 1.5, 2.4, 1.4); pl.position.y = y0 + .2; g.add(pl);
  g.add(glow(col, 1.5, 2.6, 0, 1.0, -R - .1, .35)); return g;
}
// 3 spirit level: aluminium body with 3 horizontal vials, air bubble position = value
export function spiritLevel(st, rows) {
  const g = new THREE.Group(), W = 3.1, Hh = 1.95, alu = new THREE.MeshPhysicalMaterial({ color: 0x2b3038, metalness: .8, roughness: .32, clearcoat: .6 });
  g.add(box(W, Hh, .26, alu, 0, Hh / 2, -.1, .06));
  rows.forEach((r, i) => { const y = Hh - .38 - i * .6, L = 2.4, vr = .15, p = F(r.pct);
    g.add(box(L + .24, .4, .1, M.black(.4), 0, y, .02, .05));
    const v = new THREE.Group(); v.position.set(0, y, .14); v.userData.slot = r.slot; v.userData.nobub = 1; g.add(v);
    v.add(mesh(new THREE.CapsuleGeometry(vr * .92, L - .3, 8, 32).rotateZ(Math.PI / 2), M.liquid(r.col, { transmission: .35, emissiveIntensity: .55 }), 0, 0, 0, false));
    const bx = -L / 2 + .3 + (L - .6) * p, bub = mesh(new THREE.CapsuleGeometry(vr * .55, .22, 8, 24).rotateZ(Math.PI / 2), new THREE.MeshPhysicalMaterial({ color: 0xffffff, emissive: 0xffffff, emissiveIntensity: .9, roughness: .05, clearcoat: 1 }), bx, vr * .25, .085, false); bub.scale.z = .6; bub.userData.role = 'liq'; v.add(bub);
    st.ups.push(t => bub.position.x = bx + Math.sin(t * 1.4 + i) * .015);
    v.add(shell(new THREE.CapsuleGeometry(vr, L - .3, 8, 40).rotateZ(Math.PI / 2), 1.3, .6, 2));
    for (let m = 0; m <= 10; m++) v.add(box(.012, m % 5 ? .07 : .14, .005, hot(0xffffff, m % 5 ? .7 : 1.2), -L / 2 + .3 + (L - .6) * m / 10, -vr - .02, .1, 0));
    g.add(glow(r.col, 2.8, .7, 0, y, -.05, .3)); });
  for (const s of [-1, 1]) g.add(box(.08, Hh - .2, .02, M.led(0xffffff, .6), s * (W / 2 - .1), Hh / 2, .04));
  return g;
}
// 4 vortex: magnetic stirrer spins a whirlpool, depth = load
export function vortex(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .42, h0 = .26, y1 = 1.9, lv = h0 + .2 + (y1 - h0 - .35) * pct, dep = Math.min(lv - h0 - .15, .2 + load * .8);
  g.add(box(1.05, h0, 1.0, new THREE.MeshPhysicalMaterial({ color: 0xe9edf2, roughness: .35, clearcoat: .8 }), 0, h0 / 2, 0, .05)); g.add(cyl(.09, .04, M.black(.3), .34, h0 * .5, .5, 'z'), box(.16, .05, .01, M.led(col, 3), -.25, h0 * .5, .505));
  g.add(cylShell(R, h0, y1)); g.add(mesh(new THREE.TorusGeometry(R, .015, 8, 64), shell(new THREE.TorusGeometry(R, .015, 8, 64)).children[0].material, 0, y1, 0, false).rotateX(Math.PI / 2));
  const pts = [V2(0, h0 + .01), V2(R - .02, h0 + .01), V2(R - .02, lv)]; for (let i = 1; i <= 24; i++) { const r = (R - .02) * (1 - i / 24); pts.push(V2(Math.max(.001, r), lv - dep * Math.pow(1 - r / (R - .02), 3))); }
  const body = mesh(new THREE.LatheGeometry(pts, 64), M.liquid(col, { emissiveIntensity: .4 })); g.add(body);
  const sw = new THREE.Group(); sw.userData.role = 'liq'; g.add(sw); for (let s = 0; s < 3; s++) { const c = []; for (let i = 0; i <= 60; i++) { const u = i / 60, r = (R - .06) * (1 - u * .92), a = s * 2.09 + u * 9; c.push(V3(Math.cos(a) * r, lv - dep * Math.pow(1 - r / (R - .02), 3) - .01, Math.sin(a) * r)); } sw.add(mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(c), 80, .006, 5), hot(0xffffff, 1.2), 0, 0, 0, false)); }
  const bar = mesh(new THREE.CapsuleGeometry(.04, .26, 6, 16).rotateZ(Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: .3 }), 0, h0 + .06, 0, false); g.add(bar);
  st.ups.push(t => { sw.rotation.y = -t * (1.5 + load * 4); bar.rotation.y = -t * (6 + load * 10); });
  bubblesIn(st, g, 10, (t, i, d) => { const u = (t * .15 + rnd(i + k)) % 1, a = rnd(i * 3) * 6.28 - t * 2, r = (R - .08) * (.4 + .6 * rnd(i * 5)); d.position.set(Math.cos(a) * r, h0 + .05 + u * (lv - h0 - dep - .05), Math.sin(a) * r); d.scale.setScalar(.01 + .012 * rnd(i * 7)); });
  g.add(glow(col, 1.8, 2.2, 0, 1.0, -R - .1, .3)); return g;
}
// 5 coil condenser: glass jacket, glowing fluid climbs an inner glass coil
export function condenser(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .3, y0 = .08, y1 = 2.05;
  g.add(cylShell(R, y0, y1)); for (const y of [y0, y1]) g.add(cyl(R * .42, .14, M.glass(), 0, y + (y === y0 ? -.05 : .05), 0));
  for (const [y, s] of [[.4, -1], [1.7, 1]]) { const n = mesh(new THREE.CylinderGeometry(.045, .045, .3, 16), M.glass(), s * (R + .12), y, 0); n.rotation.z = Math.PI / 2; g.add(n); }
  const turns = 7, hel = u => V3(Math.cos(u * turns * 6.28) * (R * .62), y0 + .12 + u * (y1 - y0 - .24), Math.sin(u * turns * 6.28) * (R * .62));
  const curve = new THREE.Curve(); curve.getPoint = (u, o = V3()) => o.copy(hel(u));
  g.add(shell(new THREE.TubeGeometry(curve, 400, .045, 10), 1.0, .5, 2));
  if (pct > .01) { const c2 = new THREE.Curve(); c2.getPoint = (u, o = V3()) => o.copy(hel(u * pct)); g.add(mesh(new THREE.TubeGeometry(c2, Math.max(8, 400 * pct | 0), .034, 8), M.liquid(col, { emissiveIntensity: 1.1, transmission: 0 }), 0, 0, 0, false)); }
  const n = 14, dots = new THREE.InstancedMesh(new THREE.SphereGeometry(.022, 10, 8), hot(0xffffff, 2.2), n), d = new THREE.Object3D(); dots.userData.role = 'liq'; dots.userData.nobub = 1; g.add(dots);
  st.ups.push(t => { for (let i = 0; i < n; i++) { d.position.copy(hel(((t * .05 + i / n) % 1) * pct)); d.updateMatrix(); dots.setMatrixAt(i, d.matrix); } dots.instanceMatrix.needsUpdate = true; });
  g.add(glow(col, 1.4, 2.6, 0, 1.0, -R - .1, .3)); return g;
}
// 6 liquid motion timer: droplets run down zig-zag ramps into a pool (level = value)
export function dripTimer(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = .62, y0 = .14, y1 = 2.0, lv = y0 + .05 + .5 * pct;
  for (const y of [y0 / 2, y1 + .07]) g.add(box(W + .12, .14, .4, new THREE.MeshPhysicalMaterial({ color: 0x15181c, roughness: .3, clearcoat: 1 }), 0, y, 0, .04));
  g.add(shell(new RoundedBoxGeometry(W, y1 - y0, .3, 4, .04).translate(0, (y0 + y1) / 2, 0), 1.2, .55, 2.2));
  g.add(mesh(new THREE.BoxGeometry(W - .04, y1 - y0 - .02, .005), new THREE.MeshStandardMaterial({ color: 0x0b1a2a, emissive: 0x0b2238, emissiveIntensity: .6, roughness: .4 }), 0, (y0 + y1) / 2, -.13, false));
  const ramps = []; for (let i = 0; i < 5; i++) { const y = y1 - .2 - i * .27, s = i % 2 ? 1 : -1, a = s * .22; const r = box(W - .16, .02, .2, new THREE.MeshPhysicalMaterial({ color: 0xcfe6ff, emissive: 0x6aa8e0, emissiveIntensity: .35, roughness: .1, clearcoat: 1 }), -s * .06, y, 0); r.rotation.z = a; g.add(r); ramps.push([y, s]); }
  const pool = mesh(new THREE.BoxGeometry(W - .05, lv - y0, .25), M.liquid(col, { emissiveIntensity: .7, transmission: 0 }), 0, (y0 + lv) / 2 + .01, 0, false); g.add(pool);
  const n = 10, drops = new THREE.InstancedMesh(new THREE.SphereGeometry(.035, 14, 10), new THREE.MeshPhysicalMaterial({ color: col, emissive: col, emissiveIntensity: .9, roughness: .05, clearcoat: 1 }), n), d = new THREE.Object3D(); drops.userData.role = 'liq'; g.add(drops);
  const path = u => { const seg = Math.min(4, u * 5 | 0), f = u * 5 - seg, [y, s] = ramps[seg]; const x = s * (-(W / 2 - .12) + f * (W - .3)); return V3(x, y + .04 - (x * Math.tan(s * .22)) * s * s + .0, (seg % 2 ? .04 : -.04)); };
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * .07 + i / n) % 1; let p; if (u < .85) p = path(u / .85); else { const f = (u - .85) / .15, q = path(.999); p = V3(q.x, q.y - f * (q.y - lv), q.z); } d.position.copy(p); d.scale.setScalar(.8 + .3 * rnd(i)); d.updateMatrix(); drops.setMatrixAt(i, d.matrix); } drops.instanceMatrix.needsUpdate = true; });
  g.add(glow(col, 1.6, 2.4, 0, 1.0, -.3, .3)); return g;
}
// 7 cut crystal tube: diamond-cut faceted glass column with glowing fluid
export function cutCrystal(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .34, y0 = .14, y1 = 2.0, seg = 10, rows = 7, lv = y0 + .08 + (y1 - y0 - .2) * pct;
  g.add(cyl(R + .08, y0, M.metal(0xc9a24a, .2), 0, y0 / 2, 0, 'y', seg));
  const prof = [V2(R * .9, y0)]; for (let i = 0; i <= rows * 2; i++) prof.push(V2(i % 2 ? R : R * .88, y0 + (y1 - y0) * i / (rows * 2))); prof.push(V2(R * .7, y1 + .06), V2(R * .3, y1 + .12));
  const geo = new THREE.LatheGeometry(prof, seg).toNonIndexed(); geo.computeVertexNormals();
  g.add(mesh(geo, new THREE.MeshPhysicalMaterial({ color: 0x000000, metalness: 0, roughness: .02, envMapIntensity: 3.2, clearcoat: 1, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, flatShading: true }), 0, 0, 0, false));
  g.add(shell(new THREE.LatheGeometry(prof, seg), .4, .55, 2));
  const st0 = [V2(.0, y1 + .12), V2(.1, y1 + .12), V2(.16, y1 + .3), V2(0, y1 + .5)]; g.add(mesh(new THREE.LatheGeometry(st0, 8), new THREE.MeshPhysicalMaterial({ color: col, emissive: col, emissiveIntensity: .6, roughness: .02, flatShading: true, clearcoat: 1 }), 0, 0, 0, false));
  g.add(fillLathe(st, y => (R * .82), y0 + .02, y1, lv, col, { mat: { emissiveIntensity: .6 } }));
  bubblesIn(st, g, 14, (t, i, d) => { const u = (t * (.1 + rnd(i) * .1) + rnd(i * 3 + k)) % 1, a = rnd(i * 11) * 6.28, r = R * .7 * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * r, y0 + .05 + u * (lv - y0 - .08), Math.sin(a) * r); d.scale.setScalar(.01 + .02 * rnd(i * 5)); });
  const pl = new THREE.PointLight(col, 1.4, 2.4, 1.4); pl.position.y = .6; g.add(pl);
  g.add(glow(col, 1.6, 2.6, 0, 1.0, -R - .1, .35)); return g;
}
// 8 ice cylinder: cold water, floating ice cubes, condensation drops on the glass
export function iceCylinder(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .4, y0 = .05, y1 = 1.95, lv = y0 + .25 + (y1 - y0 - .45) * pct;
  g.add(mesh(new THREE.CylinderGeometry(R + .01, R + .01, .1, 64), new THREE.MeshPhysicalMaterial({ color: 0xffffff, transmission: 1, thickness: .3, roughness: .05 }), 0, y0, 0, false));
  g.add(cylShell(R, y0, y1, 1.3));
  g.add(fillLathe(st, () => R - .025, y0 + .05, y1, lv, col, { mat: { emissiveIntensity: .35, transmission: .45 } }));
  for (let i = 0; i < 3; i++) { const ic = mesh(new RoundedBoxGeometry(.27, .24, .27, 3, .045), new THREE.MeshPhysicalMaterial({ color: 0xeef8ff, emissive: 0xcfeaff, emissiveIntensity: .55, roughness: .25, clearcoat: 1 }), (i - 1) * .2, lv - .02, (i % 2 ? .1 : -.08), false);
    ic.userData.role = 'liq'; g.add(ic); st.ups.push(t => { ic.position.y = lv + .05 + Math.sin(t * 1.1 + i * 2) * .015; ic.rotation.set(Math.sin(t * .7 + i) * .12, i + t * .05, Math.cos(t * .6 + i) * .1); }); }
  const dg = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 10, 8), new THREE.MeshPhysicalMaterial({ color: 0xffffff, roughness: .02, clearcoat: 1, transparent: true, opacity: .55, envMapIntensity: 2 }), 60), d = new THREE.Object3D(); dg.userData.role = 'liq'; g.add(dg);
  for (let i = 0; i < 60; i++) { const a = -1.2 + rnd(i * 3) * 2.4 + Math.PI / 2, y = y0 + .1 + rnd(i * 5) * (lv - y0 - .1); d.position.set(Math.cos(a) * (R + .005), y, Math.sin(a) * (R + .005)); const s = .008 + .018 * rnd(i * 7); d.scale.set(s, s * 1.3, s * .5); d.lookAt(0, y, 0); d.updateMatrix(); dg.setMatrixAt(i, d.matrix); }
  bubblesIn(st, g, 12, (t, i, d) => { const u = (t * (.08 + rnd(i) * .08) + rnd(i * 3 + k)) % 1, a = rnd(i * 11) * 6.28, r = (R - .08) * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * r, y0 + .1 + u * (lv - y0 - .15), Math.sin(a) * r); d.scale.setScalar(.008 + .014 * rnd(i * 5)); });
  g.add(glow(col, 1.8, 2.4, 0, 1.0, -R - .1, .3)); return g;
}
