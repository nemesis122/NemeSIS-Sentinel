// Round 13: more real hardware heroes (pump, radiator, peltier, LN2 pot, CPU die, liquid fans, vapour chamber,
// capacitors, GPU + HBM, chiller, power phases, hologram fan, dekatron tubes).
import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, pcb, RoundedBoxGeometry } from './kit.js';
import { fan, tubeH, radiator } from './comp.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const gun = () => M.metal(0x2a2e35, .34), alu = () => M.metal(0xb9c1ca, .3), chrome = () => M.metal(0xdfe4ea, .14), copper = () => M.metal(0xd8834f, .22), gold = () => M.metal(0xd9b45a, .3);
const slotted = (key, ...objs) => { const g = new THREE.Group(); g.userData.slot = key; objs.forEach(o => g.add(o)); return g; };
const pulse = (col, w, h, x, y, z, op = .6) => { const p = glow(col, w, h, x, y, z, op); p.userData.role = 'pulse'; return p; };
const fitting = (x, y, z, r = .09, axis = 'z') => { const g = new THREE.Group(); g.add(cyl(r, .14, chrome(), x, y, z, axis), cyl(r * .62, .142, M.black(), x, y, z + (axis === 'z' ? .002 : 0), axis)); return g; };
function bubbles(st, parent, n, fn) { const b = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); parent.add(b); st.ups.push(t => { for (let i = 0; i < n; i++) { fn(t, i, d); d.updateMatrix(); b.setMatrixAt(i, d.matrix); } b.instanceMatrix.needsUpdate = true; }); }
// glass arc gauge: a torus track with coolant filling it (value), slot by caller
function arcGauge(R, r, pct, col, from = Math.PI * 1.25, sweep = Math.PI * 1.5) {
  const g = new THREE.Group(), a = sweep * Math.max(.02, pct);
  const track = shell(new THREE.TorusGeometry(R, r, 14, 72, sweep), 1, .6, 2); track.rotation.z = from - sweep; g.add(track);
  const liq = mesh(new THREE.TorusGeometry(R, r * .72, 10, 64, a), M.liquid(col, { transmission: .35, emissiveIntensity: .45 }), 0, 0, 0, false); liq.rotation.z = from - a; g.add(liq);
  return g;
}

// ---------------------------------------------------------------- pump with a visible impeller
export function pumpImpeller(st, pct, col) {
  pct = F(pct); const g = new THREE.Group(), R = 1.05;
  g.add(cyl(R + .12, .36, M.black(.35), 0, 0, .18, 'z', 72));
  g.add(mesh(new THREE.TorusGeometry(R + .06, .05, 12, 80), chrome(), 0, 0, .38));
  const chamber = mesh(new THREE.CylinderGeometry(R * .92, R * .92, .05, 64), M.liquid(0x2ec8ff, { transmission: .4, emissiveIntensity: .25 }), 0, 0, .3); chamber.rotation.x = Math.PI / 2; chamber.userData.fixed = true; g.add(chamber);
  const rot = new THREE.Group(); rot.userData.role = 'rot'; rot.position.z = .36; g.add(rot);
  const sh = new THREE.Shape(); sh.moveTo(.14, -.03); sh.bezierCurveTo(.4, -.2, .62, -.1, .8, .14); sh.lineTo(.74, .2); sh.bezierCurveTo(.58, .02, .38, -.04, .14, .05); sh.closePath();
  const bg = new THREE.ExtrudeGeometry(sh, { depth: .05, bevelEnabled: true, bevelSize: .01, bevelThickness: .01, bevelSegments: 2 });
  const bm = new THREE.MeshPhysicalMaterial({ color: 0xf2f4f8, roughness: .25, metalness: 0, clearcoat: 1 });
  for (let i = 0; i < 7; i++) { const b = mesh(bg, bm); b.rotation.z = i * Math.PI * 2 / 7; rot.add(b); }
  rot.add(cyl(.18, .08, chrome(), 0, 0, .03, 'z', 32));
  const ag = slotted('cpu.temp', arcGauge(R * .98, .045, pct, col)); ag.position.z = .42; g.add(ag);
  const lens = shell(new THREE.SphereGeometry(R * 1.6, 48, 16, 0, Math.PI * 2, 0, .62), 1.6, .25, 3); lens.rotation.x = Math.PI / 2; lens.position.z = .42 - R * 1.6 * Math.cos(.62); g.add(lens);
  g.add(fitting(-R * .62, R * .78, .45), fitting(R * .62, R * .78, .45));
  return g;
}

// ---------------------------------------------------------------- 360 radiator with glass tubes on top
export function glassRadiator(st, cpuPct, gpuPct) {
  const g = new THREE.Group();
  const r = radiator(st, 3.3, 1.12, [4, 6, 3], [COL.fan, COL.power, COL.load]); r.position.set(0, -.25, 0); g.add(r);
  const t1 = tubeH(st, 1.55, .1, F(cpuPct), COL.cpu, 1.2); t1.position.set(-1.62, .62, .1); g.add(t1);
  const t2 = tubeH(st, 1.55, .1, F(gpuPct), COL.gpu, 1.2); t2.position.set(.07, .62, .1); g.add(t2);
  g.add(fitting(-1.75, .35, .05, .07, 'y'), fitting(1.75, .35, .05, .07, 'y'));
  return g;
}

// ---------------------------------------------------------------- thermoelectric (Peltier) stack with a thermometer
export function peltier(st, pct, col) {
  pct = F(pct); const g = new THREE.Group();
  g.add(box(2.0, .32, .5, copper(), .35, .62, .25, .03));
  g.add(box(2.0, .62, .44, M.plastic(0xeceae4, .6), .35, .15, .22, .01));
  for (let i = 0; i < 12; i++) g.add(box(.09, .5, .46, M.metal(i % 2 ? 0x5a4040 : 0x404858, .4), -.5 + i * .155, .15, .24));
  g.add(box(2.0, .34, .5, alu(), .35, -.33, .25, .03));
  for (let i = 0; i < 36; i++) { const c = rnd(i), x = -.6 + c * 1.9, y = -.54 - rnd(i + 3) * .14; const f = mesh(new THREE.OctahedronGeometry(.025 + .03 * rnd(i + 5)), M.glass({ roughness: .3 }), x, y, .5); g.add(f); }
  g.add(pulse(0x8ad8ff, 2.6, .8, .35, -.52, .55, .5), glow(0xff6a2a, 2.6, .9, .35, .9, .55, .35));
  // glass thermometer (CPU temperature)
  const th = new THREE.Group(); th.position.set(-1.2, 0, .3); g.add(th);
  const H = 1.7, lh = Math.max(.04, (H - .2) * pct);
  th.add(shell(new THREE.CapsuleGeometry(.08, H, 8, 24), 1.2, .55, 2.2));
  th.add(slotted('cpu.temp', mesh(new THREE.CapsuleGeometry(.045, lh, 6, 16), M.liquid(col, { transmission: .3, emissiveIntensity: .5 }), 0, -H / 2 + .04 + lh / 2, 0)));
  th.add(mesh(new THREE.SphereGeometry(.15, 24, 16), M.liquid(col, { transmission: .3, emissiveIntensity: .5 }), 0, -H / 2 - .1, 0));
  for (let k = 0; k <= 10; k++) th.add(box(k % 5 ? .06 : .12, .012, .01, M.plastic(0xd8dde4, .4), .16 + (k % 5 ? 0 : .03), -H / 2 + .04 + k * (H - .2) / 10, 0));
  return g;
}

// ---------------------------------------------------------------- LN2 overclocking pot with a sight glass
export function ln2Pot(st, pct, col) {
  pct = F(pct); const g = new THREE.Group();
  const pot = mesh(new THREE.CylinderGeometry(.62, .62, 1.9, 64, 1, true), copper(), -.3, .05, .5); g.add(pot);
  g.add(mesh(new THREE.CylinderGeometry(.62, .62, .06, 64), M.metal(0xb56a3a, .25), -.3, -.92, .5));
  const top = mesh(new THREE.CircleGeometry(.6, 48), M.surf(0xcfe6ff, { emissive: 0x9fd0ff, emissiveIntensity: .5, roughness: .1 }), -.3, .99, .5); top.rotation.x = -Math.PI / 2; g.add(top);
  for (let i = 0; i < 60; i++) { const a = rnd(i) * 6.28, y = -.9 + rnd(i + 3) * 1.8; g.add(mesh(new THREE.OctahedronGeometry(.02 + .02 * rnd(i + 5)), M.glass({ roughness: .4 }), -.3 + Math.cos(a) * .64, y, .5 + Math.sin(a) * .64)); }
  for (let i = 0; i < 10; i++) { const m = glow(0xe6f2ff, .9 + rnd(i) * .7, .6 + rnd(i + 2) * .5, -.3 + (rnd(i + 4) - .5) * 2.2, .9 - rnd(i + 6) * 1.9, .9, .22); m.userData.fog = true; g.add(m); }
  g.add(pulse(0x8ad8ff, 2.4, 2.6, -.3, .05, .3, .4));
  g.add(box(1.6, .16, .9, M.plastic(0x18191e, .7), -.3, -1.02, .5, .02));
  // sight glass on the side: level of LN2 (CPU temperature)
  const sg = new THREE.Group(); sg.position.set(.75, 0, .5); g.add(sg); const H = 1.5, lh = Math.max(.04, (H - .14) * pct);
  sg.add(shell(new THREE.CapsuleGeometry(.11, H, 8, 24), 1.2, .55, 2.2));
  sg.add(slotted('cpu.temp', mesh(new THREE.CapsuleGeometry(.075, lh, 6, 16), M.liquid(col, { transmission: .5, emissiveIntensity: .45 }), 0, -H / 2 + .04 + lh / 2, 0)));
  [-H / 2 - .08, H / 2 + .08].forEach(y => sg.add(cyl(.15, .1, chrome(), 0, y, 0, 'y', 32)));
  return g;
}

// ---------------------------------------------------------------- CPU die: cores light up with load (left to right)
export function cpuDie(st) {
  const g = new THREE.Group();
  g.add(box(3.0, 2.2, .06, M.plastic(0x123020, .5), 0, 0, .03, .04));
  for (let i = 0; i < 24; i++) g.add(box(.08, .04, .02, gold(), -1.35 + (i % 12) * .245, i < 12 ? 1.02 : -1.02, .07));
  g.add(box(2.3, 1.62, .06, M.metal(0x22262e, .25), 0, 0, .09, .02));
  for (let col = 0; col < 8; col++) for (let row = 0; row < 2; row++) {
    const x = -.98 + col * .28, y = row ? -.42 : .42;
    g.add(box(.24, .58, .02, M.led(COL.cpu, .1), x, y, .125));
    const l = box(.24, .58, .02, M.led(COL.cpu, 3), x, y, .127); l.userData.role = 'bar'; l.userData.slot = 'cpu.load'; g.add(l);
  }
  g.add(box(2.2, .18, .03, M.led(COL.power, 1.2), 0, 0, .125));
  const gl = shell(new RoundedBoxGeometry(2.36, 1.68, .08, 3, .03), 1.4, .5, 2.4); gl.position.z = .16; g.add(gl);
  return g;
}

// ---------------------------------------------------------------- fans with a coolant ring in the frame
export function liquidFans(st, cpuPct, gpuPct) {
  const g = new THREE.Group();
  [[-.86, F(cpuPct), COL.cpu, 'cpu.temp', COL.fan], [.86, F(gpuPct), COL.gpu, 'gpu.temp', COL.power]].forEach(([x, p, col, key, led], k) => {
    const fr = box(1.66, 1.66, .2, M.black(.4), x, 0, .1, .1); g.add(fr);
    const f = fan(st, .64, 5 + k * 2, led, k); f.position.set(x, 0, .26); g.add(f);
    const ag = slotted(key, arcGauge(.76, .055, p, col, Math.PI * 1.5 + Math.PI, Math.PI * 2)); ag.position.set(x, 0, .3); g.add(ag);
  });
  return g;
}

// ---------------------------------------------------------------- vapour chamber with a glass return channel
export function vaporChamber(st, pct, col) {
  const g = new THREE.Group();
  g.add(box(3.1, 1.9, .18, copper(), 0, .15, .09, .08));
  g.add(box(2.86, 1.66, .06, M.metal(0x101318, .4), 0, .15, .19, .04));
  for (let i = 0; i < 7; i++) for (let j = 0; j < 4; j++) g.add(cyl(.045, .12, copper(), -1.2 + i * .4, -.42 + j * .38, .26, 'z', 16));
  for (let k = 0; k < 4; k++) { const r = mesh(new THREE.TorusGeometry(.3 + k * .26, .012, 6, 72), M.led(COL.cpu, 1.6 - k * .35), 0, .15, .24, false); r.scale.y = .7; g.add(r); }
  g.add(pulse(COL.cpu, 2.6, 1.8, 0, .15, .3, .7));
  const gl = shell(new RoundedBoxGeometry(2.9, 1.7, .1, 3, .04), 1.4, .5, 2.4); gl.position.set(0, .15, .3); g.add(gl);
  const t = tubeH(st, 2.7, .09, F(pct), col, 1); t.position.set(-1.35, -1.05, .2); g.add(slotted('cpu.temp', t));
  return g;
}

// ---------------------------------------------------------------- glass capacitors charged with the power draw
export function capacitors(st, pct, col) {
  pct = F(pct); const g = new THREE.Group();
  g.add(box(3.4, .16, .7, pcb(), 0, -1.08, .3, .02));
  for (let k = 0; k < 6; k++) {
    const x = -1.4 + k * .56, H = 1.65, lh = Math.max(.04, (H - .2) * Math.min(1, pct * (1.08 - k * .04)));
    const sh = shell(new THREE.CylinderGeometry(.22, .22, H, 48, 1, true), 1.3, .6, 2.1); sh.position.set(x, -.12, .32); g.add(sh);
    g.add(slotted('cpu.power', mesh(new THREE.CylinderGeometry(.18, .18, lh, 40), M.liquid(col, { transmission: .4, emissiveIntensity: .55 }), x, -.12 - H / 2 + .1 + lh / 2, .32)));
    g.add(cyl(.23, .08, chrome(), x, -.12 + H / 2 + .04, .32, 'y', 40), cyl(.23, .06, M.black(.4), x, -.12 - H / 2 - .02, .32, 'y', 40));
    g.add(box(.3, .02, .02, M.black(.3), x, -.12 + H / 2 + .085, .32), box(.02, .02, .3, M.black(.3), x, -.12 + H / 2 + .085, .32));
    for (let i = 0; i < 6; i++) { const ring = mesh(new THREE.TorusGeometry(.2, .004, 4, 40), M.metal(0xc8ced6, .3), x, -.12 - H / 2 + .25 + i * .24, .32); ring.rotation.x = Math.PI / 2; g.add(ring); }
  }
  return g;
}

// ---------------------------------------------------------------- GPU core (load) + memory stacks (VRAM)
export function gpuHbm(st, vram, col) {
  vram = F(vram); const g = new THREE.Group();
  g.add(box(3.3, 2.2, .06, M.plastic(0x153a26, .5), 0, 0, .03, .04));
  g.add(box(1.6, 1.6, .06, M.metal(0x22262e, .25), 0, 0, .09, .02));
  for (let col2 = 0; col2 < 8; col2++) for (let row = 0; row < 6; row++) {
    const x = -.66 + col2 * .19, y = -.6 + row * .24;
    g.add(box(.15, .18, .02, M.led(COL.gpu, .08), x, y, .125));
    const l = box(.15, .18, .02, M.led(COL.gpu, 2.8), x, y, .127); l.userData.role = 'bar'; l.userData.slot = 'gpu.load'; g.add(l);
  }
  const gl = shell(new RoundedBoxGeometry(1.66, 1.66, .08, 3, .03), 1.4, .5, 2.4); gl.position.z = .16; g.add(gl);
  [-1.3, 1.3].forEach(x => [.45, -.45].forEach(y => {
    const H = .72, lh = Math.max(.03, (H - .08) * vram);
    const sh = shell(new RoundedBoxGeometry(.4, H, .3, 3, .05), 1.3, .6, 2.1); sh.position.set(x, y, .22); g.add(sh);
    g.add(slotted('vram', box(.32, lh, .22, M.liquid(COL.vram, { transmission: .45, emissiveIntensity: .45 }), x, y - H / 2 + .04 + lh / 2, .22, .02)));
  }));
  return g;
}

// ---------------------------------------------------------------- water chiller: frosted coil, tank, fan
export function chiller(st, pct, col) {
  pct = F(pct); const g = new THREE.Group();
  g.add(box(3.3, 2.3, .5, M.metal(0xc8ccd4, .35), 0, 0, .25, .06));
  g.add(box(1.6, 1.8, .06, M.metal(0x10141c, .4), -.65, .05, .52, .03));
  const c = []; for (let k = 0; k < 7; k++) { const y = .8 - k * .26; c.push(V3(-1.3, y, .56), V3(0, y, .56)); }
  const coil = new THREE.CatmullRomCurve3(c, false, 'catmullrom', .2); g.add(mesh(new THREE.TubeGeometry(coil, 300, .045, 10, false), M.metal(0xe0e8f0, .2)));
  for (let i = 0; i < 90; i++) { const p = coil.getPointAt(rnd(i)); g.add(mesh(new THREE.OctahedronGeometry(.02 + .025 * rnd(i + 2)), M.glass({ roughness: .4 }), p.x + (rnd(i + 3) - .5) * .06, p.y + (rnd(i + 4) - .5) * .06, .6)); }
  g.add(pulse(0x8ad8ff, 1.8, 2.0, -.65, .05, .62, .45));
  // tank with coolant level (CPU temperature)
  const H = 1.7, lh = Math.max(.04, (H - .14) * pct), tk = new THREE.Group(); tk.position.set(.95, .05, .62); g.add(tk);
  tk.add(shell(new THREE.CylinderGeometry(.34, .34, H, 48, 1, true), 1.3, .6, 2.1));
  tk.add(slotted('cpu.temp', mesh(new THREE.CylinderGeometry(.3, .3, lh, 40), M.liquid(col, { transmission: .5, emissiveIntensity: .35 }), 0, -H / 2 + .06 + lh / 2, 0)));
  [-H / 2 - .04, H / 2 + .04].forEach(y => tk.add(cyl(.38, .08, chrome(), 0, y, 0, 'y', 40)));
  bubbles(st, tk, 8, (t, i, d) => { const u = (t * (.2 + rnd(i) * .2) + rnd(i * 3)) % 1, a = rnd(i * 7) * 6.28; d.position.set(Math.cos(a) * .2, -H / 2 + .1 + u * lh, Math.sin(a) * .2); d.scale.setScalar(.014 + .01 * rnd(i)); });
  return g;
}

// ---------------------------------------------------------------- power phases: chokes and MOSFETs lit by the CPU load
export function powerPhases(st) {
  const g = new THREE.Group();
  g.add(box(3.4, 2.3, .05, pcb(), 0, 0, .025, .03));
  for (let k = 0; k < 8; k++) {
    const x = -1.4 + k * .4;
    g.add(box(.32, .32, .3, M.metal(0x34383f, .4), x, .62, .2, .03));
    g.add(box(.26, .2, .05, M.led(COL.cpu, .08), x, .12, .07));
    const l = box(.26, .2, .05, M.led(COL.cpu, 2.8), x, .12, .072); l.userData.role = 'bar'; l.userData.slot = 'cpu.load'; g.add(l);
    g.add(cyl(.06, .16, M.metal(0x9aa3ad, .25), x, -.2, .1, 'z', 16));
  }
  g.add(box(1.4, .7, .12, M.plastic(0x1e2026, .4), 0, -.72, .08, .02));
  g.add(box(3.2, .05, .03, gold(), 0, -.32, .06));
  return g;
}

// ---------------------------------------------------------------- hologram fan: a spinning LED blade
export function holoFan(st) {
  const g = new THREE.Group();
  g.add(box(2.6, 2.6, .16, M.black(.4), 0, 0, .08, .16));
  g.add(mesh(new THREE.CircleGeometry(1.18, 64), M.plastic(0x020204, .9), 0, 0, .17));
  const rot = new THREE.Group(); rot.userData.role = 'rot'; rot.position.set(0, 0, .2); g.add(rot);
  rot.add(box(2.3, .06, .03, M.plastic(0x20232a, .4)));
  for (let i = 0; i < 18; i++) { const x = -1.08 + i * .127; rot.add(box(.05, .04, .02, M.led(0x4dc8ff, 2.4), x, 0, .02)); }
  rot.add(glow(0x4dc8ff, 2.4, .25, 0, 0, .04, .4));
  g.add(cyl(.12, .1, M.metal(0x5a5e68, .3), 0, 0, .25, 'z', 32));
  return g;
}

// ---------------------------------------------------------------- dekatron counter tubes: the neon dot runs with the load
export function dekatron(st, k, col) {
  const g = new THREE.Group(), R = .72;
  g.add(cyl(.55, .2, M.black(.4), 0, -1.08, .3, 'y', 48));
  g.add(mesh(new THREE.CircleGeometry(.96, 64), M.plastic(0x0a0b0e, .7), 0, 0, .12));
  for (let i = 0; i < 30; i++) { const a = i / 30 * 6.28; g.add(cyl(.026, .14, M.metal(0x8a909a, .3), Math.cos(a) * R, Math.sin(a) * R, .22, 'z', 10)); }
  g.add(cyl(.22, .1, M.metal(0x4a4e58, .3), 0, 0, .2, 'z', 32));
  const rot = new THREE.Group(); rot.userData.role = 'rot'; rot.position.z = .3; g.add(rot);
  for (let tr = 0; tr < 5; tr++) { const a = -tr * .2; rot.add(mesh(new THREE.SphereGeometry(.07 - tr * .01, 16, 12), M.led(0xff7a30, 4 - tr * .7), Math.cos(a) * R, Math.sin(a) * R, 0, false)); rot.add(glow(0xff7a30, .5 - tr * .06, .5 - tr * .06, Math.cos(a) * R, Math.sin(a) * R, .02, .7 - tr * .12)); }
  const dome = shell(new THREE.CylinderGeometry(1.0, 1.0, .36, 64), 1.4, .55, 2.2); dome.rotation.x = Math.PI / 2; dome.position.z = .3; g.add(dome);
  return g;
}
