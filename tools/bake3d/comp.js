import { THREE, RoundedBoxGeometry, M, COL, rnd, mesh, box, cyl, glow, pcb, shell, F } from './kit.js';
export const slot = (o, k) => { o.userData.slot = k; return o; };

function fins(n, x0, x1, y, h, z, d, mat) { const m = new THREE.InstancedMesh(new THREE.BoxGeometry((x1 - x0) / n * .45, h, d), mat, n), o = new THREE.Object3D(); for (let i = 0; i < n; i++) { o.position.set(x0 + (x1 - x0) * (i + .5) / n, y, z); o.updateMatrix(); m.setMatrixAt(i, o.matrix); } m.castShadow = true; m.receiveShadow = true; return m; }

// lying glass tube with coolant, metal fittings. origin = left end, axis +x.
export function tubeH(st, len, r, pct, col, speed = 1) {
  const g = new THREE.Group();
  const glass = shell(new THREE.CapsuleGeometry(r, len - 2 * r, 10, 28), 1, .55, 2.2); glass.position.x = len / 2; glass.rotation.z = Math.PI / 2; g.add(glass);
  const lr = r * 0.76, ll = Math.max(0.01, (len - 2 * r) * pct);
  const liq = mesh(new THREE.CapsuleGeometry(lr, ll, 8, 20), M.liquid(col), r + ll / 2, 0, 0); liq.rotation.z = Math.PI / 2; g.add(liq);
  const mt = M.metal();
  g.add(cyl(r * 1.22, r * 1.1, mt, r * 0.2, 0, 0, 'x'), cyl(r * 1.22, r * 1.1, mt, len - r * 0.2, 0, 0, 'x'));
  g.add(box(r * 0.9, r * 1.2, r * 1.6, M.black(), r * 0.2, 0, -r * 1.5), box(r * 0.9, r * 1.2, r * 1.6, M.black(), len - r * 0.2, 0, -r * 1.5));
  const n = Math.max(2, Math.round(ll / 0.22)), bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = ((t * 0.35 * speed + i / n) % 1); d.position.set(r + u * ll, lr * 0.5 * Math.sin(i * 2.4 + t * 2), lr * 0.3); d.scale.setScalar(r * (0.1 + 0.1 * rnd(i))); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
  return g;
}

// standing thick glass reservoir on a pump base. origin = bottom centre of the glass.
export function reservoir(st, R, H, pct, col, o = {}) {
  pct = o.fixed ? pct : F(pct); const g = new THREE.Group(), wall = R * 0.13, Ri = R - wall, P = (r, y) => new THREE.Vector2(r, y);
  const prof = [P(0, 0), P(R - .01, 0), P(R, .01), P(R, H - .01), P(R - .005, H), P(Ri + .005, H), P(Ri, H - .01), P(Ri, wall), P(0, wall)];
  g.add(shell(new THREE.LatheGeometry(prof, 64), 1, .5, 2.4));
  const lh = Math.max(0.02, (H - wall - 0.04) * pct), lr = Ri - 0.006;
  const liq = mesh(new THREE.CylinderGeometry(lr, lr, lh, 48), M.liquid(col), 0, wall + lh / 2, 0); g.add(liq);
  const top = mesh(new THREE.CircleGeometry(lr, 48), M.paint(col, { emissiveIntensity: 0.55, roughness: 0.08 }), 0, wall + lh + 0.001, 0, false); top.rotation.x = -Math.PI / 2; g.add(top);
  const n = o.bubbles ?? Math.round(8 + pct * 14), bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * (0.16 + rnd(i) * 0.2) + rnd(i * 3)) % 1, a = (rnd(i * 7) - 0.5) * 2.2 + Math.sin(t * 2 + i) * 0.05; const rr = lr * (.25 + .6 * rnd(i * 13)); d.position.set(Math.sin(a) * rr, wall + u * lh, Math.cos(a) * rr); d.scale.setScalar(R * (0.03 + 0.045 * rnd(i * 5)) * (0.5 + u * 0.6)); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; top.rotation.z = Math.sin(t * 1.7) * 0.02; });
  if (o.base !== false) {
    const bh = o.baseH ?? R * 0.55;
    g.add(cyl(R + .03, .05, M.metal(0xaab2bb, .25), 0, H + .025, 0), cyl(R + .034, .016, M.black(.3), 0, H + .03, 0), cyl(R * .24, .05, M.metal(), R * .35, H + .07, 0));
    g.add(cyl(R + .05, bh, M.black(.35), 0, -bh / 2, 0), cyl(R + .058, bh * .16, M.metal(0xcdd3da, .2), 0, -bh * .12, 0));
    const ring = mesh(new THREE.TorusGeometry(R + .052, .014, 8, 64), M.led(col, 4), 0, -bh * .55, 0, false); ring.rotation.x = Math.PI / 2; g.add(ring);
    st.ups.push(t => ring.material.emissiveIntensity = 3.4 + Math.sin(t * 2) * 0.8);
    g.add(box(R * 1.1, bh * .7, R * 1.4, M.black(), 0, -bh / 2, -R - .15));
  }
  g.userData = { lvl: wall + lh, lh, wall };
  return g;
}

// RGB fan, faces +z. origin = centre.
export function fan(st, r, speed, col, k = 0) {
  const g = new THREE.Group(), P = (a, b) => new THREE.Vector2(a, b);
  const frame = mesh(new THREE.LatheGeometry([P(r, -.06), P(r + .045, -.06), P(r + .045, .06), P(r, .06), P(r, -.06)], 48), M.black(.35)); frame.rotation.x = Math.PI / 2; g.add(frame);
  const ring = mesh(new THREE.TorusGeometry(r - .004, r * .05, 8, 48), M.led(col, 2.6), 0, 0, .05, false); g.add(ring);
  g.add(cyl(r * .12, .02, M.black(), 0, 0, -.05, 'z'));
  for (let i = 0; i < 4; i++) { const s = box(r * 1.9, r * .07, .015, M.black(), 0, 0, -.055); s.rotation.z = i * Math.PI / 4; g.add(s); }
  const rot = new THREE.Group(); rot.userData.role = 'rot'; g.add(rot);
  rot.add(cyl(r * .3, .07, M.black(.25), 0, 0, 0, 'z'), cyl(r * .2, .072, M.led(col, 1.2), 0, 0, 0.001, 'z'), cyl(r * .16, .074, M.black(.2), 0, 0, 0.002, 'z'));
  const sh = new THREE.Shape(), Q = (a, rad) => [Math.cos(a) * rad * r, Math.sin(a) * rad * r];
  sh.moveTo(...Q(0, .28)); sh.quadraticCurveTo(...Q(.2, .65), ...Q(.62, .93)); sh.quadraticCurveTo(...Q(.9, .97), ...Q(1.12, .9)); sh.quadraticCurveTo(...Q(.85, .55), ...Q(.5, .28)); sh.closePath();
  const bg = new THREE.ExtrudeGeometry(sh, { depth: .012, bevelEnabled: false }), bm = new THREE.MeshPhysicalMaterial({ color: 0x4a525c, roughness: .35, metalness: .1, emissive: col, emissiveIntensity: .1, clearcoat: 1 });
  for (let i = 0; i < 7; i++) { const h = new THREE.Group(); h.rotation.z = i * Math.PI * 2 / 7; const b = mesh(bg, bm, 0, 0, -.01); b.rotation.x = .3; h.add(b); rot.add(h); }
  st.ups.push(t => { rot.rotation.z = -t * speed - k; });
  return g;
}

// mounting plate on the wall
export const plate = (w, h, x, y) => { const m = box(w, h, .06, M.plate(), x, y, .03, .028); m.castShadow = false; return m; };
export const screw = (x, y, z = .062, r = .022) => { const g = new THREE.Group(); g.add(cyl(r, .012, M.metal(0xb9c0c8, .3), x, y, z, 'z', 16)); return g; };

// graphics card with acrylic + nickel water block. origin = centre, faces +z.
export function gpuCard(st, w, h, pct, col) {
  pct = F(pct); const g = new THREE.Group(), ni = M.metal(0xd4d9df, .18);
  const p = box(w, h, .03, pcb(), 0, 0, 0); g.add(p);
  g.add(box(.035, h * 1.12, .34, M.metal(0xb9c0c8, .32), -w / 2 - .02, 0, .1));
  for (let i = 0; i < 9; i++) g.add(box(w * .035, .05, .02, M.metal(0xd9b45a, .3), -w * .3 + i * w * .045, -h / 2 - .02, 0));
  const bw = w * .9, bh = h * .84, bx = w * .02;
  g.add(box(bw, bh, .05, ni, bx, 0, .04, .02));
  g.add(fins(46, bx - bw * .44, bx + bw * .25, 0, bh * .78, .085, .04, M.metal(0xe4e8ed, .22)));
  const ih = bh * .84, lh = Math.max(.02, ih * pct);
  g.add(box(bw * .9, lh, .09, M.liquid(col, { thickness: .1, attenuationDistance: .16, emissiveIntensity: .16, transmission: .82, roughness: .06 }), bx, -ih / 2 + lh / 2, .135, .012));
  const ac = shell(new RoundedBoxGeometry(bw, bh, .16, 4, .035), 1.3, .6, 2.0); ac.position.set(bx, 0, .15); g.add(ac);
  const strip = box(bw * .96, .022, .1, M.led(col, 4), bx, bh / 2 + .012, .14); g.add(strip);
  const hsl = new THREE.Color(); st.ups.push(t => { hsl.setHSL((t * .08) % 1, 1, .55); strip.material.emissive.copy(hsl); });
  const tx = bx + bw * .36, ty = bh * .22; g.add(box(bw * .2, bh * .42, .1, M.black(.3), tx, ty, .28, .02));
  [-1, 1].forEach(s => { g.add(cyl(.062, .1, M.metal(0xd4d9df, .2), tx, ty + s * bh * .1, .37, 'z'), cyl(.04, .102, M.black(), tx, ty + s * bh * .1, .372, 'z')); });
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(c => g.add(cyl(.028, .02, M.metal(0xb9c0c8, .3), bx + c[0] * bw * .46, c[1] * bh * .42, .235, 'z', 12)));
  const n = 12, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * (.2 + rnd(i) * .2) + rnd(i * 3)) % 1; d.position.set(bx + (rnd(i * 7) - .5) * bw * .84, -ih / 2 + u * lh, .13); d.scale.setScalar(.012 + .012 * rnd(i * 5)); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
  return g;
}

// CPU water block: nickel frame + acrylic chamber. origin = centre, faces +z.
export function cpuBlock(st, s, pct, col) {
  pct = F(pct); const g = new THREE.Group(), ni = M.metal(0xd4d9df, .18);
  g.add(box(s, s, .06, M.black(.3), 0, 0, .03, .05));
  g.add(box(s * .8, s * .8, .06, ni, 0, 0, .08, .03));
  g.add(fins(30, -s * .32, s * .32, 0, s * .62, .125, .04, M.metal(0xe4e8ed, .22)));
  const ih = s * .66, lh = Math.max(.02, ih * pct);
  g.add(box(s * .66, lh, .1, M.liquid(col, { thickness: .1, attenuationDistance: .16, emissiveIntensity: .16, transmission: .82, roughness: .06 }), 0, -ih / 2 + lh / 2, .18, .012));
  { const ac = shell(new RoundedBoxGeometry(s * .76, s * .76, .17, 4, .04), 1.3, .6, 2.0); ac.position.set(0, 0, .19); g.add(ac); }
  const led = mesh(new THREE.TorusGeometry(s * .47, .012, 6, 4), M.led(col, 4), 0, 0, .1, false); led.rotation.z = Math.PI / 4; g.add(led);
  st.ups.push(t => led.material.emissiveIntensity = 3.4 + Math.sin(t * 2) * .8);
  [[-1, 1], [1, -1]].forEach(c => { g.add(cyl(.07, .12, M.metal(0xd4d9df, .2), c[0] * s * .2, c[1] * s * .2, .33, 'z'), cyl(.046, .122, M.black(), c[0] * s * .2, c[1] * s * .2, .332, 'z')); });
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(c => { g.add(cyl(.04, .1, M.metal(0xb9c0c8, .3), c[0] * s * .42, c[1] * s * .42, .1, 'z', 16), cyl(.055, .02, M.black(.3), c[0] * s * .42, c[1] * s * .42, .16, 'z', 16)); });
  const n = 9, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * (.2 + rnd(i) * .2) + rnd(i * 3)) % 1; d.position.set((rnd(i * 7) - .5) * s * .6, -ih / 2 + u * lh, .17); d.scale.setScalar(.012 + .012 * rnd(i * 5)); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
  return g;
}

// immersion-cooling tank with server blades. origin = bottom centre (back at z=0).
export function tank(st, W, H, D, blades, col = 0x22e0b0) {
  const g = new THREE.Group(), fr = M.metal(0x3a4048, .3), e = .045, zc = D / 2;
  g.add(box(W, H, .03, M.plastic(0x06080a, .7), 0, H / 2, .015), box(W, .05, D, M.black(.5), 0, .025, zc));
  [[-1, 0], [1, 0]].forEach(c => { g.add(box(e, H, e, fr, c[0] * (W / 2 - e / 2), H / 2, D - e / 2), box(e, H, e, fr, c[0] * (W / 2 - e / 2), H / 2, e / 2), box(e, e, D, fr, c[0] * (W / 2 - e / 2), H - e / 2, zc), box(e, e, D, fr, c[0] * (W / 2 - e / 2), e / 2, zc)); });
  g.add(box(W, e, e, fr, 0, H - e / 2, D - e / 2), box(W, e, e, fr, 0, e / 2, D - e / 2), box(W, e, e, fr, 0, H - e / 2, e / 2));
  const lh = H * .86;
  const liq = mesh(new THREE.BoxGeometry(W - e * 2 - .01, lh, D - e - .02), new THREE.MeshPhysicalMaterial({ color: 0xffffff, transmission: 1, thickness: .3, ior: 1.33, roughness: .02, attenuationColor: new THREE.Color(col), attenuationDistance: 1.1, emissive: col, emissiveIntensity: .07, envMapIntensity: .8, clearcoat: 1 }), 0, .05 + lh / 2, zc + e / 2 - .01, false); g.add(liq);
  g.add(glow(col, W * 1.15, H * 1.1, 0, H / 2, .04, .22));
  const front = shell(new THREE.BoxGeometry(W - e, H - e, .02), 1.2, .0, 2); front.position.set(0, H / 2, D - .01); g.add(front);
  const led = box(W - e * 2, .03, .05, M.led(col, 5), 0, .07, D * .3); g.add(led); const pl = new THREE.PointLight(col, 2.2, 4, 1.4); pl.position.set(0, .3, D * .7); g.add(pl); const pl2 = new THREE.PointLight(0xffffff, 1.6, 4, 1.4); pl2.position.set(0, H * .8, D * .9); g.add(pl2);
  const n = blades.length, bw = (W - .3) / n, sph = new THREE.SphereGeometry(1, 8, 6), anchors = [];
  blades.forEach((b, i) => {
    const x = -W / 2 + .15 + bw * (i + .5), bg = new THREE.Group(); bg.position.set(x, .08, zc - .02); bg.rotation.y = -.16; g.add(bg);
    const pw = bw * .8, ph = H * .74; bg.add(box(pw, ph, .028, pcb(), 0, ph / 2, 0));
    bg.add(box(pw * 1.02, .05, .09, M.metal(0xb9c0c8, .3), 0, ph + .02, 0), box(pw * .4, .09, .03, M.black(), 0, ph + .09, 0));
    if (b.kind === 'cpu') { bg.add(box(pw * .62, pw * .62, .05, M.metal(0xd4d9df, .22), 0, ph * .56, .04, .015), box(pw * .78, pw * .78, .02, M.plastic(0x15181c), 0, ph * .56, .018)); for (let k = 0; k < 6; k++) bg.add(box(pw * .1, ph * .16, .04, M.black(.3), -pw * .3 + k * pw * .12, ph * .2, .03)); }
    if (b.kind === 'gpu') { for (let k = 0; k < 12; k++) bg.add(box(pw * .05, ph * .5, .1, M.metal(0xaab2bb, .3), -pw * .33 + k * pw * .06, ph * .56, .06)); bg.add(box(pw * .7, ph * .12, .04, M.black(.3), 0, ph * .16, .03)); }
    if (b.kind === 'ram') for (let k = 0; k < 4; k++) { bg.add(box(pw * .12, ph * .78, .1, M.black(.3), -pw * .3 + k * pw * .2, ph * .5, .06, .01)); const l = box(pw * .1, .025, .1, M.led(b.col, 3), -pw * .3 + k * pw * .2, ph * .9, .065); bg.add(l); }
    if (b.kind === 'ssd') for (let k = 0; k < 3; k++) { bg.add(box(pw * .8, ph * .18, .03, M.plastic(0x0d1014, .4), 0, ph * (.25 + k * .26), .03, .01), box(pw * .3, ph * .1, .035, M.metal(0xd4d9df, .25), -pw * .15, ph * (.25 + k * .26), .035)); }
    const leds = []; for (let k = 0; k < 4; k++) { const l = box(.028, .028, .02, M.led(k ? b.col : 0x22e08f, 3.5), -pw * .36 + k * .06, ph * .95, .025); bg.add(l); leds.push(l); }
    st.ups.push(t => leds.forEach((l, k) => l.material.emissiveIntensity = k === 0 ? 3.5 : (Math.sin(t * (5 + k * 2.3) + i * 1.7 + k) > (.9 - b.act * 1.6) ? 4 : .25)));
    const nb = Math.round(4 + b.heat * 16), bub = new THREE.InstancedMesh(sph, M.bubble(), nb), d = new THREE.Object3D(); g.add(bub);
    st.ups.push(t => { for (let k = 0; k < nb; k++) { const u = (t * (.22 + rnd(k + i * 9) * .25) + rnd(k * 3 + i)) % 1, y0 = .08 + ph * .5; d.position.set(x + (rnd(k * 7 + i) - .5) * pw * .7 + Math.sin(t * 3 + k) * .012, y0 + u * (lh - y0 + .02), zc + .08 + rnd(k * 5) * .1); d.scale.setScalar((.01 + .016 * rnd(k * 11 + i)) * (.6 + u * .7)); d.updateMatrix(); bub.setMatrixAt(k, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
    anchors.push(new THREE.Vector3(x, H + .02, D));
  });
  g.userData = { anchors };
  return g;
}

// 4 DIMMs with liquid glass light bars. origin = centre bottom, faces +z.
export function ramSticks(st, w, h, pcts, col) {
  const g = new THREE.Group(), n = pcts.length, sw = w / n;
  pcts.forEach((p, i) => {
    const x = -w / 2 + sw * (i + .5), s = new THREE.Group(); s.position.set(x, 0, 0); g.add(s);
    s.add(box(sw * .82, h * .72, .03, pcb(), 0, h * .36, 0), box(sw * .86, h * .6, .07, M.metal(0x3a4048, .3), 0, h * .42, 0, .015), box(sw * .5, h * .06, .075, M.metal(0xd4d9df, .2), 0, h * .5, 0), box(sw * .8, .03, .06, M.led(col, 3.5), 0, h * .735, 0));
    for (let k = 0; k < 5; k++) s.add(box(sw * .7, .012, .076, M.black(.3), 0, h * (.2 + k * .045), 0));
    for (let k = 0; k < 10; k++) s.add(box(sw * .05, .04, .032, M.metal(0xd9b45a, .3), -sw * .34 + k * sw * .075, .015, 0));
    const t = tubeH(st, sw * .86, .085, p, col, .8); t.position.set(-sw * .43, h * .82, 0); s.add(t);
  });
  return g;
}

// radiator with 3 RGB fans. origin = centre.
export function radiator(st, w, h, speeds, cols) {
  const g = new THREE.Group(), n = speeds.length;
  g.add(box(w, h, .16, M.black(.4), 0, 0, -.1, .02));
  const fins = new THREE.InstancedMesh(new THREE.BoxGeometry(.006, h * .86, .1), M.metal(0x8f98a3, .35), 120), d = new THREE.Object3D();
  for (let i = 0; i < 120; i++) { d.position.set(-w * .47 + i * w * .94 / 119, 0, -.04); d.updateMatrix(); fins.setMatrixAt(i, d.matrix); } g.add(fins);
  [-1, 1].forEach(s => g.add(cyl(.05, .1, M.metal(0xd4d9df, .2), -w / 2 - .04, s * h * .22, -.08, 'x')));
  speeds.forEach((sp, i) => { const f = fan(st, h * .44, sp, cols[i], i); f.position.set(-w / 2 + w / n * (i + .5), 0, .07); g.add(f); });
  return g;
}

// ------------------------------------------------------------------ second batch
// server rack. origin = bottom centre, back at z=0. units: [{kind:'node'|'disk'|'switch', col, pct}]
export function rack(st, W, H, D, units) {
  const g = new THREE.Group(), post = M.metal(0x23272d, .35), anchors = [];
  g.add(box(W, H, .03, M.plastic(0x050608, .7), 0, H / 2, .015));
  [-1, 1].forEach(s => { g.add(box(.1, H, D, post, s * (W / 2 - .05), H / 2, D / 2)); for (let k = 0; k < 14; k++) g.add(box(.035, .035, .01, M.plastic(0x020304), s * (W / 2 - .05), .12 + k * (H - .24) / 13, D + .001)); });
  g.add(box(W, .07, D, post, 0, H - .035, D / 2), box(W, .07, D, post, 0, .035, D / 2));
  const mf = tubeH(st, H - .3, .06, 1, 0x22d0bc, 2.2); mf.rotation.z = Math.PI / 2; mf.position.set(-W / 2 + .23, .15, D * .8); g.add(mf);
  const n = units.length, uw = W - .62, ux = .16, slot = (H - .2) / n, uh = slot - .06, zf = D * .92;
  units.forEach((u, i) => {
    const y = H - .1 - slot * (i + .5);
    g.add(box(uw, uh, D * .88, M.metal(0x1a1d22, .42), ux, y, D * .46, .015), box(.06, uh * .7, .05, M.metal(0xaab2bb, .3), ux - uw / 2 + .06, y, zf + .03, .01), box(.06, uh * .7, .05, M.metal(0xaab2bb, .3), ux + uw / 2 - .06, y, zf + .03, .01));
    const pw = st.ups;
    if (u.kind === 'node') {
      g.add(box(.86, uh * .7, .012, new THREE.MeshStandardMaterial({ color: 0x020304, roughness: .12, metalness: .3 }), ux - uw / 2 + .62, y, zf + .008));
      anchors.push(new THREE.Vector3(ux - uw / 2 + .62, y, zf + .02));
      const nseg = 14, x0 = ux - uw / 2 + 1.16, sw = (uw - 1.42) / nseg;
      for (let k = 0; k < nseg; k++) { const on = k / nseg < u.pct; g.add(box(sw * .66, uh * .5, .02, M.led(u.col, .12), x0 + sw * (k + .5), y, zf + .01)); const l = box(sw * .66, uh * .5, .02, M.led(u.col, 3.2), x0 + sw * (k + .5), y, zf + .012); l.userData.role = 'bar'; l.userData.slot = u.slot; l.userData.seg = k; l.visible = on; g.add(l); }
    }
    if (u.kind === 'disk') { anchors.push(null); const nb = 8, bw = (uw - .3) / nb; for (let k = 0; k < nb; k++) { const x = ux - uw / 2 + .15 + bw * (k + .5); g.add(box(bw * .86, uh * .74, .03, M.metal(0x2c3138, .35), x, y, zf + .015, .008), box(bw * .5, .02, .035, M.black(.3), x, y - uh * .12, zf + .02)); const l = box(.03, .03, .02, M.led(k < 6 ? 0x22e08f : 0x3fb0ff, 3), x - bw * .26, y + uh * .22, zf + .03); g.add(l); pw.push(t => l.material.emissiveIntensity = Math.sin(t * (6 + k * 1.3) + k * 2.1) > (.55 - u.pct) ? 3.6 : .3); } }
    if (u.kind === 'switch') { anchors.push(null); const np = 12, bw = (uw - .3) / np; for (let k = 0; k < np; k++) for (let r = 0; r < 2; r++) { const x = ux - uw / 2 + .15 + bw * (k + .5), yy = y + (r - .5) * uh * .42; g.add(box(bw * .7, uh * .3, .02, M.plastic(0x030405, .3), x, yy, zf + .008)); const l = box(.025, .025, .02, M.led((k + r) % 3 ? 0x22e08f : 0xff9a30, 3), x + bw * .2, yy + uh * .1, zf + .022); g.add(l); pw.push(t => l.material.emissiveIntensity = Math.sin(t * (7 + (k * 3 + r) * .9) + k * 1.7 + r) > .1 ? 3.6 : .25); } }
  });
  g.userData = { anchors };
  return g;
}

// PC tower behind tempered glass. origin = bottom centre, back at z=0.
export function tower(st, W, H, D, cpuPct, gpuPct) {
  const g = new THREE.Group(), fr = M.metal(0x1c1f24, .4);
  g.add(box(W, H, .04, M.plastic(0x07090b, .6), 0, H / 2, .02), box(W, .06, D, fr, 0, H - .03, D / 2), box(W, .06, D, fr, 0, .03, D / 2), box(.06, H, D, fr, -W / 2 + .03, H / 2, D / 2), box(.06, H, D, fr, W / 2 - .03, H / 2, D / 2));
  g.add(box(W - .14, H * .17, D * .8, M.metal(0x15181c, .45), 0, .06 + H * .085, D * .42, .01));
  g.add(box(W * .6, H * .68, .03, pcb(), -W * .15, H * .6, .06));
  g.add(box(W * .1, H * .3, .12, M.black(.35), -W * .39, H * .72, .12, .01), box(W * .34, H * .07, .12, M.black(.35), -W * .16, H * .9, .12, .01));
  const c = slot(cpuBlock(st, H * .25, cpuPct, COL.cpu), 'cpu.temp'); c.position.set(-W * .17, H * .72, .08); g.add(c);
  for (let k = 0; k < 4; k++) { g.add(box(.045, H * .27, .2, M.metal(0x2c3138, .3), W * .02 + k * .085, H * .72, .16, .008)); const l = box(.045, .03, .2, M.led(COL.ram, 3), W * .02 + k * .085, H * .862, .16); g.add(l); st.ups.push(t => l.material.emissiveIntensity = 2.4 + Math.sin(t * 2 + k * .8)); }
  const gp = slot(gpuCard(st, W * .56, H * .21, gpuPct, COL.gpu), 'gpu.temp'); gp.position.set(-W * .17, H * .385, .3); g.add(gp);
  const f0 = fan(st, H * .09, 6, COL.power, 1); f0.position.set(-W / 2 + .12 + H * .09, H * .5, D * .45); g.add(f0);
  [[W / 2 - .12 - H * .125, H * .77, 5, COL.fan], [W / 2 - .12 - H * .125, H * .48, 7, COL.load]].forEach((f, k) => { const fn = fan(st, H * .118, f[2], f[3], k); fn.position.set(f[0], f[1], D * .45); g.add(fn); });
  const rs = reservoir(st, .1, H * .3, .7, 0x22d0bc, { baseH: .05, bubbles: 4 }); rs.position.set(W * .2, H * .29, D * .5); g.add(rs);
  const t1 = tubeH(st, W * .26, .04, 1, 0x22d0bc, 2); t1.position.set(-W * .08, H * .78, D * .55); g.add(t1);
  const strip = box(W - .2, .02, .03, M.led(0xffffff, 3.5), 0, H - .075, D * .7); g.add(strip); const hsl = new THREE.Color(); st.ups.push(t => { hsl.setHSL((t * .07) % 1, 1, .55); strip.material.emissive.copy(hsl); });
  const pl = new THREE.PointLight(0x88aaff, 1.2, 3, 1.5); pl.position.set(0, H * .8, D * .8); g.add(pl);
  const gl = shell(new THREE.BoxGeometry(W - .08, H - .08, .03), 1.5, 0, 2); gl.position.set(0, H / 2, D); g.add(gl);
  return g;
}

// acrylic distribution plate with two chambers. origin = centre, faces +z.
export function distro(st, W, H, pcts, cols) {
  const g = new THREE.Group();
  g.add(box(W, H, .05, M.plastic(0x0a0c10, .3), 0, 0, .025, .02));
  const hsl = new THREE.Color(), leds = [box(W - .1, .025, .04, M.led(0xffffff, 3.2), 0, H / 2 - .04, .07), box(W - .1, .025, .04, M.led(0xffffff, 3.2), 0, -H / 2 + .04, .07)]; leds.forEach(l => g.add(l));
  st.ups.push(t => leds.forEach((l, k) => { hsl.setHSL((t * .07 + k * .5) % 1, 1, .55); l.material.emissive.copy(hsl); }));
  const cw = W * .36, ch = H * .56, cy = H * .12;
  pcts.forEach((p, k) => {
    p = F(p); const ch0 = new THREE.Group(); ch0.userData.slot = k ? 'gpu.temp' : 'cpu.temp'; g.add(ch0);
    const x = (k - .5) * W * .5; g.add(box(cw, ch, .02, M.metal(0xdfe4ea, .25), x, cy, .06, .03));
    const lh = Math.max(.02, (ch - .06) * p); ch0.add(box(cw - .06, lh, .1, M.liquid(cols[k], { thickness: .12, attenuationDistance: .2, transmission: .7, emissiveIntensity: .2 }), x, cy - (ch - .06) / 2 + lh / 2, .13, .02));
    const cv = shell(new RoundedBoxGeometry(cw, ch, .13, 3, .04), 1, .7, 1.8); cv.position.set(x, cy, .135); g.add(cv);
    const n = 8, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
    st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * (.2 + rnd(i + k * 5) * .2) + rnd(i * 3 + k)) % 1; d.position.set(x + (rnd(i * 7 + k) - .5) * cw * .8, cy - ch / 2 + .04 + u * lh, .13); d.scale.setScalar(.012 + .014 * rnd(i * 5)); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
    const v = tubeH(st, H * .2, .05, 1, cols[k], 2); v.rotation.z = -Math.PI / 2; v.position.set(x, cy - ch / 2 + .02, .13); g.add(v);
    g.add(cyl(.07, .12, M.metal(0xd4d9df, .2), x - cw * .28, cy + ch / 2 - .12, .26, 'z'), cyl(.045, .122, M.black(), x - cw * .28, cy + ch / 2 - .12, .262, 'z'));
  });
  const hz = tubeH(st, W * .72, .055, 1, 0x22d0bc, 2.4); hz.position.set(-W * .36, -H * .36, .13); g.add(hz);
  const ac = shell(new RoundedBoxGeometry(W, H, .2, 4, .04), 1.3, .5, 2.2); ac.position.set(0, 0, .15); g.add(ac);
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(c => g.add(cyl(.035, .03, M.metal(0xb9c0c8, .3), c[0] * (W / 2 - .09), c[1] * (H / 2 - .09), .25, 'z', 14)));
  return g;
}

// AIO pump head with a liquid ring gauge under a glass lens. origin = centre, faces +z.
export function pumpHead(st, R, pct, col) {
  pct = F(pct); const g = new THREE.Group();
  g.add(cyl(R, .4, M.black(.35), 0, 0, .2, 'z', 64), cyl(R * .93, .02, new THREE.MeshStandardMaterial({ color: 0x020304, roughness: .1, metalness: .4 }), 0, 0, .405, 'z', 64));
  const bz = mesh(new THREE.TorusGeometry(R * .97, .035, 10, 72), M.metal(0xd4d9df, .2), 0, 0, .4); g.add(bz);
  const rr = R * .68, a = Math.PI * 1.5 * pct;
  const track = shell(new THREE.TorusGeometry(rr, .075, 14, 72, Math.PI * 1.5), 1, .6, 2); track.rotation.z = -Math.PI * .25; track.position.z = .5; g.add(track);
  const liq = mesh(new THREE.TorusGeometry(rr, .055, 10, 64, a), M.liquid(col, { transmission: .35, emissiveIntensity: .45 }), 0, 0, .5); liq.rotation.z = Math.PI * 1.25 - a; g.add(liq);
  [.42, .3].forEach((k, i) => { const r = mesh(new THREE.TorusGeometry(R * k, .008, 6, 64), M.led(col, 2.2 - i * 1.2), 0, 0, .42, false); g.add(r); st.ups.push(t => r.material.emissiveIntensity = (1.8 - i) * (.7 + .3 * Math.sin(t * 2 - i))); });
  for (let k = 0; k < 28; k++) { const an = Math.PI * 1.25 - k / 27 * Math.PI * 1.5; g.add(box(.012, k % 3 ? .03 : .06, .01, M.plastic(0x8792a0), Math.cos(an) * R * .86, Math.sin(an) * R * .86, .42).rotateZ(an + Math.PI / 2)); }
  const n = 7, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * .25 + i / n) % 1, an = Math.PI * 1.25 - u * a; d.position.set(Math.cos(an) * rr, Math.sin(an) * rr, .52); d.scale.setScalar(.012 + .01 * rnd(i)); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
  const lens = shell(new THREE.SphereGeometry(R * 1.5, 48, 16, 0, Math.PI * 2, 0, .66), 1.6, .25, 3); lens.rotation.x = Math.PI / 2; lens.position.z = .62 - R * 1.5 * Math.cos(.66) - (R * 1.5 - R * 1.5 * Math.cos(.66)) + R * 1.5 * (1 - Math.cos(.66)); g.add(lens);
  [-1, 1].forEach(s => g.add(cyl(.085, R * .8, M.plastic(0x0b0d10, .7), s * R * .3, -R - R * .3, .2), cyl(.1, .12, M.metal(0xaab2bb, .3), s * R * .3, -R + .02, .2)));
  return g;
}

// test tubes standing in a metal rack. origin = bottom centre.
export function tubeRack(st, W, H, vals) {
  const g = new THREE.Group(), n = vals.length, sw = W / n, r = Math.min(.2, sw * .36), mt = M.metal(0x8f98a3, .3), P = (a, b) => new THREE.Vector2(a, b);
  vals = vals.map(v => Object.assign({}, v, { pct: F(v.pct) }));
  g.add(box(W + .2, .06, .7, mt, 0, .03, 0, .015), box(W + .2, .05, .62, mt, 0, H * .62, 0, .015), box(.06, H * .64, .5, mt, -W / 2 - .07, H * .32, 0), box(.06, H * .64, .5, mt, W / 2 + .07, H * .32, 0));
  vals.forEach((v, i) => {
    const x = -W / 2 + sw * (i + .5), y0 = .09, prof = [], lp = [], th = H - y0 - .05, ri = r - .02;
    for (let k = 0; k <= 10; k++) { const a = k / 10 * Math.PI / 2; prof.push(P(Math.sin(a) * r, r - Math.cos(a) * r)); }
    prof.push(P(r, th - .03), P(r + .025, th - .01), P(r + .025, th), P(ri, th));
    const gl = shell(new THREE.LatheGeometry(prof, 40), 1, .55, 2.2); gl.position.set(x, y0, 0); g.add(gl);
    const lh = Math.max(r, (th - .15) * v.pct);
    for (let k = 0; k <= 10; k++) { const a = k / 10 * Math.PI / 2; lp.push(P(Math.sin(a) * ri, r - Math.cos(a) * ri)); } lp.push(P(ri, lh));
    const lq = new THREE.Group(); lq.userData.slot = v.slot; g.add(lq);
    lq.add(mesh(new THREE.LatheGeometry(lp, 32), M.liquid(v.col), x, y0, 0));
    const top = mesh(new THREE.CircleGeometry(ri, 32), M.paint(v.col, { emissiveIntensity: .55 }), x, y0 + lh, 0, false); top.rotation.x = -Math.PI / 2; lq.add(top);
    g.add(mesh(new THREE.TorusGeometry(r + .03, .022, 8, 32), M.black(.3), x, H * .62, 0).rotateX(Math.PI / 2));
    const nb = 6, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), nb), d = new THREE.Object3D(); g.add(bub);
    st.ups.push(t => { for (let k = 0; k < nb; k++) { const u = (t * (.16 + rnd(k + i * 5) * .2) + rnd(k * 3 + i)) % 1, a = (rnd(k * 7 + i) - .5) * 2; d.position.set(x + Math.sin(a) * ri * .6, y0 + r * .6 + u * (lh - r * .6), Math.cos(a) * ri * .6); d.scale.setScalar(r * (.06 + .08 * rnd(k * 5 + i))); d.updateMatrix(); bub.setMatrixAt(k, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
  });
  return g;
}

// one big RGB turbine in a square frame. origin = centre, faces +z.
export function turbine(st, r, speed, col, k = 0) {
  const g = new THREE.Group(), s = r * 2.16;
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(c => { g.add(box(r * .42, r * .42, .12, M.black(.35), c[0] * (s / 2 - r * .21), c[1] * (s / 2 - r * .21), 0, .03), cyl(r * .06, .125, M.metal(0xb9c0c8, .3), c[0] * (s / 2 - r * .17), c[1] * (s / 2 - r * .17), .002, 'z', 12)); });
  g.add(fan(st, r, speed, col, k));
  const lens = shell(new THREE.CylinderGeometry(r * .3, r * .3, .03, 40), 1.4, .3, 2); lens.rotation.x = Math.PI / 2; lens.position.z = .06; g.add(lens);
  return g;
}
