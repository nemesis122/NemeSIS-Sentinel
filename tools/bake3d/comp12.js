// Round 12: real hardware, built like the real thing (mainboard, GPU with glass backplate, liquid RAM, heat-pipe tower).
import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { cpuBlock, fan } from './comp.js';
const V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const gun = () => M.metal(0x2a2e35, .34), alu = () => M.metal(0xb9c1ca, .3), chrome = () => M.metal(0xdfe4ea, .14), copper = () => M.metal(0xd8834f, .22), gold = () => M.metal(0xd9b45a, .3);

// matte black board with fine traces, vias and silkscreen labels
let boardTex = null;
function board(w, h) {
  if (!boardTex) {
    const c = document.createElement('canvas'); c.width = 1024; c.height = 800; const g = c.getContext('2d');
    g.fillStyle = '#0b0c0f'; g.fillRect(0, 0, 1024, 800);
    g.lineWidth = 1.4;
    for (let i = 0; i < 260; i++) { g.strokeStyle = `rgba(${60 + rnd(i) * 40 | 0},${64 + rnd(i + 1) * 40 | 0},${72 + rnd(i + 2) * 40 | 0},.35)`; let x = rnd(i * 3) * 1024, y = rnd(i * 7) * 800; g.beginPath(); g.moveTo(x, y); for (let k = 0; k < 5; k++) { const d = 15 + rnd(i * 11 + k) * 90; if (k % 2) y += rnd(i + k) > .5 ? d : -d; else x += rnd(i * 2 + k) > .5 ? d : -d; g.lineTo(x, y); } g.stroke(); }
    for (let i = 0; i < 600; i++) { g.fillStyle = rnd(i * 13) > .8 ? 'rgba(217,180,90,.55)' : 'rgba(90,96,108,.5)'; g.beginPath(); g.arc(rnd(i * 5 + 1) * 1024, rnd(i * 9 + 2) * 800, 1.6, 0, 7); g.fill(); }
    g.fillStyle = 'rgba(230,232,236,.55)'; g.font = '600 15px Inter, sans-serif';
    [['DIMM_A1', 690, 90], ['DIMM_A2', 745, 90], ['DIMM_B1', 800, 90], ['DIMM_B2', 855, 90], ['PCIE_X16_1', 330, 498], ['PCIE_X16_2', 330, 668], ['M.2_1', 520, 580], ['CPU_FAN', 610, 40], ['ATX_24P', 950, 330], ['CHA_FAN1', 930, 760], ['BIOS', 120, 760], ['AUDIO', 60, 640]].forEach(([t, x, y]) => g.fillText(t, x, y));
    g.strokeStyle = 'rgba(230,232,236,.35)'; g.lineWidth = 2; g.strokeRect(250, 120, 330, 330);
    [[30, 30], [994, 30], [30, 770], [994, 770], [560, 30], [560, 770]].forEach(([x, y]) => { g.fillStyle = '#c9a24a'; g.beginPath(); g.arc(x, y, 14, 0, 7); g.fill(); g.fillStyle = '#050506'; g.beginPath(); g.arc(x, y, 8, 0, 7); g.fill(); });
    boardTex = new THREE.CanvasTexture(c); boardTex.colorSpace = THREE.SRGBColorSpace; boardTex.anisotropy = 8;
  }
  return box(w, h, .04, new THREE.MeshStandardMaterial({ map: boardTex, metalness: .25, roughness: .62 }), 0, 0, .02);
}
// finned heatsink block (gunmetal with grooves and a chamfered top)
function heatsink(w, h, d, x, y, z, vertical = false, mat = gun()) {
  const g = new THREE.Group(); g.position.set(x, y, z);
  g.add(box(w, h, d * .7, mat, 0, 0, d * .35, .02));
  const n = Math.round((vertical ? h : w) / .05), fin = new THREE.InstancedMesh(new THREE.BoxGeometry(vertical ? w * .96 : .022, vertical ? .022 : h * .96, d * .3), mat, n), o = new THREE.Object3D();
  for (let i = 0; i < n; i++) { if (vertical) o.position.set(0, -h / 2 + (i + .5) * h / n, d * .82); else o.position.set(-w / 2 + (i + .5) * w / n, 0, d * .82); o.updateMatrix(); fin.setMatrixAt(i, o.matrix); }
  fin.castShadow = true; g.add(fin);
  return g;
}
const rgbLeds = [];
function rgbBar(st, w, h, d, x, y, z, phase = 0, vertical = false) {
  const l = box(w, h, d, M.led(0xffffff, 3.2), x, y, z); const c = new THREE.Color();
  st.ups.push(t => { c.setHSL((t * .07 + phase) % 1, 1, .55); l.material.emissive.copy(c); }); return l;
}

// ---------------------------------------------------------------- 1 mainboard
export function mainboard(st, cpuPct, ramPct) {
  const g = new THREE.Group(), W = 3.4, H = 2.66;
  g.add(board(W, H));
  // I/O shroud with lit logo stripe
  const io = box(.56, 1.22, .42, M.metal(0x1d2026, .3), -W / 2 + .36, .62, .25, .04); g.add(io);
  g.add(rgbBar(st, .03, 1.0, .03, -W / 2 + .62, .62, .38, 0));
  // VRM heatsinks (L shape) + chokes + capacitors
  g.add(heatsink(1.42, .34, .36, -.32, 1.02, .04), heatsink(.36, 1.12, .36, -1.02, .26, .04, true));
  for (let i = 0; i < 10; i++) g.add(cyl(.045, .1, M.metal(0x9aa3ad, .25), -.95 + i * .13, .76, .09, 'z', 16));
  // CPU water block on the socket
  const cb = cpuBlock(st, .92, cpuPct, COL.cpu); cb.position.set(-.3, .26, .04); g.add(cb);
  // 4 DIMMs with RGB tops
  for (let i = 0; i < 4; i++) {
    const x = .52 + i * .16; g.add(box(.08, 1.36, .05, M.plastic(0x15181e, .5), x, .36, .06));
    g.add(box(.06, 1.24, .42, M.metal(0x30353d, .28), x, .36, .27, .01), box(.064, .5, .43, M.metal(0xc8ced6, .2), x, .55, .27, .01));
    g.add(rgbBar(st, .062, 1.2, .06, x, .36, .5, i * .08));
  }
  // 24-pin + fan headers
  g.add(box(.16, .62, .16, M.plastic(0x101216, .6), W / 2 - .14, .2, .1, .01));
  // PCIe slots with steel armour
  [-.36, -.92].forEach((y, i) => { g.add(box(2.1, .1, .11, M.plastic(0x0c0e12, .5), -.32, y, .07), box(2.12, .12, .05, chrome(), -.32, y, .14, .01)); });
  // M.2 heatsinks
  g.add(heatsink(1.4, .3, .14, -.4, -.64, .04, false, M.metal(0x3a3f48, .3)));
  g.add(heatsink(1.4, .26, .14, -.4, -1.17, .04, false, M.metal(0x3a3f48, .3)));
  // chipset heatsink with a glowing ring
  g.add(box(.7, .7, .18, M.metal(0x23272e, .3), 1.1, -.78, .1, .05));
  const ring = mesh(new THREE.TorusGeometry(.2, .018, 8, 48), M.led(COL.load, 3), 1.1, -.78, .2, false); g.add(ring);
  st.ups.push(t => ring.material.emissiveIntensity = 2.2 + Math.sin(t * 2) * .9);
  // SATA ports and audio caps
  for (let i = 0; i < 4; i++) g.add(box(.1, .14, .12, M.plastic(0x0c0e12, .5), W / 2 - .12, -.5 - i * .17, .07));
  for (let i = 0; i < 5; i++) g.add(cyl(.05, .1, M.metal(0xc8a24a, .3), -1.48 + (i % 3) * .13, -.95 - Math.floor(i / 3) * .14, .08, 'z', 16));
  // RGB edge strip
  g.add(rgbBar(st, .03, 1.5, .02, W / 2 - .02, -.2, .06, .3));
  return g;
}

// ---------------------------------------------------------------- 2 GPU with glass backplate and coolant channel
export function glassGpu(st, pct, col) {
  pct = F(pct); const g = new THREE.Group(), W = 3.3, H = 1.5;
  g.add(box(W, H, .05, M.metal(0x15171c, .4), 0, 0, .025, .04));
  g.add(box(.06, H * 1.08, .5, M.metal(0xb9c0c8, .3), -W / 2 - .03, 0, .2));
  for (let i = 0; i < 14; i++) g.add(box(.08, .08, .02, gold(), -W * .3 + i * .1, -H / 2 - .03, 0));
  // serpentine channel
  const pts = []; const rows = 4, x0 = -W / 2 + .3, x1 = W / 2 - .3;
  for (let r = 0; r < rows; r++) { const y = H / 2 - .26 - r * (H - .52) / (rows - 1); if (r % 2 === 0) { pts.push(V3(x0, y, .12), V3(x1, y, .12)); } else { pts.push(V3(x1, y, .12), V3(x0, y, .12)); } }
  const path = new THREE.CurvePath(); for (let i = 0; i < pts.length - 1; i++) path.add(new THREE.LineCurve3(pts[i], pts[i + 1]));
  const pts2 = path.getSpacedPoints(400); const curve = new THREE.CatmullRomCurve3(pts2, false, 'catmullrom', .02);
  const fillPts = pts2.slice(0, Math.max(4, Math.round(pts2.length * Math.max(.02, pct))));
  const lq = new THREE.Group(); lq.userData.slot = 'gpu.temp'; g.add(lq);
  lq.add(mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(fillPts, false, 'catmullrom', .02), Math.max(8, fillPts.length * 2), .085, 16, false), M.liquid(col, { transmission: .5, emissiveIntensity: .35, thickness: .2 })));
  const tube = shell(new THREE.TubeGeometry(curve, 600, .11, 16, false), 1.1, .55, 2.2); g.add(tube);
  const n = 40, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), n), d = new THREE.Object3D(); g.add(bub);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const u = (t * (.03 + .09 * pct) + i / n) % 1, p = curve.getPointAt(u); d.position.set(p.x, p.y, p.z + .02); d.scale.setScalar(.018 + .012 * rnd(i)); d.updateMatrix(); bub.setMatrixAt(i, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
  [pts[0], pts[pts.length - 1]].forEach(p => g.add(cyl(.12, .14, chrome(), p.x, p.y, .2, 'z'), cyl(.075, .142, M.black(), p.x, p.y, .202, 'z')));
  // glass backplate
  const gl = shell(new RoundedBoxGeometry(W - .1, H - .1, .05, 3, .03), 1.5, .5, 2.4); gl.position.set(0, 0, .26); g.add(gl);
  [[-1, -1], [1, -1], [-1, 1], [1, 1]].forEach(c => g.add(cyl(.035, .06, chrome(), c[0] * (W / 2 - .1), c[1] * (H / 2 - .1), .27, 'z', 14)));
  g.add(rgbBar(st, W - .3, .035, .05, 0, H / 2 + .02, .14, 0));
  return g;
}

// ---------------------------------------------------------------- 3 RAM sticks with liquid glass tops
export function liquidRam(st, pcts, col) {
  const g = new THREE.Group();
  pcts.forEach((p, i) => {
    p = F(p); const x = (i - (pcts.length - 1) / 2) * .62, s = new THREE.Group(); s.position.x = x; g.add(s);
    s.add(box(.5, 2.2, .04, M.plastic(0x0e2418, .55), 0, 0, .02));
    for (let k = 0; k < 4; k++) s.add(box(.36, .2, .05, M.plastic(0x111318, .4), 0, -.62 + k * .26, .05));
    for (let k = 0; k < 9; k++) s.add(box(.035, .09, .03, gold(), -.2 + k * .05, -1.07, .02));
    s.add(box(.54, 1.0, .18, M.metal(0x2a2f37, .3), 0, -.4, .1, .02), box(.56, .14, .19, chrome(), 0, .12, .1, .01));
    // glass chamber
    const ch = .86, cy = .62, lh = Math.max(.03, (ch - .08) * p);
    const lq = new THREE.Group(); lq.userData.slot = 'ram'; s.add(lq);
    lq.add(box(.42, lh, .14, M.liquid(col, { transmission: .6, emissiveIntensity: .3, thickness: .15 }), 0, cy - ch / 2 + .04 + lh / 2, .12, .02));
    const sh = shell(new RoundedBoxGeometry(.5, ch, .2, 3, .05), 1.4, .6, 2.1); sh.position.set(0, cy, .12); s.add(sh);
    const nb = 6, bub = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 8, 6), M.bubble(), nb), d = new THREE.Object3D(); s.add(bub);
    st.ups.push(t => { for (let b = 0; b < nb; b++) { const u = (t * (.15 + rnd(b + i * 9) * .2) + rnd(b * 3 + i)) % 1; d.position.set((rnd(b * 7 + i) - .5) * .32, cy - ch / 2 + .06 + u * lh, .12); d.scale.setScalar(.014 + .01 * rnd(b * 5)); d.updateMatrix(); bub.setMatrixAt(b, d.matrix); } bub.instanceMatrix.needsUpdate = true; });
    s.add(rgbBar(st, .5, .06, .16, 0, cy + ch / 2 + .04, .12, i * .1));
  });
  return g;
}

// ---------------------------------------------------------------- 4 heat-pipe tower cooler
export function heatpipeTower(st, temp01, speed, col) {
  const g = new THREE.Group(), W = 2.3, H = 2.4;
  // copper base + mounting
  g.add(box(1.0, .2, .5, copper(), 0, -H / 2 - .1, .3, .03), box(1.4, .08, .6, gun(), 0, -H / 2 - .24, .3, .02));
  // heat pipes: U bends from the base up into the fins, tips poking out on top
  for (let i = 0; i < 4; i++) {
    const x = -.45 + i * .3, c = new THREE.CatmullRomCurve3([V3(x - .05, -H / 2 - .08, .3), V3(x, -H / 2 + .2, .3), V3(x, H / 2 + .12, .3)]);
    g.add(mesh(new THREE.TubeGeometry(c, 40, .06, 14, false), copper()));
    g.add(cyl(.06, .03, chrome(), x, H / 2 + .13, .3, 'y', 14));
  }
  // fin stack
  const n = 46, fin = new THREE.InstancedMesh(new THREE.BoxGeometry(W, .014, .9), alu(), n), o = new THREE.Object3D();
  for (let i = 0; i < n; i++) { o.position.set(0, -H / 2 + .25 + i * (H - .3) / n, .3); o.updateMatrix(); fin.setMatrixAt(i, o.matrix); } fin.castShadow = true; g.add(fin);
  g.add(box(W + .04, .08, .94, M.metal(0x1c1f25, .3), 0, H / 2 + .02, .3, .02));
  g.add(rgbBar(st, W - .2, .03, .02, 0, H / 2 + .02, .78, 0));
  // fan on the front
  const f = fan(st, .9, speed, 0x4dc8ff, 0); f.position.set(0, .05, .82); g.add(f);
  // heat glow at the base
  const hg = glow(0xff6a2a, 2.2, 1.0, 0, -H / 2, .6, .55); hg.userData.role = 'pulse'; g.add(hg);
  return g;
}
