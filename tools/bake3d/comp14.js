// Round 14: extreme cooling – like the LN2 pot (fog, frost, cryo).
import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, pcb, RoundedBoxGeometry } from './kit.js';
import { fan } from './comp.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const chrome = () => M.metal(0xdfe4ea, .14), steel = () => M.metal(0xb8c0c8, .22), copper = () => M.metal(0xd8834f, .22), gun = () => M.metal(0x2a2e35, .34);
const slotted = (key, ...objs) => { const g = new THREE.Group(); g.userData.slot = key; objs.forEach(o => g.add(o)); return g; };
const pulse = (col, w, h, x, y, z, op = .6) => { const p = glow(col, w, h, x, y, z, op); p.userData.role = 'pulse'; return p; };
const ICE = 0x8ad8ff, LN2 = 0x7cc8ff;
function frost(g, n, fn, seed = 0) { for (let i = 0; i < n; i++) { const p = fn(i); g.add(mesh(new THREE.OctahedronGeometry(.018 + .026 * rnd(i + seed + 5)), M.glass({ roughness: .4 }), p.x, p.y, p.z)); } }
function fog(g, n, fn, seed = 0, col = 0xe6f2ff, op = .22) { for (let i = 0; i < n; i++) { const p = fn(i), m = glow(col, p.w, p.h, p.x, p.y, p.z, op * (.6 + .4 * rnd(i + seed))); m.userData.fog = true; g.add(m); } }
// vertical sight glass with a liquid level
function sight(H, r, pct, col, key) {
  const g = new THREE.Group(), lh = Math.max(.04, (H - .14) * pct);
  g.add(shell(new THREE.CapsuleGeometry(r, H, 8, 24), 1.2, .55, 2.2));
  g.add(slotted(key, mesh(new THREE.CapsuleGeometry(r * .68, lh, 6, 16), M.liquid(col, { transmission: .5, emissiveIntensity: .45 }), 0, -H / 2 + .04 + lh / 2, 0)));
  [-H / 2 - r * .7, H / 2 + r * .7].forEach(y => g.add(cyl(r * 1.4, .1, chrome(), 0, y, 0, 'y', 32)));
  return g;
}
function arcGauge(R, r, pct, col, key) {
  const g = new THREE.Group(), sweep = Math.PI * 1.5, from = Math.PI * 1.25, a = sweep * Math.max(.02, pct);
  g.add(mesh(new THREE.CircleGeometry(R * 1.25, 48), M.plastic(0x0c0e12, .5), 0, 0, -.02));
  g.add(mesh(new THREE.TorusGeometry(R * 1.28, .05, 10, 64), chrome()));
  const tr = shell(new THREE.TorusGeometry(R, r, 12, 64, sweep), 1, .6, 2); tr.rotation.z = from - sweep; g.add(tr);
  const lq = mesh(new THREE.TorusGeometry(R, r * .72, 10, 64, a), M.liquid(col, { transmission: .35, emissiveIntensity: .5 }), 0, 0, 0, false); lq.rotation.z = from - a; g.add(slotted(key, lq));
  return g;
}

// 1 dry-ice cooler: an open insulated box, dry ice, fog spilling over the edge
export function dryIce(st, pct) {
  pct = F(pct); const g = new THREE.Group();
  g.add(box(2.4, 1.3, .9, M.plastic(0x16181d, .7), -.25, -.35, .45, .06));
  g.add(box(2.24, .08, .74, M.plastic(0x0a0b0e, .9), -.25, .29, .45));
  for (let i = 0; i < 16; i++) g.add(box(.26 + .12 * rnd(i), .16 + .08 * rnd(i + 1), .26, M.surf(0xe8f2ff, { emissive: 0xbfe0ff, emissiveIntensity: .25, roughness: .9 }), -1.15 + (i % 8) * .27, .3 + (i > 7 ? .08 : 0), .3 + (i > 7 ? .25 : 0)));
  fog(g, 14, i => ({ x: -.25 + (rnd(i) - .5) * 2.8, y: .3 + rnd(i + 3) * .8 - (i > 9 ? 1.0 : 0), z: .95, w: .9 + rnd(i + 5) * .8, h: .5 + rnd(i + 7) * .4 }));
  g.add(pulse(ICE, 3, 1.6, -.25, .3, .5, .45));
  const s = sight(1.5, .1, pct, LN2, 'cpu.temp'); s.position.set(1.35, -.05, .5); g.add(s);
  return g;
}
// 2 cryo dewar: stainless vacuum flask with a frosty neck, vapour plume and a gauge
export function dewar(st, pct) {
  pct = F(pct); const g = new THREE.Group();
  const prof = [V2(0, -1.2), V2(.78, -1.2), V2(.86, -1.1), V2(.86, .5), V2(.6, .85), V2(.28, .95), V2(.28, 1.15), V2(0, 1.15)];
  g.add(mesh(new THREE.LatheGeometry(prof, 64), steel(), -.35, 0, .6));
  frost(g, 70, i => { const a = rnd(i) * 6.28, y = .6 + rnd(i + 3) * .55; const r = y > .95 ? .3 : .3 + (.95 - y) * .9; return V3(-.35 + Math.cos(a) * r, y, .6 + Math.sin(a) * r); });
  fog(g, 9, i => ({ x: -.35 + (rnd(i) - .5) * .8, y: 1.3 + i * .14, z: .9, w: .6 + i * .12, h: .5 + i * .08 }), 3, 0xe6f2ff, .25);
  g.add(pulse(ICE, 1.6, 1.4, -.35, 1.1, .9, .5));
  const ga = arcGauge(.32, .04, pct, LN2, 'cpu.temp'); ga.position.set(.9, .1, .62); g.add(ga);
  g.add(cyl(.05, .5, chrome(), .55, .1, .62, 'x', 16));
  return g;
}
// 3 cascade phase-change: frosted evaporator head, foam hoses, compressor with a fan
export function cascade(st, pct, speed) {
  pct = F(pct); const g = new THREE.Group();
  g.add(box(1.5, 1.5, .05, pcb(), -.75, .15, .03, .03));
  g.add(cyl(.38, .6, copper(), -.75, .15, .36, 'z', 48));
  frost(g, 80, i => { const a = rnd(i) * 6.28, r = .38 + rnd(i + 2) * .06; return V3(-.75 + Math.cos(a) * r, .15 + Math.sin(a) * r, .1 + rnd(i + 4) * .55); });
  g.add(pulse(ICE, 1.7, 1.7, -.75, .15, .7, .55));
  [[-.55, .95], [-.95, .95]].forEach(([x, y], k) => { const c = new THREE.CatmullRomCurve3([V3(x, .2, .6), V3(x, .9, .9), V3(.4 + k * .2, 1.0, .6), V3(.7 + k * .2, .6, .4)]); g.add(mesh(new THREE.TubeGeometry(c, 40, .09, 14, false), M.plastic(0x101114, .85))); });
  g.add(box(1.3, 1.5, .8, M.metal(0x2c3037, .35), 1.0, -.25, .4, .06));
  const f = fan(st, .48, speed, COL.fan, 0); f.position.set(1.0, -.3, .82); g.add(f);
  const s = sight(.9, .07, pct, LN2, 'cpu.temp'); s.position.set(1.0, .9, .6); s.rotation.z = Math.PI / 2; g.add(s);
  return g;
}
// 4 LN2 pour: a jug tips nitrogen into the pot, fog cascades down
export function ln2Pour(st, pct) {
  pct = F(pct); const g = new THREE.Group();
  g.add(mesh(new THREE.CylinderGeometry(.55, .55, 1.6, 64, 1, true), copper(), -.2, -.3, .5));
  const top = mesh(new THREE.CircleGeometry(.53, 48), M.surf(0xcfe6ff, { emissive: 0x9fd0ff, emissiveIntensity: .6, roughness: .1 }), -.2, .5, .5); top.rotation.x = -Math.PI / 2; g.add(top);
  frost(g, 50, i => { const a = rnd(i) * 6.28; return V3(-.2 + Math.cos(a) * .57, -1 + rnd(i + 3) * 1.5, .5 + Math.sin(a) * .57); });
  const jug = new THREE.Group(); jug.position.set(.75, 1.05, .5); jug.rotation.z = .75; g.add(jug);
  jug.add(mesh(new THREE.LatheGeometry([V2(0, -.35), V2(.3, -.35), V2(.32, .25), V2(.22, .38), V2(.24, .42), V2(0, .42)], 48), steel()));
  g.add(pulse(0xdff0ff, .14, .7, .38, .78, .7, .9));
  g.add(mesh(new THREE.CylinderGeometry(.03, .045, .6, 16), M.surf(0xe6f4ff, { emissive: 0xcfe8ff, emissiveIntensity: .9 }), .32, .78, .6));
  fog(g, 12, i => ({ x: -.2 + (rnd(i) - .5) * 1.8, y: .4 - rnd(i + 3) * 1.6, z: .95, w: .6 + rnd(i + 5) * .7, h: .4 + rnd(i + 7) * .4 }));
  const s = sight(1.3, .09, pct, LN2, 'cpu.temp'); s.position.set(-1.25, -.3, .5); g.add(s);
  g.add(box(1.4, .14, .9, M.plastic(0x18191e, .7), -.2, -1.17, .5, .02));
  return g;
}
// 5 cryo chamber: tall glass cylinder, fog swirling with the load, blue light ring
export function cryoChamber(st, pct) {
  pct = F(pct); const g = new THREE.Group(), H = 2.3, R = .72;
  g.add(cyl(R + .12, .22, gun(), 0, -H / 2 - .1, .6, 'y', 64), cyl(R + .12, .16, gun(), 0, H / 2 + .08, .6, 'y', 64));
  g.add(mesh(new THREE.TorusGeometry(R + .02, .025, 8, 72), M.led(LN2, 3.5), 0, -H / 2 + .02, .6).rotateX(Math.PI / 2));
  const lh = Math.max(.04, (H - .2) * pct * .45);
  g.add(slotted('cpu.temp', mesh(new THREE.CylinderGeometry(R * .94, R * .94, lh, 48), M.liquid(LN2, { transmission: .55, emissiveIntensity: .5 }), 0, -H / 2 + .06 + lh / 2, .6)));
  const swirl = new THREE.Group(); swirl.userData.role = 'rot'; swirl.position.set(-.02, 0, .6); g.add(swirl);
  for (let i = 0; i < 9; i++) { const a = i / 9 * 6.28; swirl.add(glow(0xe6f2ff, .7, .5, Math.cos(a) * .4, -.4 + (i % 3) * .5, Math.sin(a) * .4 + .3, .3)); }
  g.add(shell(new THREE.CylinderGeometry(R, R, H, 64, 1, true), 1.4, .6, 2.1)).children.at(-1).position.set(0, 0, .6);
  return g;
}
// 6 twin pots: CPU pot and GPU pot on a frosted board
export function twinPots(st, cpuPct, gpuPct) {
  const g = new THREE.Group();
  g.add(box(3.3, .9, .05, pcb(), 0, -.95, .03, .03));
  [[-.85, F(cpuPct), 'cpu.temp', COL.cpu], [.85, F(gpuPct), 'gpu.temp', COL.gpu]].forEach(([x, p, key, led], k) => {
    g.add(mesh(new THREE.CylinderGeometry(.46, .46, 1.5, 48, 1, true), copper(), x, -.05, .5));
    const top = mesh(new THREE.CircleGeometry(.44, 40), M.surf(0xcfe6ff, { emissive: 0x9fd0ff, emissiveIntensity: .55, roughness: .1 }), x, .7, .5); top.rotation.x = -Math.PI / 2; g.add(top);
    frost(g, 40, i => { const a = rnd(i + k * 50) * 6.28; return V3(x + Math.cos(a) * .48, -.8 + rnd(i + 3 + k * 50) * 1.4, .5 + Math.sin(a) * .48); }, k * 50);
    fog(g, 6, i => ({ x: x + (rnd(i + k * 9) - .5) * 1.0, y: .8 + i * .14, z: .9, w: .5 + i * .1, h: .4 + i * .08 }), k * 9);
    const s = sight(1.1, .065, p, LN2, key); s.position.set(x + (k ? .62 : -.62), -.1, .5); g.add(s);
    g.add(box(.6, .04, .02, M.led(led, 3), x, -.72, .5));
  });
  return g;
}
// 7 ice bath: glass tank with water, ice cubes and a copper coil
export function iceBath(st, pct) {
  pct = F(pct); const g = new THREE.Group(), W = 2.8, H = 1.8, D = .9;
  const lh = Math.max(.05, (H - .2) * (.35 + .6 * pct));
  g.add(slotted('cpu.temp', box(W - .12, lh, D - .12, M.liquid(0x9fdcff, { transmission: .9, emissiveIntensity: .06, attenuationDistance: 3, roughness: .05 }), 0, -H / 2 + .06 + lh / 2, .5, .02)));
  for (let i = 0; i < 12; i++) { const c = mesh(new THREE.BoxGeometry(.28, .28, .28), M.surf(0xeaf6ff, { emissive: 0xbfe6ff, emissiveIntensity: .25, roughness: .35, transparent: true, opacity: .85 }), -1.1 + (i % 6) * .44, -H / 2 + .25 + Math.floor(i / 6) * .34 + .1 * rnd(i), .4 + .2 * rnd(i + 1)); c.rotation.set(rnd(i) * 2, rnd(i + 2) * 2, 0); g.add(c); }
  const coil = []; for (let k = 0; k < 40; k++) { const a = k * .5; coil.push(V3(-1 + k * .05, -.1 + Math.sin(a) * .35, .5 + Math.cos(a) * .25)); }
  g.add(mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(coil), 200, .04, 10, false), copper()));
  frost(g, 40, i => V3(-W / 2 + rnd(i) * W, H / 2 - .02, .5 + (rnd(i + 3) - .5) * D), 70);
  g.add(shell(new RoundedBoxGeometry(W, H, D, 3, .05), 1.4, .55, 2.2)).children.at(-1).position.set(0, 0, .5);
  return g;
}
// 8 cryo tanks: three gas cylinders with pressure gauges, frosted valves, vapour
export function cryoTanks(st, cpuPct, gpuPct, ramPct) {
  const g = new THREE.Group();
  [[-1.1, F(cpuPct), 'cpu.temp', 0x2f7dff], [0, F(gpuPct), 'gpu.temp', 0x22e0b0], [1.1, F(ramPct), 'ram', 0xc8ced6]].forEach(([x, p, key, paint], k) => {
    g.add(mesh(new THREE.CapsuleGeometry(.4, 1.6, 10, 40), M.metal(paint, .4), x, -.25, .45));
    g.add(cyl(.12, .3, chrome(), x, 1.05, .45, 'y', 24), cyl(.2, .05, chrome(), x, 1.2, .45, 'y', 24));
    frost(g, 20, i => { const a = rnd(i + k * 30) * 6.28; return V3(x + Math.cos(a) * .14, 1.0 + rnd(i + 2 + k * 30) * .25, .45 + Math.sin(a) * .14); }, k * 30);
    fog(g, 4, i => ({ x: x + (rnd(i + k * 7) - .5) * .5, y: 1.4 + i * .16, z: .8, w: .45 + i * .1, h: .35 + i * .06 }), k * 7, 0xe6f2ff, .2);
    const ga = arcGauge(.22, .03, p, LN2, key); ga.position.set(x, .05, .9); g.add(ga);
  });
  return g;
}
