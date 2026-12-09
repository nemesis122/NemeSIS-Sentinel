import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F } from './kit.js';
import { tubeH } from './comp.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false });
function bubblesIn(st, g, n, f, mat = M.bubble()) { const b = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), mat, n), d = new THREE.Object3D(); g.add(b); st.ups.push(t => { for (let i = 0; i < n; i++) { f(t, i, d); d.updateMatrix(); b.setMatrixAt(i, d.matrix); } b.instanceMatrix.needsUpdate = true; }); return b; }

// ---------------------------------------------------------------- Nixie tube (origin = bottom centre)
function digitTex(ch, lit) {
  const c = document.createElement('canvas'); c.width = 160; c.height = 240; const x = c.getContext('2d');
  x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = '300 200px Inter'; x.lineJoin = 'round';
  if (!lit) { x.lineWidth = 2; x.strokeStyle = 'rgba(150,140,130,.16)'; '0123456789'.split('').forEach(d => x.strokeText(d, 80, 124)); }
  else { x.lineWidth = 7; x.strokeStyle = '#fff'; x.shadowColor = '#fff'; x.shadowBlur = 14; x.strokeText(ch, 80, 124); x.lineWidth = 3; x.strokeText(ch, 80, 124); }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
export function nixie(st, ch, col = 0xff7a2a, k = 0) {
  const g = new THREE.Group(), R = .27, H = 1.35, P = [];
  for (let i = 0; i <= 12; i++) { const a = i / 12 * Math.PI / 2; P.push(V2(Math.cos(a) * R, H - R + Math.sin(a) * R)); }
  P.reverse(); P.unshift(V2(R, .12)); P.push(V2(0, H));
  g.add(shell(new THREE.LatheGeometry([V2(0, .12), ...P], 48), 1.1, .6, 2.2));
  g.add(mesh(new THREE.ConeGeometry(.03, .1, 8), M.glass(), 0, H + .03, 0, false));
  g.add(cyl(R + .04, .16, M.black(.35), 0, .06, 0), cyl(R + .046, .03, M.metal(0xc8a860, .3), 0, .14, 0));
  for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2; g.add(cyl(.008, .5, M.metal(0x9aa3ad, .3), Math.cos(a) * R * .7, .4, Math.sin(a) * R * .7)); }
  const mesh0 = new THREE.Mesh(new THREE.CylinderGeometry(R * .82, R * .82, H * .66, 18, 10, true), new THREE.MeshStandardMaterial({ color: 0x3a3530, metalness: 1, roughness: .5, wireframe: true, transparent: true, opacity: .22 })); mesh0.position.y = H * .55; g.add(mesh0);
  const off = new THREE.Mesh(new THREE.PlaneGeometry(.42, .63), new THREE.MeshBasicMaterial({ map: digitTex(ch, false), transparent: true, depthWrite: false })); off.position.set(0, H * .55, -.02); g.add(off);
  const on = new THREE.Mesh(new THREE.PlaneGeometry(.42, .63), hot(col, 3.4)); on.material.map = digitTex(ch, true); on.position.set(0, H * .55, .01); on.userData.role = 'digit'; on.userData.tube = k; g.add(on);
  const pl = new THREE.PointLight(col, .9, 1.4, 1.5); pl.position.set(0, H * .55, .15); g.add(pl);
  g.add(glow(col, 1.1, 1.5, 0, H * .55, -.05, .35));
  st.ups.push(t => { const f = .92 + .08 * Math.sin(t * 37 + k * 3) * Math.sin(t * 13 + k); on.material.color.copy(new THREE.Color(col).multiplyScalar(3.4 * f)); });
  return g;
}

// ---------------------------------------------------------------- Plasma globe (origin = bottom centre)
export function plasma(st, R, pct, col) {
  const g = new THREE.Group(), cy = .42 + R;
  g.add(mesh(new THREE.LatheGeometry([V2(0, 0), V2(R * .7, 0), V2(R * .72, .03), V2(R * .55, .38), V2(R * .38, .44), V2(0, .44)], 48), M.black(.3)));
  g.add(mesh(new THREE.TorusGeometry(R * .6, .012, 6, 48), M.metal(0xc8a860, .3), 0, .2, 0).rotateX(Math.PI / 2));
  g.add(shell(new THREE.SphereGeometry(R, 56, 40), 1.2, .7, 2.0).translateY(cy));
  g.add(mesh(new THREE.SphereGeometry(R * .14, 24, 16), new THREE.MeshPhysicalMaterial({ color: 0x111111, emissive: col, emissiveIntensity: 1.2, transmission: .5, roughness: .2 }), 0, cy, 0));
  g.add(cyl(.03, R * .7, M.black(.3), 0, .44 + R * .3, 0));
  const inner = new THREE.Mesh(new THREE.SphereGeometry(R * .97, 40, 30), new THREE.MeshBasicMaterial({ color: new THREE.Color(col).multiplyScalar(.10), transparent: true, opacity: .5, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.BackSide })); inner.position.y = cy; g.add(inner);
  const n = Math.round(5 + pct * 9), bolts = new THREE.Group(); bolts.position.y = cy; bolts.userData.role = 'bolt'; g.add(bolts); g.userData.sphere = { cy, R };
  const bm = hot(col, 2.2), tm = hot(0xffffff, 1.4), dots = [];
  for (let i = 0; i < n; i++) { const d = glow(col, .28, .28, 0, 0, 0, .9); bolts.add(d); dots.push(d); }
  st.ups.push(t => {
    bolts.children.filter(c => c.isMesh && c.geometry.type === 'TubeGeometry').forEach(c => { c.geometry.dispose(); bolts.remove(c); });
    const seed = Math.floor(t * 14);
    for (let i = 0; i < n; i++) {
      const th = rnd(i * 3.1) * Math.PI * 2 + Math.sin(t * .5 + i * 1.3) * .9, ph = .35 + rnd(i * 5.7) * 1.9 + Math.sin(t * .4 + i) * .25;
      const dir = V3(Math.sin(ph) * Math.cos(th), Math.cos(ph), Math.sin(ph) * Math.sin(th)), pts = [];
      const a = V3(dir.y, -dir.x, 0).normalize(), b = dir.clone().cross(a);
      for (let k = 0; k <= 9; k++) { const u = k / 9, j = (k && k < 9) ? .07 * Math.sin(u * Math.PI) : 0; pts.push(dir.clone().multiplyScalar(R * (.14 + .82 * u)).add(a.clone().multiplyScalar((rnd(seed * 97 + i * 13 + k) - .5) * j * 2)).add(b.clone().multiplyScalar((rnd(seed * 51 + i * 7 + k) - .5) * j * 2))); }
      const cu = new THREE.CatmullRomCurve3(pts);
      bolts.add(new THREE.Mesh(new THREE.TubeGeometry(cu, 26, .011, 4), bm), new THREE.Mesh(new THREE.TubeGeometry(cu, 26, .004, 4), tm));
      dots[i].position.copy(pts[9]); dots[i].material.opacity = .6 + .4 * rnd(seed + i);
    }
  });
  const pl = new THREE.PointLight(col, 1.4, 2.4, 1.5); pl.position.y = cy; g.add(pl);
  return g;
}

// ---------------------------------------------------------------- Edison bulb (origin = bottom centre)
export function edison(st, pct, col, k = 0) {
  const g = new THREE.Group(), P = [V2(.0, .48)], m = M.metal(0xc8a860, .3);
  for (let i = 0; i <= 28; i++) { const y = i / 28; P.push(V2(.06, 0)); P.pop(); }
  // screw base
  const sb = []; for (let i = 0; i <= 40; i++) { const y = .08 + i / 40 * .36; sb.push(V2(.17 + .015 * Math.sin(i / 40 * Math.PI * 10), y)); }
  g.add(mesh(new THREE.LatheGeometry([V2(0, 0), V2(.1, 0), V2(.12, .06), V2(.16, .08), ...sb, V2(.17, .48), V2(0, .48)], 40), m));
  g.add(cyl(.07, .06, M.black(.3), 0, .03, 0));
  // glass bulb
  const bp = [V2(.15, .48), V2(.16, .6)]; for (let i = 0; i <= 24; i++) { const a = -Math.PI / 2 + i / 24 * Math.PI; bp.push(V2(.17 + .27 * Math.cos(a) * (a < 0 ? .9 : 1), 1.02 + Math.sin(a) * .42 + (a < 0 ? -.0 : 0))); } bp.push(V2(0, 1.46));
  g.add(shell(new THREE.LatheGeometry(bp, 48), 1, .5, 2.2));
  g.add(mesh(new THREE.LatheGeometry(bp.map(p => V2(Math.max(0, p.x - .01), p.y)), 48), new THREE.MeshBasicMaterial({ color: new THREE.Color(0xffa040).multiplyScalar(.06 + .12 * pct), transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.BackSide })));
  // stem + filament
  g.add(mesh(new THREE.CylinderGeometry(.03, .06, .32, 16), M.glass(), 0, .66, 0, false));
  [-1, 1].forEach(s => g.add(mesh(new THREE.CylinderGeometry(.005, .005, .5, 6), M.metal(0xb0b6bd, .3), s * .07, .95, 0)));
  const path = new THREE.CurvePath(), pts = [V3(-.07, .78, 0), V3(-.07, 1.2, 0)];
  for (let i = 0; i <= 8; i++) pts.push(V3(-.07 + i * .0175, 1.2 + (i % 2 ? .1 : 0), Math.sin(i * .8) * .04));
  pts.push(V3(.07, 1.2, 0), V3(.07, .78, 0));
  for (let i = 1; i < pts.length; i++) path.add(new THREE.LineCurve3(pts[i - 1], pts[i]));
  const fil = new THREE.Mesh(new THREE.TubeGeometry(path, 140, .007, 5), hot(0xffb050, 1)); fil.material.userData.role = 'fil'; g.add(fil);
  for (let i = 0; i < 2; i++) { const sp = new THREE.CatmullRomCurve3(Array.from({ length: 40 }, (_, j) => V3(-.06 + j / 39 * .12, 1.22 + Math.sin(j * 1.1 + i) * .045, Math.cos(j * 1.1 + i) * .045))); g.add(new THREE.Mesh(new THREE.TubeGeometry(sp, 120, .005, 4), fil.material)); }
  const pl = new THREE.PointLight(0xffa050, 1, 2.2, 1.6); pl.position.y = 1.15; g.add(pl);
  const gl = glow(0xffa040, 1.4, 1.4, 0, 1.15, .02, .3); g.add(gl);
  st.ups.push(t => { const f = .85 + .15 * Math.sin(t * 3 + k) + .05 * Math.sin(t * 23 + k * 5); fil.material.color.setRGB(1.0, .55, .18).multiplyScalar((1.2 + 3.6 * pct) * f); pl.intensity = (.4 + 1.6 * pct) * f; gl.material.opacity = (.15 + .35 * pct) * f; });
  // coloured ring light at base
  const ring = mesh(new THREE.TorusGeometry(.18, .012, 6, 40), M.led(col, 3.2), 0, .47, 0, false); ring.rotation.x = Math.PI / 2; g.add(ring);
  return g;
}

// ---------------------------------------------------------------- Glass helix (origin = bottom centre)
export function helix(st, H, R, pct, col) {
  pct = F(pct); const g = new THREE.Group(), turns = 4.2, N = 220, pts = [];
  for (let i = 0; i <= N; i++) { const u = i / N, a = u * turns * Math.PI * 2; pts.push(V3(Math.cos(a) * R, .22 + u * (H - .44), Math.sin(a) * R)); }
  const cu = new THREE.CatmullRomCurve3(pts);
  g.add(shell(new THREE.TubeGeometry(cu, 500, .075, 14), 1, .55, 2.2));
  const lp = cu.getSpacedPoints(400).slice(0, Math.max(3, Math.round(400 * pct))), lc = new THREE.CatmullRomCurve3(lp);
  g.add(mesh(new THREE.TubeGeometry(lc, 400, .055, 10), M.liquid(col, { transmission: .4, emissiveIntensity: .35 })));
  g.add(cyl(R + .14, .14, M.black(.3), 0, .07, 0), cyl(R + .15, .025, M.metal(0xd4d9df, .25), 0, .15, 0), cyl(.09, .08, M.metal(0xd4d9df, .25), 0, H - .04, 0), cyl(.04, H - .2, M.metal(0x9aa3ad, .35), 0, H / 2, 0));
  g.add(cyl(.05, .2, M.metal(0xd4d9df, .25), R, .17, 0), cyl(.05, .2, M.metal(0xd4d9df, .25), R, H - .2, 0));
  const ring = mesh(new THREE.TorusGeometry(R + .145, .012, 6, 48), M.led(col, 3), 0, .1, 0, false); ring.rotation.x = Math.PI / 2; g.add(ring);
  bubblesIn(st, g, 16, (t, i, d) => { const u = ((t * .05 + i / 16) % 1) * pct; d.position.copy(cu.getPointAt(Math.min(.999, u * (1 - 0)))); d.position.y += .02; d.scale.setScalar(.012 + .012 * rnd(i)); });
  g.add(glow(col, R * 4, H * 1.1, 0, H / 2, -R - .1, .3));
  return g;
}

// ---------------------------------------------------------------- Lava lamp (origin = bottom centre)
export function lava(st, pct, col, wax, k = 0) {
  const g = new THREE.Group(), m = M.metal(0xc0c6cd, .22), y0 = .5, y1 = 1.85, rAt = y => .3 - (y - y0) / (y1 - y0) * .14;
  g.add(mesh(new THREE.LatheGeometry([V2(0, 0), V2(.36, 0), V2(.37, .03), V2(.3, .5), V2(0, .5)], 48), m));
  g.add(mesh(new THREE.LatheGeometry([V2(0, y1), V2(.17, y1), V2(.1, y1 + .32), V2(.08, y1 + .33), V2(0, y1 + .33)], 40), m));
  const prof = [V2(0, y0), V2(rAt(y0), y0), V2(rAt(y1), y1), V2(0, y1)];
  g.add(mesh(new THREE.LatheGeometry(prof.map(p => V2(Math.max(0, p.x - .02), p.y)), 48), new THREE.MeshPhysicalMaterial({ color: col, transmission: .9, thickness: .5, roughness: .05, attenuationColor: new THREE.Color(col), attenuationDistance: 1.6, emissive: col, emissiveIntensity: .14, transparent: true, opacity: .9 })));
  g.add(shell(new THREE.LatheGeometry(prof, 48), 1, .5, 2.2));
  const wm = new THREE.MeshPhysicalMaterial({ color: wax, emissive: wax, emissiveIntensity: 1.6, roughness: .25, clearcoat: 1 });
  const n = 3 + Math.round(pct * 3), blobs = [];
  for (let i = 0; i < n; i++) { const b = mesh(new THREE.SphereGeometry(1, 28, 20), wm, 0, 0, 0, false); b.userData.role = 'blob'; g.add(b); blobs.push(b); }
  g.userData.lava = { y0, y1, r0: rAt(y0), r1: rAt(y1), wax };
  { const pool = mesh(new THREE.SphereGeometry(1, 28, 12, 0, Math.PI * 2, 0, Math.PI / 2), wm, 0, y0 + .01, 0, false); pool.scale.set(.26, .08, .26); g.add(pool); }
  st.ups.push(t => blobs.forEach((b, i) => { const sp = .07 + rnd(i * 3 + k) * .08 * (.5 + pct), u = .5 - .5 * Math.cos((t * sp + rnd(i * 7 + k)) * Math.PI * 2), y = y0 + .1 + u * (y1 - y0 - .25), r = .08 + rnd(i * 5 + k) * .06; const rr = Math.min(r, rAt(y) - .05); b.position.set(Math.sin(t * .3 + i) * (rAt(y) - rr - .04) * .5, y, Math.cos(t * .27 + i * 2) * (rAt(y) - rr - .04) * .4); b.scale.set(rr, rr * (1.1 + .4 * Math.sin(t + i)), rr); }));
  const pl = new THREE.PointLight(wax, 2.4, 2.4, 1.4); pl.position.y = y0 + .3; g.add(pl);
  g.add(glow(col, 1.5, 2.4, 0, 1.2, -.35, .3));
  return g;
}

// ---------------------------------------------------------------- Erlenmeyer flask on hot plate (origin = bottom centre)
export function flask(st, pct, col, heat, k = 0) {
  pct = F(pct); const g = new THREE.Group(), y0 = .26, rB = .46, hC = .95, nr = .11, H = 1.55;
  g.add(box(1.15, .22, .9, M.metal(0xd4d9df, .3), 0, .11, 0, .04), box(1.0, .03, .78, new THREE.MeshStandardMaterial({ color: 0xe9ecef, roughness: .5 }), 0, .235, 0, .01));
  g.add(box(.3, .1, .03, M.black(.3), .3, .11, .45), cyl(.045, .04, M.metal(0x9aa3ad, .3), -.3, .11, .45, 'z'));
  const hr = mesh(new THREE.TorusGeometry(.33, .03, 8, 48), M.led(0xff4020, 1), 0, .252, 0, false); hr.rotation.x = Math.PI / 2; g.add(hr);
  st.ups.push(t => hr.material.emissiveIntensity = .5 + heat * 3.5 + .4 * Math.sin(t * 1.5 + k));
  const prof = [V2(0, y0), V2(rB - .04, y0), V2(rB, y0 + .04)];
  for (let i = 1; i <= 10; i++) { const u = i / 10; prof.push(V2(rB + (nr - rB) * u, y0 + .04 + hC * u)); }
  prof.push(V2(nr, H), V2(nr + .03, H + .02), V2(nr + .03, H + .05), V2(nr - .01, H + .05));
  g.add(shell(new THREE.LatheGeometry(prof, 56), 1, .55, 2.2));
  const lh = hC * pct, rAt = y => rB + (nr - rB) * Math.max(0, Math.min(1, (y - y0 - .04) / hC));
  const lp = [V2(0, y0 + .01), V2(rB - .05, y0 + .01), V2(rB - .02, y0 + .05)]; for (let i = 1; i <= 8; i++) { const y = y0 + .05 + lh * i / 8; lp.push(V2(rAt(y) - .02, y)); } lp.push(V2(0, y0 + .05 + lh));
  g.add(mesh(new THREE.LatheGeometry(lp, 48), M.liquid(col, { transmission: .6, emissiveIntensity: .25 })));
  const top = mesh(new THREE.CircleGeometry(rAt(y0 + .05 + lh) - .02, 48), M.paint(col, { emissiveIntensity: .55 }), 0, y0 + .05 + lh, 0, false); top.rotation.x = -Math.PI / 2; g.add(top);
  const nb = Math.round(10 + heat * 26);
  bubblesIn(st, g, nb, (t, i, d) => { const sp = .25 + heat * .7 + rnd(i) * .2, u = (t * sp + rnd(i * 3 + k)) % 1, y = y0 + .06 + u * (lh - .04), rr = (rAt(y) - .05) * Math.sqrt(rnd(i * 7 + k)), a = rnd(i * 11) * 6.28 + t * .3; d.position.set(Math.cos(a) * rr, y, Math.sin(a) * rr); d.scale.setScalar((.012 + .02 * rnd(i * 5)) * (.6 + u * .8)); });
  const pl = new THREE.PointLight(col, 1, 2, 1.6); pl.position.y = y0 + .3; g.add(pl);
  return g;
}
