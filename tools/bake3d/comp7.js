import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const metal = (c = 0xd4d9df, r = .22) => M.metal(c, r);
function tex(w, h, draw, rep) { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; if (rep) { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(...rep); } return t; }
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false });
function noise(x, w, h, base, amt, n = 6000, seed = 1) { x.fillStyle = base; x.fillRect(0, 0, w, h); for (let i = 0; i < n; i++) { const v = rnd(i * 7 + seed) * amt; x.fillStyle = `rgba(${v > amt / 2 ? 255 : 0},${v > amt / 2 ? 255 : 0},${v > amt / 2 ? 255 : 0},${.04 + rnd(i + seed) * .06})`; x.fillRect(rnd(i * 3 + seed) * w, rnd(i * 5 + seed) * h, 1 + rnd(i) * 3, 1 + rnd(i * 9) * 3); } }
function gaugeFace(col, style) { return tex(512, 512, (x, w) => { const c = w / 2;
  if (style === 'wood') { const g = x.createRadialGradient(c, c * .8, 20, c, c, 256); g.addColorStop(0, '#fbf3dc'); g.addColorStop(1, '#e6d6ae'); x.fillStyle = g; } else { x.fillStyle = '#121417'; } x.fillRect(0, 0, w, w);
  const ink = style === 'wood' ? '#2a1c0c' : '#e8edf2';
  for (let i = 0; i <= 50; i++) { const a = Math.PI * .75 + i / 50 * Math.PI * 1.5, r0 = 228, r1 = i % 5 ? 212 : 190; x.strokeStyle = i > 40 ? '#c62a1c' : ink; x.lineWidth = i % 5 ? 3 : 7; x.beginPath(); x.moveTo(c + Math.cos(a) * r0, c + Math.sin(a) * r0); x.lineTo(c + Math.cos(a) * r1, c + Math.sin(a) * r1); x.stroke(); if (i % 10 === 0) { x.fillStyle = ink; x.font = (style === 'wood' ? 'italic 700 ' : '700 ') + '40px ' + (style === 'wood' ? 'serif' : 'Space Grotesk'); x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(i * 2, c + Math.cos(a) * 155, c + Math.sin(a) * 155); } }
  x.strokeStyle = '#c62a1c'; x.lineWidth = 10; x.beginPath(); x.arc(c, c, 236, Math.PI * .75 + Math.PI * 1.2, Math.PI * 2.25); x.stroke();
  x.fillStyle = style === 'wood' ? '#6b4a2b' : '#9fb0c2'; x.font = (style === 'wood' ? 'italic 600 34px serif' : '600 30px Inter'); x.textAlign = 'center'; x.fillText(style === 'wood' ? 'Celsius' : '°C', c, c + 110);
  if (style === 'wood') { x.font = '600 26px serif'; x.fillText('NemeSIS', c, c - 80); } }); }
function needle(st, g, R, pct, z, col, k) { const nd = new THREE.Group(); nd.position.z = z; nd.userData.role = 'needle'; g.add(nd); nd.add(box(.028, R * .86, .012, col, 0, R * .36, 0), cyl(.06, .04, metal(0x9aa3ad, .2), 0, 0, 0, 'z')); st.ups.push(t => nd.rotation.z = -(F(pct) * 1.5 - .75) * Math.PI + Math.sin(t * 6 + k) * .008); return nd; }

// 1 industrial cockpit: riveted steel, heavy gauges, cables, warning lamp
export function cockpit(st, cpu, gpu) {
  const g = new THREE.Group(), steelT = tex(512, 512, (x, w, h) => { noise(x, w, h, '#4a5058', 60, 9000, 3); for (let i = 0; i < 30; i++) { x.strokeStyle = 'rgba(255,255,255,.05)'; x.beginPath(); x.moveTo(0, i * 17 + rnd(i) * 6); x.lineTo(w, i * 17 + rnd(i * 3) * 6); x.stroke(); } }, [2, 1]);
  const steel = new THREE.MeshStandardMaterial({ map: steelT, metalness: .75, roughness: .45 });
  g.add(box(3.4, 2.2, .14, steel, 0, 1.1, -.08, .03));
  for (let i = 0; i < 12; i++) { const x = -1.6 + (i % 6) * .64, y = i < 6 ? .1 : 2.1; g.add(cyl(.045, .03, metal(0xb9c0c8, .3), x, y, .0, 'z', 10)); }
  const haz = tex(256, 32, (x, w, h) => { for (let i = -2; i < 18; i++) { x.fillStyle = i % 2 ? '#111' : '#f4c430'; x.beginPath(); x.moveTo(i * 18, h); x.lineTo(i * 18 + 18, h); x.lineTo(i * 18 + 34, 0); x.lineTo(i * 18 + 16, 0); x.fill(); } });
  g.add(mesh(new THREE.PlaneGeometry(3.2, .12), new THREE.MeshStandardMaterial({ map: haz, roughness: .6 }), 0, .26, .0, false));
  [[-.85, cpu, COL.cpu], [.85, gpu, COL.gpu]].forEach(([x, p, col], k) => { const gg = new THREE.Group(); gg.position.set(x, 1.22, .02); g.add(gg); const R = .62;
    gg.add(cyl(R + .16, .2, metal(0x2a2f36, .4), 0, 0, 0, 'z', 48)); for (let i = 0; i < 8; i++) { const a = i / 8 * 6.28; gg.add(cyl(.035, .04, metal(0xb9c0c8, .3), Math.cos(a) * (R + .1), Math.sin(a) * (R + .1), .11, 'z', 10)); }
    gg.add(mesh(new THREE.CircleGeometry(R, 56), new THREE.MeshStandardMaterial({ map: gaugeFace(col, 'dark'), emissive: 0xffffff, emissiveMap: gaugeFace(col, 'dark'), emissiveIntensity: .25, roughness: .6 }), 0, 0, .1, false));
    needle(st, gg, R, p, .12, M.led(0xff4020, 2), k);
    gg.add(shell(new THREE.CylinderGeometry(R, R, .02, 48).rotateX(Math.PI / 2).translate(0, 0, .14), 1.5, .3, 3));
    });
  const cab = (pts, c) => g.add(mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts.map(p => V3(...p))), 40, .045, 8), new THREE.MeshStandardMaterial({ color: c, roughness: .5 })));
  cab([[-1.65, 1.8, .05], [-1.4, 2.0, .15], [-.2, 2.05, .15], [.2, 1.95, .1]], 0x1b1f25); cab([[1.65, .5, .05], [1.4, .45, .15], [.4, .4, .15], [-.1, .5, .1]], 0x8a2020);
  const lamp = mesh(new THREE.SphereGeometry(.09, 20, 12, 0, 6.28, 0, 1.6), M.led(0xff3030, 3), 0, 1.9, .02, false); g.add(lamp); g.add(cyl(.11, .05, metal(0x2a2f36, .3), 0, 1.9, .0, 'z'));
  st.ups.push(t => lamp.material.emissiveIntensity = Math.sin(t * 4) > 0 ? 4 : .4);
  return g;
}
// 2 frosted glass cards (iOS-style) over colour blobs, progress rings
export function glassCard(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  [[-.35, .35, col, .9], [.4, -.3, k ? 0xa46bff : 0xffc53d, .7], [.2, .5, k ? 0x2fe39b : 0xff4d8a, .5]].forEach(([x, y, c, s], i) => { const b = mesh(new THREE.SphereGeometry(s * .5, 32, 20), hot(c, 1.2), x, 1.0 + y, -.35, false); g.add(b); st.ups.push(t => { b.position.x = x + Math.sin(t * .5 + i * 2 + k) * .12; b.position.y = 1.0 + y + Math.cos(t * .4 + i) * .1; }); });
  g.add(mesh(new RoundedBoxGeometry(1.5, 1.8, .08, 6, .16), new THREE.MeshPhysicalMaterial({ color: 0xffffff, transmission: 1, roughness: .42, thickness: .6, ior: 1.45, envMapIntensity: .6 }), 0, 1.0, 0, false));
  g.add(shell(new RoundedBoxGeometry(1.5, 1.8, .08, 6, .16).translate(0, 1.0, 0), .8, .7, 1.8));
  const R = .5; g.add(mesh(new THREE.TorusGeometry(R, .05, 12, 80), new THREE.MeshPhysicalMaterial({ color: 0xffffff, transparent: true, opacity: .18, roughness: .3 }), 0, 1.1, .07));
  const arc = mesh(new THREE.TorusGeometry(R, .055, 12, 80, Math.PI * 2 * Math.max(.02, pct)), hot(col, 1.6), 0, 1.1, .08, false); arc.rotation.z = Math.PI / 2; arc.scale.x = -1; g.add(arc);
  g.add(mesh(new THREE.SphereGeometry(.07, 16, 10), hot(0xffffff, 1.4), Math.cos(Math.PI / 2 + Math.PI * 2 * pct) * -R * -1, 1.1 + Math.sin(Math.PI / 2 + Math.PI * 2 * pct) * R, .1, false));
  return g;
}
// 3 sci-fi planet HUD: rotating planet, orbit rings with value markers
export function planetHud(st, cpu, gpu) {
  const g = new THREE.Group(), earth = tex(1024, 512, (x, w, h) => { const o = x.createLinearGradient(0, 0, 0, h); o.addColorStop(0, '#0b2a55'); o.addColorStop(.5, '#0e4a8a'); o.addColorStop(1, '#0b2a55'); x.fillStyle = o; x.fillRect(0, 0, w, h);
    for (let i = 0; i < 40; i++) { const cx = rnd(i * 3) * w, cy = h * (.2 + rnd(i * 5) * .6), r = 20 + rnd(i * 7) * 70; x.fillStyle = `rgba(${40 + rnd(i) * 40 | 0},${110 + rnd(i * 2) * 60 | 0},${60 + rnd(i * 4) * 30 | 0},.9)`; x.beginPath(); for (let a = 0; a < 6.3; a += .3) { const rr = r * (.6 + rnd(i * 13 + a * 10) * .6); x.lineTo(cx + Math.cos(a) * rr * 1.6, cy + Math.sin(a) * rr); } x.fill(); }
    x.fillStyle = 'rgba(255,255,255,.85)'; x.fillRect(0, 0, w, 26); x.fillRect(0, h - 26, w, 26); for (let i = 0; i < 300; i++) { x.fillStyle = 'rgba(255,255,255,.35)'; x.beginPath(); x.ellipse(rnd(i) * w, rnd(i * 3) * h, 30 + rnd(i * 5) * 60, 4 + rnd(i * 7) * 6, 0, 0, 6.3); x.fill(); } });
  const P = .72, pl = mesh(new THREE.SphereGeometry(P, 64, 40), new THREE.MeshStandardMaterial({ map: earth, roughness: .7, emissive: 0x0a2a55, emissiveIntensity: .2 }), 0, 1.15, 0); g.add(pl); st.ups.push(t => pl.rotation.y = t * .25);
  g.add(mesh(new THREE.SphereGeometry(P * 1.06, 48, 32), new THREE.MeshBasicMaterial({ color: new THREE.Color(0x3fa0ff).multiplyScalar(.6), transparent: true, opacity: .35, blending: THREE.AdditiveBlending, side: THREE.BackSide, depthWrite: false }), 0, 1.15, 0, false));
  g.add(glow(0x3fa0ff, 2.6, 2.6, 0, 1.15, -.5, .4));
  [[1.05, cpu, COL.cpu, .25], [1.32, gpu, COL.gpu, -.2]].forEach(([r, p, c, tilt], k) => { const rg = new THREE.Group(); rg.position.y = 1.15; rg.rotation.x = 1.25; rg.rotation.y = tilt; g.add(rg);
    rg.add(mesh(new THREE.TorusGeometry(r, .008, 6, 128), new THREE.MeshBasicMaterial({ color: c, transparent: true, opacity: .35, toneMapped: false }), 0, 0, 0, false));
    rg.add(mesh(new THREE.TorusGeometry(r, .016, 6, 128, Math.PI * 2 * F(p)), hot(c, 1.8), 0, 0, 0, false));
    const mk = mesh(new THREE.SphereGeometry(.05, 16, 10), hot(c, 2.4), Math.cos(Math.PI * 2 * F(p)) * r, Math.sin(Math.PI * 2 * F(p)) * r, 0, false); rg.add(mk); });
  const hudT = tex(512, 512, (x, w) => { const c = w / 2; x.strokeStyle = 'rgba(120,200,255,.55)'; x.lineWidth = 2; for (let i = 0; i < 4; i++) { x.beginPath(); x.arc(c, c, 236, i * 1.57 + .2, i * 1.57 + 1.2); x.stroke(); } for (let i = 0; i < 72; i++) { const a = i / 72 * 6.28, r0 = 246, r1 = i % 6 ? 252 : 236; x.beginPath(); x.moveTo(c + Math.cos(a) * r0, c + Math.sin(a) * r0); x.lineTo(c + Math.cos(a) * r1, c + Math.sin(a) * r1); x.stroke(); } });
  const hud = mesh(new THREE.PlaneGeometry(2.9, 2.9), new THREE.MeshBasicMaterial({ map: hudT, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false }), 0, 1.15, .8, false); g.add(hud); st.ups.push(t => hud.rotation.z = -t * .1);
  return g;
}
// 4 80s neon synthwave: sunset, neon grid, neon pillars
export function synthwave(st, vals) {
  const g = new THREE.Group(), sun = tex(512, 512, (x, w) => { const gr = x.createLinearGradient(0, 0, 0, w); gr.addColorStop(0, '#ffe14d'); gr.addColorStop(.55, '#ff6a3d'); gr.addColorStop(1, '#ff2d8a'); x.fillStyle = gr; x.beginPath(); x.arc(256, 256, 250, 0, 6.3); x.fill(); x.globalCompositeOperation = 'destination-out'; for (let i = 0; i < 7; i++) x.fillRect(0, 300 + i * 30, w, 6 + i * 2.5); });
  g.add(mesh(new THREE.PlaneGeometry(1.7, 1.7), new THREE.MeshBasicMaterial({ map: sun, transparent: true, toneMapped: false, color: new THREE.Color(1.3, 1.3, 1.3) }), 0, 1.35, -1.2, false)); g.add(glow(0xff4d8a, 3.4, 2.4, 0, 1.2, -1.3, .5));
  const grid = tex(512, 512, (x, w) => { x.fillStyle = '#0a0014'; x.fillRect(0, 0, w, w); x.strokeStyle = '#ff2dd4'; x.lineWidth = 4; for (let i = 0; i <= 8; i++) { x.beginPath(); x.moveTo(i * 64, 0); x.lineTo(i * 64, w); x.stroke(); x.beginPath(); x.moveTo(0, i * 64); x.lineTo(w, i * 64); x.stroke(); } }, [3, 3]);
  const fl = mesh(new THREE.PlaneGeometry(4.5, 3), new THREE.MeshBasicMaterial({ map: grid, toneMapped: false, color: new THREE.Color(1.6, 1.6, 1.6) }), 0, .02, 0, false); fl.rotation.x = -Math.PI / 2; g.add(fl); st.ups.push(t => grid.offset.y = (t * .4) % 1);
  const mt = new THREE.Shape(); mt.moveTo(-2.2, 0); [[-1.7, .5], [-1.3, .2], [-.9, .75], [-.5, .3], [0, .15], [.6, .55], [1.0, .25], [1.5, .8], [2.2, 0]].forEach(p => mt.lineTo(...p)); mt.lineTo(-2.2, 0);
  const m = mesh(new THREE.ShapeGeometry(mt), new THREE.MeshBasicMaterial({ color: 0x140022 }), 0, .02, -1.0, false); g.add(m); g.add(new THREE.LineLoop(new THREE.BufferGeometry().setFromPoints(mt.getPoints().map(p => V3(p.x, p.y + .02, -.99))), new THREE.LineBasicMaterial({ color: 0x2fe3ff })));
  vals.forEach((v, i) => { const x = -1.3 + i * (2.6 / (vals.length - 1)), h = .2 + F(v.pct) * 1.3; const p = box(.16, h, .16, new THREE.MeshStandardMaterial({ color: 0x0a0014, emissive: v.col, emissiveIntensity: .25 }), x, h / 2 + .02, .55); g.add(p); g.add(box(.17, .025, .17, hot(v.col, 2.2), x, h + .02, .55)); [-1, 1].forEach(s => g.add(box(.012, h, .012, hot(v.col, 1.8), x + s * .08, h / 2 + .02, .63))); });
  return g;
}
// 5 wooden dials: walnut panel, brass bezels, cream faces
export function woodDials(st, cpu, gpu) {
  const g = new THREE.Group(), wood = tex(512, 256, (x, w, h) => { x.fillStyle = '#5a3a20'; x.fillRect(0, 0, w, h); for (let i = 0; i < 90; i++) { x.strokeStyle = `rgba(${30 + rnd(i) * 40 | 0},${15 + rnd(i * 3) * 20 | 0},5,.35)`; x.lineWidth = 1 + rnd(i * 5) * 3; x.beginPath(); const y = rnd(i * 7) * h; x.moveTo(0, y); for (let xx = 0; xx < w; xx += 16) x.lineTo(xx, y + Math.sin(xx * .02 + i) * 6); x.stroke(); } });
  g.add(box(3.4, 1.9, .18, new THREE.MeshPhysicalMaterial({ map: wood, roughness: .45, clearcoat: .6 }), 0, .95, -.1, .06));
  const brass = metal(0xc9a24a, .22);
  [[-.85, cpu, COL.cpu], [.85, gpu, COL.gpu]].forEach(([x, p, col], k) => { const gg = new THREE.Group(); gg.position.set(x, 1.0, .0); g.add(gg); const R = .68;
    gg.add(mesh(new THREE.TorusGeometry(R + .04, .07, 16, 64), brass, 0, 0, .04)); gg.add(mesh(new THREE.CircleGeometry(R, 64), new THREE.MeshStandardMaterial({ map: gaugeFace(col, 'wood'), roughness: .7 }), 0, 0, .03, false));
    needle(st, gg, R, p, .06, M.black(.3), k); gg.add(cyl(.05, .05, brass, 0, 0, .08, 'z'));
    gg.add(shell(new THREE.SphereGeometry(R * 1.8, 48, 16, 0, 6.28, 0, .4).rotateX(Math.PI / 2).translate(0, 0, .1 - R * 1.8 * Math.cos(.4)), 1.4, .3, 3));
    gg.add(box(.34, .1, .02, brass, 0, -R - .16, .0, .02)); });
  return g;
}
// 6 circuit board: translucent PCB, glowing traces, pulses run with the load
export function circuit(st, cpu, gpu, load) {
  const g = new THREE.Group(); g.add(mesh(new RoundedBoxGeometry(3.3, 2.0, .06, 4, .04), new THREE.MeshPhysicalMaterial({ color: 0x0f6b4a, transmission: .55, roughness: .25, thickness: .1, emissive: 0x053a26, emissiveIntensity: .4, clearcoat: 1 }), 0, 1.0, -.05));
  const traces = []; for (let i = 0; i < 14; i++) { const y = .25 + i * .11, s = i % 2 ? -1 : 1, pts = [V3(s * 1.55, y, .0), V3(s * (1.0 - rnd(i) * .3), y, 0), V3(s * (.7 - rnd(i * 3) * .2), y + (rnd(i * 5) - .5) * .3, 0), V3(s * .38, 1.0 + (i - 7) * .04, 0)]; traces.push(new THREE.CatmullRomCurve3(pts, false, 'catmullrom', 0)); }
  traces.forEach((c, i) => g.add(mesh(new THREE.TubeGeometry(c, 40, .012, 6), new THREE.MeshStandardMaterial({ color: 0xc9a24a, metalness: .9, roughness: .3, emissive: i % 2 ? COL.gpu : COL.cpu, emissiveIntensity: .25 }), 0, 0, .0)));
  const chip = (x, col, lbl) => { g.add(box(.62, .62, .08, M.black(.25), x, 1.0, .04, .02), box(.42, .42, .02, metal(0x9aa3ad, .25), x, 1.0, .09, .01)); for (let i = 0; i < 8; i++) [-1, 1].forEach(s => { g.add(box(.03, .08, .01, metal(0xd9b45a, .3), x - .25 + i * .07, 1.0 + s * .35, .01)); g.add(box(.08, .03, .01, metal(0xd9b45a, .3), x + s * .35, .75 + i * .07, .01)); }); g.add(box(.64, .64, .01, M.led(col, 1.5), x, 1.0, .0)); };
  chip(-.38, COL.cpu); chip(.38, COL.gpu);
  const n = 24, pulses = new THREE.InstancedMesh(new THREE.SphereGeometry(.025, 10, 8), hot(0xffffff, 2.5), n), d = new THREE.Object3D(); g.add(pulses);
  st.ups.push(t => { for (let i = 0; i < n; i++) { const c = traces[i % traces.length], u = (t * (.25 + load * .6) + i * .37) % 1; d.position.copy(c.getPointAt(u)); d.position.z = .02; d.updateMatrix(); pulses.setMatrixAt(i, d.matrix); } pulses.instanceMatrix.needsUpdate = true; });
  return g;
}
// 7 military / rust: armoured plate, scratches, stencil, LED bar gauges
export function military(st, cpu, gpu) {
  const g = new THREE.Group(), rust = tex(512, 320, (x, w, h) => { noise(x, w, h, '#4b5a3a', 60, 12000, 9); for (let i = 0; i < 60; i++) { const gr = x.createRadialGradient(rnd(i) * w, rnd(i * 3) * h, 1, rnd(i) * w, rnd(i * 3) * h, 10 + rnd(i * 5) * 40); gr.addColorStop(0, 'rgba(120,60,20,.7)'); gr.addColorStop(1, 'rgba(120,60,20,0)'); x.fillStyle = gr; x.fillRect(0, 0, w, h); }
    for (let i = 0; i < 40; i++) { x.strokeStyle = 'rgba(220,220,200,.35)'; x.lineWidth = 1; x.beginPath(); const a = rnd(i * 7) * w, b = rnd(i * 9) * h; x.moveTo(a, b); x.lineTo(a + (rnd(i) - .5) * 80, b + (rnd(i * 2) - .5) * 30); x.stroke(); }
    x.fillStyle = 'rgba(230,220,180,.75)'; x.font = '900 54px Impact, sans-serif'; x.fillText('NMS-01', 24, 70); x.font = '700 22px monospace'; x.fillText('UNIT · SENTINEL', 26, 100); for (let i = 0; i < 5; i++) { x.fillStyle = '#111'; x.beginPath(); x.arc(380 + rnd(i) * 100, 40 + rnd(i * 3) * 240, 5 + rnd(i * 5) * 4, 0, 6.3); x.fill(); } });
  g.add(box(3.4, 2.1, .2, new THREE.MeshStandardMaterial({ map: rust, roughness: .8, metalness: .4 }), 0, 1.05, -.1, .08));
  for (let i = 0; i < 10; i++) { const x = -1.55 + (i % 5) * .775, y = i < 5 ? .12 : 1.98; g.add(mesh(new THREE.CylinderGeometry(.06, .06, .05, 6), metal(0x6d7680, .5), x, y, .02).rotateX(Math.PI / 2)); }
  [[-.7, cpu, COL.cpu], [.7, gpu, COL.gpu]].forEach(([x, p, col]) => { const fr = box(.9, 1.45, .14, new THREE.MeshStandardMaterial({ color: 0x23272b, roughness: .6, metalness: .6 }), x, 1.0, .03, .03); g.add(fr); g.add(box(.72, 1.25, .02, M.plastic(0x050607, .3), x, 1.0, .11));
    const n = 12, lit = Math.round(F(p) * n); for (let i = 0; i < n; i++) { const cc = i > 9 ? COL.hot : i > 7 ? COL.clock : col; g.add(box(.56, .07, .02, i < lit ? M.led(cc, 2.6) : M.plastic(0x15181c, .4), x, .45 + i * .095, .125)); }
    g.add(shell(new THREE.BoxGeometry(.72, 1.25, .02).translate(x, 1.0, .14), 1.3, .3, 3)); });
  const tape = tex(256, 32, (x, w, h) => { for (let i = -2; i < 18; i++) { x.fillStyle = i % 2 ? '#111' : '#d9b02a'; x.beginPath(); x.moveTo(i * 18, h); x.lineTo(i * 18 + 18, h); x.lineTo(i * 18 + 34, 0); x.lineTo(i * 18 + 16, 0); x.fill(); } });
  g.add(mesh(new THREE.PlaneGeometry(.5, .1), new THREE.MeshStandardMaterial({ map: tape }), 0, 1.65, .01, false), mesh(new THREE.PlaneGeometry(.5, .1), new THREE.MeshStandardMaterial({ map: tape }), 0, .35, .01, false));
  return g;
}
// 8 sun & moon: sun (CPU) and moon (GPU) rise along an arc with the value
export function sunMoon(st, cpu, gpu) {
  const g = new THREE.Group(), sky = tex(16, 256, (x, w, h) => { const gr = x.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, '#0a1030'); gr.addColorStop(.6, '#3a2a6a'); gr.addColorStop(1, '#ff8a4d'); x.fillStyle = gr; x.fillRect(0, 0, w, h); });
  g.add(mesh(new THREE.PlaneGeometry(3.6, 2.2), new THREE.MeshBasicMaterial({ map: sky, toneMapped: false }), 0, 1.1, -.6, false));
  for (let i = 0; i < 60; i++) g.add(mesh(new THREE.CircleGeometry(.008 + rnd(i) * .01, 6), hot(0xffffff, 1.5), (rnd(i * 3) - .5) * 3.4, 1.3 + rnd(i * 5) * .9, -.55, false));
  const hills = new THREE.Shape(); hills.moveTo(-1.9, 0); for (let i = 0; i <= 20; i++) hills.lineTo(-1.9 + i * .19, .35 + Math.sin(i * .9) * .1 + Math.sin(i * 2.3) * .05); hills.lineTo(1.9, 0);
  g.add(mesh(new THREE.ShapeGeometry(hills), new THREE.MeshBasicMaterial({ color: 0x07090f }), 0, 0, -.2, false));
  const arcR = 1.45; g.add(mesh(new THREE.TorusGeometry(arcR, .006, 6, 128, Math.PI), new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: .25 }), 0, .3, -.3, false));
  const place = (o, p) => { const a = Math.PI * (1 - F(p)); o.position.set(Math.cos(a) * arcR, .3 + Math.sin(a) * arcR, -.25); };
  const sun = mesh(new THREE.SphereGeometry(.22, 32, 20), new THREE.MeshBasicMaterial({ color: new THREE.Color(1, .6, .2).multiplyScalar(2.2), toneMapped: false }), 0, 0, 0, false); place(sun, cpu); g.add(sun); const sg = glow(0xff8a30, 1.4, 1.4, 0, 0, -.02, .7); sg.position.copy(sun.position).add(V3(0, 0, -.05)); g.add(sg);
  const moonT = tex(256, 256, (x, w) => { x.fillStyle = '#d8dde6'; x.fillRect(0, 0, w, w); for (let i = 0; i < 30; i++) { x.fillStyle = `rgba(120,130,150,${.2 + rnd(i) * .3})`; x.beginPath(); x.arc(rnd(i * 3) * w, rnd(i * 5) * w, 6 + rnd(i * 7) * 20, 0, 6.3); x.fill(); } });
  const moon = mesh(new THREE.SphereGeometry(.18, 32, 20), new THREE.MeshStandardMaterial({ map: moonT, emissive: 0x8fb4ff, emissiveIntensity: .35, roughness: .9 }), 0, 0, 0, false); place(moon, gpu); g.add(moon); const mg = glow(0x6fa0ff, 1.1, 1.1, 0, 0, 0, .5); mg.position.copy(moon.position).add(V3(0, 0, -.05)); g.add(mg);
  st.ups.push(t => { sun.rotation.y = t * .2; moon.rotation.y = t * .1; });
  return g;
}
