import { THREE, makeStage, M, COL, hex, rnd, mesh, box, cyl, glow, pcb, cfg, shell, F } from './kit.js';
import { tubeH, reservoir, fan, plate, gpuCard, cpuBlock, tank, ramSticks, radiator, rack, tower, distro, pumpHead, tubeRack, turbine } from './comp.js';
import { nixie, plasma, edison, helix, lava, flask } from './comp3.js';
import { orb, jar, cookpot, measuring, organ, bulbChain } from './comp4.js';
import * as C5 from './comp5.js';
import * as C6 from './comp6.js';
import * as C7 from './comp7.js';
import * as C8 from './comp8.js';
import * as C9 from './comp9.js';
import * as C10 from './comp10.js';
import * as C11 from './comp11.js';
import * as C12 from './comp12.js';
import * as C13 from './comp13.js';
import * as C14 from './comp14.js';

const T = (x, y, s, txt, o = {}) => `<text x="${x.toFixed(1)}" y="${y.toFixed(1)}" font-size="${s}" fill="${o.fill || '#eef3f8'}" font-family="${o.font || 'Space Grotesk'}" font-weight="${o.w || 700}" text-anchor="${o.a || 'middle'}" style="font-variant-numeric:tabular-nums;${o.halo ? 'paint-order:stroke;stroke:rgba(0,0,0,.55);stroke-width:' + (o.halo === 1 ? 5 : o.halo) + 'px;stroke-linejoin:round' : ''}" ${o.ls ? `letter-spacing="${o.ls}"` : ''}>${txt}</text>`;
const L = (x, y, s, txt, o = {}) => T(x, y, s, txt, Object.assign({ font: 'Inter', w: 500, fill: '#9fb0c2' }, o));
const svg = (w, h, s) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}">${s}</svg>`;

// ---------------------------------------------------------------- sidebars (380 x 1080)
function heroView(hero, dpr) { const st = sidebar(hero, dpr, { heroOnly: true }); st.overlay = () => { const p = st.parts(); return `<svg xmlns="http://www.w3.org/2000/svg" width="356" height="300"><g transform="translate(-12 -52)">${p.s}</g>${p.d}</svg>`; }; st.w = 356; st.h = 300; return st; }
export function sidebar(hero, dpr, o = {}) {
  cfg.ortho = 1; const W = 380, H = 1080, st = o.heroOnly ? makeStage(356, 300, dpr) : makeStage(W, H, dpr), sc = st.scene, p = 0.24, tp = Math.tan(p);
  const cam = new THREE.OrthographicCamera(-1.9, 1.9, 5.4 * Math.cos(p), -5.4 * Math.cos(p), 0.1, 60);
  cam.position.set(0, 20 * Math.sin(p), 20 * Math.cos(p)); cam.lookAt(0, 0, 0); if (o.heroOnly) cam.setViewOffset(380, 1080, 12, 52, 356, 300); cam.updateMatrixWorld(); st.camera = cam;
  const X = x => (x - 190) / 100, Y = (y, z = 0) => (540 - y) / 100 + z * tp;
  const key = new THREE.DirectionalLight(0xffffff, 2.4); key.position.set(-2.2, 5, 11); key.castShadow = true;
  Object.assign(key.shadow.camera, { left: -2.6, right: 2.6, top: 6.4, bottom: -6.4, near: 1, far: 30 }); key.shadow.mapSize.set(1536, 4096); key.shadow.bias = -0.0006; key.shadow.radius = 7; sc.add(key);
  sc.add(new THREE.HemisphereLight(0xbfd4ff, 0x0a0c10, 0.35));
  const wall = mesh(new THREE.PlaneGeometry(3.8, 10.8), M.plastic(0x050608, .8)); wall.castShadow = false; sc.add(wall);
  const PL = (y0, h) => sc.add(plate(3.56, h / 100, 0, Y(y0 + h / 2)));
  let s = `<image href="logo.png" x="12" y="9" width="30" height="30"/>` + T(50, 31, 16.5, 'NemeSIS Sentinel', { a: 'start', fill: '#e8b44a' }) + L(368, 31, 14, '21:47', { a: 'end' });
  const dyn = [];
  // ---- hero
  PL(52, 300);
  if (hero === 'res') {
    [[105, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [275, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach(d => {
      const R = .4, z = .64, r = reservoir(st, R, 1.72, d[1], d[2]); r.position.set(X(d[0]), Y(285, z), z); sc.add(r);
      sc.add(glow(d[2], 1.9, 2.6, X(d[0]), Y(210), .065, .22));
      const a = new THREE.Vector3(X(d[0]), Y(285, z) + r.userData.lvl * .5, z + R);
      dyn.push(() => { const q = st.px(a); return T(q[0], q[1] + 12, 34, d[4], { halo: 1 }); });
      s += L(d[0], 80, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + L(d[0], 344, 11.5, d[5]);
    });
  }
  if (hero === 'tank') {
    const bl = [{ kind: 'cpu', col: COL.cpu, heat: .62, act: .47 }, { kind: 'gpu', col: COL.gpu, heat: .71, act: .88 }, { kind: 'ram', col: COL.ram, heat: .3, act: .46 }, { kind: 'ssd', col: COL.c, heat: .25, act: .3 }];
    const tk = tank(st, 3.3, 2.12, .62, bl); tk.position.set(0, Y(316, 0), .06); sc.add(tk);
    const lab = [['CPU', '62°'], ['GPU', '71°'], ['RAM', '46%'], ['SSD', '41°']];
    bl.forEach((b, i) => { const x = 190 + (i - 1.5) * 75; s += L(x, 78, 12, lab[i][0], { fill: hex(b.col), w: 700, ls: 1 }); });
    dyn.push(() => bl.map((b, i) => { const q = st.px(new THREE.Vector3(tk.userData.anchors[i].x, tk.position.y + .52, .7)); return T(q[0], q[1], i < 2 ? 27 : 21, lab[i][1], { halo: 1 }); }).join(''));
    s += L(190, 344, 11.5, 'Ryzen 9 7950X · RTX 4080 · 32 GB · NVMe');
  }
  if (hero === 'blocks') {
    const c = cpuBlock(st, 1.46, .62, COL.cpu); c.position.set(X(88), Y(200, .1), .06); sc.add(c);
    const g = gpuCard(st, 1.9, 1.42, .71, COL.gpu); g.position.set(X(270), Y(200, .1), .08); sc.add(g);
    sc.add(glow(COL.cpu, 2, 2, X(92), Y(196), .065, .2), glow(COL.gpu, 2.6, 2, X(265), Y(196), .065, .2));
    s += L(88, 80, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(270, 80, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + L(88, 342, 11.5, 'Ryzen 9 7950X') + L(270, 342, 11.5, 'RTX 4080');
    s += T(88, 246, 30, '62°', { halo: 1 }) + T(262, 250, 30, '71°', { halo: 1 });
  }
  if (hero === 'rack') {
    const un = [{ kind: 'node', col: COL.cpu, pct: F(.47), slot: 'cpu.load' }, { kind: 'node', col: COL.gpu, pct: F(.88), slot: 'gpu.load' }, { kind: 'disk', pct: .3 }, { kind: 'switch', pct: .5 }];
    const rk = rack(st, 3.36, 2.38, .5, un); rk.position.set(0, Y(326, 0), .06); sc.add(rk);
    const lab = [['CPU', '62°', COL.cpu], ['GPU', '71°', COL.gpu]];
    dyn.push(() => lab.map((l, i) => { const a = rk.userData.anchors[i].clone().add(rk.position), q = st.px(a); return L(q[0] - 38, q[1] + 5, 12, l[0], { a: 'start', fill: hex(l[2]), w: 700 }) + T(q[0] + 38, q[1] + 8, 23, l[1], { a: 'end' }); }).join(''));
    s += L(190, 76, 11.5, 'Ryzen 9 7950X · RTX 4080 · 2 Disks · 2.5 Gbit/s');
  }
  if (hero === 'tower') {
    const TH = 2.38, tw = tower(st, 3.3, TH, .75, .62, .71); tw.position.set(0, Y(326, 0), .06); sc.add(tw);
    dyn.push(() => { const a = st.px(new THREE.Vector3(-3.3 * .17, tw.position.y + TH * .72, .5)), b = st.px(new THREE.Vector3(-3.3 * .2, tw.position.y + TH * .385, .6)), c = st.px(new THREE.Vector3(0, tw.position.y + TH * .1, .7)); return T(a[0], a[1] + 9, 21, '62°', { halo: 1 }) + T(b[0], b[1] + 8, 21, '71°', { halo: 1 }) + T(c[0], c[1] + 5, 13, 'NemeSIS', { fill: '#e8b44a', ls: 3 }); });
    s += L(190, 76, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'distro') {
    const dp = distro(st, 3.3, 2.3, [.62, .71], [COL.cpu, COL.gpu]); dp.position.set(0, Y(208, .1), .06); sc.add(dp);
    s += L(107, 80, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(273, 80, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(107, 232, 30, '62°', { halo: 1 }) + T(273, 228, 30, '71°', { halo: 1 }) + L(190, 345, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'pump') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach(d => { const ph = pumpHead(st, .78, d[1], d[2]); ph.position.set(X(d[0]), Y(192, .3), .06); sc.add(ph); sc.add(glow(d[2], 2.4, 2.4, X(d[0]), Y(186), .065, .25));
      dyn.push(() => { const q = st.px(new THREE.Vector3(X(d[0]), Y(192, .3), .6)); return T(q[0], q[1] + 12, 32, d[4], { halo: 1 }); });
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'tubes') {
    const vals = [['CPU', '62°', .62, COL.cpu], ['GPU', '71°', .71, COL.gpu], ['Load', '47%', .47, COL.load], ['RAM', '46%', .46, COL.ram], ['Power', '118W', .5, COL.power]];
    const sl = ['cpu.temp', 'gpu.temp', 'cpu.load', 'ram', 'cpu.power']; const tr = tubeRack(st, 3.1, 2.3, vals.map((v, i) => ({ pct: v[2], col: v[3], slot: sl[i] }))); tr.position.set(0, Y(312, .45), .45); sc.add(tr);
    vals.forEach((v, i) => { const x = 190 + (i - 2) * 62; s += L(x, 78, 11.5, v[0], { fill: hex(v[3]), w: 700, ls: .5 }) + T(x, 344, 15, v[1], {}); sc.add(glow(v[3], .9, 2.4, X(x), Y(210), .065, .2)); });
  }
  if (hero === 'turbines') {
    [[100, 5, COL.cpu, 'CPU', '62°', '1240 rpm'], [280, 8, COL.gpu, 'GPU', '71°', '1680 rpm']].forEach((d, k) => { const tb = turbine(st, .76, d[1], d[2], k); tb.position.set(X(d[0]), Y(196, .14), .14); sc.add(tb); sc.add(glow(d[2], 2.6, 2.6, X(d[0]), Y(196), .065, .25));
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0], 206, 21, d[4], { halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'nixie') {
    [[56, '6', 0], [134, '2', 1], [246, '7', 2], [324, '1', 3]].forEach(d => { const nx = nixie(st, d[1], 0xff7a2a, d[2]); nx.position.set(X(d[0]), Y(318, .45), .45); nx.scale.setScalar(1.48); sc.add(nx); });
    sc.add(box(1.7, .1, .9, M.black(.3), X(95), Y(322, .45), .45, .02), box(1.7, .1, .9, M.black(.3), X(285), Y(322, .45), .45, .02));
    s += L(95, 78, 12.5, 'CPU °C', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(285, 78, 12.5, 'GPU °C', { fill: hex(COL.gpu), w: 700, ls: 1 }) + L(95, 344, 11.5, 'Ryzen 9 7950X') + L(285, 344, 11.5, 'RTX 4080');
  }
  if (hero === 'plasma') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach(d => { const p = plasma(st, .72, d[1], d[2]); p.position.set(X(d[0]), Y(322, .6), .6); sc.add(p); sc.add(glow(d[2], 2.4, 2.6, X(d[0]), Y(190), .065, .22));
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0], 318, 20, d[4], { halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'edison') {
    [[100, .47, COL.cpu, 'CPU', '62°', 'Load 47 %'], [280, .88, COL.gpu, 'GPU', '71°', 'Load 88 %']].forEach((d, k) => { const e = edison(st, d[1], d[2], k); e.position.set(X(d[0]), Y(318, .5), .5); e.scale.setScalar(1.45); sc.add(e);
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0] + 52, 300, 24, d[4], { a: 'start', halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'helix') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach(d => { const h = helix(st, 2.25, .42, d[1], d[2]); h.position.set(X(d[0]), Y(326, .5), .5); sc.add(h);
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0], 212, 30, d[4], { halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'lava') {
    [[100, .62, 0xa01838, 0xffa030, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, 0x1838b0, 0x50e0ff, 'GPU', '71°', 'RTX 4080']].forEach((d, k) => { const l = lava(st, d[1], d[2], d[3], k); l.position.set(X(d[0]), Y(326, .4), .4); l.scale.setScalar(1.08); sc.add(l);
      s += L(d[0], 78, 12.5, d[4], { fill: hex(k ? COL.gpu : COL.cpu), w: 700, ls: 1 }) + T(d[0] + 46, 286, 24, d[5], { a: 'start', halo: 1 }) + L(d[0], 344, 11.5, d[6]); });
  }
  if (hero === 'flask') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X', .62], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080', .71]].forEach((d, k) => { const f = flask(st, d[1], d[2], d[6], k); f.position.set(X(d[0]), Y(324, .5), .5); f.scale.setScalar(1.3); sc.add(f);
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0], 262, 28, d[4], { halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'orbs') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach((d, k) => { const o = orb(st, .76, d[1], d[2], k); o.position.set(X(d[0]), Y(326, .6), .6); sc.add(o);
      dyn.push(() => { const q = st.px(new THREE.Vector3(X(d[0]), Y(324, .6) + o.userData.cy, 1.3)); return T(q[0], q[1] + 11, 30, d[4], { halo: 1 }); });
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'jars') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach((d, k) => { const j = jar(st, d[1], d[2], k); j.position.set(X(d[0]), Y(322, .5), .5); j.scale.setScalar(1.48); sc.add(j);
      dyn.push(() => { const q = st.px(new THREE.Vector3(X(d[0]), Y(322, .5) + .55 * 1.48, .5 + .47 * 1.48)); return T(q[0], q[1] + 9, 25, d[4], { fill: '#2a2116' }); });
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'pots') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach((d, k) => { const p = cookpot(st, d[1], d[2], d[1], k); p.position.set(X(d[0]), Y(312, .6), .6); p.scale.setScalar(1.28); sc.add(p);
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0], 270, 30, d[4], { halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'measure') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach((d, k) => { const m = measuring(st, d[1], d[2], k); m.position.set(X(d[0]), Y(326, .5), .5); m.scale.setScalar(.95); sc.add(m);
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0] + 58, 230, 26, d[4], { a: 'start', halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'organ') {
    const vals = [['CPU', '62°', .62, COL.cpu, 1.75], ['GPU', '71°', .71, COL.gpu, 1.9], ['Load', '47%', .47, COL.load, 1.5], ['GPU%', '88%', .88, COL.load, 1.68], ['RAM', '46%', .46, COL.ram, 1.32], ['VRAM', '59%', .59, COL.vram, 1.42], ['Power', '118W', .5, COL.power, 1.15]];
    const sl = ['cpu.temp', 'gpu.temp', 'cpu.load', 'gpu.load', 'ram', 'vram', 'cpu.power']; const og = organ(st, 3.3, vals.map((v, i) => ({ pct: v[2], col: v[3], h: v[4], slot: sl[i] }))); og.position.set(0, Y(322, .5), .5); sc.add(og);
    vals.forEach((v, i) => { const x = 190 + (i - 3) * 47.1; s += L(x, 78, 10.5, v[0], { fill: hex(v[3]), w: 700 }) + T(x, 344, 13, v[1], {}); });
  }
  if (hero === 'chain') {
    [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']].forEach((d, k) => { const c = bulbChain(st, 4, .26, d[1], d[2], k); c.position.set(X(d[0]), Y(328, .4), .4); c.scale.setScalar(.88); sc.add(c);
      s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + T(d[0] + 38, 230, 26, d[4], { a: 'start', halo: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }

  if (hero === 'mobo') {
    const mb = C12.mainboard(st, .62, .46); mb.position.set(0, Y(208, .02), .06); sc.add(mb);
    sc.add(glow(COL.cpu, 2.4, 2.4, X(160), Y(170), .065, .16));
    dyn.push(() => { const q = st.px(new THREE.Vector3(-.3, mb.position.y + .26, .5)); return T(q[0], q[1] + 11, 30, '62°', { halo: 1 }); });
    dyn.push(() => { const q = st.px(new THREE.Vector3(.76, mb.position.y + 1.18, .6)); return L(q[0] - 22, q[1] - 4, 12, 'RAM', { halo: 1, fill: hex(COL.ram), w: 700 }) + T(q[0] + 16, q[1] - 4, 15, '46%', { halo: 1 }); });
    dyn.push(() => { const q = st.px(new THREE.Vector3(-.32, mb.position.y - .5, .2)); return L(q[0] - 18, q[1] + 5, 12, 'GPU', { halo: 1, fill: hex(COL.gpu), w: 700 }) + T(q[0] + 16, q[1] + 5, 14, '71°', { halo: 1 }); });
    s += L(60, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'gpuglass') {
    const gc = C12.glassGpu(st, .88, COL.gpu); gc.position.set(0, Y(205, .1), .1); sc.add(gc);
    sc.add(glow(COL.gpu, 3.6, 2, 0, Y(205), .065, .22));
    dyn.push(() => { const q = st.px(new THREE.Vector3(0, gc.position.y + .02, .4)); return T(q[0], q[1] + 13, 40, '71°', { halo: 1 }); });
    s += L(190, 78, 12.5, 'GPU · Load 88 %', { fill: hex(COL.gpu), w: 700, ls: 1 }) + L(190, 346, 11.5, 'RTX 4080');
  }
  if (hero === 'ramliquid') {
    const rm = C12.liquidRam(st, [.46, .52, .41, .46], COL.ram); rm.position.set(0, Y(214, .1), .1); sc.add(rm);
    sc.add(glow(COL.ram, 3.2, 1.6, 0, Y(150), .065, .2));
    s += L(170, 78, 12.5, 'RAM', { fill: hex(COL.ram), w: 700, ls: 1 }) + T(208, 79, 15, '46%');
  }
  if (hero === 'hptower') {
    const tw = C12.heatpipeTower(st, .55, 4, COL.cpu); tw.position.set(X(186), Y(200, .3), .02); tw.scale.setScalar(.84); sc.add(tw);
    dyn.push(() => { const q = st.px(new THREE.Vector3(tw.position.x, tw.position.y + .04, .9)); return T(q[0], q[1] + 10, 28, '62°', { halo: 1 }); });
    s += L(190, 78, 12.5, 'CPU · Load 47 %', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }

  const head = (txt, col) => L(190, 78, 12.5, txt, { fill: hex(col), w: 700, ls: 1 });
  const at = (v, txt, size, o = {}) => () => { const q = st.px(v()); return T(q[0] + (o.dx || 0), q[1] + (o.dy || 0), size, txt, Object.assign({ halo: 1 }, o)); };
  if (hero === 'impeller') {
    const p = C13.pumpImpeller(st, .62, COL.cpu); p.position.set(X(186), Y(202, .2), .06); p.scale.setScalar(1.05); sc.add(p);
    dyn.push(at(() => new THREE.Vector3(p.position.x, p.position.y, .8), '62°', 30, { dy: 11 }));
    s += head('CPU · Load 47 %', COL.cpu) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'glassrad') {
    const r = C13.glassRadiator(st, .62, .71); r.position.set(0, Y(212, .2), .06); sc.add(r);
    s += L(100, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(280, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(100, 104, 22, '62°', { halo: 1 }) + T(280, 104, 22, '71°', { halo: 1 });
    s += L(100, 340, 11.5, '1240 rpm') + L(280, 340, 11.5, '1680 rpm');
  }
  if (hero === 'peltier') {
    const p = C13.peltier(st, .62, COL.cpu); p.position.set(X(178), Y(214, .3), .06); sc.add(p);
    s += head('CPU · Load 47 %', COL.cpu) + T(226, 176, 24, '62°', { halo: 1, fill: '#3a1a0a' }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'ln2') {
    const p = C13.ln2Pot(st, .62, 0x7cc8ff); p.position.set(X(200), Y(214, .5), .06); p.scale.setScalar(1.05); sc.add(p);
    s += head('CPU · Load 47 %', COL.cpu) + T(276, 128, 26, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'cpudie') {
    const d = C13.cpuDie(st); d.position.set(0, Y(208, .1), .06); sc.add(d);
    sc.add(glow(COL.cpu, 3.4, 2.4, 0, Y(208), .065, .18));
    s += head('CPU', COL.cpu) + T(190, 112, 26, '62°', { halo: 1 }) + L(190, 300, 12, 'Load 47 %') + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'liqfans') {
    const f = C13.liquidFans(st, .62, .71); f.position.set(0, Y(205, .3), .06); sc.add(f);
    s += L(104, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(276, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(104, 316, 22, '62°', { halo: 1 }) + T(276, 316, 22, '71°', { halo: 1 }) + L(104, 340, 11.5, '1240 rpm') + L(276, 340, 11.5, '1680 rpm');
  }
  if (hero === 'vapor') {
    const v = C13.vaporChamber(st, .62, COL.cpu); v.position.set(0, Y(200, .3), .06); sc.add(v);
    s += head('CPU · Load 47 %', COL.cpu) + T(190, 196, 30, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'caps') {
    const c = C13.capacitors(st, .5, COL.power); c.position.set(0, Y(214, .3), .06); sc.add(c);
    s += head('CPU POWER', COL.power) + T(190, 104, 24, '118W', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'gpuhbm') {
    const h = C13.gpuHbm(st, .59, COL.gpu); h.position.set(0, Y(206, .1), .06); sc.add(h);
    sc.add(glow(COL.gpu, 3, 2.4, 0, Y(206), .065, .2));
    s += head('GPU · Load 88 %', COL.gpu) + T(190, 112, 24, '71°', { halo: 1 }) + L(60, 300, 11, 'VRAM', { fill: hex(COL.vram), w: 700 }) + T(320, 301, 13, '59%', { halo: 1 }) + L(190, 346, 11.5, 'RTX 4080');
  }
  if (hero === 'chiller') {
    const c = C13.chiller(st, .62, COL.cpu); c.position.set(0, Y(206, .6), .06); sc.add(c);
    s += head('CPU · Load 47 %', COL.cpu) + T(285, 112, 24, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'phases') {
    const p = C13.powerPhases(st); p.position.set(0, Y(204, .1), .06); sc.add(p);
    s += head('CPU · Load 47 %', COL.cpu) + T(190, 266, 22, '118W', { halo: 1 }) + T(190, 112, 22, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'holofan') {
    const f = C13.holoFan(st); f.position.set(X(186), Y(204, .1), .06); sc.add(f);
    s += `<defs><filter id="hg" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="5"/></filter></defs><g filter="url(#hg)" opacity=".9">${T(186, 214, 58, '62°', { fill: '#ffb48a' })}</g>` + T(186, 214, 58, '62°', { fill: '#ffb48a' }) + L(186, 246, 13, 'Load 47 %', { fill: '#9fc4ff' }) + head('CPU', COL.cpu) + L(190, 346, 11.5, 'Ryzen 9 7950X');
  }
  if (hero === 'dekatron') {
    [[100, COL.cpu, 'CPU', '62°', '47%'], [280, COL.gpu, 'GPU', '71°', '88%']].forEach((d, k) => { const t = C13.dekatron(st, k, d[1]); t.position.set(X(d[0]), Y(196, .3), .06); t.scale.setScalar(.82); sc.add(t);
      s += L(d[0], 78, 12.5, d[2], { fill: hex(d[1]), w: 700, ls: 1 }) + T(d[0], 202, 24, d[3], { halo: 1, fill: '#ffb070' }) + T(d[0], 316, 16, d[4], { halo: 1 }); });
  }

  if (hero === 'dryice') { const o = C14.dryIce(st, .62); o.position.set(X(190), Y(214, .4), .06); sc.add(o); s += head('CPU · Load 47 %', COL.cpu) + T(320, 122, 24, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X'); }
  if (hero === 'cryodewar') { const o = C14.dewar(st, .62); o.position.set(X(190), Y(214, .4), .06); sc.add(o); s += head('CPU · Load 47 %', COL.cpu) + T(280, 262, 22, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X'); }
  if (hero === 'cascade') { const o = C14.cascade(st, .62, 5); o.position.set(X(186), Y(214, .4), .06); sc.add(o); s += head('CPU · Load 47 %', COL.cpu) + T(110, 300, 22, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X'); }
  if (hero === 'ln2pour') { const o = C14.ln2Pour(st, .62); o.position.set(X(196), Y(222, .4), .06); sc.add(o); s += head('CPU · Load 47 %', COL.cpu) + T(186, 300, 24, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X'); }
  if (hero === 'cryochamber') { const o = C14.cryoChamber(st, .62); o.position.set(X(184), Y(212, .4), .06); sc.add(o); s += head('CPU · Load 47 %', COL.cpu) + T(190, 200, 30, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X'); }
  if (hero === 'twinpots') { const o = C14.twinPots(st, .62, .71); o.position.set(0, Y(208, .4), .06); sc.add(o); s += L(100, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(280, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(100, 112, 22, '62°', { halo: 1 }) + T(280, 112, 22, '71°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X · RTX 4080'); }
  if (hero === 'icebath') { const o = C14.iceBath(st, .62); o.position.set(0, Y(214, .5), .06); sc.add(o); s += head('CPU · Load 47 %', COL.cpu) + T(190, 112, 24, '62°', { halo: 1 }) + L(190, 346, 11.5, 'Ryzen 9 7950X'); }
  if (hero === 'cryotanks') { const o = C14.cryoTanks(st, .62, .71, .46); o.position.set(0, Y(214, .4), .06); sc.add(o); s += L(80, 300, 12, 'CPU', { fill: hex(COL.cpu), w: 700 }) + T(80, 322, 16, '62°', { halo: 1 }) + L(190, 300, 12, 'GPU', { fill: hex(COL.gpu), w: 700 }) + T(190, 322, 16, '71°', { halo: 1 }) + L(300, 300, 12, 'RAM', { fill: hex(COL.ram), w: 700 }) + T(300, 322, 16, '46%', { halo: 1 }); }
  const PAIR = [[100, .62, COL.cpu, 'CPU', '62°', 'Ryzen 9 7950X'], [280, .71, COL.gpu, 'GPU', '71°', 'RTX 4080']];
  const pairH = (fn, o = {}) => PAIR.forEach((d, k) => { const z = o.z ?? .5, obj = fn(d, k); obj.position.set(X(d[0]), o.center ? Y(o.center, z) : Y(o.base ?? 326, z), z); if (o.scale) obj.scale.setScalar(o.scale); sc.add(obj);
    s += L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + (o.ny ? T(d[0] + (o.nx ?? 0), o.ny, o.ns ?? 28, d[4], { a: o.na ?? 'middle', halo: 1, fill: o.nfill }) : '') + (o.noName ? '' : L(d[0], 344, 11.5, d[5])); });
  if (hero === 'crystal') pairH((d, k) => C5.crystal(st, d[1], d[2], k), { scale: 1.12, ny: 236 });
  if (hero === 'hardline') {
    const rows = [['CPU', '62°', .62, COL.cpu, 'cpu.temp'], ['GPU', '71°', .71, COL.gpu, 'gpu.temp'], ['Load', '47%', .47, COL.load, 'cpu.load'], ['RAM', '46%', .46, COL.ram, 'ram']];
    const h = C5.hardline(st, rows.map(r => ({ pct: r[2], col: r[3], slot: r[4] })), 2.2); h.position.set(0, Y(118, .3), .3); sc.add(h);
    rows.forEach((r, i) => { const y = 118 + i * 52 + 5; s += L(28, y, 13, r[0], { a: 'start', fill: hex(r[3]), w: 700 }) + T(352, y + 2, 20, r[1], { a: 'end' }); });
    s += L(190, 344, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'edgelit') {
    PAIR.forEach((d, k) => { const e = C5.edgelit(st, d[2]); e.position.set(X(d[0]), Y(322, .3), .3); e.scale.setScalar(1.05); sc.add(e); });
    s += `<defs><filter id="eg" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="5"/></filter></defs>`;
    PAIR.forEach(d => { const c = d[2] === COL.cpu ? '#ffb48a' : '#9fc4ff'; s += `<g filter="url(#eg)" opacity=".9">${T(d[0], 222, 46, d[4], { fill: c })}</g>` + T(d[0], 222, 46, d[4], { fill: c }) + L(d[0], 248, 11, d[3] + ' · Load ' + (d[3] === 'CPU' ? '47' : '88') + ' %', { fill: c }) + L(d[0], 78, 12.5, d[3], { fill: hex(d[2]), w: 700, ls: 1 }) + L(d[0], 344, 11.5, d[5]); });
  }
  if (hero === 'flowmeter') pairH((d, k) => C5.flowmeter(st, .58, k ? .88 : .47, d[2], k), { center: 196, z: .3, ny: 300, ns: 24 });
  if (hero === 'roundflask') pairH((d, k) => C5.roundflask(st, d[1], d[2], k), { scale: 1.12, ny: 262 });
  if (hero === 'hexprism') pairH((d, k) => C5.hexprism(st, d[1], d[2], k), { scale: 1.1, ny: 214 });
  if (hero === 'v8') {
    const v = C5.v8(st, .62, .71, .6); v.position.set(0, Y(326, .5), .5); v.scale.setScalar(1.0); sc.add(v);
    s += L(100, 78, 12.5, 'CPU bank', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(280, 78, 12.5, 'GPU bank', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(104, 312, 22, '62°', { halo: 1 }) + T(276, 312, 22, '71°', { halo: 1 }) + L(190, 344, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'leaf') pairH((d, k) => C5.leaf(st, d[1], d[2], k), { scale: 1.08, ny: 262 });
  if (hero === 'lake') pairH((d, k) => C5.lake(st, d[1], d[2], k), { scale: 1.12, base: 300, ny: 324, ns: 22, noName: true });
  if (hero === 'vase') pairH((d, k) => C5.vase(st, d[1], d[2], k ? 0x5aa0ff : 0xff7a3d, k), { scale: 1.08, ny: 296 });
  if (hero === 'drop') pairH((d, k) => C5.drop(st, d[1], d[2], k), { scale: 1.1, ny: 270 });
  if (hero === 'bottle') pairH((d, k) => C5.bottle(st, d[1], d[2], k), { scale: 1.02, ny: 276, ns: 22, nfill: '#2a2116' });
  if (hero === 'capsulepro') pairH((d, k) => C5.capsulePro(st, d[1], d[2], k), { scale: 1.05, ny: 214 });
  if (hero === 'utube') pairH((d, k) => C5.utube(st, d[1], d[2], k), { scale: .95, base: 336, ny: 318, ns: 22, noName: true });
  if (hero === 'doublewall') {
    const dw = C5.doublewall(st, .62, .71); dw.position.set(0, Y(326, .8), .8); dw.scale.setScalar(.98); sc.add(dw);
    s += L(100, 78, 12.5, 'CPU · inside', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(280, 78, 12.5, 'GPU · outside', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(190, 232, 32, '62°', { halo: 1 }) + T(300, 150, 26, '71°', { halo: 1 }) + L(190, 344, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'helixpair') {
    const hp = C5.helixPair(st, .62, .71, 2.3, .55); hp.position.set(0, Y(330, .6), .6); sc.add(hp);
    s += L(80, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(300, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(80, 118, 28, '62°', { halo: 1 }) + T(300, 118, 28, '71°', { halo: 1 }) + L(190, 344, 11.5, 'Ryzen 9 7950X · RTX 4080');
  }
  if (hero === 'ampoule') pairH((d, k) => C5.ampoule(st, d[1], d[2], k), { scale: 1.0, ny: 252 });
  if (hero === 'liquidlight') pairH((d, k) => C5.liquidLight(st, d[1], d[2], k), { scale: 1.0, ny: 218 });
  if (hero === 'floating') pairH((d, k) => C5.floating(st, d[1], d[2], k), { scale: .98, ny: 220, nx: 44, na: 'start' });
  if (hero === 'radiatorglass') pairH((d, k) => C5.radiatorGlass(st, d[1], d[2], k), { scale: 1.0, base: 336, ny: 112, ns: 22, noName: true });
  if (hero === 'vu') pairH((d, k) => C6.vuMeter(st, d[1], d[2], k), { base: 262, z: .3, scale: 1.12, ny: 306, ns: 28, noName: true });
  if (hero === 'turntable') pairH((d, k) => C6.turntable(st, k ? .88 : .47, d[2], k), { scale: 1.08, base: 250, z: .9, ny: 314, ns: 26, noName: true });
  if (hero === 'faders') { const rows = [['CPU', '62°', .62, COL.cpu, 'cpu.temp'], ['GPU', '71°', .71, COL.gpu, 'gpu.temp'], ['Load', '47%', .47, COL.load, 'cpu.load'], ['GPU%', '88%', .88, COL.load, 'gpu.load'], ['RAM', '46%', .46, COL.ram, 'ram'], ['VRAM', '59%', .59, COL.vram, 'vram'], ['Power', '118W', .5, COL.power, 'cpu.power']];
    const f = C6.faders(st, rows.map(r => ({ pct: r[2], col: r[3], slot: r[4] }))); f.position.set(0, Y(330, .3), .3); sc.add(f);
    rows.forEach((r, i) => { const x = 190 + (i - 3) * 45.7; s += L(x, 78, 10.5, r[0], { fill: hex(r[3]), w: 700 }) + T(x, 344, 13, r[1], {}); }); }
  if (hero === 'speaker') pairH((d, k) => C6.speaker(st, k ? .88 : .47, d[2], k), { scale: 1.08, base: 326, z: .4, ny: 314, ns: 22, noName: true });
  if (hero === 'reactor') pairH((d, k) => C6.reactor(st, d[1], d[2], k), { center: 196, z: .3, ny: 208, ns: 26 });
  if (hero === 'battery') pairH((d, k) => C6.battery(st, d[1], d[2], k), { scale: 1.08, ny: 160 });
  if (hero === 'city') { const c = C6.city(st, [42, 61, 35, 78, 50, 22, 66, 40, 31, 57, 48, 70, 25, 44, 59, 38]); c.position.set(0, Y(318, .7), .7); sc.add(c);
    s += `<defs><filter id="ng" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4"/></filter></defs>` + [['CPU 62°', 100, '#ff3d8a'], ['GPU 71°', 280, '#2fe3ff']].map(([t, x, c]) => `<g filter="url(#ng)">${T(x, 112, 30, t, { fill: c })}</g>` + T(x, 112, 30, t, { fill: c })).join('') + L(190, 344, 11.5, 'Ryzen 9 7950X · 16 cores · RTX 4080'); }
  if (hero === 'rocket') pairH((d, k) => C6.rocket(st, d[1], k ? .88 : .47, d[2], k), { scale: 1.1, base: 310, ny: 208, nx: 40, na: 'start' });
  if (hero === 'dial') pairH((d, k) => C6.dial(st, d[1], d[2], k), { center: 196, z: .3, ny: 250, ns: 30 });
  if (hero === 'hourglass') pairH((d, k) => C6.hourglass(st, d[1], d[2], k), { scale: 1.08, ny: 156 });
  if (hero === 'aquarium') pairH((d, k) => C6.aquarium(st, d[1], k ? .88 : .47, d[2], k), { scale: 1.08, base: 300, ny: 326, ns: 22, noName: true });
  if (hero === 'crystals') pairH((d, k) => C6.crystals(st, d[1], d[2], k), { scale: 1.2, base: 300, ny: 320, ns: 24, noName: true });
  const one = (o, y = 326, z = .3, sc0 = 1) => { o.position.set(0, Y(y, z), z); o.scale.setScalar(sc0); sc.add(o); return o; };
  const names = L(190, 344, 11.5, 'Ryzen 9 7950X · RTX 4080');
  if (hero === 'cockpit') { one(C7.cockpit(st, .62, .71), 330, .3, .98); s += L(105, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(275, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(105, 268, 18, '62°', { fill: '#ffb070' }) + T(275, 268, 18, '71°', { fill: '#9fc4ff' }) + names; }
  if (hero === 'glasscard') { pairH((d, k) => C6 && C7.glassCard(st, d[1], d[2], k), { base: 316, z: .3, scale: 1.0, ny: 226, ns: 32 }); }
  if (hero === 'planet') { one(C7.planetHud(st, .62, .71), 316, .9, 1.0); s += L(70, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(310, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(70, 106, 26, '62°', { halo: 1 }) + T(310, 106, 26, '71°', { halo: 1 }) + names; }
  if (hero === 'synthwave') { const rows = [['CPU', '62°', .62, 0xff2dd4], ['GPU', '71°', .71, 0x2fe3ff], ['Load', '47%', .47, 0xffe14d], ['RAM', '46%', .46, 0xff6a3d], ['Power', '118W', .5, 0xa46bff]];
    one(C7.synthwave(st, rows.map(r => ({ pct: r[2], col: r[3] }))), 300, .6, 1.0); s += `<defs><filter id="sw" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="3"/></filter></defs>` + rows.map((r, i) => { const x = 190 + (i - 2) * 66; return `<g filter="url(#sw)">${T(x, 336, 17, r[1], { fill: hex(r[3]) })}</g>` + T(x, 336, 17, r[1], { fill: hex(r[3]) }) + L(x, 78, 11, r[0], { fill: hex(r[3]), w: 700 }); }).join(''); }
  if (hero === 'wood') { one(C7.woodDials(st, .62, .71), 318, .3, .98); s += L(105, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(275, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(105, 250, 20, '62°', { fill: '#2a1c0c' }) + T(275, 250, 20, '71°', { fill: '#2a1c0c' }) + names; }
  if (hero === 'circuit') { one(C7.circuit(st, .62, .71, .6), 318, .2, 1.0); s += L(152, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(228, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(152, 227, 22, '62°', { halo: 1 }) + T(228, 227, 22, '71°', { halo: 1 }) + names; }
  if (hero === 'military') { one(C7.military(st, .62, .71), 326, .3, 1.0); s += L(120, 78, 12.5, 'CPU', { fill: hex(COL.cpu), w: 700, ls: 1 }) + L(260, 78, 12.5, 'GPU', { fill: hex(COL.gpu), w: 700, ls: 1 }) + T(120, 112, 24, '62°', { fill: '#e6dcb4', font: 'Space Grotesk' }) + T(260, 112, 24, '71°', { fill: '#e6dcb4' }) + names; }
  if (hero === 'sunmoon') { one(C7.sunMoon(st, .62, .71), 322, .6, 1.0); s += L(80, 300, 12.5, 'CPU · Sonne', { fill: hex(COL.cpu), w: 700 }) + L(300, 300, 12.5, 'GPU · Mond', { fill: '#9fc4ff', w: 700 }) + T(80, 324, 22, '62°', { halo: 1 }) + T(300, 324, 22, '71°', { halo: 1 }); }
  if (hero === 'galileo') pairH((d, k) => C8.galileo(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'bubblecol') pairH((d, k) => C8.bubbleColumn(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1 });
  if (hero === 'level') { const rows = [['CPU', '62°', .62, COL.cpu, 'cpu.temp'], ['GPU', '71°', .71, COL.gpu, 'gpu.temp'], ['Load', '47%', .47, COL.load, 'cpu.load']]; one(C8.spiritLevel(st, rows.map(r => ({ pct: r[2], col: r[3], slot: r[4] }))), 296, .3, 1.0);
    rows.forEach((r, i) => { const y = 117 + i * 60; s += L(58, y, 11.5, r[0], { a: 'start', fill: hex(r[3]), w: 700 }) + T(322, y + 1, 14, r[1], { a: 'end' }); }); s += names; }
  if (hero === 'vortex') pairH((d, k) => C8.vortex(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 200, ns: 22, noName: 1, scale: .95 });
  if (hero === 'condenser') pairH((d, k) => C8.condenser(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1 });
  if (hero === 'drip') pairH((d, k) => C8.dripTimer(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1 });
  if (hero === 'cutcrystal') pairH((d, k) => C8.cutCrystal(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: .95 });
  if (hero === 'ice') pairH((d, k) => C8.iceCylinder(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1 });
  if (hero === 'centrifuge') pairH((d, k) => C9.centrifuge(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: .95 });
  if (hero === 'heatpipe') pairH((d, k) => C9.heatpipe(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: .95 });
  if (hero === 'still') pairH((d, k) => C9.still(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.05 });
  if (hero === 'planet3d') pairH((d, k) => C9.planet3d(st, d[1], k ? .88 : .47, d[2], k), { base: 325, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'snowglobe') pairH((d, k) => C9.snowglobe(st, d[1], k ? .88 : .47, d[2], k), { base: 325, ny: 345, ns: 22, noName: 1, scale: 1.05 });
  if (hero === 'funnel') pairH((d, k) => C9.funnel(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'waterwheel') pairH((d, k) => C9.waterwheel(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'coolingtower') pairH((d, k) => C9.coolingtower(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: .95 });
  if (hero === 'siphon') pairH((d, k) => C10.siphon(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.05 });
  if (hero === 'watertower') pairH((d, k) => C10.watertower(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 0.95 });
  if (hero === 'gearpump') pairH((d, k) => C10.gearpump(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 0.95 });
  if (hero === 'peristaltic') pairH((d, k) => C10.peristaltic(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 0.95 });
  if (hero === 'rainbox') pairH((d, k) => C10.rainbox(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 0.95 });
  if (hero === 'dewar') pairH((d, k) => C10.dewar(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'hydraulic') pairH((d, k) => C10.hydraulic(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 0.95 });
  if (hero === 'fountain') pairH((d, k) => C10.fountain(st, d[1], k ? .88 : .47, d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cycaged') pairH((d, k) => C11.caged(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cyhorizontal') pairH((d, k) => C11.horizontal(st, d[1], d[2], k), { base: 300, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cystacked') pairH((d, k) => C11.stacked(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cyfloatgauge') pairH((d, k) => C11.floatgauge(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: .95 });
  if (hero === 'cydrum') pairH((d, k) => C11.drum(st, d[1], d[2], k), { base: 320, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cyetched') pairH((d, k) => C11.etched(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cynested') pairH((d, k) => C11.nested(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  if (hero === 'cyfluted') pairH((d, k) => C11.fluted(st, d[1], d[2], k), { base: 330, ny: 345, ns: 22, noName: 1, scale: 1.0 });
  // ---- rows
  if (!o.heroOnly) {
  const row = (y, lab, val, unit, pct, col, sp = 1) => { const t = tubeH(st, 1.54, .066, pct, col, sp); t.position.set(X(108), Y(y, .17), .17); sc.add(t); s += L(28, y + 4.5, 12.5, lab, { a: 'start', fill: '#cfd8e2' }) + T(332, y + 6, 16, val, { a: 'end' }) + L(364, y + 6, 10.5, unit, { a: 'end' }); };
  PL(360, 170); s += L(28, 384, 11.5, 'CPU', { a: 'start', fill: hex(COL.cpu), w: 700, ls: 1 });
  row(404, 'Load', '47', '%', .47, COL.load); row(432, 'Clock', '4.82', 'GHz', .8, COL.clock, 1.4); row(460, 'Power', '118', 'W', .5, COL.power);
  const cores = [42, 61, 35, 78, 50, 22, 66, 40, 31, 57, 48, 70, 25, 44, 59, 38], vg = new THREE.CapsuleGeometry(.07, .26, 6, 14), lm = M.liquid(COL.cpu);
  cores.forEach((c, i) => { const x = X(36 + i * 20.5), z = .13; const v = shell(vg, 1, .5, 2.2); v.position.set(x, Y(499, z), z); sc.add(v); const lh = .32 * c / 100; sc.add(mesh(new THREE.CapsuleGeometry(.046, Math.max(.01, lh - .04), 4, 10), lm, x, Y(499, z) - .16 + lh / 2, z)); });
  PL(538, 178); s += L(28, 562, 11.5, 'GPU', { a: 'start', fill: hex(COL.gpu), w: 700, ls: 1 });
  row(584, 'Hotspot', '84', '°C', .76, COL.hot); row(612, 'Load', '88', '%', .88, COL.load, 1.6); row(640, 'Clock', '2610', 'MHz', .87, COL.clock, 1.4); row(668, 'Power', '284', 'W', .89, COL.power, 1.5); row(696, 'VRAM', '9.4', 'GB', .59, COL.vram);
  PL(724, 120); s += L(28, 746, 11.5, 'FANS', { a: 'start', fill: hex(COL.fan), w: 700, ls: 1 });
  [[1240, 'CPU', 5, COL.fan], [2810, 'Pump', 11, COL.power], [860, 'Sys 1', 3.4, COL.load], [0, 'Sys 2', 0, COL.clock]].forEach((f, k) => { const cx = 52 + k * 62, z = .14, fn = fan(st, .215, f[2], f[3], k); fn.position.set(X(cx), Y(786, z), z); sc.add(fn); s += T(cx, 826, 12, f[0], { w: 600 }) + L(cx, 838, 10, f[1]); });
  s += T(352, 792, 24, '48°', { a: 'end' }) + L(352, 810, 10.5, 'iGPU', { a: 'end' });
  PL(852, 50); s += L(28, 881.5, 11.5, 'RAM', { a: 'start', fill: hex(COL.ram), w: 700, ls: 1 }) + T(318, 883, 16, '14.7', { a: 'end' }) + L(364, 883, 10.5, '/ 32 GB', { a: 'end' });
  { const t = tubeH(st, 1.75, .07, .46, COL.ram); t.position.set(X(72), Y(877, .17), .17); sc.add(t); }
  PL(910, 100);
  [[41, 'C:', .58, COL.c, 'R 212 MB/s'], [36, 'D:', .81, COL.d, 'idle']].forEach((d, k) => { const cx = 54 + k * 176, z = .3, r = reservoir(st, .2, .62, d[2], d[3], { baseH: .1, bubbles: 5 }); r.position.set(X(cx), Y(992, z), z); sc.add(r); s += T(cx + 36, 948, 15.5, d[1] + ' ' + d[0] + '°', { a: 'start', fill: hex(d[3]) }) + L(cx + 36, 968, 11.5, d[4], { a: 'start', fill: '#cfd8e2' }) + L(cx + 36, 986, 10.5, Math.round(d[2] * 100) + '% used', { a: 'start' }); });
  PL(1018, 54);
  [['DL', 1035, .62, COL.dl, '48.2 MB/s', 3], ['UP', 1057, .3, COL.up, '3.1 MB/s', 1.5]].forEach(d => { const t = tubeH(st, 1.7, .055, d[2], d[3], d[5]); t.position.set(X(60), Y(d[1], .15), .15); sc.add(t); s += L(28, d[1] + 4.5, 11.5, d[0], { a: 'start', fill: hex(d[3]), w: 700 }) + T(364, d[1] + 5.5, 14.5, d[4], { a: 'end' }); });
  }
  st.finish(cam, [0.22, 0.45, 1.0]);
  st.overlay = () => svg(W, H, s + dyn.map(f => f()).join(''));
  st.parts = () => ({ s, d: dyn.map(f => f()).join('') });
  return st;
}

// ---------------------------------------------------------------- tiles (720 x 560)
function tile(kind, dpr) {
  const W = 720, H = 560, st = makeStage(W, H, dpr), sc = st.scene;
  const cam = new THREE.PerspectiveCamera(26, W / H, 0.1, 100);
  const key = new THREE.DirectionalLight(0xffffff, 2.6); key.position.set(-4, 7, 6); key.castShadow = true;
  Object.assign(key.shadow.camera, { left: -4, right: 4, top: 4, bottom: -4, near: 1, far: 30 }); key.shadow.mapSize.set(2048, 2048); key.shadow.bias = -0.0006; key.shadow.radius = 6; sc.add(key);
  sc.add(new THREE.HemisphereLight(0xbfd4ff, 0x0a0c10, 0.3));
  const floor = mesh(new THREE.PlaneGeometry(60, 60), new THREE.MeshStandardMaterial({ color: 0x0b0e12, roughness: .32, metalness: .4 })); floor.rotation.x = -Math.PI / 2; floor.castShadow = false; sc.add(floor);
  const fglow = (col, x, z, w = 2.4) => { const g = glow(col, w, w, x, .004, z, .5); g.rotation.x = -Math.PI / 2; sc.add(g); };
  let look = [0, 1, 0], pos = [2.6, 2.3, 7.4], title = '', desc = '', dyn = [];
  const num = (v, txt, size = 44, o = {}) => dyn.push(() => { const q = st.px(v); return T(q[0], q[1] + size * .35, size, txt, Object.assign({ halo: 6 }, o)); });
  const lab = (v, txt, col) => dyn.push(() => { const q = st.px(v); return L(q[0], q[1], 17, txt, { fill: hex(col), w: 700, ls: 1.5 }); });
  if (kind === 'res') {
    title = 'Crystal Reservoirs'; desc = 'dickes Glas, Pumpe, LED-Ring';
    [[-0.95, .62, COL.cpu, 'CPU', '62°'], [0.95, .71, COL.gpu, 'GPU', '71°']].forEach(d => { const r = reservoir(st, .52, 2.1, d[1], d[2], { baseH: .34 }); r.position.set(d[0], .34, 0); sc.add(r); fglow(d[2], d[0], .2, 3); num(new THREE.Vector3(d[0], .34 + r.userData.lvl * .5, .52), d[4]); lab(new THREE.Vector3(d[0], 2.78, 0), d[3], d[2]); });
    look = [0, 1.28, 0]; pos = [2.0, 2.5, 7.6];
  }
  if (kind === 'tank') {
    title = 'Immersion Tank'; desc = 'Server-Karten im Kühlbad, Blasen = Hitze';
    const bl = [{ kind: 'cpu', col: COL.cpu, heat: .62, act: .47 }, { kind: 'gpu', col: COL.gpu, heat: .71, act: .88 }, { kind: 'ram', col: COL.ram, heat: .3, act: .46 }, { kind: 'ssd', col: COL.c, heat: .25, act: .3 }];
    const tk = tank(st, 3.9, 2.25, 1.0, bl); tk.position.set(0, 0, -.5); sc.add(tk); fglow(0x22e0b0, 0, .3, 5);
    const lb = [['CPU', '62°'], ['GPU', '71°'], ['RAM', '46%'], ['SSD', '41°']];
    bl.forEach((b, i) => { const a = tk.userData.anchors[i]; lab(new THREE.Vector3(a.x, 2.5, 0), lb[i][0], b.col); num(new THREE.Vector3(a.x, .5, .5), lb[i][1], 34); });
    look = [0, 1.2, 0]; pos = [2.3, 2.6, 8.6];
  }
  if (kind === 'gpu') {
    title = 'GPU Waterblock'; desc = 'Acryl + Nickel, RGB-Kante';
    const g = gpuCard(st, 3.6, 1.9, .71, COL.gpu); g.position.set(0, 1.12, 0); sc.add(g); fglow(COL.gpu, 0, .4, 5);
    num(new THREE.Vector3(-.25, .85, .3), '71°', 58); look = [0, 1.08, 0]; pos = [2.4, 2.0, 7.2];
  }
  if (kind === 'cpu') {
    title = 'CPU Water Chamber'; desc = 'Kühlblock auf dem Mainboard';
    const mb = new THREE.Group(); mb.position.set(0, 1.35, -.1); sc.add(mb);
    mb.add(box(3.9, 2.7, .05, pcb(), 0, 0, -.03));
    mb.add(box(.5, 1.5, .3, M.black(.35), -1.55, .35, .14, .03), box(1.7, .42, .3, M.black(.35), -.3, 1.08, .14, .03));
    for (let i = 0; i < 9; i++) mb.add(box(.42, .03, .34, M.metal(0x6d7680, .35), -1.55, -.3 + i * .16, .15));
    for (let i = 0; i < 4; i++) { mb.add(box(.09, 2.0, .12, M.plastic(0x101318, .4), 1.25 + i * .16, .05, .05)); }
    const c = cpuBlock(st, 1.5, .62, COL.cpu); c.position.set(-.3, -.05, 0); mb.add(c);
    const t1 = tubeH(st, 1.15, .1, 1, COL.cpu, 2); t1.rotation.z = Math.PI / 2; t1.position.set(-.6, .3, .46); mb.add(t1);
    const t2 = tubeH(st, 1.75, .1, 1, COL.gpu, 2); t2.position.set(.02, -.35, .46); mb.add(t2);
    fglow(COL.cpu, -.3, .4, 4.4); num(new THREE.Vector3(-.28, 1.02, .38), '62°', 46); look = [0, 1.3, 0]; pos = [2.7, 2.2, 7.6];
  }
  if (kind === 'ram') {
    title = 'Liquid RAM'; desc = 'Glasröhren auf den Riegeln = Belegung';
    sc.add(box(4.4, .05, 1.5, pcb(), 0, .03, 0));
    const r = ramSticks(st, 3.6, 1.7, [.46, .52, .4, .46], COL.ram); r.position.set(0, .06, 0); r.rotation.y = 0; sc.add(r); fglow(COL.ram, 0, .5, 5);
    num(new THREE.Vector3(0, .72, .1), '14.7 / 32 GB', 34); look = [.12, .9, 0]; pos = [1.5, 2.0, 6.7];
  }
  if (kind === 'rad') {
    title = 'Radiator 360'; desc = 'Lüfter drehen mit echter Drehzahl';
    const r = radiator(st, 4.2, 1.45, [5, 8, 3.4], [COL.fan, COL.power, COL.load]); r.position.set(0, .78, 0); sc.add(r);
    fglow(COL.fan, -1.4, .4, 2.6); fglow(COL.power, 0, .4, 2.6); fglow(COL.load, 1.4, .4, 2.6);
    ['1240', '2810', '860'].forEach((v, i) => num(new THREE.Vector3(-1.4 + i * 1.4, 1.72, .1), v + ' rpm', 22));
    look = [0, .9, 0]; pos = [2.2, 2.0, 7.4];
  }
  cam.position.set(...pos); cam.lookAt(...look); cam.updateMatrixWorld();
  st.finish(cam, [0.28, 0.5, 1.0]);
  const s0 = T(26, H - 22, 22, title, { a: 'start', w: 600 }) + L(W - 26, H - 22, 15, desc, { a: 'end' });
  st.overlay = () => svg(W, H, s0 + dyn.map(f => f()).join(''));
  return st;
}

const q = new URLSearchParams(location.search), name = q.get('s') || 'sb-res', dpr = +(q.get('dpr') || 2);
if (!q.get('bake')) {
const st = name.startsWith('sb-') ? sidebar(name.slice(3), dpr) : name.startsWith('hb-') ? heroView(name.slice(3), dpr) : tile(name, dpr);
if (q.get('motion')) { // drafts only: extra motion (the app animates rotors, bars and pulses itself)
  const fogs = [], rots = [], pulses = [], bars = {};
  st.scene.traverse(o => { const u = o.userData; if (u.fog) fogs.push([o, o.position.clone(), o.material.opacity, rnd(fogs.length * 7)]); if (u.role === 'rot') rots.push(o); if (u.role === 'pulse') pulses.push([o, o.material.opacity]); if (u.role === 'bar') (bars[u.slot] = bars[u.slot] || []).push(o); });
  Object.values(bars).forEach(l => l.sort((a, b) => a.getWorldPosition(new THREE.Vector3()).x - b.getWorldPosition(new THREE.Vector3()).x));
  st.ups.push(t => {
    fogs.forEach(([o, p0, op, ph], i) => { const k = (t * .22 + ph) % 1; o.position.set(p0.x + Math.sin(t * .7 + i) * .18, p0.y + (k - .3) * .9, p0.z); o.material.opacity = op * 1.3 * Math.sin(k * Math.PI); o.scale.setScalar(.8 + k * .6); });
    rots.forEach((o, i) => o.rotation.z = -t * (2.2 + i * .4));
    pulses.forEach(([o, op], i) => o.material.opacity = op * (.55 + .45 * Math.sin(t * 2.6 + i)));
    Object.values(bars).forEach((l, j) => { const f = .5 + .45 * Math.sin(t * 1.1 + j); l.forEach((o, i) => o.visible = (i + .5) / l.length < f); });
  });
}
document.body.style.width = st.w + 'px'; document.body.style.height = st.h + 'px';
window.draw = t => { st.render(t); document.getElementById('ov').innerHTML = st.overlay(); return true; };
document.fonts.ready.then(() => { window.draw(1.3); window.ready = true; });
}
