import * as THREE from 'three';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
const q = new URLSearchParams(location.search), which = q.get('s') || 'parts';
const W = 712, H = 600;
const r = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
r.setSize(W, H); r.toneMapping = THREE.ACESFilmicToneMapping; r.toneMappingExposure = 1.05;
r.shadowMap.enabled = true; r.shadowMap.type = THREE.PCFSoftShadowMap; r.outputColorSpace = THREE.SRGBColorSpace;
document.body.appendChild(r.domElement);
const scene = new THREE.Scene(); scene.background = new THREE.Color('#07090c');
const pm = new THREE.PMREMGenerator(r); scene.environment = pm.fromScene(new RoomEnvironment(), 0.04).texture;
scene.environmentIntensity = 0.55;
const cam = new THREE.PerspectiveCamera(30, W / H, 0.1, 100);
function key(x, y, z, i, col = '#ffffff') { const l = new THREE.SpotLight(col, i, 40, 0.6, 0.7); l.position.set(x, y, z); l.castShadow = true; l.shadow.mapSize.set(1024, 1024); l.shadow.bias = -0.0005; scene.add(l); return l; }
function floor(y, col = '#06080b') { const f = new THREE.Mesh(new THREE.PlaneGeometry(40, 40), new THREE.MeshStandardMaterial({ color: col, roughness: 0.55, metalness: 0.0, envMapIntensity: 0.25 })); f.rotation.x = -Math.PI / 2; f.position.y = y; f.receiveShadow = true; scene.add(f); }
function glowDisc(x, y, z, rad, col, a) { const c = document.createElement('canvas'); c.width = c.height = 256; const g = c.getContext('2d'); const gr = g.createRadialGradient(128, 128, 0, 128, 128, 128); gr.addColorStop(0, col); gr.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = gr; g.fillRect(0, 0, 256, 256);
  const m = new THREE.Mesh(new THREE.PlaneGeometry(rad * 2, rad * 2), new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(c), transparent: true, opacity: a, blending: THREE.AdditiveBlending, depthWrite: false })); m.rotation.x = -Math.PI / 2; m.position.set(x, y, z); scene.add(m); }
function lcd(temp, label, col) {
  const c = document.createElement('canvas'); c.width = c.height = 512; const g = c.getContext('2d');
  const bg = g.createRadialGradient(256, 230, 20, 256, 256, 256); bg.addColorStop(0, '#141a22'); bg.addColorStop(1, '#030405'); g.fillStyle = bg; g.beginPath(); g.arc(256, 256, 256, 0, 7); g.fill();
  g.lineCap = 'round'; g.lineWidth = 26; g.strokeStyle = 'rgba(255,255,255,0.08)'; g.beginPath(); g.arc(256, 256, 200, Math.PI * 0.75, Math.PI * 2.25); g.stroke();
  const k = Math.min(1, temp / 100); const gg = g.createLinearGradient(56, 0, 456, 0); gg.addColorStop(0, col); gg.addColorStop(1, '#ffffff');
  g.strokeStyle = gg; g.shadowColor = col; g.shadowBlur = 30; g.beginPath(); g.arc(256, 256, 200, Math.PI * 0.75, Math.PI * (0.75 + 1.5 * k)); g.stroke(); g.shadowBlur = 0;
  g.fillStyle = '#ffffff'; g.font = '700 150px Inter, Arial'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(temp + '°', 266, 250);
  g.fillStyle = col; g.font = '700 44px Inter, Arial'; g.fillText(label, 256, 370);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}
const metal = (col, rough = 0.32) => new THREE.MeshPhysicalMaterial({ color: col, metalness: 1, roughness: rough, clearcoat: 0.3 });
if (which === 'parts') {
  cam.position.set(0, 6.6, 6.9); cam.lookAt(0, 0.0, -0.1);
  floor(0); key(-4, 7, 5, 120, '#fff4e8'); key(5, 5, 3, 60, '#e8f0ff');
  // ---- AIO pump head (CPU)
  const pump = new THREE.Group(); pump.position.set(-1.75, 0, 0.2); scene.add(pump);
  const base = new THREE.Mesh(new THREE.CylinderGeometry(1.05, 1.12, 0.55, 96), metal('#2a2e35', 0.45)); base.position.y = 0.3; base.castShadow = true; pump.add(base);
  const ring = new THREE.Mesh(new THREE.TorusGeometry(1.0, 0.07, 24, 128), metal('#c9ced6', 0.18)); ring.rotation.x = Math.PI / 2; ring.position.y = 0.6; pump.add(ring);
  const rgb = new THREE.Mesh(new THREE.TorusGeometry(1.08, 0.025, 12, 128), new THREE.MeshBasicMaterial({ color: '#ff7a2e' })); rgb.rotation.x = Math.PI / 2; rgb.position.y = 0.12; pump.add(rgb);
  const screen = new THREE.Mesh(new THREE.CircleGeometry(0.93, 96), new THREE.MeshBasicMaterial({ map: lcd(38, 'CPU', '#ff7a2e') })); screen.rotation.x = -Math.PI / 2; screen.position.y = 0.585; pump.add(screen);
  const glass = new THREE.Mesh(new THREE.CylinderGeometry(0.95, 0.95, 0.02, 96), new THREE.MeshPhysicalMaterial({ transmission: 1, roughness: 0.02, thickness: 0.05, clearcoat: 1, metalness: 0, transparent: true, opacity: 0.25 })); glass.position.y = 0.6; pump.add(glass);
  // hoses
  for (const dx of [-0.35, 0.35]) {
    const curve = new THREE.CatmullRomCurve3([new THREE.Vector3(dx, 0.35, -0.9), new THREE.Vector3(dx * 1.4, 0.55, -1.9), new THREE.Vector3(dx * 2.2, 1.6, -3.2), new THREE.Vector3(dx * 2.6, 3.2, -4.4)]);
    const hose = new THREE.Mesh(new THREE.TubeGeometry(curve, 64, 0.17, 20), new THREE.MeshStandardMaterial({ color: '#15171b', roughness: 0.8 })); hose.castShadow = true; pump.add(hose);
  }
  glowDisc(-1.75, 0.01, 0.2, 2.0, 'rgba(255,120,40,0.9)', 0.55);
  // ---- graphics card (GPU), seen from the fan side, tilted towards the viewer
  const gpu = new THREE.Group(); gpu.position.set(1.75, 0.2, -0.15); gpu.rotation.set(-Math.PI / 2, 0, 0); scene.add(gpu);
  const shroud = new THREE.Mesh(new THREE.BoxGeometry(2.0, 3.7, 0.36), metal('#1b1e24', 0.42)); shroud.castShadow = true; gpu.add(shroud);
  const plate = new THREE.Mesh(new THREE.BoxGeometry(2.06, 3.76, 0.06), metal('#8d96a2', 0.22)); plate.position.z = -0.19; gpu.add(plate);
  const strip = new THREE.Mesh(new THREE.BoxGeometry(0.06, 3.0, 0.08), new THREE.MeshBasicMaterial({ color: '#3d8bff' })); strip.position.set(1.02, 0, 0.1); gpu.add(strip);
  for (const fy of [0.92, -0.92]) {
    const hole = new THREE.Mesh(new THREE.CircleGeometry(0.82, 64), new THREE.MeshStandardMaterial({ color: '#06070a', roughness: 1 })); hole.position.set(0, fy, 0.165); gpu.add(hole);
    const rim = new THREE.Mesh(new THREE.TorusGeometry(0.84, 0.035, 12, 96), metal('#c9ced6', 0.2)); rim.position.set(0, fy, 0.19); gpu.add(rim);
    const led = new THREE.Mesh(new THREE.TorusGeometry(0.88, 0.018, 8, 96), new THREE.MeshBasicMaterial({ color: '#4a90ff' })); led.position.set(0, fy, 0.19); gpu.add(led);
    const hub = new THREE.Mesh(new THREE.CylinderGeometry(0.2, 0.2, 0.06, 48), metal('#30343b', 0.4)); hub.rotation.x = Math.PI / 2; hub.position.set(0, fy, 0.2); gpu.add(hub);
    for (let b = 0; b < 11; b++) {
      const sh = new THREE.Shape(); sh.moveTo(0.19, -0.06); sh.bezierCurveTo(0.35, 0.02, 0.55, 0.16, 0.8, 0.12); sh.bezierCurveTo(0.74, -0.02, 0.5, -0.14, 0.19, -0.16); sh.closePath();
      const bl = new THREE.Mesh(new THREE.ExtrudeGeometry(sh, { depth: 0.012, bevelEnabled: false }), new THREE.MeshPhysicalMaterial({ color: '#30353d', roughness: 0.28, metalness: 0.35, clearcoat: 0.8 }));
      bl.position.set(0, fy, 0.17); bl.rotation.z = b / 11 * Math.PI * 2 + fy; gpu.add(bl);
    }
  }
  // the temperature on a small display at the card's edge
  const c = document.createElement('canvas'); c.width = 512; c.height = 160; const g = c.getContext('2d'); g.fillStyle = '#05070a'; g.fillRect(0, 0, 512, 160);
  g.fillStyle = '#ffffff'; g.font = '700 110px Inter, Arial'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText('50°', 200, 84); g.fillStyle = '#3d8bff'; g.font = '700 46px Inter, Arial'; g.fillText('GPU', 400, 88);
  const tx = new THREE.CanvasTexture(c); tx.colorSpace = THREE.SRGBColorSpace;
  const disp = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 0.5), new THREE.MeshBasicMaterial({ map: tx })); disp.position.set(1.75, 0.45, 1.95); disp.rotation.x = -Math.PI / 2 + 0.9; /* text drawn on top */
  glowDisc(1.75, 0.01, -0.15, 2.4, 'rgba(60,130,255,0.9)', 0.55);
} else {
  // ---- better materials: real glass flasks with refraction, liquid, shadows and caustic light
  cam.position.set(0, 2.7, 9.6); cam.lookAt(0, 1.35, 0);
  const back = new THREE.SpotLight('#9fc6ff', 60, 30, 0.5, 0.8); back.position.set(0, 2.2, -7); back.target.position.set(0, 1.6, 0); scene.add(back); scene.add(back.target);
  floor(0, '#0a0c10'); key(-3, 8, 4, 140, '#fff6ec'); key(4, 6, -3, 70, '#dfe8ff');
  const prof = []; const P = (x, y) => prof.push(new THREE.Vector2(x, y));
  for (let i = 0; i <= 28; i++) { const a = -Math.PI / 2 + i / 28 * Math.PI * 0.86; P(Math.max(0.001, Math.cos(a) * 1.05), 1.07 + Math.sin(a) * 1.05); }
  P(0.3, 2.25); P(0.28, 3.0); P(0.34, 3.06);
  const inner = prof.map(v => new THREE.Vector2(Math.max(0.001, v.x - 0.05), v.y + 0.03));
  function flask(x, temp, label, col, level) {
    const grp = new THREE.Group(); grp.position.x = x; scene.add(grp);
    const glassM = new THREE.MeshPhysicalMaterial({ color: '#ffffff', transmission: 1, ior: 1.5, thickness: 0.12, roughness: 0.03, metalness: 0, clearcoat: 1, clearcoatRoughness: 0.02, specularIntensity: 1, envMapIntensity: 1.6, side: THREE.DoubleSide, transparent: true });
    const gl = new THREE.Mesh(new THREE.LatheGeometry(prof, 128), glassM); gl.castShadow = true; gl.renderOrder = 3; glassM.depthWrite = false; grp.add(gl);
    const liq = inner.filter(v => v.y <= level).concat([new THREE.Vector2(0.001, level)]);
    const lm = new THREE.MeshPhysicalMaterial({ color: col, roughness: 0.12, clearcoat: 1, transparent: true, opacity: 0.88, emissive: new THREE.Color(col), emissiveIntensity: 0.35, envMapIntensity: 1.2 });
    const lq = new THREE.Mesh(new THREE.LatheGeometry(liq, 128), lm); lq.castShadow = true; lq.renderOrder = 1; grp.add(lq);
    const top = new THREE.Mesh(new THREE.CircleGeometry(liq[liq.length - 2].x, 96), new THREE.MeshPhysicalMaterial({ color: col, roughness: 0.04, clearcoat: 1, transparent: true, opacity: 0.95, emissive: new THREE.Color(col), emissiveIntensity: 0.6 })); top.rotation.x = -Math.PI / 2; top.position.y = level; top.renderOrder = 2; grp.add(top);
    for (let i = 0; i < 22; i++) { const b = new THREE.Mesh(new THREE.SphereGeometry(0.025 + Math.random() * 0.04, 16, 12), new THREE.MeshPhysicalMaterial({ color: '#ffffff', roughness: 0, clearcoat: 1, transparent: true, opacity: 0.55, envMapIntensity: 2.5 })); const a = Math.random() * 6.28, rr = Math.random() * 0.7; b.position.set(Math.cos(a) * rr, 0.2 + Math.random() * (level - 0.3), Math.sin(a) * rr); grp.add(b); }
    glowDisc(x, 0.012, 0.25, 1.8, col, 0.45);
    const c = document.createElement('canvas'); c.width = 512; c.height = 200; const g = c.getContext('2d');
    g.fillStyle = '#ffffff'; g.font = '700 120px Inter, Arial'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.shadowColor = 'rgba(0,0,0,0.8)'; g.shadowBlur = 12; g.fillText(temp + '°', 256, 100);
    const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace;
    
  }
  flask(-1.55, 38, 'CPU', '#3fb6ff', 0.95);
  flask(1.55, 50, 'GPU', '#2fd38a', 1.3);
}
r.render(scene, cam); window.done = true;
