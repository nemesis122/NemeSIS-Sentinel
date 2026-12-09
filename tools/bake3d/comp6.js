import { THREE, M, COL, rnd, mesh, box, cyl, glow, shell, F, RoundedBoxGeometry } from './kit.js';
import { bubblesIn, fillLathe } from './comp4.js';
const V2 = (a, b) => new THREE.Vector2(a, b), V3 = (a, b, c) => new THREE.Vector3(a, b, c);
const metal = (c = 0xd4d9df, r = .22) => M.metal(c, r);
function canvasTex(w, h, draw) { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t; }
const hot = (c, k) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(k), toneMapped: false });

// 1 analog VU meter, amber backlit
export function vuMeter(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = 1.45, H = 1.0;
  g.add(box(W + .16, H + .16, .3, M.black(.35), 0, H / 2, -.1, .05), box(W + .06, H + .06, .04, metal(0xc8ccd2, .2), 0, H / 2, .06, .02));
  const face = canvasTex(512, 352, (x, w, h) => { const gr = x.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, '#ffe7b0'); gr.addColorStop(1, '#f2c46a'); x.fillStyle = gr; x.fillRect(0, 0, w, h);
    x.strokeStyle = '#2a1c0c'; x.lineWidth = 4; x.beginPath(); x.arc(w / 2, h * 1.05, h * .82, -Math.PI * .78, -Math.PI * .22); x.stroke();
    x.strokeStyle = '#c0281c'; x.lineWidth = 9; x.beginPath(); x.arc(w / 2, h * 1.05, h * .82, -Math.PI * .36, -Math.PI * .22); x.stroke();
    for (let i = 0; i <= 20; i++) { const a = -Math.PI * .78 + i / 20 * Math.PI * .56, r0 = h * .82, r1 = r0 + (i % 5 ? 14 : 26); x.strokeStyle = i > 15 ? '#c0281c' : '#2a1c0c'; x.lineWidth = i % 5 ? 3 : 5; x.beginPath(); x.moveTo(w / 2 + Math.cos(a) * r0, h * 1.05 + Math.sin(a) * r0); x.lineTo(w / 2 + Math.cos(a) * r1, h * 1.05 + Math.sin(a) * r1); x.stroke(); }
    x.fillStyle = '#2a1c0c'; x.font = '700 46px Space Grotesk'; x.textAlign = 'center'; x.fillText('°C', w / 2, h * .74); x.font = '600 26px Inter'; x.fillText('0', w * .17, h * .42); x.fillText('50', w / 2, h * .13); x.fillStyle = '#c0281c'; x.fillText('100', w * .84, h * .42); });
  g.add(mesh(new THREE.PlaneGeometry(W - .08, H - .08), new THREE.MeshBasicMaterial({ map: face, color: new THREE.Color(1, 1, 1).multiplyScalar(.8) }), 0, H / 2, .085, false));
  const pv = new THREE.Group(); pv.position.set(0, H / 2 - (H - .08) / 2 - .02, .1); pv.userData.role = 'liq'; pv.userData.nobub = 1; pv.userData.sweep = .56 * 180; g.add(pv);
  pv.add(box(.012, H * .82, .01, M.black(.3), 0, H * .41, 0)); pv.add(cyl(.05, .03, M.black(.3), 0, 0, 0, 'z'));
  st.ups.push(t => { const j = Math.sin(t * 9 + k) * .012 + Math.sin(t * 23 + k * 2) * .006; pv.rotation.z = -(-.5 + pct + j) * Math.PI * .56; });
  g.add(shell(new THREE.BoxGeometry(W - .08, H - .08, .02).translate(0, H / 2, .12), 1.6, .4, 3));
  g.add(glow(0xffb050, W * 1.4, H * 1.4, 0, H / 2, -.25, .35));
  g.add(box(.06, .06, .03, M.led(col, 4), W / 2 - .02, -.02, .1));
  return g;
}
// 2 turntable: platter spins with the load
export function turntable(st, load, col, k = 0) {
  const g0 = new THREE.Group(), g = new THREE.Group(); g0.add(g); g.rotation.x = .62; const W = 1.55, D = 1.25;
  g.add(box(W, .16, D, new THREE.MeshStandardMaterial({ color: 0x1a1d22, metalness: .6, roughness: .35 }), 0, .08, 0, .03));
  const vinyl = canvasTex(512, 512, (x, w) => { x.fillStyle = '#0b0c0e'; x.beginPath(); x.arc(256, 256, 256, 0, 7); x.fill(); for (let r = 90; r < 250; r += 3) { x.strokeStyle = `rgba(255,255,255,${.03 + .03 * Math.sin(r)})`; x.lineWidth = 1; x.beginPath(); x.arc(256, 256, r, 0, 7); x.stroke(); }
    x.fillStyle = '#' + new THREE.Color(col).getHexString(); x.beginPath(); x.arc(256, 256, 84, 0, 7); x.fill(); x.fillStyle = '#111'; x.beginPath(); x.arc(256, 256, 8, 0, 7); x.fill(); x.fillStyle = 'rgba(255,255,255,.85)'; x.font = '700 30px Space Grotesk'; x.textAlign = 'center'; x.fillText('NemeSIS', 256, 236); });
  const pl = new THREE.Group(); pl.position.set(-.12, .2, 0); g.add(pl);
  pl.add(cyl(.56, .05, metal(0xaab2bb, .3), 0, 0, 0, 'y', 64));
  for (let i = 0; i < 36; i++) { const a = i / 36 * 6.28; pl.add(box(.02, .02, .02, metal(0xeef1f4, .2), Math.cos(a) * .565, 0, Math.sin(a) * .565)); }
  const rec = new THREE.Group(); rec.userData.role = 'rot'; rec.position.y = .03; pl.add(rec);
  rec.add(mesh(new THREE.CylinderGeometry(.53, .53, .012, 64), [new THREE.MeshStandardMaterial({ color: 0x0b0c0e }), new THREE.MeshPhysicalMaterial({ map: vinyl, roughness: .35, clearcoat: 1, clearcoatRoughness: .2 }), new THREE.MeshStandardMaterial({ color: 0x0b0c0e })], 0, 0, 0));
  st.ups.push(t => rec.rotation.y = -t * (1.2 + load * 4) - k);
  const arm = new THREE.Group(); arm.position.set(.55, .22, -.42); g.add(arm);
  arm.add(cyl(.07, .1, metal(), 0, 0, 0)); const a2 = box(.025, .025, .72, metal(0xeef1f4, .2), -.2, .06, .3); a2.rotation.y = .55; arm.add(a2); arm.add(box(.06, .04, .1, M.black(.3), -.39, .05, .6));
  g.add(box(.12, .03, .12, M.led(col, 3), .6, .17, .45), cyl(.06, .04, metal(), .6, .18, .2));
  return g0;
}
// 3 mixer faders: every channel a value, LED meters beside
export function faders(st, vals) {
  const g = new THREE.Group(), n = vals.length, W = 3.2, H = 1.9, cw = W / n;
  g.add(box(W + .12, H + .12, .14, new THREE.MeshStandardMaterial({ color: 0x15181d, metalness: .5, roughness: .4 }), 0, H / 2, -.05, .04));
  vals.forEach((v, i) => {
    const pct = F(v.pct), x = -W / 2 + cw * (i + .5), y0 = .22, len = H - .45;
    g.add(box(.035, len, .02, M.plastic(0x020304, .4), x - .08, y0 + len / 2, .03));
    const cap = new THREE.Group(); cap.position.set(x - .08, y0 + len * pct, .08); cap.userData.role = 'fadercap'; cap.userData.slot = v.slot; g.add(cap);
    cap.add(box(.2, .1, .08, metal(0xd4d9df, .25), 0, 0, 0, .015), box(.2, .012, .082, M.led(v.col, 2.2), 0, 0, .001));
    const segs = 14; for (let s = 0; s < segs; s++) { const on = s / segs < pct, cc = s > 11 ? COL.hot : s > 9 ? COL.clock : v.col; const l = box(.06, len / segs * .62, .02, M.led(cc, on ? 2.6 : .06), x + .08, y0 + len * (s + .5) / segs, .03); if (on) { l.userData.role = 'bar'; l.userData.slot = v.slot; } g.add(l); }
    g.add(cyl(.06, .05, metal(0x9aa3ad, .3), x, H - .1, .03, 'z', 20), cyl(.045, .052, M.black(.3), x, H - .1, .04, 'z', 20));
  });
  return g;
}
// 4 speaker: the cone pumps with the load
export function speaker(st, load, col, k = 0) {
  const g = new THREE.Group(), W = 1.2, H = 1.75;
  g.add(box(W, H, .7, new THREE.MeshStandardMaterial({ color: 0x14161a, roughness: .7 }), 0, H / 2, -.3, .05));
  const R = .45, cy = .65, cone = new THREE.Group(); cone.position.set(0, cy, .06); cone.userData.role = 'cone'; g.add(cone);
  cone.add(mesh(new THREE.LatheGeometry([V2(.08, .02), V2(.15, -.04), V2(R * .92, -.14), V2(R, -.12)], 48).rotateX(Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0x23272d, roughness: .5, side: THREE.DoubleSide }), 0, 0, .06));
  cone.add(mesh(new THREE.SphereGeometry(.12, 24, 12, 0, 6.28, 0, 1.2).rotateX(Math.PI / 2), metal(0xb9c0c8, .2), 0, 0, -.03));
  g.add(mesh(new THREE.TorusGeometry(R + .03, .04, 10, 56), M.black(.4), 0, cy, .07)); const ring = mesh(new THREE.TorusGeometry(R + .09, .014, 6, 64), M.led(col, 3), 0, cy, .07, false); ring.userData.role = 'pulse'; g.add(ring);
  st.ups.push(t => { const b = Math.max(0, Math.sin(t * (4 + load * 6) + k)) ** 6; cone.position.z = .06 + b * .05 * (.4 + load); ring.material.emissiveIntensity = 2 + b * 3; });
  const tw = mesh(new THREE.SphereGeometry(.1, 20, 10, 0, 6.28, 0, 1.2).rotateX(Math.PI / 2), metal(0xd4d9df, .2), 0, 1.42, .05); g.add(tw); g.add(mesh(new THREE.TorusGeometry(.15, .03, 8, 32), M.black(.4), 0, 1.42, .06));
  g.add(glow(col, 2.2, 2.2, 0, cy, -.6, .35)); return g;
}
// 5 arc reactor: coil segments light up with the value
export function reactor(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .62, n = 10, lit = Math.round(pct * n);
  g.add(cyl(R + .12, .14, metal(0x8f98a3, .3), 0, 0, -.05, 'z', 64), mesh(new THREE.TorusGeometry(R + .06, .05, 12, 64), metal(0xd4d9df, .2), 0, 0, .04));
  for (let i = 0; i < n; i++) { const a = i / n * 6.28 + Math.PI / 2, on = i < lit; const s = box(.16, .1, .08, on ? M.led(col, 3.2) : M.plastic(0x1b1f25, .4), Math.cos(a) * R * .78, Math.sin(a) * R * .78, .06, .015); s.rotation.z = a; g.add(s); g.add(box(.04, .13, .1, metal(0x6d7680, .3), Math.cos(a + .31) * R * .78, Math.sin(a + .31) * R * .78, .06).rotateZ(a + .31)); }
  g.add(mesh(new THREE.TorusGeometry(R * .48, .03, 10, 48), M.led(col, 2.5), 0, 0, .09));
  const core = mesh(new THREE.SphereGeometry(R * .3, 32, 20), new THREE.MeshPhysicalMaterial({ color: 0xffffff, emissive: col, emissiveIntensity: 1 + pct * 2.5, transmission: .3, roughness: .1 }), 0, 0, .08); g.add(core);
  st.ups.push(t => core.material.emissiveIntensity = (1 + pct * 2.5) * (.85 + .15 * Math.sin(t * 3 + k)));
  g.add(shell(new THREE.SphereGeometry(R * .55, 40, 20, 0, 6.28, 0, 1.2).rotateX(Math.PI / 2).translate(0, 0, .02), 1.4, .5, 2.4));
  g.add(glow(col, 2.6, 2.6, 0, 0, -.1, .45)); const pl = new THREE.PointLight(col, 2, 2.5, 1.4); pl.position.z = .6; g.add(pl); return g;
}
// 6 battery: glass body, cells light up with the value
export function battery(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .32, H = 1.6, y0 = .12, n = 6, lit = Math.round(pct * n);
  g.add(cyl(R + .02, .12, metal(0xc8ccd2, .22), 0, y0 - .06, 0), cyl(R + .02, .1, metal(0xc8ccd2, .22), 0, y0 + H + .05, 0), cyl(.12, .1, metal(0xd4d9df, .2), 0, y0 + H + .15, 0));
  for (let i = 0; i < n; i++) { const on = i < lit, h = H / n - .04, onM = new THREE.MeshPhysicalMaterial({ color: col, emissive: col, emissiveIntensity: .9 + i * .1, roughness: .2, clearcoat: 1 }), offM = new THREE.MeshStandardMaterial({ color: 0x1b1f25, roughness: .4 }); const cell = mesh(new THREE.CylinderGeometry(R - .05, R - .05, h, 40), on ? onM : offM, 0, y0 + .02 + (i + .5) * H / n, 0); Object.assign(cell.userData, { role: 'ball', onM, offM, index: i, count: n, still: 1 }); g.add(cell); }
  g.add(shell(new THREE.CylinderGeometry(R, R, H, 48).translate(0, y0 + H / 2, 0), 1.2, .6, 2.1));
  g.add(glow(col, 1.5, 2.4, 0, y0 + H * .35, -R - .1, .35));
  const sym = box(.18, .04, .02, M.led(0xffffff, 1.6), 0, y0 + H + .21, .0); g.add(sym); return g;
}
// 7 neon city: buildings rise with the core loads
export function city(st, cores) {
  const g = new THREE.Group(), n = cores.length, W = 3.3, cw = W / 8;
  g.add(box(W + .2, .06, 1.3, M.plastic(0x0a0c10, .6), 0, .03, 0));
  cores.forEach((c, i) => {
    const col = i % 3 === 0 ? 0xff3d8a : i % 3 === 1 ? 0x2fe3ff : 0xffc53d, row = i < 8 ? 0 : 1, x = -W / 2 + cw * ((i % 8) + .5) + (row ? cw * .3 : 0), z = row ? -.35 : .25, h = .25 + F(c / 100) * 1.9, w = cw * .72;
    g.add(box(w, h, w, new THREE.MeshStandardMaterial({ color: row ? 0x151922 : 0x1c212b, metalness: .4, roughness: .5 }), x, .06 + h / 2, z));
    const win = canvasTex(32, 128, (cx) => { cx.fillStyle = '#000'; cx.fillRect(0, 0, 32, 128); for (let yy = 4; yy < 128; yy += 8) for (let xx = 3; xx < 32; xx += 7) if (rnd(i * 31 + xx * 7 + yy) > .45) { cx.fillStyle = '#' + new THREE.Color(col).getHexString(); cx.fillRect(xx, yy, 4, 4); } });
    win.repeat.set(1, h / .8); win.wrapT = THREE.RepeatWrapping;
    g.add(mesh(new THREE.PlaneGeometry(w * .9, h - .06), new THREE.MeshBasicMaterial({ map: win, color: new THREE.Color(1.6, 1.6, 1.6), transparent: true, blending: THREE.AdditiveBlending, toneMapped: false }), x, .06 + h / 2, z + w / 2 + .002, false));
    g.add(box(w + .01, .02, w + .01, M.led(col, 3), x, .06 + h, z));
  });
  g.add(glow(0xff3d8a, 2.5, 1.2, -.8, .9, -.8, .3), glow(0x2fe3ff, 2.5, 1.2, .9, 1.1, -.8, .3));
  return g;
}
// 8 rocket: fuel tank window shows the value, the flame grows with the load
export function rocket(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), P = [V2(0, 2.0), V2(.12, 1.85), V2(.22, 1.6), V2(.27, 1.3), V2(.28, .55), V2(.24, .4), V2(0, .4)];
  g.add(mesh(new THREE.LatheGeometry(P, 48), new THREE.MeshPhysicalMaterial({ color: 0xeef1f4, roughness: .3, metalness: .2, clearcoat: 1 })));
  g.add(cyl(.285, .06, M.led(col, 2.5), 0, 1.35, 0, 'y', 48));
  [0, 2.09, 4.19].forEach(a => { const f = box(.04, .42, .3, new THREE.MeshStandardMaterial({ color: new THREE.Color(col).multiplyScalar(.8), roughness: .4 }), Math.sin(a) * .3, .55, Math.cos(a) * .3); f.rotation.y = a; g.add(f); });
  const win = new THREE.Group(); win.position.set(0, .62, .24); g.add(win);
  win.add(box(.26, .6, .04, metal(0x9aa3ad, .3), 0, .3, 0, .03)); const lh = .5 * pct;
  win.add(box(.2, lh, .03, M.liquid(col, { transmission: .2, emissiveIntensity: .6 }), 0, .05 + lh / 2, .02));
  win.add(shell(new THREE.BoxGeometry(.2, .52, .02).translate(0, .3, .035), 1.5, .5, 2));
  g.add(cyl(.16, .14, metal(0x5a636e, .3), 0, .33, 0));
  const fl = new THREE.Group(); fl.position.y = .26; g.add(fl);
  const f1 = mesh(new THREE.ConeGeometry(.13, .6, 20, 1, true).rotateX(Math.PI), hot(0xffb040, 2.4), 0, -.3, 0, false), f2 = mesh(new THREE.ConeGeometry(.07, .4, 16, 1, true).rotateX(Math.PI), hot(0xffffff, 2.6), 0, -.2, 0, false); f1.material.transparent = true; f1.material.opacity = .9; fl.add(f1, f2);
  st.ups.push(t => { const s = .5 + load * .9 + .08 * Math.sin(t * 31 + k); fl.scale.set(1, s, 1); });
  g.add(glow(0xff8a30, 1.2, 1.2, 0, .05, .2, .6)); return g;
}
// 9 chrono dial: chrome bezel, red needle, glass dome
export function dial(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), R = .66;
  g.add(cyl(R + .1, .16, metal(0xd4d9df, .15), 0, 0, -.04, 'z', 72), mesh(new THREE.TorusGeometry(R + .06, .04, 12, 72), metal(0xeef1f4, .12), 0, 0, .05));
  const face = canvasTex(512, 512, (x, w) => { x.fillStyle = '#0c0e12'; x.fillRect(0, 0, w, w); const c = w / 2; for (let i = 0; i <= 50; i++) { const a = Math.PI * .75 + i / 50 * Math.PI * 1.5, r0 = 230, r1 = i % 5 ? 214 : 196; x.strokeStyle = i > 40 ? '#ff4d4d' : '#e8edf2'; x.lineWidth = i % 5 ? 3 : 6; x.beginPath(); x.moveTo(c + Math.cos(a) * r0, c + Math.sin(a) * r0); x.lineTo(c + Math.cos(a) * r1, c + Math.sin(a) * r1); x.stroke(); if (i % 10 === 0) { x.fillStyle = '#e8edf2'; x.font = '700 40px Space Grotesk'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(i * 2, c + Math.cos(a) * 160, c + Math.sin(a) * 160); } }
    x.strokeStyle = '#' + new THREE.Color(col).getHexString(); x.lineWidth = 8; x.beginPath(); x.arc(c, c, 240, Math.PI * .75, Math.PI * .75 + Math.PI * 1.5 * pct); x.stroke(); x.fillStyle = '#9fb0c2'; x.font = '600 30px Inter'; x.textAlign = 'center'; x.fillText('°C', c, c + 120); });
  g.add(mesh(new THREE.CircleGeometry(R, 72), new THREE.MeshStandardMaterial({ map: face, roughness: .5, emissive: 0xffffff, emissiveMap: face, emissiveIntensity: .35 }), 0, 0, .04, false));
  const nd = new THREE.Group(); nd.position.z = .07; nd.userData.role = 'needle'; g.add(nd); const nb = box(.03, R * .85, .01, M.led(0xff3030, 2.2), 0, R * .38, 0); nd.add(nb); nd.add(cyl(.06, .03, metal(), 0, 0, 0, 'z'));
  st.ups.push(t => nd.rotation.z = -(-.75 + 1.5 * pct + Math.sin(t * 7 + k) * .004) * Math.PI + Math.PI * 0);
  nd.rotation.z = -(pct * 1.5 - .75) * Math.PI;
  st.ups.push(t => nd.rotation.z = -(pct * 1.5 - .75) * Math.PI + Math.sin(t * 7 + k) * .01);
  g.add(shell(new THREE.SphereGeometry(R * 1.6, 48, 16, 0, 6.28, 0, .66).rotateX(Math.PI / 2).translate(0, 0, .1 - R * 1.6 * Math.cos(.66)), 1.6, .35, 3));
  return g;
}
// 10 hourglass: sand runs down, the lower heap shows the value
export function hourglass(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), H = 1.7, R = .42, y0 = .14, mid = y0 + H / 2, rAt = y => { const u = Math.abs(y - mid) / (H / 2); return .04 + (R - .04) * Math.sin(Math.min(1, u) * Math.PI / 2) ** .8; };
  const wood = new THREE.MeshStandardMaterial({ color: 0x6b4a2b, roughness: .6 });
  g.add(cyl(R + .14, .1, wood, 0, y0 - .05, 0), cyl(R + .14, .1, wood, 0, y0 + H + .05, 0)); [0, 2.09, 4.19].forEach(a => g.add(cyl(.035, H, wood, Math.cos(a) * (R + .08), y0 + H / 2, Math.sin(a) * (R + .08))));
  const prof = []; for (let i = 0; i <= 60; i++) { const y = y0 + i / 60 * H; prof.push(V2(rAt(y), y)); } g.add(shell(new THREE.LatheGeometry(prof, 48), 1.2, .6, 2.1));
  const sand = new THREE.MeshPhysicalMaterial({ color: col, emissive: col, emissiveIntensity: .35, roughness: .8 });
  const bot = []; const bh = (H / 2 - .1) * pct; bot.push(V2(0, y0 + .02)); for (let i = 0; i <= 20; i++) { const y = y0 + .02 + bh * i / 20; bot.push(V2(Math.max(.001, rAt(y) - .02) * (1 - .55 * (i / 20) ** 2), y)); } bot.push(V2(0, y0 + .02 + bh + .08)); g.add(mesh(new THREE.LatheGeometry(bot, 40), sand));
  const top = []; const th = (H / 2 - .1) * (1 - pct); for (let i = 0; i <= 20; i++) { const y = mid + .06 + th * i / 20; top.push(V2(Math.max(.001, rAt(y) - .02), y)); } top.push(V2(0, mid + .06 + th - .05)); top.unshift(V2(0, mid + .06)); if (th > .02) g.add(mesh(new THREE.LatheGeometry(top, 40), sand));
  const stream = mesh(new THREE.CylinderGeometry(.008, .008, H / 2 - bh - .05, 8), sand, 0, mid - (H / 2 - bh) / 2 + .02, 0); g.add(stream);
  bubblesIn(st, g, 12, (t, i, d) => { const u = (t * 1.2 + i / 12) % 1; d.position.set((rnd(i) - .5) * .01, mid - u * (H / 2 - bh - .05), 0); d.scale.setScalar(.008); });
  g.add(glow(col, 1.6, 2.4, 0, y0 + H / 2, -R - .2, .25)); return g;
}
// 11 aquarium: water level is the value, fish swim faster with load
export function aquarium(st, pct, load, col, k = 0) {
  pct = F(pct); const g = new THREE.Group(), W = 1.5, H = 1.3, D = .8, y0 = .12;
  g.add(box(W + .1, .12, D + .1, M.black(.3), 0, .06, 0, .02), box(W - .1, .02, .04, M.led(0xffffff, 2.4), 0, y0 + H - .01, .2));
  for (let i = 0; i < 40; i++) g.add(mesh(new THREE.DodecahedronGeometry(.04 + .03 * rnd(i + k)), new THREE.MeshStandardMaterial({ color: new THREE.Color().setHSL(.08 + rnd(i) * .05, .3, .3 + rnd(i * 3) * .3), roughness: .8 }), (rnd(i * 7) - .5) * (W - .2), y0 + .04, (rnd(i * 11) - .5) * (D - .2)));
  [-.45, -.2, .4, .55].forEach((x, i) => { const p = mesh(new THREE.ConeGeometry(.06, .5 + rnd(i) * .5, 6), new THREE.MeshStandardMaterial({ color: 0x2fae5a, roughness: .6, emissive: 0x0a3a1a }), x, y0 + .3, -.2 + rnd(i * 5) * .3); g.add(p); st.ups.push(t => p.rotation.z = Math.sin(t + i) * .08); });
  const lh = Math.max(.05, (H - .1) * pct); g.add(box(W - .04, lh, D - .04, M.liquid(0x46b4ff, { transmission: .9, emissiveIntensity: .05, attenuationDistance: 1.4, thickness: .6 }), 0, y0 + lh / 2, 0));
  for (let i = 0; i < 4; i++) { const f = new THREE.Group(); f.userData.role = 'fish'; g.add(f); const fc = i % 2 ? col : 0xffc53d; const body = mesh(new THREE.SphereGeometry(.08, 16, 10), new THREE.MeshPhysicalMaterial({ color: fc, emissive: fc, emissiveIntensity: .3, roughness: .3, clearcoat: 1 })); body.scale.set(1.6, 1, .6); f.add(body); const tail = mesh(new THREE.ConeGeometry(.06, .1, 4), body.material, -.15, 0, 0); tail.rotation.z = Math.PI / 2; f.add(tail);
    st.ups.push(t => { const sp = (.3 + load * .9) * (.7 + rnd(i) * .5), a = t * sp + i * 1.7, y = y0 + .15 + (lh - .3) * (.3 + .5 * rnd(i * 3)) + Math.sin(t * 1.3 + i) * .04; f.position.set(Math.sin(a) * (W / 2 - .25), Math.min(y, y0 + lh - .1), Math.cos(a * .7) * .15); f.rotation.y = Math.cos(a) > 0 ? 0 : Math.PI; tail.rotation.y = Math.sin(t * 12 + i) * .4; }); }
  bubblesIn(st, g, 14, (t, i, d) => { const u = (t * .3 + i / 14) % 1; d.position.set(.6 + Math.sin(t * 3 + i) * .02, y0 + .05 + u * (lh - .08), -.2); d.scale.setScalar(.012 + .01 * rnd(i)); });
  g.add(shell(new THREE.BoxGeometry(W, H, D).translate(0, y0 + H / 2, 0), 1.15, .55, 2.4));
  return g;
}
// 12 crystal cluster: grows and glows with the value
export function crystals(st, pct, col, k = 0) {
  pct = F(pct); const g = new THREE.Group();
  g.add(mesh(new THREE.DodecahedronGeometry(.55, 0), new THREE.MeshStandardMaterial({ color: 0x2a2d33, roughness: .9, flatShading: true }), 0, .05, 0).scale.set(1.3, .35, .9) && g.children.at(-1) || new THREE.Object3D());
  const mat = new THREE.MeshPhysicalMaterial({ color: col, transmission: .55, thickness: .4, roughness: .05, ior: 1.6, emissive: col, emissiveIntensity: .25 + pct * .9, clearcoat: 1, flatShading: true }); Object.assign(mat.userData, { role: 'liq', nobub: 1 });
  for (let i = 0; i < 9; i++) { const h = (.5 + rnd(i * 3 + k) * .9) * (.55 + pct * .6), r = .07 + rnd(i * 5) * .08, c = new THREE.Group(); c.position.set((rnd(i * 7 + k) - .5) * .9, .15, (rnd(i * 11) - .5) * .4); c.rotation.set((rnd(i * 13) - .5) * .7, rnd(i) * 3, (rnd(i * 17) - .5) * .9); g.add(c);
    c.add(mesh(new THREE.CylinderGeometry(r, r * 1.1, h, 6), mat, 0, h / 2, 0), mesh(new THREE.ConeGeometry(r, r * 2.2, 6), mat, 0, h + r * 1.1, 0)); }
  const pl = new THREE.PointLight(col, 1 + pct * 3, 2.5, 1.4); pl.position.set(0, .7, .5); g.add(pl); g.add(glow(col, 2.4, 2.4, 0, .7, -.5, .2 + pct * .4));
  st.ups.push(t => mat.emissiveIntensity = (.25 + pct * .9) * (.85 + .15 * Math.sin(t * 2 + k)));
  return g;
}
