import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F } from './kit.js';
const V2 = (a, b) => new THREE.Vector2(a, b);
export function bubblesIn(st, g, n, f) { const b = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(b); st.ups.push(t => { for (let i = 0; i < n; i++) { f(t, i, d); d.updateMatrix(); b.setMatrixAt(i, d.matrix); } b.instanceMatrix.needsUpdate = true; }); return b; }
// liquid that fills a lathe profile p(y)->radius up to level; returns group with body + glowing surface
export function fillLathe(st, rAt, y0, y1, level, col, o = {}) {
  const g = new THREE.Group(), pts = [V2(0, y0)], n = 24, top = Math.min(level, y1);
  for (let i = 0; i <= n; i++) { const y = y0 + (top - y0) * i / n; pts.push(V2(Math.max(.001, rAt(y)), y)); }
  pts.push(V2(0, top));
  g.add(mesh(new THREE.LatheGeometry(pts, 48), M.liquid(o.col || col, Object.assign({ transmission: .55, emissiveIntensity: .28 }, o.mat || {}))));
  const s = mesh(new THREE.CircleGeometry(Math.max(.001, rAt(top)), 48), M.paint(col, { emissiveIntensity: .6, roughness: .06 }), 0, top + .001, 0, false); s.rotation.x = -Math.PI / 2; g.add(s);
  st.ups.push(t => { s.rotation.y = 0; s.rotation.x = -Math.PI / 2 + Math.sin(t * 1.8 + y0) * .025; s.rotation.z = Math.cos(t * 1.5) * .02; });
  g.userData.top = top; return g;
}
export const spherePts = (r, cy, a0 = 0, a1 = Math.PI, n = 32) => Array.from({ length: n + 1 }, (_, i) => { const a = a0 + (a1 - a0) * i / n; return V2(Math.sin(a) * r, cy - Math.cos(a) * r); });

// ---------------------------------------------------------------- crystal orb on a ring stand (origin = bottom centre)
export function orb(st, R, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), cy = .32 + R, m = M.metal(0xc8a860, .28);
  g.add(cyl(R * .62, .06, M.black(.3), 0, .03, 0), cyl(R * .5, .03, m, 0, .075, 0));
  for (let i = 0; i < 3; i++) { const a = i / 3 * Math.PI * 2 + .5, l = mesh(new THREE.CylinderGeometry(.018, .022, .42, 8), m, Math.cos(a) * R * .42, .27, Math.sin(a) * R * .42); l.rotation.set(Math.sin(a) * .35, 0, -Math.cos(a) * .35); g.add(l); }
  const ring = mesh(new THREE.TorusGeometry(R * .62, .028, 10, 56), m, 0, cy - R * .78, 0); ring.rotation.x = Math.PI / 2; g.add(ring);
  const prof = spherePts(R, cy, .0, Math.PI - .12); prof.push(V2(R * .12, cy + R + .12), V2(R * .14, cy + R + .14), V2(R * .1, cy + R + .14));
  g.add(shell(new THREE.LatheGeometry(prof, 64), 1.2, .65, 2.0));
  g.add(cyl(R * .1, .09, new THREE.MeshStandardMaterial({ color: 0x8a6a42, roughness: .8 }), 0, cy + R + .17, 0));
  const ri = R - .03, lv = cy - ri + 2 * ri * pct;
  g.add(fillLathe(st, y => Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)), cy - ri, cy + ri, lv, col));
  bubblesIn(st, g, 14, (t, i, d) => { const u = (t * (.12 + rnd(i + k) * .12) + rnd(i * 3 + k)) % 1, y = cy - ri * .9 + u * (lv - cy + ri * .9), rr = Math.sqrt(Math.max(0, ri * ri - (y - cy) ** 2)) * .8 * Math.sqrt(rnd(i * 7)), a = rnd(i * 11) * 6.28; d.position.set(Math.cos(a) * rr, y, Math.sin(a) * rr); d.scale.setScalar(.012 + .022 * rnd(i * 5)); });
  const pl = new THREE.PointLight(col, 1.2, 2.2, 1.5); pl.position.y = cy - R * .3; g.add(pl);
  g.add(glow(col, R * 3.6, R * 3.6, 0, cy, -R - .1, .3));
  g.userData.cy = cy; return g;
}

// ---------------------------------------------------------------- apothecary jar with glass lid (origin = bottom centre)
export function jar(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = .46, y1 = 1.12;
  const rAt = y => y < .06 ? W - .06 + y : y < .86 ? W : y < 1.0 ? W - (y - .86) / .14 * .16 : W - .16;
  const prof = [V2(0, 0), V2(W - .06, 0), V2(W, .06), V2(W, .86), V2(W - .16, 1.0), V2(W - .16, y1), V2(W - .12, y1 + .02), V2(W - .12, y1 + .05), V2(W - .19, y1 + .05)];
  g.add(shell(new THREE.LatheGeometry(prof, 64), 1.1, .6, 2.1));
  g.add(mesh(new THREE.CylinderGeometry(W - .012, W - .012, .02, 64), new THREE.MeshPhysicalMaterial({ color: 0xffffff, transmission: 1, thickness: .05, roughness: .05 }), 0, .012, 0, false));
  const lid = [V2(0, y1 + .3), V2(.06, y1 + .3), V2(.08, y1 + .24), V2(.04, y1 + .2), V2(.05, y1 + .16)]; for (let i = 0; i <= 10; i++) { const a = i / 10 * Math.PI / 2; lid.push(V2(.05 + (W - .14) * Math.sin(a), y1 + .16 - .12 * (1 - Math.cos(a)))); } lid.push(V2(W - .1, y1 + .02), V2(W - .2, y1 + .02));
  const lg = shell(new THREE.LatheGeometry(lid, 56), 1.2, .6, 2); g.add(lg);
  const label = box(.36, .22, .01, new THREE.MeshStandardMaterial({ color: 0xe9e2cf, roughness: .9 }), 0, .55, W + .005); label.castShadow = false; g.add(label);
  const lv = .04 + .8 * pct; g.add(fillLathe(st, y => rAt(y) - .025, .025, y1, lv, col));
  bubblesIn(st, g, 12, (t, i, d) => { const u = (t * (.1 + rnd(i + k) * .1) + rnd(i * 3 + k)) % 1, a = rnd(i * 11) * 6.28, rr = (W - .06) * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * rr, .05 + u * (lv - .07), Math.sin(a) * rr); d.scale.setScalar(.012 + .02 * rnd(i * 5)); });
  const pl = new THREE.PointLight(col, 1, 2, 1.6); pl.position.y = .4; g.add(pl);
  g.add(glow(col, 1.6, 2, 0, .6, -W - .1, .25));
  g.userData.label = V2(0, .55); return g;
}

// ---------------------------------------------------------------- glass cooking pot with lid on a glowing hob (origin = bottom centre)
export function cookpot(st, pct, col, heat, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .5, y0 = .2, H = .62, st1 = M.metal(0xd4d9df, .22);
  g.add(cyl(.66, .18, M.black(.3), 0, .09, 0, 'y', 56), cyl(.62, .01, new THREE.MeshStandardMaterial({ color: 0x050607, roughness: .08, metalness: .2 }), 0, .185, 0, 'y', 56));
  [.42, .3].forEach((r, i) => { const h = mesh(new THREE.TorusGeometry(r, .016, 6, 64), M.led(0xff3a10, 1), 0, .19, 0, false); h.rotation.x = Math.PI / 2; g.add(h); st.ups.push(t => h.material.emissiveIntensity = .4 + heat * 3.4 * (.85 + .15 * Math.sin(t * 2 + i))); });
  const prof = [V2(0, y0), V2(R - .08, y0), V2(R, y0 + .08), V2(R, y0 + H), V2(R + .03, y0 + H + .02)];
  g.add(shell(new THREE.LatheGeometry(prof, 64), 1.1, .6, 2.1));
  const rim = mesh(new THREE.TorusGeometry(R + .02, .016, 8, 64), st1, 0, y0 + H + .01, 0); rim.rotation.x = Math.PI / 2; g.add(rim);
  [-1, 1].forEach(s => { const h = mesh(new THREE.TorusGeometry(.09, .022, 8, 20, Math.PI), st1, s * (R + .02), y0 + H - .08, 0); h.rotation.set(0, s > 0 ? 0 : Math.PI, -Math.PI / 2 * s * 0); h.rotation.z = s > 0 ? -Math.PI / 2 : Math.PI / 2; g.add(h); });
  const lid = new THREE.Group(); lid.position.y = y0 + H + .02; g.add(lid);
  const lp = []; for (let i = 0; i <= 16; i++) { const a = i / 16 * Math.PI / 2; lp.push(V2(Math.sin(a) * (R + .02), .14 * Math.cos(a))); } lp.reverse();
  lid.add(shell(new THREE.LatheGeometry(lp, 56), 1.3, .6, 2)); const lr = mesh(new THREE.TorusGeometry(R + .02, .02, 8, 64), st1, 0, 0, 0); lr.rotation.x = Math.PI / 2; lid.add(lr);
  lid.add(cyl(.05, .04, st1, 0, .15, 0), cyl(.09, .05, M.black(.3), 0, .19, 0));
  st.ups.push(t => { lid.position.y = y0 + H + .02 + heat * .012 * Math.max(0, Math.sin(t * 9 + k)) ** 4; lid.rotation.z = heat * .01 * Math.sin(t * 7 + k); });
  const lv = y0 + .03 + (H - .1) * pct; g.add(fillLathe(st, y => (y < y0 + .1 ? R - .1 + (y - y0) : R) - .025, y0 + .02, y0 + H, lv, col));
  bubblesIn(st, g, Math.round(14 + heat * 30), (t, i, d) => { const sp = .3 + heat * .8 + rnd(i) * .3, u = (t * sp + rnd(i * 3 + k)) % 1, a = rnd(i * 11) * 6.28, rr = (R - .08) * Math.sqrt(rnd(i * 7 + k)); d.position.set(Math.cos(a) * rr, y0 + .05 + u * (lv - y0 - .06), Math.sin(a) * rr); d.scale.setScalar((.012 + .02 * rnd(i * 5)) * (.6 + u)); });
  const pl = new THREE.PointLight(col, 1, 2, 1.6); pl.position.y = y0 + .3; g.add(pl);
  return g;
}

// ---------------------------------------------------------------- graduated measuring cylinder (origin = bottom centre)
let scaleTex = null;
function scaleMap() {
  if (scaleTex) return scaleTex;
  const c = document.createElement('canvas'); c.width = 64; c.height = 512; const x = c.getContext('2d'); x.fillStyle = 'rgba(255,255,255,.85)'; x.font = '600 17px Inter'; x.textAlign = 'right';
  for (let i = 0; i <= 50; i++) { const y = 500 - i * 9.6; x.fillRect(64 - (i % 5 ? 14 : 30), y - 1, i % 5 ? 14 : 30, 2); if (i % 10 === 0 && i) x.fillText(i * 2, 32, y + 6); }
  scaleTex = new THREE.CanvasTexture(c); scaleTex.colorSpace = THREE.SRGBColorSpace; return scaleTex;
}
export function measuring(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .26, y0 = .12, H = 2.1;
  const base = new THREE.Shape(); for (let i = 0; i < 6; i++) { const a = i / 6 * Math.PI * 2 + Math.PI / 6; base[i ? 'lineTo' : 'moveTo'](Math.cos(a) * .48, Math.sin(a) * .48); }
  const bg = new THREE.ExtrudeGeometry(base, { depth: .1, bevelEnabled: true, bevelSize: .02, bevelThickness: .02, bevelSegments: 2 }); const b = mesh(bg, M.glass({ thickness: .2 }), 0, .1, 0, false); b.rotation.x = -Math.PI / 2; g.add(b);
  const bs = shell(bg, 1, .5, 2); bs.rotation.x = -Math.PI / 2; bs.position.y = .1; g.add(bs);
  const prof = [V2(0, y0), V2(R, y0), V2(R, y0 + H), V2(R + .02, y0 + H + .015), V2(R + .02, y0 + H + .04), V2(R - .015, y0 + H + .04)];
  g.add(shell(new THREE.LatheGeometry(prof, 56), 1.1, .6, 2.1));
  const sp = new THREE.Mesh(new THREE.CylinderGeometry(R + .002, R + .002, H * .86, 32, 1, true, -Math.PI * .22, Math.PI * .44), new THREE.MeshBasicMaterial({ map: scaleMap(), transparent: true, depthWrite: false, toneMapped: false, color: 0xbfd4ff })); sp.position.y = y0 + .05 + H * .43; g.add(sp);
  const lv = y0 + .03 + H * .86 * pct; g.add(fillLathe(st, y => R - .022, y0 + .02, y0 + H, lv, col));
  bubblesIn(st, g, 14, (t, i, d) => { const u = (t * (.12 + rnd(i + k) * .12) + rnd(i * 3 + k)) % 1, a = rnd(i * 11) * 6.28, rr = (R - .05) * Math.sqrt(rnd(i * 7)); d.position.set(Math.cos(a) * rr, y0 + .05 + u * (lv - y0 - .07), Math.sin(a) * rr); d.scale.setScalar(.01 + .016 * rnd(i * 5)); });
  const pl = new THREE.PointLight(col, 1, 2, 1.6); pl.position.y = lv - .3; g.add(pl);
  g.add(glow(col, 1.2, 2.6, 0, 1.1, -R - .1, .28));
  return g;
}

// ---------------------------------------------------------------- organ of glass pipes (origin = bottom centre)
export function organ(st, W, vals) {
  const g = new THREE.Group(), n = vals.length, sw = W / n, r = sw * .32, m = M.metal(0xd4d9df, .22);
  g.add(box(W + .16, .16, .5, M.black(.3), 0, .08, 0, .03), box(W + .1, .04, .44, m, 0, .18, 0, .01));
  vals.forEach((v, i) => {
    v = Object.assign({}, v, { pct: F(v.pct) });
    const x = -W / 2 + sw * (i + .5), H = v.h, y0 = .2;
    const prof = [V2(0, y0), V2(r * .5, y0), V2(r, y0 + r * .5), V2(r, y0 + H), V2(r + .015, y0 + H + .01), V2(r + .015, y0 + H + .03), V2(r - .012, y0 + H + .03)];
    const gl = shell(new THREE.LatheGeometry(prof, 36), 1, .6, 2.2); gl.position.x = x; g.add(gl);
    g.add(cyl(r + .03, .06, m, x, y0 + .02, 0, 'y', 24));
    const lq = fillLathe(st, y => (y < y0 + r * .5 ? r * .5 + (y - y0) : r) - .02, y0 + .02, y0 + H, y0 + .04 + (H - .06) * v.pct, v.col); lq.position.x = x; lq.userData.slot = v.slot; g.add(lq);
    bubblesIn(st, g, 6, (t, j, d) => { const u = (t * (.14 + rnd(j + i * 5) * .12) + rnd(j * 3 + i)) % 1, top = y0 + .04 + (H - .06) * v.pct; d.position.set(x + (rnd(j * 7 + i) - .5) * r, y0 + .08 + u * (top - y0 - .1), (rnd(j * 9 + i) - .5) * r * .8 + r * .3); d.scale.setScalar(.008 + .012 * rnd(j * 5 + i)); });
    g.add(glow(v.col, sw * 1.6, H * 1.1, x, y0 + H / 2, -r - .1, .22));
  });
  return g;
}

// ---------------------------------------------------------------- chain of glass bulbs (origin = bottom centre)
export function bulbChain(st, n, R, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), neck = R * .22, gap = R * .45, pitch = 2 * R + gap, P = [V2(0, 0)], m = M.metal(0xd4d9df, .22);
  g.add(cyl(R * 1.1, .1, M.black(.3), 0, .05, 0), cyl(R * 1.12, .02, m, 0, .1, 0));
  for (let i = 0; i < n; i++) { const cy = .12 + gap / 2 + R + i * pitch; const a0 = Math.asin(neck / R); spherePts(R, cy, a0, Math.PI - a0, 22).forEach(p => P.push(p)); P.push(V2(neck, cy + R + gap / 2)); }
  P[0] = V2(neck, .12); g.add(shell(new THREE.LatheGeometry(P, 48), 1.1, .6, 2.1));
  g.add(cyl(neck + .03, .06, m, 0, .12 + n * pitch + .02, 0));
  const ri = R - .022, tot = n * pitch, lvl = .12 + tot * pct;
  const rAt = y => { const yy = y - .12, i = Math.min(n - 1, Math.floor(yy / pitch)), cy = gap / 2 + R + i * pitch; return Math.max(neck - .02, Math.sqrt(Math.max(0, ri * ri - (yy - cy) ** 2))); };
  const P2 = [V2(0, .13)]; for (let j = 0; j <= 160; j++) { const y = .13 + (lvl - .13) * j / 160; P2.push(V2(Math.max(.001, rAt(y)), y)); } P2.push(V2(0, lvl));
  g.add(mesh(new THREE.LatheGeometry(P2, 40), M.liquid(col, { transmission: .55, emissiveIntensity: .3 })));
  const s = mesh(new THREE.CircleGeometry(rAt(lvl), 40), M.paint(col, { emissiveIntensity: .6 }), 0, lvl + .001, 0, false); s.rotation.x = -Math.PI / 2; g.add(s);
  bubblesIn(st, g, 16, (t, i, d) => { const u = (t * (.08 + rnd(i + k) * .06) + rnd(i * 3 + k)) % 1, y = .15 + u * (lvl - .17), rr = rAt(y) * .7 * Math.sqrt(rnd(i * 7)), a = rnd(i * 11) * 6.28; d.position.set(Math.cos(a) * rr, y, Math.sin(a) * rr); d.scale.setScalar(.012 + .016 * rnd(i * 5)); });
  for (let i = 0; i < n; i++) { const cy = .12 + gap / 2 + R + i * pitch; if (cy - R < lvl) g.add(glow(col, R * 3, R * 3, 0, cy, -R - .05, .22)); }
  return g;
}
