import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { bubblesIn, fillLathe, spherePts } from './comp4.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false });
const chrome = () => M.metal(0xdfe4ea, .14), dark = () => M.metal(0x23272d, .35);
const copper = () => M.metal(0xc8743a, .24);
function soft(col, a) { const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d'), g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, `rgba(255,255,255,${a})`); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64); const t = new THREE.CanvasTexture(c); return new THREE.SpriteMaterial({ map: t, color: col, transparent: true, depthWrite: false }); }

// 1 Centrifuge: a glass porthole, the rotor with glass tubes spins with the load; liquid is thrown outward
export function centrifuge(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .62, cy = 1.0;
  g.add(box(1.5, 1.95, .5, new THREE.MeshPhysicalMaterial({ color: 0xe9edf2, roughness: .35, clearcoat: .8 }), 0, .98, -.2, .12));
  g.add(mesh(new THREE.TorusGeometry(R + .05, .06, 16, 64), chrome(), 0, cy, .08));
  g.add(mesh(new THREE.CircleGeometry(R, 64), new THREE.MeshStandardMaterial({ color: 0x0b0e13, roughness: .7 }), 0, cy, .04, false));
  const rot = new THREE.Group(); rot.position.set(0, cy, .1); g.add(rot);
  rot.add(cyl(.11, .06, chrome(), 0, 0, 0, 'z', 32), mesh(new THREE.CircleGeometry(R * .92, 48), dark(), 0, 0, -.02, false));
  const n = 6; for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2, tg = new THREE.Group(); tg.rotation.z = a; rot.add(tg);
    tg.add(shell(new THREE.CapsuleGeometry(.055, .36, 6, 16).translate(0, .34, 0), 1.1, .6, 2));
    const lh = .04 + .36 * pct; tg.add(mesh(new THREE.CapsuleGeometry(.042, lh, 6, 12).translate(0, .34 + .18 - lh / 2, 0), M.liquid(col, { emissiveIntensity: .7, transmission: .2 }), 0, 0, .0, false)); }
  st.ups.push(t => rot.rotation.z = -t * (1.5 + load * 9));
  g.add(shell(new THREE.SphereGeometry(R * 1.8, 48, 16, 0, 6.28, 0, .36).rotateX(Math.PI / 2).translate(0, cy, .2 - R * 1.8 * Math.cos(.36)), 1.3, .3, 3));
  g.add(box(.5, .08, .02, M.led(col, 2.5), -.25, .16, .06), cyl(.05, .04, chrome(), .45, .16, .06, 'z'));
  g.add(glow(col, 1.6, 1.6, 0, cy, -.4, .3)); return g;
}
// 2 Heatpipe tower: CPU tower cooler, glass heat pipes glow up to the value
export function heatpipe(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), fin = M.metal(0xc9ced6, .2);
  g.add(box(.7, .12, .55, copper(), 0, .08, 0, .02));
  const H = 1.75; for (let i = 0; i < 30; i++) g.add(box(1.0, .012, .5, fin, 0, .45 + i * (H - .5) / 30, 0));
  g.add(box(1.04, .05, .54, M.black(.3), 0, H + .02, 0, .02), box(.6, .02, .01, M.led(col, 3), 0, H + .02, .275));
  [-.3, -.1, .1, .3].forEach((x, i) => { const top = H - .05, lv = .14 + (top - .14) * pct;
    g.add(shell(new THREE.CylinderGeometry(.04, .04, top - .1, 20).translate(x, (top + .1) / 2, .3), 1.0, .6, 2));
    g.add(cyl(.032, lv - .12, M.liquid(col, { emissiveIntensity: .9, transmission: .2 }), x, .12 + (lv - .12) / 2, .3)); });

  for (let i = 0; i < 30; i += 3) g.add(box(1.0, .006, .01, M.led(col, .8 + 1.6 * (i / 30 < pct ? 1 : 0)), 0, .45 + i * (H - .5) / 30, .251));
  g.add(glow(col, 1.6, 2.2, 0, 1.0, -.4, .3)); return g;
}
// 3 Copper still: copper pot over a flame, glass swan neck, the flask fills up with the value
export function still(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), cu = copper();
  const pot = new THREE.LatheGeometry([V2(0, .3), V2(.28, .32), V2(.36, .5), V2(.34, .72), V2(.2, .86), V2(.1, .95), V2(.08, 1.05)], 40); g.add(mesh(pot, cu, -.35, 0, 0));
  g.add(cyl(.32, .28, dark(), -.35, .14, 0, 'y', 32));
  const fl = []; for (let i = 0; i < 5; i++) { const f = mesh(new THREE.ConeGeometry(.05, .16, 10), hot(0xff8a30, 2.2), -.35 + (i - 2) * .07, .3, .15, false); g.add(f); fl.push(f); }
  st.ups.push(t => fl.forEach((f, i) => f.scale.y = .8 + .4 * Math.sin(t * 9 + i * 2) * (.5 + load)));
  const neck = new THREE.CatmullRomCurve3([V3(-.35, 1.05, 0), V3(-.25, 1.25, 0), V3(.05, 1.3, 0), V3(.3, 1.1, 0), V3(.38, .78, 0)]);
  g.add(shell(new THREE.TubeGeometry(neck, 60, .035, 10), 1.1, .6, 2));
  const fx = .38, R = .26, cy = .34; const prof = spherePts(R, cy, 0, Math.PI - .35); prof.push(V2(.06, cy + R + .05), V2(.06, cy + R + .28));
  g.add(shell(new THREE.LatheGeometry(prof, 48).translate(fx, 0, 0), 1.2, .6, 2));
  const ri = R - .02, lv = cy - ri + 2 * ri * Math.min(.92, pct); const liq = fillLathe(st, y => Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)), cy - ri, cy + ri, lv, col); liq.position.x = fx; g.add(liq);
  bubblesIn(st, liq, 6, (t, i, d) => { const u = (t * .2 + rnd(i * 3 + k)) % 1; d.position.set((rnd(i) - .5) * .2, cy - ri + .03 + u * (lv - cy + ri - .05), (rnd(i * 5) - .5) * .2); d.scale.setScalar(.01); });
  const drop = mesh(new THREE.SphereGeometry(.02, 10, 8), M.liquid(col, { emissiveIntensity: 1 }), fx, .7, 0, false); g.add(drop); st.ups.push(t => { const u = (t * 1.2) % 1; drop.position.y = .74 - u * (.74 - lv); drop.visible = u < .95; });
  g.add(glow(col, 1.2, 1.2, fx, cy, -.3, .3), glow(0xff8a30, 1.0, .6, -.35, .25, -.1, .25)); return g;
}
// 4 Ringed planet 3D: glass sphere with liquid, glass ring orbiting
export function planet3d(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .52, cy = 1.0;
  g.add(cyl(.22, .08, dark(), 0, .04, 0, 'y', 32), cyl(.03, cy - R - .08, chrome(), 0, (cy - R) / 2 + .04, 0, 'y', 12));
  g.add(shell(new THREE.SphereGeometry(R, 64, 40).translate(0, cy, 0), 1.2, .7, 2));
  const ri = R - .025, lv = cy - ri + 2 * ri * pct; g.add(fillLathe(st, y => Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)), cy - ri, cy + ri, lv, col));
  bubblesIn(st, g, 12, (t, i, d) => { const u = (t * (.1 + rnd(i) * .1) + rnd(i * 3 + k)) % 1, y = cy - ri * .9 + u * (lv - cy + ri * .9), rr = Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)) * .8 * Math.sqrt(rnd(i * 7)), a = rnd(i * 11) * 6.28; d.position.set(Math.cos(a) * rr, y, Math.sin(a) * rr); d.scale.setScalar(.012 + .018 * rnd(i * 5)); });
  const ring = new THREE.Group(); ring.position.y = cy; ring.rotation.set(1.02, 0, .32); g.add(ring);
  ring.add(mesh(new THREE.RingGeometry(R * 1.2, R * 1.5, 96), new THREE.MeshPhysicalMaterial({ color: col, emissive: col, emissiveIntensity: .35, transparent: true, opacity: .45, side: THREE.DoubleSide, roughness: .2 }), 0, 0, 0, false));
  const n = 40, dots = new THREE.InstancedMesh(new THREE.SphereGeometry(.014, 8, 6), hot(0xffffff, 2), n), d = new THREE.Object3D(); ring.add(dots);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const a = i / n * 6.28 + t * (.3 + load * .8), r = R * (1.22 + .26 * rnd(i)); d.position.set(Math.cos(a) * r, Math.sin(a) * r, 0); d.updateMatrix(); dots.setMatrixAt(i, d.matrix); } dots.instanceMatrix.needsUpdate = true; });
  g.add(glow(col, 2.2, 2.2, 0, cy, -.6, .35)); return g;
}
// 5 Snow globe 3D: a tiny PC tower inside, the snow swirls with the load, the base LED ring shows the value
export function snowglobe(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .58, cy = .92;
  g.add(mesh(new THREE.CylinderGeometry(.5, .58, .3, 48), new THREE.MeshPhysicalMaterial({ color: 0x15181d, roughness: .35, clearcoat: 1 }), 0, .15, 0));
  g.add(mesh(new THREE.TorusGeometry(.53, .012, 6, 64, Math.PI * 2 * Math.max(.02, pct)), hot(col, 2.4), 0, .2, 0, false).rotateX(Math.PI / 2));
  g.add(mesh(new THREE.TorusGeometry(.53, .006, 6, 64), new THREE.MeshBasicMaterial({ color: 0x2a3038 }), 0, .2, 0, false).rotateX(Math.PI / 2));
  const tw = new THREE.Group(); tw.position.set(0, .42, 0); g.add(tw);
  tw.add(box(.26, .42, .3, M.metal(0x5a626e, .3), 0, .21, 0, .02), box(.2, .3, .01, new THREE.MeshPhysicalMaterial({ color: 0x0b0d10, transmission: .6, roughness: .1 }), .0, .23, .151));
  tw.add(mesh(new THREE.TorusGeometry(.06, .01, 6, 24), M.led(col, 3), 0, .33, .156, false), mesh(new THREE.TorusGeometry(.06, .01, 6, 24), M.led(col, 3), 0, .16, .156, false));
  { const w = mesh(new THREE.SphereGeometry(R - .03, 48, 32, 0, 6.28, 0, Math.PI - .5), new THREE.MeshPhysicalMaterial({ color: 0xcfe8ff, emissive: col, emissiveIntensity: .08, transparent: true, opacity: .12, depthWrite: false }), 0, cy, 0, false); w.material.userData.role = 'liq'; g.add(w); }
  g.add(shell(new THREE.SphereGeometry(R, 64, 40, 0, 6.28, 0, Math.PI - .45).translate(0, cy, 0), 1.3, .7, 2));
  const n = 70, sn = new THREE.InstancedMesh(new THREE.SphereGeometry(.012, 6, 4), hot(0xffffff, 1.6), n), d = new THREE.Object3D(); g.add(sn);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const sp = .3 + load * 2.2, a = rnd(i) * 6.28 + t * sp * (.4 + rnd(i * 3)), r = (R - .1) * Math.sqrt(rnd(i * 5)), fall = ((rnd(i * 7) - t * .05 * (1 + load * 3)) % 1 + 1) % 1; d.position.set(Math.cos(a) * r, cy - R * .6 + fall * R * 1.4, Math.sin(a) * r * .6); d.updateMatrix(); sn.setMatrixAt(i, d.matrix); } sn.instanceMatrix.needsUpdate = true; });
  g.add(glow(col, 1.8, 1.8, 0, cy, -.6, .3)); return g;
}
// 6 Separatory funnel: two liquid layers, the coloured layer is the value, drops fall into the beaker
export function funnel(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  g.add(box(.5, .04, .4, dark(), .35, .02, 0, .01), cyl(.02, 2.0, chrome(), .55, 1.0, -.1, 'y', 10));
  g.add(mesh(new THREE.TorusGeometry(.2, .015, 8, 40), chrome(), 0, 1.25, 0).rotateX(Math.PI / 2), box(.55, .02, .02, chrome(), .28, 1.25, -.05));
  const prof = [V2(.02, .78), V2(.03, .95), V2(.22, 1.3), V2(.26, 1.5), V2(.2, 1.7), V2(.06, 1.82), V2(.05, 1.92), V2(.06, 1.96)];
  g.add(shell(new THREE.LatheGeometry(prof, 48), 1.2, .6, 2));
  g.add(cyl(.04, .06, new THREE.MeshPhysicalMaterial({ color: 0x1a1d22, roughness: .3 }), 0, .9, 0, 'y'), box(.14, .02, .02, M.black(.3), 0, .9, .05), cyl(.035, .07, M.black(.3), 0, 1.97, 0));
  const rAt = y => y < .95 ? .02 : y < 1.3 ? .03 + (y - .95) / .35 * .17 : y < 1.5 ? .2 + (y - 1.3) / .2 * .04 : .24 - (y - 1.5) / .2 * .06;
  const y0 = 1.0, yTop = 1.62, split = y0 + (yTop - y0) * pct;
  const low = fillLathe(st, y => rAt(y) - .02, y0, yTop, split, col, { mat: { emissiveIntensity: .55 } }); g.add(low);
  if (split < yTop - .01) { const up = fillLathe(st, y => rAt(y) - .02, split, yTop, yTop, 0xd9c27a, { mat: { emissiveIntensity: .15, transmission: .8 } }); g.add(up); }
  const bk = [V2(0, .05), V2(.17, .05), V2(.18, .07), V2(.18, .5), V2(.2, .52)]; g.add(shell(new THREE.LatheGeometry(bk, 40), 1.1, .6, 2));
  g.add(fillLathe(st, () => .165, .06, .5, .08 + .32 * pct, col, { mat: { emissiveIntensity: .45 } }));
  const drop = mesh(new THREE.SphereGeometry(.018, 10, 8), M.liquid(col, { emissiveIntensity: 1 }), 0, .82, 0, false); g.add(drop);
  st.ups.push(t => { const u = (t * (.8 + load * 1.5)) % 1; drop.position.y = .8 - u * u * (.8 - (.1 + .32 * pct)); });
  g.add(glow(col, 1.2, 2.2, 0, 1.0, -.4, .3)); return g;
}
// 7 Water wheel: in a glass box, the wheel turns with the load, the water level is the value
export function waterwheel(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = 1.3, H = 1.7, D = .5;
  g.add(box(W + .06, .08, D + .06, dark(), 0, .04, 0, .02));
  g.add(shell(new RoundedBoxGeometry(W, H, D, 3, .03).translate(0, .08 + H / 2, 0), 1.2, .55, 2.2));
  const lv = .12 + (H * .6) * pct; g.add(box(W - .04, lv - .1, D - .04, M.liquid(col, { emissiveIntensity: .45 }), 0, .1 + (lv - .1) / 2, 0));
  const wh = new THREE.Group(); wh.position.set(0, .95, 0); g.add(wh); const R = .46;
  wh.add(mesh(new THREE.TorusGeometry(R, .02, 8, 48), M.metal(0x9aa3ad, .3), 0, 0, .1), mesh(new THREE.TorusGeometry(R, .02, 8, 48), M.metal(0x9aa3ad, .3), 0, 0, -.1), cyl(.05, .3, chrome(), 0, 0, 0, 'z'));
  for (let i = 0; i < 10; i++) { const a = i / 10 * 6.28, p = new THREE.Group(); p.rotation.z = a; wh.add(p); p.add(box(.012, R, .012, M.metal(0x9aa3ad, .3), 0, R / 2, .1), box(.012, R, .012, M.metal(0x9aa3ad, .3), 0, R / 2, -.1), box(.03, .14, .22, new THREE.MeshPhysicalMaterial({ color: 0xbfe6ff, transmission: .5, roughness: .1, emissive: col, emissiveIntensity: .15 }), 0, R, 0)); }
  st.ups.push(t => wh.rotation.z = -t * (.4 + load * 2.6));
  g.add(shell(new THREE.CylinderGeometry(.05, .05, .5, 16).rotateZ(Math.PI / 2).translate(-.35, 1.65, 0), 1, .6, 2));
  const n = 18, st2 = new THREE.InstancedMesh(new THREE.SphereGeometry(.035, 8, 6), hot(col, 1.6), n), d = new THREE.Object3D(); g.add(st2);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * 1.6 + i / n) % 1; d.position.set(-.1 + u * .06, 1.62 - u * (1.62 - 1.38), .26 + (rnd(i) - .5) * .04); d.updateMatrix(); st2.setMatrixAt(i, d.matrix); } st2.instanceMatrix.needsUpdate = true; });
  g.add(glow(col, 1.8, 1.8, 0, .8, -.5, .3)); return g;
}
// 8 Cooling tower: a hyperbolic glass tower over its water basin, steam rises with the heat
export function coolingtower(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  const prof = []; for (let i = 0; i <= 30; i++) { const y = .3 + i / 30 * 1.5, u = (y - 1.25) / .95; prof.push(V2(.28 + .3 * u * u, y)); }
  g.add(shell(new THREE.LatheGeometry(prof, 64), 1.2, .6, 2));
  for (let i = 0; i < 12; i++) { const a = i / 12 * 6.28; const l = mesh(new THREE.CylinderGeometry(.012, .012, .32, 6), chrome(), Math.cos(a) * .55, .15, Math.sin(a) * .55); l.rotation.z = Math.cos(a) * .25; l.rotation.x = -Math.sin(a) * .25; g.add(l); }
  g.add(mesh(new THREE.CylinderGeometry(.72, .74, .14, 64, 1, true), new THREE.MeshPhysicalMaterial({ color: 0x9aa3ad, metalness: .6, roughness: .3, side: THREE.DoubleSide }), 0, .07, 0));
  g.add(fillLathe(st, () => .7, .01, .14, .02 + .11 * Math.max(.2, pct), col, { mat: { emissiveIntensity: .7 } }));
  const ri = y => { const u = (y - 1.25) / .95; return .26 + .3 * u * u; }, lv = .32 + 1.3 * pct;
  g.add(fillLathe(st, y => ri(y) - .02, .32, 1.78, lv, col, { mat: { emissiveIntensity: .45, transmission: .5 } }));
  // steam plume: soft planes (no sprites, so the app can bake it into the base picture)
  for (let i = 0; i < 6; i++) { const u = (i + .5) / 6, m = soft(0xffffff, .55); const pm = new THREE.MeshBasicMaterial({ map: m.map, transparent: true, depthWrite: false, opacity: .3 * Math.sin(Math.PI * u) }); const sc = .2 + u * .45; g.add(mesh(new THREE.PlaneGeometry(sc, sc), pm, Math.sin(i * 1.7) * .06 * u, 1.84 + u * .42, .02 * i, false)); }
  g.add(glow(col, 1.8, 2.4, 0, 1.0, -.6, .3)); return g;
}
