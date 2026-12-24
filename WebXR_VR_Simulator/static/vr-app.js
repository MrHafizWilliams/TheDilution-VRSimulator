/**
 * THE DILUTION - Spacious 4-Section Sterile Dilution Compounding Medicine Robot Workstation (WebXR VR + Desktop 3D)
 * Generous White-and-Glass Sterile Cleanroom Enclosure (1.44m W x 1.32m D x 0.86m H at 1:1 Lab Scale, 2.0x Walkthrough):
 *   Center: Central 6-Axis Robotic Arm (Official Elephant Robotics myCobot 280 Pi + Adaptive Gripper, 1.45x scaled)
 *           mounted squarely in the center with wide open floor space separating all 4 corner sections.
 *   Section 1 — Empty Tray Area (Back-Left): Spacious elevated deck with 2 stainless racks of 24 empty dosing bottles
 *   Section 2 — Microdosing & Mixing Station (Front-Left):
 *       - 8-Canister Rotary Carousel Canister Dispenser (4 medicines M1-M4 + 4 diluents D1-D4)
 *       - Clamping Nest & Built-in Load Cell Scale with crisp live digital weight LCD
 *       - Integrated Orbital Mixer (smooth circular orbital shaking)
 *       - Inline Barcode Labeler (thermal label roll + extending barcode applicator arm)
 *   Section 3 — Prepared Bottle Area (Back-Right): Roomy 4-Slot Labeled Storage Grid (numbered 1-4)
 *   Section 4 — Compartment Area (Front-Right): Spacious Transparent Pickup Hatch with hinged glass door & keypad
 */

import * as THREE from '/vr-assets/vendor/three.module.min.js';

const loadingEl = document.getElementById('vr-loading');
const loadStatusEl = document.getElementById('vr-load-status');
const btnEnterVR = document.getElementById('btn-enter-vr');
const httpsWarnEl = document.getElementById('https-warn');
const scaleBadgeEl = document.getElementById('scale-badge');
const btnAutoDemo = document.getElementById('btn-auto-demo');
const btnRunBatch = document.getElementById('btn-run-batch');
const btnStaffReady = document.getElementById('btn-staff-ready');
const btnToggleScale = document.getElementById('btn-toggle-scale');
const btnLiveSync = document.getElementById('btn-live-sync');
const btnResetPos = document.getElementById('btn-reset-pos');
const btnCollectHatch = document.getElementById('btn-collect-hatch');
const vrStageTitleEl = document.getElementById('vr-stage-title');
const vrStageDescEl = document.getElementById('vr-stage-desc');
const vrScaleReadoutEl = document.getElementById('vr-scale-readout');
const vrBatchLblEl = document.getElementById('vr-batch-lbl');
const vrPrepCountEl = document.getElementById('vr-prep-count');

// --- Scene & WebXR Renderer ---
const container = document.getElementById('vr-canvas-wrap');
const scene = new THREE.Scene();
scene.background = new THREE.Color(0x0b1524);

const camera = new THREE.PerspectiveCamera(56, window.innerWidth / window.innerHeight, 0.02, 48);
const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.08;
renderer.xr.enabled = true;
renderer.xr.setReferenceSpaceType('local-floor');
container.appendChild(renderer.domElement);

const BENCH_TOP_Y = 0.66; // Architectural hospital compounding island height so 2.24m x 2.04m isolator sits at majestic eye level!
const ARM_SCALE = 1.90;   // Scales central 6-axis arm & exact IK targets cleanly for grand 2.24m x 2.04m enclosure!
const PEDESTAL_TOP_Y = 0.200;
const ikPos = (x0, y0, z0) => new THREE.Vector3(x0 * ARM_SCALE, PEDESTAL_TOP_Y + (y0 - 0.120) * ARM_SCALE, z0 * ARM_SCALE);

const playerRig = new THREE.Group();
playerRig.position.set(0, 0, 2.38);
scene.add(playerRig);
playerRig.add(camera);

const desktopCam = { yaw: -0.54, pitch: 0.42, dist: 3.35, target: new THREE.Vector3(0, 1.32, 0) };
let isPointerDown = false;
let prevPointer = { x: 0, y: 0 };
let pointerDragDist = 0;

// --- Hospital Cleanroom Studio Lighting ---
scene.add(new THREE.HemisphereLight(0xedf6fc, 0x455364, 1.15));
const keyLight = new THREE.DirectionalLight(0xffffff, 1.32);
keyLight.position.set(-3.2, 6.0, 4.2);
scene.add(keyLight);
const fillLight = new THREE.DirectionalLight(0xc6e9ff, 0.65);
fillLight.position.set(4.2, 3.6, 2.2);
scene.add(fillLight);
const chamberLight = new THREE.PointLight(0xf6fcff, 1.25, 4.6);
chamberLight.position.set(0, BENCH_TOP_Y + 1.08, 0.0);
scene.add(chamberLight);

const texLoader = new THREE.TextureLoader();
function loadTex(fileName) {
  const t = texLoader.load(`/vr-assets/textures/${fileName}`);
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}
function loadTiledTex(fileName, rx, ry) {
  const t = loadTex(fileName);
  t.wrapS = THREE.RepeatWrapping;
  t.wrapT = THREE.RepeatWrapping;
  t.repeat.set(rx, ry);
  return t;
}

// --- Shared PBR Materials (Realistic Hospital-Pharmaceutical Textures & Crisp White-and-Glass Isolator) ---
const mats = {
  enclosureWhite: new THREE.MeshStandardMaterial({ color: 0xf7fafc, metalness: 0.04, roughness: 0.34 }),
  enclosureTrim: new THREE.MeshStandardMaterial({ color: 0xd6e0ea, metalness: 0.38, roughness: 0.38 }),
  deckGrey: new THREE.MeshStandardMaterial({ map: loadTiledTex('sterile_deck_corian.png', 3, 3), color: 0xffffff, metalness: 0.04, roughness: 0.44 }),
  zoneMat: new THREE.MeshStandardMaterial({ color: 0xdbe3ec, metalness: 0.04, roughness: 0.50 }),
  pedestalWhite: new THREE.MeshStandardMaterial({ color: 0xf2f6fa, metalness: 0.05, roughness: 0.38 }),
  glassWall: new THREE.MeshPhysicalMaterial({
    color: 0xdff5ff, transparent: true, opacity: 0.13, roughness: 0.04, metalness: 0.04, depthWrite: false
  }),
  hatchGlass: new THREE.MeshPhysicalMaterial({
    color: 0xcffafe, transparent: true, opacity: 0.22, roughness: 0.05, metalness: 0.08, depthWrite: false
  }),
  chrome: new THREE.MeshStandardMaterial({ color: 0xdde5ee, metalness: 0.88, roughness: 0.16 }),
  stainless: new THREE.MeshStandardMaterial({ map: loadTiledTex('brushed_stainless_steel.png', 3, 2), color: 0xe6edf2, metalness: 0.72, roughness: 0.32 }),
  stainlessDark: new THREE.MeshStandardMaterial({ color: 0x64748b, metalness: 0.68, roughness: 0.40 }),
  islandWhite: new THREE.MeshStandardMaterial({ color: 0xf2f6fa, metalness: 0.05, roughness: 0.42 }),
  darkMetal: new THREE.MeshStandardMaterial({ color: 0x1e293b, metalness: 0.55, roughness: 0.45 }),
  cableBlack: new THREE.MeshStandardMaterial({ color: 0x161b22, metalness: 0.15, roughness: 0.72 }),
  yellow: new THREE.MeshStandardMaterial({ color: 0xf5c710, roughness: 0.4 }),
  redBtn: new THREE.MeshStandardMaterial({ color: 0xdc1a1a, roughness: 0.35 }),
  vialGlass: new THREE.MeshPhysicalMaterial({ color: 0xe6f7ff, transparent: true, opacity: 0.58, roughness: 0.08, metalness: 0.05 }),
  vialCapWhite: new THREE.MeshStandardMaterial({ color: 0xf1f5f9, roughness: 0.38 }),
  labelPaper: new THREE.MeshStandardMaterial({ color: 0xfefefe, roughness: 0.6 }),
  esdMat: new THREE.MeshStandardMaterial({ color: 0x1a2b40, roughness: 0.65 }),
  wallPanel: new THREE.MeshStandardMaterial({ map: loadTiledTex('hospital_wall_cladding.png', 5, 2), color: 0xffffff, roughness: 0.52 }),
  tealStripe: new THREE.MeshStandardMaterial({ color: 0x0d8a8a, roughness: 0.46 }),
  mullion: new THREE.MeshStandardMaterial({ color: 0xb6c3cd, metalness: 0.72, roughness: 0.36 }),
  epoxyFloor: new THREE.MeshStandardMaterial({ map: loadTiledTex('hospital_floor_terrazzo.png', 7, 6), color: 0xffffff, roughness: 0.40 }),
  floorSeam: new THREE.MeshStandardMaterial({ color: 0x8fa3b5, roughness: 0.6 }),
  ceiling: new THREE.MeshStandardMaterial({ color: 0xebf1f5, roughness: 0.65 }),
  hepa: new THREE.MeshStandardMaterial({ map: loadTiledTex('hepa_perforated_grille.png', 2, 2), color: 0xffffff, metalness: 0.58, roughness: 0.48 }),
  winGlass: new THREE.MeshStandardMaterial({ color: 0xc2ecfa, transparent: true, opacity: 0.16, roughness: 0.08, depthWrite: false }),
  corridor: new THREE.MeshStandardMaterial({ color: 0x294d66, roughness: 0.6 }),
  bezel: new THREE.MeshStandardMaterial({ color: 0x141c26, metalness: 0.3, roughness: 0.5 }),
  ledTroffer: new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xeef8ff, emissiveIntensity: 1.55 }),
  amberGlass: new THREE.MeshStandardMaterial({ color: 0x9e470d, transparent: true, opacity: 0.82, roughness: 0.14 }),
  clearGlass: new THREE.MeshStandardMaterial({ color: 0xd6f5ff, transparent: true, opacity: 0.56, roughness: 0.1 }),
  capTeal: new THREE.MeshStandardMaterial({ color: 0x0ab8a3, roughness: 0.42 }),
  capBlue: new THREE.MeshStandardMaterial({ color: 0x1470db, roughness: 0.42 }),
  capWhite: new THREE.MeshStandardMaterial({ color: 0xf0f5f7, roughness: 0.5 }),
  bin: new THREE.MeshStandardMaterial({ color: 0x247aad, roughness: 0.55 }),
};

const interactables = [];

function addBox(parent, w, h, d, x, y, z, mat, actionId = null) {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
  m.position.set(x, y, z);
  parent.add(m);
  if (actionId) { m.userData.actionId = actionId; interactables.push(m); }
  return m;
}
function addCyl(parent, rTop, rBot, h, x, y, z, mat, seg = 20, actionId = null) {
  const m = new THREE.Mesh(new THREE.CylinderGeometry(rTop, rBot, h, seg), mat);
  m.position.set(x, y, z);
  parent.add(m);
  if (actionId) { m.userData.actionId = actionId; interactables.push(m); }
  return m;
}
function addPlane(parent, w, h, x, y, z, rx, ry, rz, fileName, emissiveBoost = 0) {
  const tex = loadTex(fileName);
  const mat = new THREE.MeshStandardMaterial({
    map: tex, roughness: 0.5,
    emissive: emissiveBoost > 0 ? new THREE.Color(0xffffff) : new THREE.Color(0x000000),
    emissiveMap: emissiveBoost > 0 ? tex : null,
    emissiveIntensity: emissiveBoost,
  });
  const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), mat);
  m.position.set(x, y, z);
  m.rotation.set(rx, ry, rz);
  parent.add(m);
  return m;
}
function addPharmaBottle(parent, x, y, z, diam, height, glassMat, capMat) {
  const g = new THREE.Group();
  g.position.set(x, y, z);
  parent.add(g);
  const r = diam * 0.5;
  const bH = height * 0.72, nH = height * 0.14, cH = height * 0.14;
  addCyl(g, r, r, bH, 0, bH * 0.5, 0, glassMat, 14);
  addCyl(g, r * 0.48, r * 0.48, nH, 0, bH + nH * 0.5, 0, glassMat, 12);
  addCyl(g, r * 0.54, r * 0.54, cH, 0, bH + nH + cH * 0.5, 0, capMat, 12);
}

function makeBarcodeTexture(codeText = 'DIL-RX-2026') {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 128;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#ffffff'; ctx.fillRect(0, 0, 256, 128);
  ctx.fillStyle = '#0d9488'; ctx.fillRect(0, 0, 256, 22);
  ctx.fillStyle = '#ffffff'; ctx.font = 'bold 14px monospace';
  ctx.fillText('THE DILUTION • STERILE RX', 12, 16);
  ctx.fillStyle = '#0f172a';
  let x = 14;
  for (let i = 0; i < 42; i++) {
    const w = ((i * 7 + 3) % 4 === 0) ? 5 : ((i % 3 === 0) ? 3 : 2);
    ctx.fillRect(x, 30, w, 64);
    x += w + ((i % 2 === 0) ? 2 : 3);
    if (x > 240) break;
  }
  ctx.font = 'bold 18px monospace';
  ctx.fillText(codeText, 16, 114);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}
const barcodeLabelMat = new THREE.MeshStandardMaterial({ map: makeBarcodeTexture('DIL-RX-2026'), roughness: 0.45 });

function makeBadgeTexture(numStr, titleStr, subStr, accentHex = '#38bdf8') {
  const c = document.createElement('canvas');
  c.width = 384; c.height = 104;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#0a1626'; ctx.fillRect(0, 0, 384, 104);
  ctx.strokeStyle = accentHex; ctx.lineWidth = 5; ctx.strokeRect(3, 3, 378, 98);
  ctx.fillStyle = accentHex; ctx.fillRect(10, 10, 68, 84);
  ctx.fillStyle = '#07101c'; ctx.font = 'bold 40px "Segoe UI", sans-serif';
  ctx.textAlign = 'center'; ctx.fillText(numStr, 44, 66);
  ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 23px "Segoe UI", sans-serif';
  ctx.textAlign = 'left'; ctx.fillText(titleStr, 92, 46);
  ctx.fillStyle = '#94a3b8'; ctx.font = '17px "Segoe UI", sans-serif';
  ctx.fillText(subStr, 92, 78);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

// =========================================================================
// 1. Grand Hospital Sterile Compounding Pharmacy Cleanroom Suite
//    (13.6m W x 10.6m D x 4.1m H — Realistic Textures, Clean Perimeter Furniture!)
// =========================================================================
const envRoot = new THREE.Group();
scene.add(envRoot);

const ceilY = 4.10;
const roomMidY = ceilY * 0.5;
const backZ = -3.80;
const sideX = 6.80;

// Seamless Hospital Terrazzo Floor + Cleanroom Safety Perimeter Border
addBox(envRoot, 14.2, 0.08, 11.4, 0, -0.04, 1.5, mats.epoxyFloor);
addBox(envRoot, 4.10, 0.004, 0.035, 0, 0.002,  2.35, mats.tealStripe);
addBox(envRoot, 4.10, 0.004, 0.035, 0, 0.002, -1.75, mats.tealStripe);
addBox(envRoot, 0.035, 0.004, 4.14, -2.05, 0.002, 0.30, mats.tealStripe);
addBox(envRoot, 0.035, 0.004, 4.14,  2.05, 0.002, 0.30, mats.tealStripe);

// Modular Hygienic Hospital HPL Cleanroom Walls + Cove Kickplates + Teal Dado Stripe
addBox(envRoot, 13.8, ceilY, 0.14, 0, roomMidY, backZ, mats.wallPanel);
addBox(envRoot, 0.14, ceilY, 10.8, -sideX, roomMidY, 1.5, mats.wallPanel);
addBox(envRoot, 0.14, ceilY, 10.8,  sideX, roomMidY, 1.5, mats.wallPanel);
addBox(envRoot, 13.8, ceilY, 0.14, 0, roomMidY, 6.8, mats.wallPanel);

addBox(envRoot, 13.6, 0.22, 0.025, 0, 0.11, backZ + 0.08, mats.stainlessDark);
addBox(envRoot, 13.6, 0.11, 0.014, 0, 1.08, backZ + 0.075, mats.tealStripe);
addBox(envRoot, 0.014, 0.11, 10.6, -sideX + 0.075, 1.08, 1.5, mats.tealStripe);
addBox(envRoot, 0.014, 0.11, 10.6,  sideX - 0.075, 1.08, 1.5, mats.tealStripe);
for (let mx = -6.0; mx <= 6.01; mx += 1.5) addBox(envRoot, 0.038, ceilY, 0.025, mx, roomMidY, backZ + 0.075, mats.mullion);

// Back-Left: Large Photorealistic Hospital Corridor Observation Window (3.40m x 1.92m!)
const winG = new THREE.Group();
winG.position.set(-3.50, 1.96, backZ + 0.08);
envRoot.add(winG);
addBox(winG, 3.56, 2.06, 0.05, 0, 0, -0.02, mats.mullion);
addPlane(winG, 3.40, 1.91, 0, 0, 0.012, 0, 0, 0, 'hospital_corridor_window.png', 0.42);
addBox(winG, 3.40, 1.91, 0.010, 0, 0, 0.026, mats.winGlass);
addBox(winG, 3.64, 0.07, 0.12, 0, -1.04, 0.035, mats.stainless);

// Center-Top: Backlit Hospital Sterile Compounding Pharmacy Plaque
addBox(envRoot, 3.30, 0.84, 0.04, 0, 3.22, backZ + 0.09, mats.bezel);
addPlane(envRoot, 3.20, 0.80, 0, 3.22, backZ + 0.115, 0, 0, 0, 'hospital_pharmacy_wall_sign.png', 0.36);

// Back-Right: Large Clinical Pharmacy EHR Telemetry Monitor + Tidy Credenza
addBox(envRoot, 2.26, 1.30, 0.05, 3.40, 2.05, backZ + 0.09, mats.bezel);
addPlane(envRoot, 2.16, 1.22, 3.40, 2.05, backZ + 0.120, 0, 0, 0, 'hospital_ehr_telemetry_screen.png', 0.48);
const credG = new THREE.Group();
credG.position.set(3.40, 0, backZ + 0.42);
envRoot.add(credG);
addBox(credG, 2.40, 0.88, 0.62, 0, 0.44, 0, mats.islandWhite);
addBox(credG, 2.46, 0.04, 0.66, 0, 0.90, 0, mats.stainless);
for (let i = 0; i < 5; i++) {
  const amber = i % 2 === 0;
  addPharmaBottle(credG, -0.80 + i * 0.40, 0.92, -0.05, 0.095, 0.24, amber ? mats.amberGlass : mats.clearGlass, amber ? mats.capWhite : mats.capTeal);
}

// Left Perimeter Wall: Clean Hospital Cold-Chain Refrigerator (4°C) + Biosafety Hood (well clear of center!)
const fridgeG = new THREE.Group();
fridgeG.position.set(-sideX + 0.55, 0, -1.75);
fridgeG.rotation.y = Math.PI / 2;
envRoot.add(fridgeG);
addBox(fridgeG, 1.15, 2.25, 0.86, 0, 1.125, 0, mats.islandWhite);
addBox(fridgeG, 1.08, 0.24, 0.03, 0, 2.08, 0.44, mats.bezel);
addBox(fridgeG, 0.96, 1.60, 0.02, 0, 1.06, 0.435, mats.winGlass);
addBox(fridgeG, 0.03, 0.46, 0.04, 0.42, 1.14, 0.46, mats.chrome);
for (let s = 0; s < 4; s++) {
  const sy = 0.42 + s * 0.38;
  addBox(fridgeG, 0.94, 0.02, 0.64, 0, sy, 0.04, mats.stainless);
  for (let b = 0; b < 4; b++) {
    addPharmaBottle(fridgeG, -0.30 + b * 0.20, sy + 0.01, 0.14, 0.08, 0.19, (s + b) % 2 === 0 ? mats.amberGlass : mats.clearGlass, b % 2 === 0 ? mats.capTeal : mats.capBlue);
  }
}

const hoodG = new THREE.Group();
hoodG.position.set(-sideX + 0.56, 0, 0.65);
hoodG.rotation.y = Math.PI / 2;
envRoot.add(hoodG);
addBox(hoodG, 1.85, 0.85, 0.84, 0, 0.425, 0, mats.stainlessDark);
addBox(hoodG, 1.90, 0.05, 0.88, 0, 0.875, 0.02, mats.stainless);
addBox(hoodG, 1.85, 1.18, 0.10, 0, 1.48, -0.37, mats.islandWhite);
addBox(hoodG, 0.08, 1.18, 0.84, -0.89, 1.48, 0, mats.islandWhite);
addBox(hoodG, 0.08, 1.18, 0.84,  0.89, 1.48, 0, mats.islandWhite);
addBox(hoodG, 1.90, 0.34, 0.88, 0, 2.22, 0.02, mats.islandWhite);
addBox(hoodG, 1.66, 0.04, 0.14, 0, 2.02, 0, mats.ledTroffer);
addBox(hoodG, 1.72, 0.58, 0.015, 0, 1.64, 0.41, mats.winGlass);

// Right Perimeter Wall: Authentic USP <797> Protocol Placard + Clinical Pharmacy Verification Bench
addBox(envRoot, 0.035, 1.56, 1.18, sideX - 0.09, 1.85, -1.75, mats.mullion);
addPlane(envRoot, 1.12, 1.50, sideX - 0.112, 1.85, -1.75, 0, -Math.PI / 2, 0, 'hospital_poster_usp797.png', 0.18);

const rightBenchG = new THREE.Group();
rightBenchG.position.set(sideX - 0.56, 0, 0.45);
rightBenchG.rotation.y = -Math.PI / 2;
envRoot.add(rightBenchG);
addBox(rightBenchG, 2.80, 0.86, 0.84, 0, 0.43, 0, mats.islandWhite);
addBox(rightBenchG, 2.86, 0.05, 0.88, 0, 0.885, 0, mats.stainless);
addBox(rightBenchG, 0.58, 0.36, 0.03, 0.65, 1.24, -0.18, mats.bezel);
addPlane(rightBenchG, 0.54, 0.31, 0.65, 1.24, -0.162, 0, 0, 0, 'hospital_ehr_telemetry_screen.png', 0.40);
addBox(rightBenchG, 0.28, 0.08, 0.30, -0.55, 0.95, 0, mats.islandWhite);
addBox(rightBenchG, 0.24, 0.26, 0.24, -0.55, 1.12, -0.02, mats.winGlass);

// Ceiling + Perforated HEPA Diffuser Arrays + Daylight LED Troffers
addBox(envRoot, 14.0, 0.10, 11.0, 0, ceilY, 1.5, mats.ceiling);
addBox(envRoot, 1.65, 0.06, 1.65, -0.95, ceilY - 0.06, 0.0, mats.hepa);
addBox(envRoot, 1.65, 0.06, 1.65,  0.95, ceilY - 0.06, 0.0, mats.hepa);
addBox(envRoot, 2.2, 0.03, 0.45, -3.4, ceilY - 0.055, 0.0, mats.ledTroffer);
addBox(envRoot, 2.2, 0.03, 0.45,  3.4, ceilY - 0.055, 0.0, mats.ledTroffer);
addBox(envRoot, 2.8, 0.03, 0.45,  0.0, ceilY - 0.055, 2.8, mats.ledTroffer);

// Architectural Hospital Equipment Island Base (2.64m W x 2.38m D, Top Y = 0.66m)
const workbenchGroup = new THREE.Group();
envRoot.add(workbenchGroup);
const islW = 2.64, islD = 2.38;
addBox(workbenchGroup, islW, 0.05, islD, 0, BENCH_TOP_Y - 0.025, 0, mats.stainless);
addBox(workbenchGroup, islW - 0.06, 0.036, islD - 0.06, 0, BENCH_TOP_Y - 0.068, 0, mats.tealStripe);
addBox(workbenchGroup, islW - 0.12, 0.52, islD - 0.12, 0, 0.315, 0, mats.islandWhite);
addBox(workbenchGroup, islW - 0.24, 0.07, islD - 0.24, 0, 0.035, 0, mats.stainlessDark);
addBox(workbenchGroup, 2.34, 0.004, 2.14, 0, BENCH_TOP_Y + 0.002, 0, mats.esdMat);
for (const cx of [-0.78, 0, 0.78]) {
  addBox(workbenchGroup, 0.70, 0.44, 0.018, cx, 0.32, (islD - 0.10) * 0.5, mats.stainless);
  addBox(workbenchGroup, 0.20, 0.016, 0.022, cx, 0.47, (islD - 0.06) * 0.5, mats.stainlessDark);
}

// Left Front Free-Standing VR Controls Guide Pedestal (clear of the 2.64m island!)
const guideG = new THREE.Group();
guideG.position.set(-1.62, 1.06, 1.24);
guideG.rotation.set(-0.22, 0.44, 0);
workbenchGroup.add(guideG);
addCyl(guideG, 0.16, 0.16, 0.028, 0, -1.04, -0.04, mats.stainlessDark, 18);
addCyl(guideG, 0.022, 0.022, 1.04, 0, -0.52, -0.04, mats.stainless, 14);
addBox(guideG, 0.42, 0.295, 0.016, 0, 0, -0.008, mats.bezel, 'vr_scale_toggle');
addPlane(guideG, 0.405, 0.280, 0, 0, 0, 0, 0, 0, 'vr_controls_card.png', 0.35);

// Right Front Free-Standing Interactive 3D Clinical Control Kiosk (Run Batch / Staff Ready Toggle)
const kioskG = new THREE.Group();
kioskG.position.set(1.62, 1.06, 1.24);
kioskG.rotation.set(-0.24, -0.44, 0);
workbenchGroup.add(kioskG);
addCyl(kioskG, 0.16, 0.16, 0.028, 0, -1.04, -0.04, mats.stainlessDark, 18);
addCyl(kioskG, 0.022, 0.022, 1.04, 0, -0.52, -0.04, mats.stainless, 14);
addBox(kioskG, 0.42, 0.295, 0.02, 0, 0, -0.01, mats.bezel);
const kioskCanvas = document.createElement('canvas');
kioskCanvas.width = 512; kioskCanvas.height = 360;
const kioskCtx = kioskCanvas.getContext('2d');
const kioskTex = new THREE.CanvasTexture(kioskCanvas);
kioskTex.colorSpace = THREE.SRGBColorSpace;
const kioskScreen = new THREE.Mesh(new THREE.PlaneGeometry(0.40, 0.27), new THREE.MeshBasicMaterial({ map: kioskTex }));
kioskScreen.position.set(0, 0, 0.002);
kioskG.add(kioskScreen);
addBox(kioskG, 0.165, 0.072, 0.014, -0.095, -0.076, 0.005, mats.capTeal, 'run_batch');
addBox(kioskG, 0.165, 0.072, 0.014,  0.095, -0.076, 0.005, mats.yellow, 'toggle_staff_ready');

// =========================================================================
// 2. GRAND White-and-Glass Sterile Dilution Compounding Robot Workstation
//    2.24m W x 2.04m D x 1.18m H — Wide open sterile floor separating Center Robot & 4 Sections!
// =========================================================================
const machineRoot = new THREE.Group();
machineRoot.position.set(0, BENCH_TOP_Y, 0);
scene.add(machineRoot);

const W = 2.24, D = 2.04, H = 1.18;
const xL = -W / 2, xR = W / 2;   // -1.12 .. +1.12
const zB = -D / 2, zF = D / 2;   // -1.02 .. +1.02
const yBase = 0.04, yRoof = 1.22;
const postW = 0.050;

// 4 Heavy-Duty Leveling Feet
for (const [fx, fz] of [[xL + 0.09, zB + 0.09], [xR - 0.09, zB + 0.09], [xL + 0.09, zF - 0.09], [xR - 0.09, zF - 0.09]]) {
  addCyl(machineRoot, 0.036, 0.042, 0.04, fx, 0.020, fz, mats.darkMetal, 16);
}

// Structural White Plinth & Corian Sterile Interior Deck (Top Y = 0.086m)
addBox(machineRoot, W, 0.042, D, 0, 0.060, 0, mats.enclosureWhite);
addBox(machineRoot, W - 0.08, 0.008, D - 0.08, 0, 0.082, 0, mats.deckGrey);

// 4 Clean Flush Corner Zone Pads (Generously separated from Central Robot!) + Teal Safety Ring
addBox(machineRoot, 0.82, 0.002, 0.72, -0.62, 0.087, -0.56, mats.zoneMat); // 01 Empty Tray Zone
addBox(machineRoot, 0.92, 0.002, 0.78, -0.56, 0.087,  0.52, mats.zoneMat); // 02 Microdosing & Mixing Zone
addBox(machineRoot, 0.80, 0.002, 0.72,  0.62, 0.087, -0.56, mats.zoneMat); // 03 Prepared Bottle Zone
addBox(machineRoot, 0.80, 0.002, 0.74,  0.62, 0.087,  0.54, mats.zoneMat); // 04 Compartment Hatch Zone
const centerRingMat = new THREE.MeshStandardMaterial({ color: 0x0d9488, emissive: 0x0d9488, emissiveIntensity: 0.24, roughness: 0.4 });
const centerRing = new THREE.Mesh(new THREE.RingGeometry(0.205, 0.225, 48), centerRingMat);
centerRing.rotation.x = -Math.PI / 2;
centerRing.position.set(0, 0.0875, 0);
machineRoot.add(centerRing);

// 4 Corner Posts + Top & Bottom White Structural Frame Rails + Slim Mullions
for (const [px, pz] of [[xL + postW / 2, zB + postW / 2], [xR - postW / 2, zB + postW / 2], [xL + postW / 2, zF - postW / 2], [xR - postW / 2, zF - postW / 2]]) {
  addBox(machineRoot, postW, H, postW, px, yBase + H / 2, pz, mats.enclosureWhite);
}
addBox(machineRoot, W, postW, postW, 0, yRoof - postW / 2, zB + postW / 2, mats.enclosureWhite);
addBox(machineRoot, W, postW, postW, 0, yRoof - postW / 2, zF - postW / 2, mats.enclosureWhite);
addBox(machineRoot, postW, postW, D, xL + postW / 2, yRoof - postW / 2, 0, mats.enclosureWhite);
addBox(machineRoot, postW, postW, D, xR - postW / 2, yRoof - postW / 2, 0, mats.enclosureWhite);
addBox(machineRoot, W, 0.088, postW, 0, yBase + 0.044, zB + postW / 2, mats.enclosureWhite);
addBox(machineRoot, W, 0.088, postW, 0, yBase + 0.044, zF - postW / 2, mats.enclosureWhite);
addBox(machineRoot, postW, 0.088, D, xL + postW / 2, yBase + 0.044, 0, mats.enclosureWhite);
addBox(machineRoot, postW, 0.088, D, xR - postW / 2, yBase + 0.044, 0, mats.enclosureWhite);
addBox(machineRoot, 0.026, H - 0.08, 0.026, 0, yBase + H / 2, zB + 0.022, mats.enclosureTrim);
addBox(machineRoot, 0.026, H - 0.08, 0.026, xL + 0.022, yBase + H / 2, 0, mats.enclosureTrim);
addBox(machineRoot, 0.026, H - 0.08, 0.026, xR - 0.022, yBase + H / 2, 0, mats.enclosureTrim);

// Ultra-Clear Laminated Safety Glass Panels (All 4 Sides + Glass Roof)
addBox(machineRoot, W - 0.10, H - 0.14, 0.008, 0, yBase + H / 2 + 0.02, zB + 0.022, mats.glassWall);
addBox(machineRoot, W - 0.10, H - 0.14, 0.008, 0, yBase + H / 2 + 0.02, zF - 0.022, mats.glassWall);
addBox(machineRoot, 0.008, H - 0.14, D - 0.10, xL + 0.022, yBase + H / 2 + 0.02, 0, mats.glassWall);
addBox(machineRoot, 0.008, H - 0.14, D - 0.10, xR - 0.022, yBase + H / 2 + 0.02, 0, mats.glassWall);
addBox(machineRoot, W - 0.10, 0.008, D - 0.10, 0, yRoof - 0.020, 0, mats.glassWall);

// Sculpted Overhead HEPA Laminar Flow Canopy + Live Status Display
const hepaUnit = new THREE.Group();
hepaUnit.position.set(0.0, yRoof + 0.090, -0.42);
machineRoot.add(hepaUnit);
addBox(hepaUnit, 0.92, 0.165, 0.54, 0, 0, 0, mats.enclosureWhite);
addBox(hepaUnit, 0.76, 0.018, 0.38, 0, 0.086, 0, mats.hepa);

const statusCanvas = document.createElement('canvas');
statusCanvas.width = 768; statusCanvas.height = 176;
const statusCtx = statusCanvas.getContext('2d');
const statusTex = new THREE.CanvasTexture(statusCanvas);
statusTex.colorSpace = THREE.SRGBColorSpace;
addBox(hepaUnit, 0.82, 0.140, 0.014, 0, 0, 0.274, mats.bezel);
const statusPlane = new THREE.Mesh(new THREE.PlaneGeometry(0.79, 0.128), new THREE.MeshBasicMaterial({ map: statusTex }));
statusPlane.position.set(0, 0, 0.285);
hepaUnit.add(statusPlane);

// Clickable Front Emergency Stop Mushroom Button
const estopG = new THREE.Group();
estopG.position.set(0.0, 0.105, zF + 0.044);
machineRoot.add(estopG);
addBox(estopG, 0.115, 0.068, 0.088, 0, -0.016, 0, mats.enclosureWhite, 'estop');
addCyl(estopG, 0.036, 0.036, 0.012, 0, 0.022, 0, mats.yellow, 18, 'estop');
const eStopCap = addCyl(estopG, 0.026, 0.026, 0.024, 0, 0.040, 0, mats.redBtn, 18, 'estop');

// Upright Red / Amber / Green Status Tower Light (rear-right roof corner)
const towerG = new THREE.Group();
towerG.position.set(xR - 0.060, yRoof + 0.006, zB + 0.060);
machineRoot.add(towerG);
addCyl(towerG, 0.033, 0.033, 0.016, 0, 0.008, 0, mats.darkMetal, 14, 'tower_cycle');
addCyl(towerG, 0.010, 0.010, 0.20, 0, 0.105, 0, mats.chrome, 12, 'tower_cycle');
const towerMats = {
  green: new THREE.MeshStandardMaterial({ color: 0x0e471a, emissive: 0x19f259, emissiveIntensity: 2.2, roughness: 0.25 }),
  amber: new THREE.MeshStandardMaterial({ color: 0x5c3808, emissive: 0x000000, emissiveIntensity: 2.2, roughness: 0.25 }),
  red:   new THREE.MeshStandardMaterial({ color: 0x520d0d, emissive: 0x000000, emissiveIntensity: 2.4, roughness: 0.25 }),
};
addCyl(towerG, 0.033, 0.033, 0.056, 0, 0.230, 0, towerMats.green, 18, 'tower_cycle');
addCyl(towerG, 0.033, 0.033, 0.056, 0, 0.292, 0, towerMats.amber, 18, 'tower_cycle');
addCyl(towerG, 0.033, 0.033, 0.056, 0, 0.354, 0, towerMats.red, 18, 'tower_cycle');
addCyl(towerG, 0.032, 0.032, 0.018, 0, 0.392, 0, mats.enclosureWhite, 16);
const towerHalo = new THREE.PointLight(0x19f259, 1.1, 1.65);
towerHalo.position.set(0, 0.29, 0);
towerG.add(towerHalo);

// Central White Robotic Arm Pedestal (Exact Center X=0, Z=0, Top Y=0.200m) + Clean Rear Floor Conduit
addBox(machineRoot, 0.265, 0.112, 0.265, 0, 0.144, 0, mats.pedestalWhite);
addBox(machineRoot, 0.295, 0.014, 0.295, 0, 0.094, 0, mats.enclosureTrim);
addBox(machineRoot, 0.275, 0.006, 0.275, 0, 0.198, 0, mats.stainless);
addBox(machineRoot, 0.056, 0.016, 0.82, 0, 0.096, -0.54, mats.cableBlack);

// Razor-Thin Flush Workflow Route Inlays (Minimalist when idle, glowing cleanly when active!)
function createRouteStrip(points, hexColor) {
  const mat = new THREE.MeshStandardMaterial({
    color: hexColor, emissive: hexColor, emissiveIntensity: 0.08,
    transparent: true, opacity: 0.14, roughness: 0.35
  });
  const curve = new THREE.CatmullRomCurve3(points.map(p => new THREE.Vector3(p[0], 0.089, p[1])));
  const mesh = new THREE.Mesh(new THREE.TubeGeometry(curve, 24, 0.007, 8, false), mat);
  machineRoot.add(mesh);
  return { mesh, mat };
}
const routeStrips = {
  EMPTY_TO_DISPENSE: createRouteStrip([[-0.56, -0.34], [-0.66, 0.0], [-0.56, 0.30]], 0x22d3ee),
  TO_STORAGE:        createRouteStrip([[-0.34, 0.32], [-0.04, 0.26], [0.22, 0.02], [0.36, -0.30]], 0xf59e0b),
  DIRECT_HATCH:      createRouteStrip([[-0.34, 0.36], [0.0, 0.56], [0.36, 0.36]], 0x10b981),
  ON_DEMAND_PICKUP:  createRouteStrip([[0.46, -0.32], [0.64, 0.0], [0.48, 0.32]], 0x38bdf8),
};

// Reusable Dosing Bottle scaled cleanly by ARM_SCALE (height = 0.084m, diam = 0.040m)
function createDosingBottle(parent, withFluid = true, applyScale = true) {
  const g = new THREE.Group();
  if (applyScale) g.scale.setScalar(ARM_SCALE);
  parent.add(g);
  addCyl(g, 0.014, 0.014, 0.044, 0, -0.005, 0, mats.vialGlass, 18);
  addCyl(g, 0.014, 0.014, 0.003, 0, -0.027, 0, mats.enclosureTrim, 16);
  addCyl(g, 0.0085, 0.012, 0.008, 0, 0.020, 0, mats.vialGlass, 14);
  addCyl(g, 0.0085, 0.0085, 0.007, 0, 0.026, 0, mats.vialCapWhite, 14);

  let fluid = null, fluidMat = null;
  if (withFluid) {
    fluidMat = new THREE.MeshStandardMaterial({
      color: 0x38bdf8, emissive: 0x0ea5e9, emissiveIntensity: 0.35,
      transparent: true, opacity: 0.84, roughness: 0.15
    });
    const fGeo = new THREE.CylinderGeometry(0.0118, 0.0118, 0.038, 16);
    fGeo.translate(0, 0.019, 0);
    fluid = new THREE.Mesh(fGeo, fluidMat);
    fluid.position.set(0, -0.025, 0);
    fluid.scale.y = 0.001;
    fluid.visible = false;
    g.add(fluid);
  }
  const labelGeo = new THREE.CylinderGeometry(0.0146, 0.0146, 0.024, 18, 1, true, -Math.PI * 0.55, Math.PI * 1.1);
  const labelMesh = new THREE.Mesh(labelGeo, barcodeLabelMat);
  labelMesh.position.set(0, -0.005, 0);
  labelMesh.visible = false;
  g.add(labelMesh);
  return { group: g, fluid, fluidMat, labelMesh };
}

function updateBottleVisual(b, fill01, hexColor, labeled) {
  if (!b) return;
  if (b.fluid && b.fluidMat) {
    const f = THREE.MathUtils.clamp(fill01, 0, 1);
    b.fluid.visible = f > 0.015;
    b.fluid.scale.y = Math.max(0.001, f);
    if (hexColor !== undefined && hexColor !== null) {
      b.fluidMat.color.set(hexColor);
      b.fluidMat.emissive.set(hexColor);
    }
  }
  if (b.labelMesh) b.labelMesh.visible = !!labeled;
}

// =========================================================================
// SECTION 01: EMPTY TRAY AREA (Far Back-Left Corner — Generous Space to Center Robot!)
// =========================================================================
const EMPTY_PICKUP_POS = ikPos(-0.185, 0.175, -0.175); // (-0.352, 0.305, -0.333)
const station01G = new THREE.Group();
machineRoot.add(station01G);

addBox(station01G, 0.64, 0.156, 0.50, -0.68, 0.165, -0.60, mats.enclosureWhite);
addBox(station01G, 0.65, 0.010, 0.51, -0.68, 0.246, -0.60, mats.stainless);

// Clean pickup staging pedestal supporting active bottle at exact IK (-0.352, 0.305, -0.333)
const pickupPedH = (EMPTY_PICKUP_POS.y - 0.086) - 0.052;
addCyl(station01G, 0.058, 0.062, pickupPedH, EMPTY_PICKUP_POS.x, 0.086 + pickupPedH * 0.5, EMPTY_PICKUP_POS.z, mats.enclosureWhite, 22);
addCyl(station01G, 0.048, 0.048, 0.008, EMPTY_PICKUP_POS.x, 0.086 + pickupPedH + 0.004, EMPTY_PICKUP_POS.z, mats.stainless, 20);

const emptyRackBottles = [];
for (let rack = 0; rack < 2; rack++) {
  const rx = -0.80 + rack * 0.245;
  const rz = -0.61;
  addBox(station01G, 0.215, 0.010, 0.37, rx, 0.256, rz, mats.stainlessDark);
  addBox(station01G, 0.215, 0.006, 0.006, rx, 0.322, rz - 0.180, mats.chrome);
  addBox(station01G, 0.215, 0.006, 0.006, rx, 0.322, rz + 0.180, mats.chrome);
  addBox(station01G, 0.006, 0.006, 0.37, rx - 0.106, 0.322, rz, mats.chrome);
  addBox(station01G, 0.006, 0.006, 0.37, rx + 0.106, 0.322, rz, mats.chrome);

  for (let row = 0; row < 4; row++) {
    for (let col = 0; col < 3; col++) {
      const bx = rx - 0.066 + col * 0.066;
      const bz = rz - 0.132 + row * 0.088;
      const b = createDosingBottle(station01G, false, true);
      b.group.position.set(bx, 0.312, bz);
      emptyRackBottles.push(b);
    }
  }
}
const pickupShelfBottle = createDosingBottle(station01G, false, true);
pickupShelfBottle.group.position.copy(EMPTY_PICKUP_POS);

addPlane(machineRoot, 0.48, 0.12, -0.62, 1.04, zB + 0.04, 0, 0, 0, 'station_sign_01.png', 0.14);

// =========================================================================
// SECTION 02: MICRODOSING & MIXING STATION (Far Front-Left Corner)
// =========================================================================
const NEST_POS = ikPos(-0.195, 0.165, 0.150); // (-0.371, 0.286, +0.285)
const CAROUSEL_RADIUS = 0.230;
const CAROUSEL_CENTER = new THREE.Vector3(NEST_POS.x - CAROUSEL_RADIUS, 0.086, NEST_POS.z); // (-0.601, 0.086, +0.285)

const station02G = new THREE.Group();
machineRoot.add(station02G);

// 2A. Flagship 8-Canister Rotary Carousel Dispenser
addCyl(station02G, 0.178, 0.188, 0.308, CAROUSEL_CENTER.x, 0.240, CAROUSEL_CENTER.z, mats.enclosureWhite, 36);
addCyl(station02G, 0.190, 0.190, 0.020, CAROUSEL_CENTER.x, 0.400, CAROUSEL_CENTER.z, mats.stainless, 36);
addCyl(station02G, 0.042, 0.042, 0.29,  CAROUSEL_CENTER.x, 0.545, CAROUSEL_CENTER.z, mats.chrome, 18);

const carouselTurret = new THREE.Group();
carouselTurret.position.set(CAROUSEL_CENTER.x, 0.415, CAROUSEL_CENTER.z);
station02G.add(carouselTurret);

addCyl(carouselTurret, 0.272, 0.272, 0.020, 0, 0.0,   0, mats.enclosureWhite, 36);
addCyl(carouselTurret, 0.265, 0.265, 0.020, 0, 0.220, 0, mats.stainless, 36);
addCyl(carouselTurret, 0.078, 0.078, 0.044, 0, 0.248, 0, mats.darkMetal, 20);

const CANISTER_CATALOG = [
  { id: 'M1', name: 'Amoxicillin',       angleDeg:   0, color: 0x38bdf8, cap: 0xdc2626 },
  { id: 'M2', name: 'Vancomycin',        angleDeg:  45, color: 0x3b82f6, cap: 0xe11d48 },
  { id: 'M3', name: 'Cefazolin',         angleDeg:  90, color: 0xa855f7, cap: 0x9333ea },
  { id: 'M4', name: 'Ondansetron',       angleDeg: 135, color: 0xf59e0b, cap: 0xd97706 },
  { id: 'D1', name: 'Sterile Saline',    angleDeg: 180, color: 0x14b8a6, cap: 0x0d9488 },
  { id: 'D2', name: 'Dextrose 5%',       angleDeg: 225, color: 0x06b6d4, cap: 0x0284c7 },
  { id: 'D3', name: 'Ringer Lactate',    angleDeg: 270, color: 0x10b981, cap: 0x059669 },
  { id: 'D4', name: 'Sterile Water WFI', angleDeg: 315, color: 0x22d3ee, cap: 0x0891b2 },
];

for (const c of CANISTER_CATALOG) {
  const a = THREE.MathUtils.degToRad(c.angleDeg);
  const cg = new THREE.Group();
  cg.position.set(Math.cos(a) * CAROUSEL_RADIUS, 0, -Math.sin(a) * CAROUSEL_RADIUS);
  carouselTurret.add(cg);

  addCyl(cg, 0.034, 0.034, 0.200, 0, 0.106, 0, mats.enclosureWhite, 20);
  addCyl(cg, 0.0355, 0.0355, 0.030, 0, 0.140, 0, new THREE.MeshStandardMaterial({ color: c.color, roughness: 0.35 }), 20);
  const capMat = new THREE.MeshStandardMaterial({ color: c.cap, metalness: 0.2, roughness: 0.35 });
  addCyl(cg, 0.026, 0.029, 0.040, 0, 0.238, 0, capMat, 14);
  addBox(cg, 0.048, 0.015, 0.015, 0, 0.266, 0, capMat);
  addCyl(cg, 0.010, 0.006, 0.044, 0, -0.025, 0, mats.chrome, 10);
}

const pourStreamMat = new THREE.MeshStandardMaterial({
  color: 0x38bdf8, emissive: 0x38bdf8, emissiveIntensity: 0.9,
  transparent: true, opacity: 0.86, roughness: 0.1
});
const pourStreamMesh = addCyl(station02G, 0.0055, 0.0042, 0.088, NEST_POS.x, 0.352, NEST_POS.z, pourStreamMat, 10);
pourStreamMesh.visible = false;

// 2B. Built-in Load Cell Scale + Live Digital Weight LCD + Integrated Orbital Mixer + Clamping Nest
const scaleBaseG = new THREE.Group();
scaleBaseG.position.set(NEST_POS.x, 0.086, NEST_POS.z);
station02G.add(scaleBaseG);
addBox(scaleBaseG, 0.215, 0.120, 0.215, 0, 0.060, 0, mats.enclosureWhite);
addBox(scaleBaseG, 0.225, 0.016, 0.225, 0, 0.008, 0, mats.enclosureTrim);

const lcdCanvas = document.createElement('canvas');
lcdCanvas.width = 256; lcdCanvas.height = 96;
const lcdCtx = lcdCanvas.getContext('2d');
const lcdTex = new THREE.CanvasTexture(lcdCanvas);
lcdTex.colorSpace = THREE.SRGBColorSpace;
const lcdBezel = addBox(scaleBaseG, 0.168, 0.064, 0.028, 0, 0.052, 0.110, mats.bezel);
lcdBezel.rotation.x = -0.35;
const lcdMesh = new THREE.Mesh(new THREE.PlaneGeometry(0.156, 0.056), new THREE.MeshBasicMaterial({ map: lcdTex }));
lcdMesh.position.set(0, 0.001, 0.016);
lcdBezel.add(lcdMesh);

let lastLcdKey = '';
function drawScaleLCD(weightG, targetG, statusText, accentHex = '#38bdf8') {
  const key = `${weightG.toFixed(2)}|${targetG.toFixed(2)}|${statusText}`;
  if (key === lastLcdKey) return;
  lastLcdKey = key;
  lcdCtx.fillStyle = '#04141d'; lcdCtx.fillRect(0, 0, 256, 96);
  lcdCtx.strokeStyle = accentHex; lcdCtx.lineWidth = 4; lcdCtx.strokeRect(2, 2, 252, 92);
  lcdCtx.fillStyle = '#67e8f9'; lcdCtx.font = 'bold 14px monospace'; lcdCtx.fillText('LOAD CELL SCALE', 12, 22);
  lcdCtx.fillStyle = '#ffffff'; lcdCtx.font = 'bold 30px monospace'; lcdCtx.fillText(`${weightG.toFixed(2)} g`, 12, 58);
  lcdCtx.fillStyle = accentHex; lcdCtx.font = 'bold 15px monospace'; lcdCtx.fillText(statusText, 12, 84);
  lcdTex.needsUpdate = true;
}
drawScaleLCD(0, 15.0, 'TARE 0.00g OK', '#38bdf8');

// Integrated Orbital Mixer Stage (orbitalRest Y = 0.214 -> nest bottle center Y = 0.286 = exact NEST_POS.y!)
const orbitalStage = new THREE.Group();
orbitalStage.position.set(NEST_POS.x, 0.214, NEST_POS.z);
station02G.add(orbitalStage);
addBox(orbitalStage, 0.175, 0.022, 0.175, 0, 0, 0, mats.stainless);
addCyl(orbitalStage, 0.042, 0.046, 0.014, 0, 0.016, 0, mats.darkMetal, 20);
const clampJawL = addBox(orbitalStage, 0.014, 0.042, 0.044, -0.054, 0.036, 0, mats.enclosureTrim);
const clampJawR = addBox(orbitalStage, 0.014, 0.042, 0.044,  0.054, 0.036, 0, mats.enclosureTrim);

const nestBottle = createDosingBottle(orbitalStage, true, true);
nestBottle.group.position.set(0, NEST_POS.y - 0.214, 0);
nestBottle.group.visible = false;

// 2C. Clean Well-Spaced Inline Barcode Labeler (Front-Left clear of robot & scale)
const labelerG = new THREE.Group();
labelerG.position.set(-0.220, 0.086, 0.560);
labelerG.rotation.y = Math.atan2(NEST_POS.x - (-0.220), NEST_POS.z - 0.560);
station02G.add(labelerG);
addBox(labelerG, 0.125, 0.168, 0.150, 0, 0.084, 0, mats.enclosureWhite);
addBox(labelerG, 0.132, 0.020, 0.156, 0, 0.010, 0, mats.enclosureTrim);
addBox(labelerG, 0.086, 0.040, 0.012, 0, 0.115, 0.076, mats.darkMetal);
const labelRoll = addCyl(labelerG, 0.046, 0.046, 0.060, 0, 0.200, -0.012, mats.labelPaper, 22);
labelRoll.rotation.z = Math.PI / 2;
addCyl(labelerG, 0.015, 0.015, 0.068, 0, 0.200, -0.012, mats.darkMetal, 12).rotation.z = Math.PI / 2;

const labelArmG = new THREE.Group();
labelArmG.position.set(0, 0.200, 0.065);
labelerG.add(labelArmG);
addBox(labelArmG, 0.018, 0.016, 0.115, 0, 0, 0.056, mats.chrome);
addBox(labelArmG, 0.048, 0.048, 0.010, 0, 0, 0.115, mats.darkMetal);
const peelLabelQuad = new THREE.Mesh(new THREE.PlaneGeometry(0.044, 0.038), barcodeLabelMat);
peelLabelQuad.position.set(0, 0, 0.121);
peelLabelQuad.visible = false;
labelArmG.add(peelLabelQuad);

addPlane(machineRoot, 0.48, 0.12, xL + 0.04, 1.04, 0.46, 0, Math.PI / 2, 0, 'station_sign_02.png', 0.14);

// =========================================================================
// SECTION 03: PREPARED BOTTLE AREA (Far Back-Right Corner: Airy 4-Slot Grid)
// =========================================================================
const SLOT_WORLD_POS = [
  ikPos(0.155, 0.245, -0.200), // Slot 1 (Top-Left)
  ikPos(0.215, 0.245, -0.148), // Slot 2 (Top-Right)
  ikPos(0.155, 0.148, -0.200), // Slot 3 (Bottom-Left)
  ikPos(0.215, 0.148, -0.148), // Slot 4 (Bottom-Right)
];

const station03G = new THREE.Group();
machineRoot.add(station03G);

const CAB_CENTER = new THREE.Vector3(
  (SLOT_WORLD_POS[0].x + SLOT_WORLD_POS[1].x) * 0.5,
  0.086,
  (SLOT_WORLD_POS[0].z + SLOT_WORLD_POS[1].z) * 0.5
);
const CAB_YAW = Math.atan2(-(SLOT_WORLD_POS[1].z - SLOT_WORLD_POS[0].z), SLOT_WORLD_POS[1].x - SLOT_WORLD_POS[0].x);
const cabG = new THREE.Group();
cabG.position.copy(CAB_CENTER);
cabG.rotation.y = CAB_YAW;
station03G.add(cabG);

const cabW = 0.370, cabD = 0.180;
const botShelfLocalY = SLOT_WORLD_POS[2].y - 0.086 - 0.056;
const midShelfLocalY = SLOT_WORLD_POS[0].y - 0.086 - 0.056;
const topRoofLocalY  = midShelfLocalY + 0.160;
addBox(cabG, cabW, botShelfLocalY, cabD, 0, botShelfLocalY * 0.5, -0.030, mats.enclosureWhite);
addBox(cabG, cabW, 0.018, cabD, 0, botShelfLocalY, -0.030, mats.enclosureWhite);
addBox(cabG, cabW, 0.018, cabD, 0, midShelfLocalY, -0.030, mats.enclosureWhite);
addBox(cabG, cabW, 0.022, cabD, 0, topRoofLocalY,  -0.030, mats.enclosureWhite);
addBox(cabG, 0.020, topRoofLocalY, cabD, -cabW / 2 + 0.010, topRoofLocalY * 0.5, -0.030, mats.enclosureWhite);
addBox(cabG, 0.020, topRoofLocalY, cabD,  cabW / 2 - 0.010, topRoofLocalY * 0.5, -0.030, mats.enclosureWhite);
addBox(cabG, 0.016, topRoofLocalY - botShelfLocalY, cabD, 0, (topRoofLocalY + botShelfLocalY) * 0.5, -0.030, mats.enclosureTrim);
addBox(cabG, cabW, topRoofLocalY, 0.016, 0, topRoofLocalY * 0.5, -cabD / 2 - 0.024, mats.enclosureTrim);

const preparedSlotVisuals = [];
for (let i = 0; i < 4; i++) {
  const slotId = i + 1;
  const col = (i % 2 === 0) ? -0.0755 : 0.0755;
  const rowY = (i < 2) ? (SLOT_WORLD_POS[0].y - 0.086) : (SLOT_WORLD_POS[2].y - 0.086);

  const numCanvas = document.createElement('canvas');
  numCanvas.width = 64; numCanvas.height = 64;
  const nctx = numCanvas.getContext('2d');
  nctx.fillStyle = '#1e293b'; nctx.fillRect(0, 0, 64, 64);
  nctx.strokeStyle = '#64748b'; nctx.lineWidth = 4; nctx.strokeRect(2, 2, 60, 60);
  nctx.fillStyle = '#ffffff'; nctx.font = 'bold 42px sans-serif';
  nctx.textAlign = 'center'; nctx.fillText(String(slotId), 32, 47);
  const numTex = new THREE.CanvasTexture(numCanvas);
  numTex.colorSpace = THREE.SRGBColorSpace;
  const numBadge = new THREE.Mesh(new THREE.PlaneGeometry(0.042, 0.042), new THREE.MeshBasicMaterial({ map: numTex }));
  numBadge.position.set(col - 0.048, rowY + 0.056, 0.058);
  cabG.add(numBadge);

  const ledMat = new THREE.MeshStandardMaterial({ color: 0x334155, emissive: 0x000000, emissiveIntensity: 2.2 });
  addBox(cabG, 0.024, 0.014, 0.014, col - 0.048, rowY - 0.044, 0.056, ledMat);

  const padMat = new THREE.MeshStandardMaterial({ color: 0x1e293b, transparent: true, opacity: 0.20 });
  addBox(cabG, 0.138, 0.145, 0.125, col, rowY, 0.0, padMat, `retrieve_slot:${slotId}`);

  const bottle = createDosingBottle(station03G, true, true);
  bottle.group.position.copy(SLOT_WORLD_POS[i]);
  bottle.group.rotation.y = CAB_YAW;
  bottle.group.visible = false;

  preparedSlotVisuals.push({ id: slotId, ledMat, bottle, occupied: false, barcode: '', color: 0x14b8a6, weightG: 15.0 });
}

addPlane(machineRoot, 0.48, 0.12, 0.62, 1.04, zB + 0.04, 0, 0, 0, 'station_sign_03.png', 0.14);

// =========================================================================
// SECTION 04: COMPARTMENT AREA — GRAND TRANSPARENT PICKUP HATCH (Far Front-Right)
// =========================================================================
const HATCH_POS = ikPos(0.188, 0.138, 0.172); // (+0.357, 0.234, +0.327)
const station04G = new THREE.Group();
station04G.position.set(HATCH_POS.x + 0.10, 0.086, HATCH_POS.z + 0.10);
machineRoot.add(station04G);

const hW = 0.42, hH = 0.42, hD = 0.38;
addBox(station04G, hW, 0.024, hD, 0, 0.012, 0, mats.enclosureWhite);
addBox(station04G, hW, 0.024, hD, 0, hH - 0.012, 0, mats.enclosureWhite);
const hatchLedMat = new THREE.MeshStandardMaterial({ color: 0x1e3a4c, emissive: 0x000000, emissiveIntensity: 1.8 });
const pedH = (HATCH_POS.y - 0.086) - 0.052;
addCyl(station04G, 0.058, 0.062, pedH, -0.10, pedH * 0.5 + 0.016, -0.10, mats.stainless, 22);
addCyl(station04G, 0.050, 0.050, 0.010, -0.10, pedH + 0.018, -0.10, hatchLedMat, 22, 'collect_hatch');

for (const [cx, cz] of [[-hW/2+0.015, -hD/2+0.015], [hW/2-0.015, -hD/2+0.015], [-hW/2+0.015, hD/2-0.015], [hW/2-0.015, hD/2-0.015]]) {
  addBox(station04G, 0.026, hH, 0.026, cx, hH/2, cz, mats.enclosureWhite);
}
addBox(station04G, 0.007, hH - 0.048, hD - 0.04, hW/2 - 0.014, hH/2, 0, mats.hatchGlass);
addBox(station04G, hW - 0.04, hH - 0.048, 0.007, 0, hH/2, -hD/2 + 0.014, mats.hatchGlass);

// Hinged Transparent Outer Pickup Door facing +Z (front medical staff access!)
const hatchDoorPivot = new THREE.Group();
hatchDoorPivot.position.set(hW / 2 - 0.020, hH / 2, hD / 2 - 0.014);
station04G.add(hatchDoorPivot);
addBox(hatchDoorPivot, hW - 0.040, hH - 0.044, 0.012, -(hW - 0.040) / 2, 0, 0, mats.hatchGlass, 'collect_hatch');
addBox(hatchDoorPivot, hW - 0.034, 0.016, 0.020, -(hW - 0.040) / 2,  (hH - 0.048)/2, 0, mats.enclosureTrim);
addBox(hatchDoorPivot, hW - 0.034, 0.016, 0.020, -(hW - 0.040) / 2, -(hH - 0.048)/2, 0, mats.enclosureTrim);
addBox(hatchDoorPivot, 0.016, hH - 0.044, 0.020, -(hW - 0.048), 0, 0, mats.enclosureTrim);
addBox(hatchDoorPivot, 0.018, 0.115, 0.028, -(hW - 0.078), 0, 0.022, mats.chrome, 'collect_hatch');

// Flush Side Digital Keypad & Status Panel on right wall of Compartment Hatch
addBox(station04G, 0.022, 0.145, 0.105, hW/2 + 0.008, hH * 0.56, 0.03, mats.bezel, 'collect_hatch');
const hatchKeypadMat = new THREE.MeshStandardMaterial({ color: 0x0f2936, emissive: 0x10b981, emissiveIntensity: 0.35 });
addBox(station04G, 0.006, 0.095, 0.082, hW/2 + 0.020, hH * 0.60, 0.03, hatchKeypadMat, 'collect_hatch');

const hatchBottle = createDosingBottle(machineRoot, true, true);
hatchBottle.group.position.copy(HATCH_POS);
hatchBottle.group.visible = false;

addPlane(machineRoot, 0.48, 0.12, xR - 0.04, 1.04, 0.46, 0, -Math.PI / 2, 0, 'station_sign_04.png', 0.14);

// =========================================================================
// 3. Official myCobot 280 Pi + Adaptive Gripper (Centered & Scaled 1.45x!)
// =========================================================================
function posRosToThree(x, y, z) { return new THREE.Vector3(y, z, x); }
function rpyRosToThree(r, p, y) {
  const hr = r * 0.5, hp = p * 0.5, hy = y * 0.5;
  const sr = Math.sin(hr), cr = Math.cos(hr);
  const sp = Math.sin(hp), cp = Math.cos(hp);
  const sy = Math.sin(hy), cy = Math.cos(hy);
  const qx = sr * cp * cy - cr * sp * sy;
  const qy = cr * sp * cy + sr * cp * sy;
  const qz = cr * cp * sy - sr * cp * cy;
  const qw = cr * cp * cy + sr * sp * sy;
  return new THREE.Quaternion(qy, qz, qx, qw).normalize();
}

const robotState = {
  targetAngles: [0, 0, 0, 0, 0, -129],
  currentAngles: [0, 0, 0, 0, 0, -129],
  targetGripper: 100,
  currentGripper: 100,
  joints: [],
  gripperJoints: [],
  carriedBottle: null,
  ledMatrixMat: null,
};

async function buildOfficialMyCobot() {
  loadStatusEl.textContent = 'Loading official myCobot 280 Pi 6-axis meshes…';
  const [manifestRes, binRes] = await Promise.all([
    fetch('/vr-assets/meshes/mycobot_pack.json'),
    fetch('/vr-assets/meshes/mycobot_pack.bin'),
  ]);
  const manifest = await manifestRes.json();
  const ab = await binRes.arrayBuffer();

  function makeGeo(name) {
    const e = manifest[name];
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(new Float32Array(ab, e.posOffset, e.posBytes / 4), 3));
    geo.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(ab, e.normOffset, e.normBytes / 4), 3));
    geo.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(ab, e.uvOffset, e.uvBytes / 4), 2));
    geo.setIndex(new THREE.BufferAttribute(new Uint32Array(ab, e.idxOffset, e.idxBytes / 4), 1));
    return geo;
  }

  const matBaseDark = new THREE.MeshStandardMaterial({ color: 0x292e36, metalness: 0.35, roughness: 0.52 });
  const matGripDark = new THREE.MeshStandardMaterial({ color: 0x2e333b, metalness: 0.25, roughness: 0.5 });
  const matGripWhite = new THREE.MeshStandardMaterial({ color: 0xebedf2, metalness: 0.08, roughness: 0.45 });
  const linkMats = [null];
  for (let i = 1; i <= 7; i++) {
    linkMats[i] = new THREE.MeshStandardMaterial({ map: loadTex(`joint${i}.png`), color: 0xf7f8fa, metalness: 0.08, roughness: 0.42 });
  }

  // Exact Center Mount: pedestal top Y = 0.160m -> root Y = 0.160 + 0.030 * ARM_SCALE = 0.2035m
  const robotRoot = new THREE.Group();
  robotRoot.position.set(0, PEDESTAL_TOP_Y + 0.030 * ARM_SCALE, 0);
  robotRoot.rotation.y = THREE.MathUtils.degToRad(150);
  robotRoot.scale.setScalar(ARM_SCALE);
  machineRoot.add(robotRoot);

  function frame(parent, xyz, rpy) {
    const g = new THREE.Group();
    g.position.copy(posRosToThree(...xyz));
    g.quaternion.copy(rpyRosToThree(...rpy));
    parent.add(g);
    return g;
  }
  function attachMesh(parent, name, xyz, rpy, mat) {
    const holder = frame(parent, xyz, rpy);
    holder.add(new THREE.Mesh(makeGeo(name), mat));
    return holder;
  }

  const linkGBase = frame(robotRoot, [0, 0, 0], [0, 0, 0]);
  attachMesh(linkGBase, 'G_base', [0, 0, -0.03], [0, 0, 1.5708], matBaseDark);
  const linkJ1 = frame(linkGBase, [0, 0, 0], [0, 0, 0]);
  attachMesh(linkJ1, 'joint1_pi', [0, 0, 0], [0, 0, 0], linkMats[1]);
  const j1 = frame(linkJ1, [0, 0, 0.13956], [0, 0, 0]);
  attachMesh(j1, 'joint2', [0, 0, -0.06096], [0, 0, -1.5708], linkMats[2]);
  const j2 = frame(j1, [0, 0, -0.001], [0, 1.5708, -1.5708]);
  attachMesh(j2, 'joint3', [0, 0, 0.03256], [0, -1.5708, 0], linkMats[3]);
  const j3 = frame(j2, [-0.1104, 0, 0], [0, 0, 0]);
  attachMesh(j3, 'joint4', [0, 0, 0.03056], [0, -1.5708, 0], linkMats[4]);
  const j4 = frame(j3, [-0.096, 0, 0.06462], [0, 0, -1.5708]);
  attachMesh(j4, 'joint5', [0, -0.001, -0.0345], [0, -1.5708, 1.5708], linkMats[5]);
  const j5 = frame(j4, [0, -0.07318, -0.001], [1.5708, -1.5708, 0]);
  attachMesh(j5, 'joint6', [0, 0, -0.038], [0, 0, 0], linkMats[6]);
  const j6 = frame(j5, [0, 0.0456, 0], [-1.5708, 0, 0]);
  attachMesh(j6, 'joint7', [0, 0, -0.012], [0, 0, 0], linkMats[7]);

  const gBase = frame(j6, [0, 0, 0.034], [1.579, 0, 0]);
  attachMesh(gBase, 'gripper_base', [0, 0, -0.012], [0, 0, 0], matGripWhite);

  const gl3 = frame(gBase, [-0.012, 0.005, 0], [0, 0, 0]);
  attachMesh(gl3, 'gripper_left3', [0.012, 0.0025, -0.012], [0, 0, 0], matGripDark);
  const gl2 = frame(gBase, [-0.005, 0.027, 0], [0, 0, 0]);
  attachMesh(gl2, 'gripper_left2', [0.005, -0.0195, -0.012], [0, 0, 0], matGripDark);
  const gl1 = frame(gl3, [-0.027, 0.016, 0], [0, 0, 0]);
  attachMesh(gl1, 'gripper_left1', [0.039, -0.0133, -0.012], [0, 0, 0], matGripWhite);

  const gr3 = frame(gBase, [0.012, 0.005, 0], [0, 0, 0]);
  attachMesh(gr3, 'gripper_right3', [-0.012, 0.0025, -0.012], [0, 0, 0], matGripDark);
  const gr2 = frame(gBase, [0.005, 0.027, 0], [0, 0, 0]);
  attachMesh(gr2, 'gripper_right2', [-0.005, -0.0195, -0.012], [0, 0, 0], matGripDark);
  const gr1 = frame(gr3, [0.027, 0.016, 0], [0, 0, 0]);
  attachMesh(gr1, 'gripper_right1', [-0.039, -0.0133, -0.012], [0, 0, 0], matGripWhite);

  const ledMatrixMat = new THREE.MeshStandardMaterial({ color: 0x10b981, emissive: 0x10ff70, emissiveIntensity: 1.5, roughness: 0.3 });
  addBox(j5, 0.024, 0.024, 0.004, 0, 0.002, -0.026, ledMatrixMat);
  robotState.ledMatrixMat = ledMatrixMat;

  // Carried Dosing Bottle inherits robotRoot ARM_SCALE automatically -> applyScale = false!
  const carried = createDosingBottle(gBase, true, false);
  carried.group.position.copy(posRosToThree(0, 0.055, 0));
  carried.group.visible = false;
  robotState.carriedBottle = carried;

  robotState.joints = [j1, j2, j3, j4, j5, j6].map(pivot => ({ pivot, zeroQ: pivot.quaternion.clone() }));
  robotState.gripperJoints = [
    { pivot: gl3, zeroQ: gl3.quaternion.clone(), mul: 1 },
    { pivot: gl2, zeroQ: gl2.quaternion.clone(), mul: 1 },
    { pivot: gl1, zeroQ: gl1.quaternion.clone(), mul: -1 },
    { pivot: gr3, zeroQ: gr3.quaternion.clone(), mul: -1 },
    { pivot: gr2, zeroQ: gr2.quaternion.clone(), mul: -1 },
    { pivot: gr1, zeroQ: gr1.quaternion.clone(), mul: 1 },
  ];
}

// =========================================================================
// 4. Exact URDF-Solved 4-Station Poses & Full State Machine
// =========================================================================
const POSES = {
  HOME:                 [   0.00,   0.00,   0.00,   0.00,   0.00, -129.00],
  EMPTY_TRAY_APPROACH:  [-155.56,  -0.01, 146.00,  25.26, -24.61,  -88.60],
  EMPTY_TRAY_GRIP:      [-142.72,  56.67, 112.88,  -8.85, -30.62,  -75.26],
  EMPTY_TRAY_LIFT:      [-145.91,   4.77, 131.89,  13.18, -33.36,  -63.42],
  TRANSIT_LEFT:         [-109.09,  -0.01, 127.52,  54.90, -21.78, -100.42],
  NEST_APPROACH:        [ -63.85,  10.80, 128.64,  10.86, -33.24,  -63.93],
  NEST_PLACE:           [ -63.26,  61.31, 115.48, -13.61, -29.94,  -77.94],
  NEST_RETREAT:         [ -76.90,   6.59, 146.00,  58.57,  -7.46, -133.64],
  TRANSIT_CENTER:       [ -23.02,   0.00, 134.74,  72.05,  -7.92, -130.11],
  PREP_SLOT_1_APPROACH: [ 119.89,  -0.01, 142.50,  37.32, -21.43,  -98.33],
  PREP_SLOT_1_PLACE:    [ 132.20,  17.19, 123.74,   9.97, -33.13,  -64.62],
  PREP_SLOT_2_APPROACH: [ 103.61,  -0.01, 142.19,  32.75, -22.95,  -92.89],
  PREP_SLOT_2_PLACE:    [ 115.91,  20.85, 119.06,   9.34, -33.52,  -62.86],
  PREP_SLOT_3_APPROACH: [ 119.26,  74.41, 138.02, -33.87, -25.42,  -94.74],
  PREP_SLOT_3_PLACE:    [ 132.68,  71.19, 105.70, -14.75, -30.22,  -76.84],
  PREP_SLOT_4_APPROACH: [ 103.45,  72.45, 136.05, -32.10, -26.13,  -92.34],
  PREP_SLOT_4_PLACE:    [ 116.31,  72.01, 101.28, -13.64, -30.88,  -74.14],
  TRANSIT_RIGHT:        [  70.13,  -0.01, 136.18,  39.92, -23.21,  -93.78],
  HATCH_APPROACH:       [  25.20,  24.09, 146.00,  10.00, -24.04,  -97.08],
  HATCH_PLACE:          [  38.28,  76.76, 101.41, -17.02, -30.47,  -75.75],
  HATCH_RETREAT:        [  21.29,  20.89, 146.00,  39.84, -11.13, -128.01],
};

const appState = {
  walkthroughScale: false,
  currentScale: 1.0,
  targetScale: 1.0,
  targetMachineY: BENCH_TOP_Y,
  targetMachineZ: 0.0,
  towerMode: 'auto',
  estopActive: false,
  liveSync: false,
  autoDemo: true,
  eyeHeightOffset: 0,
};

const sim = {
  mode: 'IDLE',
  steps: [],
  stepIdx: 0,
  stepTime: 0,
  batchCount: 0,
  staffReady: false,
  emptyCount: 24,
  activeRoute: 'NONE',
  bottleLoc: 'NONE',
  bottleFill: 0,
  bottleColor: 0x38bdf8,
  bottleLabeled: false,
  bottleBarcode: 'DIL-001',
  nestClamped: false,
  targetCarouselDeg: 0,
  currentCarouselDeg: 0,
  dispensingStream: false,
  streamColor: 0x38bdf8,
  scaleWeightG: 0,
  scaleTargetG: 15.0,
  scaleVerified: false,
  orbitalMixing: false,
  labelingActive: false,
  labelArmExt: 0,
  hatchOccupied: false,
  hatchDoorOpen: false,
  hatchDoorTimer: 0,
  hatchBarcode: '',
  hatchColor: 0x14b8a6,
  hatchWeightG: 0,
  stageTitle: 'WORKSTATION READY',
  stageDesc: 'Press Run Batch or enable Auto Demo',
  autoCooldown: 0.6,
};

function buildCompoundingSteps(batchNum) {
  const recipe = [
    { idx: 0, id: 'M1', name: 'Amoxicillin', doseG: 2.5, color: 0x38bdf8 },
    { idx: 1, id: 'M2', name: 'Vancomycin',  doseG: 1.5, color: 0x3b82f6 },
    { idx: 2, id: 'M3', name: 'Cefazolin',   doseG: 1.0, color: 0xa855f7 },
    { idx: 4, id: 'D1', name: 'Sterile Saline 0.9%', doseG: 10.0, color: 0x14b8a6 },
  ];
  const totalG = 15.0;
  const barcode = `DIL-VR-${String(batchNum).padStart(3, '0')}`;
  const list = [
    { dur: 1.0, pose: 'EMPTY_TRAY_APPROACH', grip: 100, route: 'EMPTY_TO_DISPENSE', title: '01 EMPTY TRAY • APPROACHING', desc: `Targeting sterile dosing bottle (${barcode})` },
    { dur: 0.9, pose: 'EMPTY_TRAY_GRIP',     grip: 100, route: 'EMPTY_TO_DISPENSE', title: '01 EMPTY TRAY • ENGAGING',    desc: 'Aligning adaptive gripper jaws' },
    { dur: 0.6, pose: 'EMPTY_TRAY_GRIP',     grip:  48, route: 'EMPTY_TO_DISPENSE', onEnter: () => { sim.bottleLoc = 'GRIPPER'; sim.bottleFill = 0; sim.bottleLabeled = false; sim.bottleBarcode = barcode; sim.scaleWeightG = 0; sim.scaleTargetG = totalG; sim.scaleVerified = false; sim.emptyCount = Math.max(1, sim.emptyCount - 1); }, title: '01 EMPTY TRAY • GRIPPED', desc: 'Empty bottle picked from tray rack' },
    { dur: 0.85, pose: 'EMPTY_TRAY_LIFT',    grip:  48, route: 'EMPTY_TO_DISPENSE', title: '01 → 02 TRANSIT', desc: 'Lifting empty bottle toward Microdoser' },
    { dur: 0.85, pose: 'TRANSIT_LEFT',       grip:  48, route: 'EMPTY_TO_DISPENSE', title: '01 → 02 TRANSIT', desc: 'Carrying bottle to Microdosing & Mixing Station' },
    { dur: 0.85, pose: 'NEST_APPROACH',      grip:  48, route: 'EMPTY_TO_DISPENSE', title: '02 MICRODOSER • ALIGNING NEST', desc: 'Positioning bottle under rotary carousel nozzle' },
    { dur: 0.9,  pose: 'NEST_PLACE',         grip:  48, route: 'EMPTY_TO_DISPENSE', title: '02 MICRODOSER • SEATING', desc: 'Seating dosing bottle onto Load Cell Scale' },
    { dur: 0.55, pose: 'NEST_PLACE',         grip: 100, route: 'EMPTY_TO_DISPENSE', onEnter: () => { sim.nestClamped = true; sim.bottleLoc = 'NEST'; }, title: '02 MICRODOSER • CLAMPED', desc: 'Clamping nest jaws locked • Load cell tared 0.00g' },
    { dur: 0.85, pose: 'NEST_RETREAT',       grip: 100, route: 'EMPTY_TO_DISPENSE', title: '02 MICRODOSER • ARM CLEAR', desc: 'Retracting central arm clear of rotary carousel' },
  ];

  let wSoFar = 0;
  for (const r of recipe) {
    const startW = wSoFar, endW = wSoFar + r.doseG;
    const cAngle = CANISTER_CATALOG[r.idx].angleDeg;
    list.push({
      dur: 0.85, pose: 'NEST_RETREAT', grip: 100, route: 'EMPTY_TO_DISPENSE',
      onEnter: () => { sim.targetCarouselDeg = cAngle; sim.dispensingStream = false; },
      title: `02 CAROUSEL • INDEXING ${r.id}`, desc: `Rotating canister ${r.id} (${r.name}) over bottle`
    });
    list.push({
      dur: 1.5, pose: 'NEST_RETREAT', grip: 100, route: 'EMPTY_TO_DISPENSE',
      onEnter: () => { sim.dispensingStream = true; sim.streamColor = r.color; },
      onTick: (p) => {
        sim.scaleWeightG = THREE.MathUtils.lerp(startW, endW, p);
        sim.bottleFill = Math.min(0.86, (sim.scaleWeightG / totalG) * 0.85);
        sim.bottleColor = r.color;
      },
      onExit: () => { sim.dispensingStream = false; sim.scaleWeightG = endW; },
      title: `02 DISPENSING ${r.id} (${r.name})`, desc: `Microdosing +${r.doseG.toFixed(1)}g • Load cell verifying mass`
    });
    wSoFar = endW;
  }

  list.push({
    dur: 0.65, pose: 'NEST_RETREAT', grip: 100, route: 'EMPTY_TO_DISPENSE',
    onEnter: () => { sim.scaleVerified = true; sim.scaleWeightG = totalG; },
    title: '02 SCALE WEIGHT VERIFIED ✓', desc: `Load cell confirmed ${totalG.toFixed(2)}g / ${totalG.toFixed(2)}g PASS`
  });
  list.push({
    dur: 2.3, pose: 'NEST_RETREAT', grip: 100, route: 'EMPTY_TO_DISPENSE',
    onEnter: () => { sim.orbitalMixing = true; },
    onTick: (p) => { if (p > 0.5) sim.bottleColor = 0x14b8a6; },
    onExit: () => { sim.orbitalMixing = false; },
    title: '02 INTEGRATED ORBITAL MIXER', desc: 'Blending medicines & sterile diluent evenly'
  });
  list.push({
    dur: 1.6, pose: 'NEST_RETREAT', grip: 100, route: 'EMPTY_TO_DISPENSE',
    onEnter: () => { sim.labelingActive = true; },
    onTick: (p) => {
      sim.labelArmExt = p < 0.55 ? (p / 0.55) : Math.max(0, 1 - (p - 0.55) / 0.45);
      if (p >= 0.52) sim.bottleLabeled = true;
    },
    onExit: () => { sim.labelingActive = false; sim.labelArmExt = 0; sim.bottleLabeled = true; },
    title: '02 INLINE BARCODE LABELER', desc: `Applying sterile barcode label [${barcode}]`
  });

  list.push({ dur: 0.85, pose: 'NEST_APPROACH', grip: 100, title: '02 UNCLAMPING BOTTLE', desc: 'Approaching labeled bottle in nest' });
  list.push({ dur: 0.80, pose: 'NEST_PLACE',    grip: 100, title: '02 ENGAGING LABELED BOTTLE', desc: 'Aligning jaws around labeled bottle' });
  list.push({
    dur: 0.55, pose: 'NEST_PLACE', grip: 48,
    onEnter: () => { sim.nestClamped = false; sim.bottleLoc = 'GRIPPER'; },
    title: '02 RELEASING CLAMP NEST', desc: 'Bottle gripped — evaluating Staff Ready flag'
  });
  list.push({
    dur: 0.85, pose: 'NEST_APPROACH', grip: 48,
    onExit: () => {
      const openSlot = preparedSlotVisuals.find(s => !s.occupied);
      const goHatch = (sim.staffReady && !sim.hatchOccupied) || (!openSlot && !sim.hatchOccupied);
      if (goHatch) {
        sim.steps.push(
          { dur: 0.9, pose: 'TRANSIT_CENTER', grip: 48, route: 'DIRECT_HATCH', title: '02 → 04 STAFF READY: DIRECT TO HATCH', desc: `Transferring ${barcode} directly to Pickup Hatch` },
          { dur: 0.85, pose: 'HATCH_APPROACH', grip: 48, route: 'DIRECT_HATCH', title: '04 COMPARTMENT • ALIGNING HATCH', desc: 'Entering Transparent Pickup Hatch' },
          { dur: 0.9, pose: 'HATCH_PLACE',     grip: 48, route: 'DIRECT_HATCH', title: '04 COMPARTMENT • PLACING BOTTLE', desc: 'Seating bottle onto Pickup Hatch pedestal' },
          { dur: 0.55, pose: 'HATCH_PLACE',    grip: 100, route: 'DIRECT_HATCH', onEnter: () => { sim.bottleLoc = 'HATCH'; sim.hatchOccupied = true; sim.hatchBarcode = barcode; sim.hatchColor = sim.bottleColor; sim.hatchWeightG = totalG; }, title: '04 PICKUP HATCH • READY FOR STAFF', desc: `${barcode} ready for Nurse/Doctor pickup!` },
          { dur: 0.8, pose: 'HATCH_RETREAT',   grip: 100, route: 'DIRECT_HATCH', title: '04 PICKUP HATCH • RETRACTING', desc: 'Clearing Compartment Area' },
          { dur: 1.0, pose: 'HOME',            grip: 100, route: 'DIRECT_HATCH', title: 'COMPLETE • READY IN PICKUP HATCH', desc: 'Click Hatch to collect bottle' },
        );
      } else if (openSlot) {
        const sid = openSlot.id;
        sim.steps.push(
          { dur: 0.85, pose: 'TRANSIT_CENTER', grip: 48, route: 'TO_STORAGE', title: `02 → 03 STORING IN SLOT ${sid}`, desc: `Staff not ready → routing to Prepared Slot ${sid}` },
          { dur: 0.85, pose: 'TRANSIT_RIGHT',  grip: 48, route: 'TO_STORAGE', title: `03 PREPARED AREA • SLOT ${sid}`, desc: 'Sweeping toward 4-Slot Labeled Storage Grid' },
          { dur: 0.85, pose: `PREP_SLOT_${sid}_APPROACH`, grip: 48, route: 'TO_STORAGE', title: `03 PREPARED SLOT ${sid} • ALIGNING`, desc: `Aligning ${barcode} with cubby #${sid}` },
          { dur: 0.9,  pose: `PREP_SLOT_${sid}_PLACE`,    grip: 48, route: 'TO_STORAGE', title: `03 PREPARED SLOT ${sid} • STORING`,  desc: `Inserting labeled bottle into Slot ${sid}` },
          { dur: 0.55, pose: `PREP_SLOT_${sid}_PLACE`,    grip: 100, route: 'TO_STORAGE', onEnter: () => { sim.bottleLoc = 'NONE'; openSlot.occupied = true; openSlot.barcode = barcode; openSlot.color = sim.bottleColor; openSlot.weightG = totalG; }, title: `03 STORED IN SLOT ${sid}`, desc: `${barcode} stored • Click Slot ${sid} for On-Demand Pickup` },
          { dur: 0.8,  pose: `PREP_SLOT_${sid}_APPROACH`, grip: 100, route: 'TO_STORAGE', title: '03 PREPARED AREA • RETRACTING', desc: 'Withdrawing gripper cleanly' },
          { dur: 1.0,  pose: 'HOME',                      grip: 100, route: 'TO_STORAGE', title: `STORED IN SLOT ${sid} • STANDBY`, desc: 'Ready for On-Demand Pickup or next batch' },
        );
      } else {
        sim.steps.push({ dur: 1.0, pose: 'HOME', grip: 100, title: 'ALL SLOTS FULL', desc: 'Collect Hatch or retrieve a slot' });
      }
    },
    title: '02 LIFTING LABELED BOTTLE', desc: 'Routing to Pickup Hatch or Prepared Storage'
  });
  return list;
}

function startLocalBatch() {
  if (appState.liveSync) {
    fetch('/api/compounding/start', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ patient_id: 'VR-QUEST', staff_ready_for_pickup: sim.staffReady, speed: 40 })
    }).catch(() => {});
    return;
  }
  if (sim.mode !== 'IDLE') return;
  if (sim.staffReady && sim.hatchOccupied) collectLocalHatch();
  if (!sim.staffReady && preparedSlotVisuals.every(s => s.occupied)) {
    startLocalRetrieve(1);
    return;
  }
  sim.batchCount++;
  sim.mode = 'COMPOUNDING';
  sim.steps = buildCompoundingSteps(sim.batchCount);
  sim.stepIdx = 0;
  sim.stepTime = 0;
}

function startLocalRetrieve(slotId) {
  if (appState.liveSync) {
    fetch(`/api/compounding/retrieve/${slotId}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{}' }).catch(() => {});
    return;
  }
  const slot = preparedSlotVisuals[slotId - 1];
  if (!slot || !slot.occupied || sim.mode !== 'IDLE') return;
  if (sim.hatchOccupied) collectLocalHatch();

  const bCode = slot.barcode, bCol = slot.color, bW = slot.weightG;
  sim.mode = 'RETRIEVING';
  sim.steps = [
    { dur: 0.9, pose: `PREP_SLOT_${slotId}_APPROACH`, grip: 100, route: 'ON_DEMAND_PICKUP', title: `ON-DEMAND • APPROACHING SLOT ${slotId}`, desc: `Retrieving ${bCode} for medical staff` },
    { dur: 0.85, pose: `PREP_SLOT_${slotId}_PLACE`,   grip: 100, route: 'ON_DEMAND_PICKUP', title: `ON-DEMAND • ENGAGING SLOT ${slotId}`,    desc: `Aligning jaws on ${bCode}` },
    { dur: 0.55, pose: `PREP_SLOT_${slotId}_PLACE`,   grip:  48, route: 'ON_DEMAND_PICKUP', onEnter: () => { slot.occupied = false; sim.bottleLoc = 'GRIPPER'; sim.bottleFill = 0.85; sim.bottleColor = bCol; sim.bottleLabeled = true; sim.bottleBarcode = bCode; }, title: `ON-DEMAND • GRIPPED SLOT ${slotId}`, desc: `Retrieved ${bCode} from Prepared Area` },
    { dur: 0.8,  pose: `PREP_SLOT_${slotId}_APPROACH`, grip: 48, route: 'ON_DEMAND_PICKUP', title: '03 → 04 ON-DEMAND PICKUP', desc: `Withdrawing ${bCode} from Slot ${slotId}` },
    { dur: 0.85, pose: 'TRANSIT_RIGHT',  grip: 48, route: 'ON_DEMAND_PICKUP', title: '03 → 04 ON-DEMAND TRANSFER', desc: 'Carrying bottle to Compartment Area' },
    { dur: 0.85, pose: 'HATCH_APPROACH', grip: 48, route: 'ON_DEMAND_PICKUP', title: '04 PICKUP HATCH • ALIGNING', desc: 'Entering Transparent Pickup Hatch' },
    { dur: 0.9,  pose: 'HATCH_PLACE',    grip: 48, route: 'ON_DEMAND_PICKUP', title: '04 PICKUP HATCH • PLACING',  desc: `Placing ${bCode} inside Pickup Hatch` },
    { dur: 0.55, pose: 'HATCH_PLACE',    grip: 100, route: 'ON_DEMAND_PICKUP', onEnter: () => { sim.bottleLoc = 'HATCH'; sim.hatchOccupied = true; sim.hatchBarcode = bCode; sim.hatchColor = bCol; sim.hatchWeightG = bW; }, title: '04 HATCH • ON-DEMAND READY', desc: `${bCode} ready for Nurse/Doctor pickup!` },
    { dur: 0.8,  pose: 'HATCH_RETREAT',  grip: 100, route: 'ON_DEMAND_PICKUP', title: '04 PICKUP HATCH • RETRACTING', desc: 'Returning arm to Standby' },
    { dur: 0.95, pose: 'HOME',           grip: 100, route: 'ON_DEMAND_PICKUP', title: 'ON-DEMAND DELIVERY COMPLETE', desc: `${bCode} waiting in Pickup Hatch` },
  ];
  sim.stepIdx = 0;
  sim.stepTime = 0;
}

function collectLocalHatch() {
  if (appState.liveSync) {
    fetch('/api/compounding/hatch/collect', { method: 'POST' }).catch(() => {});
    return;
  }
  if (!sim.hatchOccupied) return;
  sim.hatchOccupied = false;
  sim.hatchDoorOpen = true;
  sim.hatchDoorTimer = 2.4;
  if (sim.bottleLoc === 'HATCH') sim.bottleLoc = 'NONE';
  sim.stageTitle = 'STAFF PICKUP COMPLETE';
  sim.stageDesc = `Nurse/Doctor collected ${sim.hatchBarcode} from Compartment Hatch`;
}

function toggleStaffReady() {
  sim.staffReady = !sim.staffReady;
  if (appState.liveSync) {
    fetch('/api/compounding/staff_ready', {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ready: sim.staffReady })
    }).catch(() => {});
  }
  updateHudButtons();
}

function updateHudButtons() {
  btnAutoDemo.textContent = appState.autoDemo ? '▶ Auto Demo: ON' : '⏸ Auto Demo: OFF';
  btnAutoDemo.classList.toggle('active', appState.autoDemo);
  btnStaffReady.textContent = sim.staffReady ? '👩‍⚕️ Staff Ready: YES (→ Hatch)' : '👩‍⚕️ Staff Ready: NO (→ Slot 1-4)';
  btnStaffReady.className = `vr-btn ${sim.staffReady ? 'green' : 'amber'}`;
  btnLiveSync.textContent = `📡 Dashboard Sync: ${appState.liveSync ? 'ON' : 'OFF'}`;
  btnLiveSync.classList.toggle('active', appState.liveSync);
}

let lastBannerKey = '';
function drawStatusBanner(title, desc, weightG, targetG, batchNum, accentHex) {
  const key = `${title}|${desc}|${weightG.toFixed(1)}|${batchNum}|${sim.staffReady}|${sim.hatchOccupied}`;
  if (key === lastBannerKey) return;
  lastBannerKey = key;

  const ctx = statusCtx;
  ctx.fillStyle = '#081422'; ctx.fillRect(0, 0, 768, 176);
  ctx.strokeStyle = accentHex || '#14b8a6'; ctx.lineWidth = 6; ctx.strokeRect(4, 4, 760, 168);
  ctx.fillStyle = accentHex || '#14b8a6'; ctx.fillRect(18, 18, 12, 62);
  ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 28px "Segoe UI", sans-serif'; ctx.fillText(title.slice(0, 38), 44, 48);
  ctx.fillStyle = '#38bdf8'; ctx.font = 'bold 22px monospace'; ctx.fillText(`BATCH #${batchNum}`, 605, 48);
  ctx.fillStyle = '#cbd5e1'; ctx.font = '21px "Segoe UI", sans-serif'; ctx.fillText(desc.slice(0, 56), 44, 86);
  const fillPct = targetG > 0 ? THREE.MathUtils.clamp(weightG / targetG, 0, 1) : 0;
  ctx.fillStyle = '#1e293b'; ctx.fillRect(44, 114, 490, 34);
  ctx.fillStyle = accentHex || '#14b8a6'; ctx.fillRect(44, 114, Math.round(490 * fillPct), 34);
  ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 23px monospace'; ctx.fillText(`${weightG.toFixed(2)}g / ${targetG.toFixed(1)}g`, 550, 139);
  statusTex.needsUpdate = true;

  const k = kioskCtx;
  k.fillStyle = '#071220'; k.fillRect(0, 0, 512, 360);
  k.strokeStyle = '#38bdf8'; k.lineWidth = 6; k.strokeRect(4, 4, 504, 352);
  k.fillStyle = '#38bdf8'; k.font = 'bold 24px "Segoe UI", sans-serif'; k.fillText('CLINICAL WORKSTATION CONTROL', 24, 42);
  k.fillStyle = '#f8fafc'; k.font = 'bold 22px "Segoe UI", sans-serif'; k.fillText(title.slice(0, 34), 24, 88);
  k.fillStyle = '#94a3b8'; k.font = '18px "Segoe UI", sans-serif'; k.fillText(desc.slice(0, 46), 24, 120);
  k.fillStyle = sim.staffReady ? '#10b981' : '#f59e0b'; k.font = 'bold 20px monospace';
  k.fillText(`STAFF READY: ${sim.staffReady ? 'YES -> DIRECT HATCH' : 'NO -> STORE SLOT 1-4'}`, 24, 166);
  const occ = preparedSlotVisuals.filter(s => s.occupied).length;
  k.fillStyle = '#e2e8f0'; k.font = '18px monospace';
  k.fillText(`PREPARED SLOTS: ${occ}/4  |  HATCH: ${sim.hatchOccupied ? 'READY' : 'EMPTY'}`, 24, 206);
  k.fillStyle = '#0d9488'; k.fillRect(28, 250, 210, 76);
  k.fillStyle = '#ffffff'; k.font = 'bold 22px sans-serif'; k.fillText('RUN BATCH', 64, 296);
  k.fillStyle = sim.staffReady ? '#10b981' : '#d97706'; k.fillRect(272, 250, 212, 76);
  k.fillStyle = '#ffffff'; k.fillText('STAFF READY', 302, 296);
  kioskTex.needsUpdate = true;

  if (vrStageTitleEl) vrStageTitleEl.textContent = title;
  if (vrStageDescEl) vrStageDescEl.textContent = desc;
  if (vrScaleReadoutEl) vrScaleReadoutEl.textContent = `${weightG.toFixed(2)} / ${targetG.toFixed(2)} g`;
  if (vrBatchLblEl) vrBatchLblEl.textContent = `BATCH #${batchNum}`;
  if (vrPrepCountEl) vrPrepCountEl.textContent = `${occ}/4`;
  if (btnCollectHatch) btnCollectHatch.style.display = sim.hatchOccupied ? 'inline-flex' : 'none';
  document.querySelectorAll('.vr-slot-btn[data-prep-slot]').forEach(btn => {
    const id = parseInt(btn.dataset.prepSlot, 10);
    const s = preparedSlotVisuals[id - 1];
    if (!s) return;
    btn.classList.toggle('occupied', s.occupied);
    const sub = btn.querySelector('.vr-slot-sub');
    if (sub) sub.textContent = s.occupied ? `${s.barcode} • Pickup →` : 'Open Slot';
  });
}

function updateLocalStateMachine(dt) {
  if (sim.hatchDoorTimer > 0) {
    sim.hatchDoorTimer = Math.max(0, sim.hatchDoorTimer - dt);
    if (sim.hatchDoorTimer === 0) sim.hatchDoorOpen = false;
  }
  if (appState.estopActive) {
    sim.dispensingStream = false; sim.orbitalMixing = false; sim.labelingActive = false;
    sim.stageTitle = '⛔ EMERGENCY STOP ACTIVE';
    sim.stageDesc = 'Click red E-Stop button to reset workstation';
    return;
  }
  if (sim.mode === 'IDLE') {
    robotState.targetAngles = POSES.HOME;
    robotState.targetGripper = 100;
    if (appState.autoDemo) {
      sim.autoCooldown -= dt;
      if (sim.autoCooldown <= 0) {
        if (sim.hatchOccupied) {
          collectLocalHatch();
          sim.autoCooldown = 1.6;
        } else {
          const occSlots = preparedSlotVisuals.filter(s => s.occupied);
          if (occSlots.length >= 2) {
            startLocalRetrieve(occSlots[0].id);
          } else {
            sim.staffReady = (sim.batchCount % 3 === 2);
            updateHudButtons();
            startLocalBatch();
          }
          sim.autoCooldown = 2.0;
        }
      }
    }
    return;
  }
  const st = sim.steps[sim.stepIdx];
  if (!st) { sim.mode = 'IDLE'; sim.autoCooldown = 1.8; return; }
  if (!st.entered) {
    st.entered = true;
    if (st.onEnter) st.onEnter();
    if (st.route) sim.activeRoute = st.route;
    sim.stageTitle = st.title || sim.stageTitle;
    sim.stageDesc = st.desc || sim.stageDesc;
  }
  sim.stepTime += dt;
  const p = THREE.MathUtils.clamp(sim.stepTime / st.dur, 0, 1);
  if (st.pose && POSES[st.pose]) robotState.targetAngles = POSES[st.pose];
  if (typeof st.grip === 'number') robotState.targetGripper = st.grip;
  if (st.onTick) st.onTick(p);
  if (sim.stepTime >= st.dur) {
    if (st.onExit) st.onExit();
    sim.stepTime = 0;
    sim.stepIdx++;
    if (sim.stepIdx >= sim.steps.length) { sim.mode = 'IDLE'; sim.autoCooldown = 2.0; }
  }
}

setInterval(async () => {
  if (!appState.liveSync) return;
  try {
    const r = await fetch('/api/status', { cache: 'no-store' });
    if (!r.ok) return;
    const d = await r.json();
    if (Array.isArray(d.angles) && d.angles.length === 6) robotState.targetAngles = d.angles;
    if (typeof d.gripper_value === 'number') robotState.targetGripper = d.gripper_value;
    appState.estopActive = !!d.estop_active;
    if (d.tower_light) appState.towerMode = d.tower_light;

    const c = d.compounding;
    if (c) {
      sim.mode = c.running ? 'COMPOUNDING' : 'IDLE';
      sim.batchCount = c.batch_counter || 0;
      sim.staffReady = !!c.staff_ready_for_pickup;
      sim.emptyCount = c.empty_bottles_count ?? 24;
      sim.activeRoute = c.active_route || 'NONE';
      sim.bottleLoc = c.bottle_location || 'NONE';
      sim.bottleFill = Number(c.bottle_fill || 0);
      sim.bottleColor = c.bottle_color || '#38bdf8';
      sim.bottleLabeled = !!c.bottle_labeled;
      sim.bottleBarcode = c.bottle_barcode || '';
      sim.nestClamped = !!c.nest_clamped;
      sim.targetCarouselDeg = Number(c.carousel_angle_deg || 0);
      sim.dispensingStream = !!c.dispensing_stream;
      sim.streamColor = c.bottle_color || '#38bdf8';
      sim.scaleWeightG = Number(c.scale_weight_g || 0);
      sim.scaleTargetG = Number(c.scale_target_g || 0);
      sim.scaleVerified = !!c.scale_verified;
      sim.orbitalMixing = !!c.orbital_mixing;
      sim.labelingActive = !!c.labeling_active;
      sim.labelArmExt = c.labeling_active ? Math.sin(Number(c.label_progress || 0) * Math.PI) : 0;
      sim.stageTitle = c.step_title || 'WORKSTATION READY';
      sim.stageDesc = c.step_detail || '';
      if (Array.isArray(c.prepared_slots)) {
        c.prepared_slots.forEach((ps, i) => {
          if (preparedSlotVisuals[i]) {
            preparedSlotVisuals[i].occupied = !!ps.occupied;
            preparedSlotVisuals[i].barcode = ps.barcode || '';
            preparedSlotVisuals[i].color = ps.color || '#14b8a6';
            preparedSlotVisuals[i].weightG = Number(ps.weight_g || 0);
          }
        });
      }
      if (c.compartment_hatch) {
        sim.hatchOccupied = !!c.compartment_hatch.occupied;
        sim.hatchDoorOpen = !!c.compartment_hatch.door_open;
        sim.hatchBarcode = c.compartment_hatch.barcode || '';
        sim.hatchColor = c.compartment_hatch.color || '#14b8a6';
        sim.hatchWeightG = Number(c.compartment_hatch.weight_g || 0);
      }
      updateHudButtons();
    }
  } catch (_) {}
}, 140);

// =========================================================================
// 5. Scale Mode (1:1 Grand Hospital Scale <-> 1.55x Walk-In Scale), XR & Desktop Controls
// =========================================================================
function setScaleMode(walkthrough) {
  appState.walkthroughScale = walkthrough;
  appState.targetScale = walkthrough ? 1.55 : 1.0;
  appState.targetMachineY = walkthrough ? 0.0 : BENCH_TOP_Y;
  appState.targetMachineZ = walkthrough ? -0.35 : 0.0;
  workbenchGroup.visible = !walkthrough;
  scaleBadgeEl.textContent = walkthrough ? '1.55× Walk-In Scale' : '1:1 Hospital Suite Scale';
  btnToggleScale.classList.toggle('active', walkthrough);
  if (renderer.xr.isPresenting) {
    playerRig.position.set(0, appState.eyeHeightOffset, walkthrough ? 3.25 : 2.38);
    playerRig.rotation.set(0, 0, 0);
  } else {
    desktopCam.target.set(0, walkthrough ? 1.00 : 1.32, walkthrough ? -0.35 : 0);
    desktopCam.dist = walkthrough ? 5.10 : 3.35;
  }
}

function resetView() {
  appState.eyeHeightOffset = 0;
  playerRig.position.set(0, 0, appState.walkthroughScale ? 3.25 : 2.38);
  playerRig.rotation.set(0, 0, 0);
  desktopCam.yaw = -0.54;
  desktopCam.pitch = 0.42;
  desktopCam.dist = appState.walkthroughScale ? 5.10 : 3.35;
  desktopCam.target.set(0, appState.walkthroughScale ? 1.00 : 1.32, appState.walkthroughScale ? -0.35 : 0);
}

function handleAction(actionId) {
  if (!actionId) return;
  if (actionId === 'vr_scale_toggle') setScaleMode(!appState.walkthroughScale);
  else if (actionId === 'estop') {
    appState.estopActive = !appState.estopActive;
    if (appState.liveSync && appState.estopActive) fetch('/api/stop', { method: 'POST' }).catch(() => {});
  } else if (actionId === 'tower_cycle') {
    const order = ['auto', 'green', 'amber_blink', 'red_blink', 'off'];
    appState.towerMode = order[(order.indexOf(appState.towerMode) + 1) % order.length];
  } else if (actionId === 'run_batch') startLocalBatch();
  else if (actionId === 'toggle_staff_ready') toggleStaffReady();
  else if (actionId === 'collect_hatch') collectLocalHatch();
  else if (actionId.startsWith('retrieve_slot:')) {
    const id = parseInt(actionId.split(':')[1], 10);
    if (id >= 1 && id <= 4) startLocalRetrieve(id);
  }
}

const raycaster = new THREE.Raycaster();
const tempMatrix = new THREE.Matrix4();
const controllers = [];
function buildXRController(index) {
  const ctrl = renderer.xr.getController(index);
  playerRig.add(ctrl);
  const handle = addCyl(ctrl, 0.015, 0.015, 0.11, 0, -0.02, 0.03, mats.darkMetal, 12);
  handle.rotation.x = 1.2;
  addCyl(ctrl, 0.011, 0.011, 0.016, 0, 0.005, -0.025, mats.capTeal, 12);
  const lineGeo = new THREE.BufferGeometry().setFromPoints([new THREE.Vector3(0, 0, 0), new THREE.Vector3(0, 0, -5.0)]);
  const lineMat = new THREE.LineBasicMaterial({ color: 0x38bdf8, transparent: true, opacity: 0.85 });
  ctrl.add(new THREE.Line(lineGeo, lineMat));
  ctrl.userData = { lineMat, hovered: null };
  ctrl.addEventListener('selectstart', () => { if (ctrl.userData.hovered) handleAction(ctrl.userData.hovered); });
  controllers.push(ctrl);
}
buildXRController(0);
buildXRController(1);

let snapTurnReady = true, prevScaleBtn = false, prevResetBtn = false, prevGripBtn = false;
const moveVec = new THREE.Vector3(), headFwd = new THREE.Vector3(), headRight = new THREE.Vector3();

function updateXRControllersAndLocomotion(dt) {
  const session = renderer.xr.getSession();
  if (!session) return;
  let lx = 0, ly = 0, rx = 0, ry = 0;
  let scalePressed = false, resetPressed = false, gripPressed = false;
  for (const src of session.inputSources) {
    const gp = src.gamepad;
    if (!gp) continue;
    const axX = gp.axes.length >= 4 ? gp.axes[2] : (gp.axes[0] || 0);
    const axY = gp.axes.length >= 4 ? gp.axes[3] : (gp.axes[1] || 0);
    if (src.handedness === 'left') { lx = axX; ly = axY; }
    else if (src.handedness === 'right') { rx = axX; ry = axY; }
    if (gp.buttons[1]?.pressed) gripPressed = true;
    if (gp.buttons[4]?.pressed) scalePressed = true;
    if (gp.buttons[5]?.pressed) resetPressed = true;
  }
  if (Math.hypot(lx, ly) > 0.14) {
    renderer.xr.getCamera().getWorldDirection(headFwd);
    headFwd.y = 0;
    if (headFwd.lengthSq() > 0.001) headFwd.normalize();
    headRight.crossVectors(headFwd, new THREE.Vector3(0, 1, 0)).normalize();
    moveVec.set(0, 0, 0).addScaledVector(headFwd, -ly * 1.65 * dt).addScaledVector(headRight, lx * 1.65 * dt);
    playerRig.position.x = THREE.MathUtils.clamp(playerRig.position.x + moveVec.x, -6.1, 6.1);
    playerRig.position.z = THREE.MathUtils.clamp(playerRig.position.z + moveVec.z, -3.1, 6.1);
  }
  if (Math.abs(rx) > 0.65) {
    if (snapTurnReady) { playerRig.rotation.y -= Math.sign(rx) * (Math.PI / 6); snapTurnReady = false; }
  } else if (Math.abs(rx) < 0.25) snapTurnReady = true;
  if (Math.abs(ry) > 0.35) {
    appState.eyeHeightOffset = THREE.MathUtils.clamp(appState.eyeHeightOffset - ry * 0.75 * dt, -0.55, 0.75);
    playerRig.position.y = appState.eyeHeightOffset;
  }
  if (gripPressed && !prevGripBtn) { appState.autoDemo = !appState.autoDemo; updateHudButtons(); }
  prevGripBtn = gripPressed;
  if (scalePressed && !prevScaleBtn) setScaleMode(!appState.walkthroughScale);
  prevScaleBtn = scalePressed;
  if (resetPressed && !prevResetBtn) resetView();
  prevResetBtn = resetPressed;

  for (const ctrl of controllers) {
    tempMatrix.identity().extractRotation(ctrl.matrixWorld);
    raycaster.ray.origin.setFromMatrixPosition(ctrl.matrixWorld);
    raycaster.ray.direction.set(0, 0, -1).applyMatrix4(tempMatrix);
    const hits = raycaster.intersectObjects(interactables, false);
    if (hits.length > 0 && hits[0].distance <= 5.0) {
      ctrl.userData.hovered = hits[0].object.userData.actionId;
      ctrl.userData.lineMat.color.setHex(0x10eb8f);
    } else {
      ctrl.userData.hovered = null;
      ctrl.userData.lineMat.color.setHex(0x38bdf8);
    }
  }
}

let activeXRSession = null;
async function setupWebXRButton() {
  const isSecure = window.isSecureContext || location.hostname === 'localhost' || location.hostname === '127.0.0.1';
  if (!isSecure) {
    const httpsUrl = `https://${location.hostname}:8443/vr`;
    httpsWarnEl.style.display = 'block';
    httpsWarnEl.innerHTML = `Meta Quest 3 WebXR requires HTTPS! Open <a href="${httpsUrl}">${httpsUrl}</a> on Quest 3 Browser (tap Advanced → Proceed once).`;
    btnEnterVR.textContent = '🔒 Open HTTPS (:8443) for VR';
    btnEnterVR.onclick = () => { window.location.href = httpsUrl; };
    return;
  }
  if (navigator.xr && await navigator.xr.isSessionSupported('immersive-vr')) {
    btnEnterVR.disabled = false;
    btnEnterVR.textContent = '🥽 ENTER VR (META QUEST 3)';
    btnEnterVR.onclick = async () => {
      if (activeXRSession) { await activeXRSession.end(); return; }
      try {
        const session = await navigator.xr.requestSession('immersive-vr', { optionalFeatures: ['local-floor', 'bounded-floor'] });
        activeXRSession = session;
        session.addEventListener('end', () => { activeXRSession = null; btnEnterVR.textContent = '🥽 ENTER VR (META QUEST 3)'; });
        await renderer.xr.setSession(session);
        btnEnterVR.textContent = 'Exit VR';
      } catch (err) { alert('Could not start VR session: ' + err.message); }
    };
  } else {
    btnEnterVR.disabled = true;
    btnEnterVR.textContent = '💻 Desktop 3D Preview (Open on Meta Quest 3 Browser for Immersive VR)';
  }
}

btnAutoDemo.addEventListener('click', () => { appState.autoDemo = !appState.autoDemo; if (appState.autoDemo && appState.liveSync) appState.liveSync = false; updateHudButtons(); });
btnRunBatch.addEventListener('click', startLocalBatch);
btnStaffReady.addEventListener('click', toggleStaffReady);
btnToggleScale.addEventListener('click', () => setScaleMode(!appState.walkthroughScale));
btnResetPos.addEventListener('click', resetView);
btnCollectHatch.addEventListener('click', collectLocalHatch);
btnLiveSync.addEventListener('click', () => { appState.liveSync = !appState.liveSync; if (appState.liveSync) appState.autoDemo = false; updateHudButtons(); });
document.querySelectorAll('.vr-slot-btn[data-prep-slot]').forEach(btn => {
  btn.addEventListener('click', () => { const id = parseInt(btn.dataset.prepSlot, 10); if (id >= 1 && id <= 4) startLocalRetrieve(id); });
});

const keys = {};
window.addEventListener('keydown', (e) => {
  keys[e.code] = true;
  if (e.code === 'Space') { e.preventDefault(); appState.autoDemo = !appState.autoDemo; updateHudButtons(); }
  if (e.code === 'KeyV') setScaleMode(!appState.walkthroughScale);
  if (e.code === 'KeyR') resetView();
});
window.addEventListener('keyup', (e) => { keys[e.code] = false; });

renderer.domElement.addEventListener('pointerdown', (e) => {
  isPointerDown = true; pointerDragDist = 0; prevPointer = { x: e.clientX, y: e.clientY };
});
window.addEventListener('pointerup', (e) => {
  if (isPointerDown && pointerDragDist < 7 && !renderer.xr.isPresenting) {
    const rect = renderer.domElement.getBoundingClientRect();
    const ndc = new THREE.Vector2(((e.clientX - rect.left) / rect.width) * 2 - 1, -((e.clientY - rect.top) / rect.height) * 2 + 1);
    raycaster.setFromCamera(ndc, camera);
    const hits = raycaster.intersectObjects(interactables, false);
    if (hits.length > 0) handleAction(hits[0].object.userData.actionId);
  }
  isPointerDown = false;
});
window.addEventListener('pointermove', (e) => {
  if (!isPointerDown || renderer.xr.isPresenting) return;
  const dx = e.clientX - prevPointer.x, dy = e.clientY - prevPointer.y;
  pointerDragDist += Math.hypot(dx, dy);
  desktopCam.yaw -= dx * 0.006;
  desktopCam.pitch = THREE.MathUtils.clamp(desktopCam.pitch + dy * 0.006, -0.25, 1.38);
  prevPointer = { x: e.clientX, y: e.clientY };
});
renderer.domElement.addEventListener('wheel', (e) => {
  if (renderer.xr.isPresenting) return;
  desktopCam.dist = THREE.MathUtils.clamp(desktopCam.dist + e.deltaY * 0.0024, 1.05, 8.0);
}, { passive: true });
window.addEventListener('resize', () => {
  camera.aspect = window.innerWidth / window.innerHeight;
  camera.updateProjectionMatrix();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

// =========================================================================
// 6. Main 90 FPS Animation Loop
// =========================================================================
const yAxis = new THREE.Vector3(0, 1, 0);
const tmpQ = new THREE.Quaternion();
const clock = new THREE.Clock();

function animate() {
  const dt = Math.min(clock.getDelta(), 0.05);
  const now = clock.elapsedTime;
  const smooth = 1 - Math.exp(-8 * dt);

  appState.currentScale = THREE.MathUtils.lerp(appState.currentScale, appState.targetScale, smooth);
  machineRoot.scale.setScalar(appState.currentScale);
  machineRoot.position.y = THREE.MathUtils.lerp(machineRoot.position.y, appState.targetMachineY, smooth);
  machineRoot.position.z = THREE.MathUtils.lerp(machineRoot.position.z, appState.targetMachineZ, smooth);
  chamberLight.position.set(0, machineRoot.position.y + 1.08 * appState.currentScale, machineRoot.position.z);
  chamberLight.distance = 4.6 * appState.currentScale;

  if (!appState.liveSync) updateLocalStateMachine(dt);

  const jointSpeed = 1 - Math.exp(-6.8 * dt);
  for (let i = 0; i < robotState.joints.length; i++) {
    robotState.currentAngles[i] = THREE.MathUtils.lerp(robotState.currentAngles[i], robotState.targetAngles[i], jointSpeed);
    tmpQ.setFromAxisAngle(yAxis, THREE.MathUtils.degToRad(robotState.currentAngles[i]));
    robotState.joints[i].pivot.quaternion.copy(robotState.joints[i].zeroQ).multiply(tmpQ);
  }
  robotState.currentGripper = THREE.MathUtils.lerp(robotState.currentGripper, robotState.targetGripper, 1 - Math.exp(-10 * dt));
  const gripRad = THREE.MathUtils.lerp(-0.70, 0.14, THREE.MathUtils.clamp(robotState.currentGripper / 100, 0, 1));
  for (const g of robotState.gripperJoints) {
    tmpQ.setFromAxisAngle(yAxis, gripRad * g.mul);
    g.pivot.quaternion.copy(g.zeroQ).multiply(tmpQ);
  }

  const showEmptyBottles = Math.max(0, Math.min(emptyRackBottles.length, sim.emptyCount));
  for (let i = 0; i < emptyRackBottles.length; i++) emptyRackBottles[i].group.visible = i < showEmptyBottles;
  pickupShelfBottle.group.visible = (sim.bottleLoc === 'NONE' || sim.bottleLoc === 'HATCH') && sim.emptyCount > 0;

  let angleDiff = ((sim.targetCarouselDeg - sim.currentCarouselDeg + 540) % 360) - 180;
  sim.currentCarouselDeg = (sim.currentCarouselDeg + angleDiff * (1 - Math.exp(-7 * dt)) + 360) % 360;
  carouselTurret.rotation.y = -THREE.MathUtils.degToRad(sim.currentCarouselDeg);

  const jawTargetX = sim.nestClamped ? 0.033 : 0.054;
  clampJawL.position.x = THREE.MathUtils.lerp(clampJawL.position.x, -jawTargetX, 1 - Math.exp(-12 * dt));
  clampJawR.position.x = THREE.MathUtils.lerp(clampJawR.position.x,  jawTargetX, 1 - Math.exp(-12 * dt));

  if (sim.orbitalMixing) {
    const rOrb = 0.012;
    orbitalStage.position.x = NEST_POS.x + Math.cos(now * 26) * rOrb;
    orbitalStage.position.z = NEST_POS.z + Math.sin(now * 26) * rOrb;
  } else {
    orbitalStage.position.x = THREE.MathUtils.lerp(orbitalStage.position.x, NEST_POS.x, smooth);
    orbitalStage.position.z = THREE.MathUtils.lerp(orbitalStage.position.z, NEST_POS.z, smooth);
  }

  pourStreamMesh.visible = sim.dispensingStream;
  if (sim.dispensingStream) {
    pourStreamMat.color.set(sim.streamColor);
    pourStreamMat.emissive.set(sim.streamColor);
    const pulse = 0.85 + 0.25 * Math.sin(now * 32);
    pourStreamMesh.scale.set(pulse, 1, pulse);
  }

  labelArmG.position.z = THREE.MathUtils.lerp(labelArmG.position.z, 0.065 + sim.labelArmExt * 0.102, 1 - Math.exp(-14 * dt));
  peelLabelQuad.visible = sim.labelingActive && !sim.bottleLabeled;

  if (robotState.carriedBottle) {
    robotState.carriedBottle.group.visible = (sim.bottleLoc === 'GRIPPER');
    updateBottleVisual(robotState.carriedBottle, sim.bottleFill, sim.bottleColor, sim.bottleLabeled);
  }
  nestBottle.group.visible = (sim.bottleLoc === 'NEST');
  updateBottleVisual(nestBottle, sim.bottleFill, sim.bottleColor, sim.bottleLabeled);

  let lcdStatus = 'TARE READY', lcdAccent = '#38bdf8';
  if (sim.orbitalMixing) { lcdStatus = 'ORBITAL MIXING'; lcdAccent = '#14b8a6'; }
  else if (sim.labelingActive) { lcdStatus = 'APPLY LABEL...'; lcdAccent = '#a855f7'; }
  else if (sim.dispensingStream) { lcdStatus = 'MICRODOSING...'; lcdAccent = '#38bdf8'; }
  else if (sim.scaleVerified) { lcdStatus = 'VERIFIED OK'; lcdAccent = '#10b981'; }
  else if (sim.nestClamped) { lcdStatus = 'CLAMPED 0.00g'; lcdAccent = '#f59e0b'; }
  drawScaleLCD(sim.scaleWeightG, sim.scaleTargetG, lcdStatus, lcdAccent);

  for (const s of preparedSlotVisuals) {
    s.bottle.group.visible = s.occupied;
    if (s.occupied) updateBottleVisual(s.bottle, 0.85, s.color, true);
    s.ledMat.color.setHex(s.occupied ? 0xf59e0b : 0x334155);
    s.ledMat.emissive.setHex(s.occupied ? 0xf59e0b : 0x000000);
  }

  hatchBottle.group.visible = sim.hatchOccupied;
  if (sim.hatchOccupied) updateBottleVisual(hatchBottle, 0.85, sim.hatchColor, true);
  hatchDoorPivot.rotation.y = THREE.MathUtils.lerp(hatchDoorPivot.rotation.y, sim.hatchDoorOpen ? 1.45 : 0.0, 1 - Math.exp(-7 * dt));
  hatchLedMat.emissive.setHex(sim.hatchOccupied ? 0x10b981 : 0x000000);
  hatchKeypadMat.emissive.setHex(sim.hatchOccupied ? 0x10b981 : (sim.hatchDoorOpen ? 0x38bdf8 : 0x0f766e));

  for (const [key, strip] of Object.entries(routeStrips)) {
    const active = sim.activeRoute === key;
    strip.mat.opacity = active ? (0.70 + 0.22 * Math.sin(now * 6)) : 0.10;
    strip.mat.emissiveIntensity = active ? 1.25 : 0.05;
  }

  const isBusy = sim.mode !== 'IDLE';
  const accentHex = appState.estopActive ? '#ef4444' : (sim.hatchOccupied ? '#10b981' : (isBusy ? '#f59e0b' : '#14b8a6'));
  drawStatusBanner(sim.stageTitle, sim.stageDesc, sim.scaleWeightG, sim.scaleTargetG || 15.0, Math.max(1, sim.batchCount), accentHex);

  if (robotState.ledMatrixMat) {
    const col = appState.estopActive ? 0xff241f : (isBusy ? 0x10ff70 : 0x38bdf8);
    robotState.ledMatrixMat.color.setHex(col);
    robotState.ledMatrixMat.emissive.setHex(col);
  }
  eStopCap.position.y = THREE.MathUtils.lerp(eStopCap.position.y, appState.estopActive ? 0.028 : 0.040, smooth);

  const blink = Math.sin(now * Math.PI * 4.2) >= 0;
  let effTower = appState.towerMode;
  if (effTower === 'auto') {
    if (appState.estopActive) effTower = 'red_blink';
    else if (isBusy) effTower = 'amber_blink';
    else effTower = 'green';
  }
  const gOn = effTower === 'green';
  const aOn = effTower === 'amber' || (effTower === 'amber_blink' && blink);
  const rOn = effTower === 'red' || (effTower === 'red_blink' && blink);
  towerMats.green.emissive.setHex(gOn ? 0x19f259 : 0x000000);
  towerMats.amber.emissive.setHex(aOn ? 0xffa80d : 0x000000);
  towerMats.red.emissive.setHex(rOn ? 0xff241f : 0x000000);
  towerHalo.intensity = rOn ? 1.2 : (aOn ? 1.0 : (gOn ? 0.9 : 0));
  if (rOn) towerHalo.color.setHex(0xff241f);
  else if (aOn) towerHalo.color.setHex(0xffa80d);
  else if (gOn) towerHalo.color.setHex(0x19f259);

  if (renderer.xr.isPresenting) {
    updateXRControllersAndLocomotion(dt);
  } else {
    const moveStep = 1.8 * dt;
    if (keys['KeyW']) desktopCam.dist = Math.max(1.05, desktopCam.dist - moveStep);
    if (keys['KeyS']) desktopCam.dist = Math.min(8.0, desktopCam.dist + moveStep);
    if (keys['KeyA']) desktopCam.yaw += 1.2 * dt;
    if (keys['KeyD']) desktopCam.yaw -= 1.2 * dt;
    playerRig.position.set(0, 0, 0);
    playerRig.rotation.set(0, 0, 0);
    camera.position.set(
      desktopCam.target.x + Math.sin(desktopCam.yaw) * Math.cos(desktopCam.pitch) * desktopCam.dist,
      desktopCam.target.y + Math.sin(desktopCam.pitch) * desktopCam.dist,
      desktopCam.target.z + Math.cos(desktopCam.yaw) * Math.cos(desktopCam.pitch) * desktopCam.dist
    );
    camera.lookAt(desktopCam.target);
  }

  renderer.render(scene, camera);
}

(async function boot() {
  try {
    updateHudButtons();
    await buildOfficialMyCobot();
    await setupWebXRButton();
    loadingEl.style.display = 'none';
    renderer.setAnimationLoop(animate);
  } catch (err) {
    loadStatusEl.textContent = 'Error loading VR workstation: ' + err.message;
    console.error(err);
  }
})();
