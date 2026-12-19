import * as THREE from 'three';
import { WORLDS, SURFACES } from './worlds.js';
import {
  VEHICLES,
  PAINT_COLORS,
  UPGRADE_DEFS,
  getUpgradeCost,
  computeEffectiveStats,
} from './vehicles.js';
import { SoundEngine } from './audio.js';

// ============================================================
// PERSISTENCE
// ============================================================
const SAVE_KEY = 'apex_peaks_save_v1';

function defaultSave() {
  return {
    coins: 250,
    selectedWorld: 'alpine',
    selectedVehicle: 'trail_suv',
    unlockedWorlds: ['alpine'],
    unlockedVehicles: ['trail_suv'],
    upgrades: {},       // { [vehicleId]: { engine, suspension, tires, nitro, fuel } }
    paints: {},         // { [vehicleId]: hexInt }
    bestDist: {},       // { [worldId]: meters }
    sound: true,
    weather: true,
  };
}

function loadSave() {
  try {
    const raw = localStorage.getItem(SAVE_KEY);
    if (!raw) return defaultSave();
    return { ...defaultSave(), ...JSON.parse(raw) };
  } catch {
    return defaultSave();
  }
}

let save = loadSave();
function persistSave() {
  try {
    localStorage.setItem(SAVE_KEY, JSON.stringify(save));
  } catch {}
}

// ============================================================
// AUDIO
// ============================================================
const sound = new SoundEngine();
sound.setMuted(!save.sound);

// ============================================================
// THREE.JS SETUP
// ============================================================
const container = document.getElementById('canvas-container');
const scene = new THREE.Scene();

const camera = new THREE.PerspectiveCamera(
  56,
  window.innerWidth / window.innerHeight,
  0.2,
  500
);

const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
container.appendChild(renderer.domElement);

const ambientLight = new THREE.HemisphereLight(0xffffff, 0x334155, 0.85);
scene.add(ambientLight);

const sunLight = new THREE.DirectionalLight(0xfff5e6, 1.4);
sunLight.position.set(25, 45, 28);
sunLight.castShadow = true;
sunLight.shadow.mapSize.set(1024, 1024);
sunLight.shadow.camera.near = 2;
sunLight.shadow.camera.far = 160;
const d = 38;
sunLight.shadow.camera.left = -d;
sunLight.shadow.camera.right = d;
sunLight.shadow.camera.top = d;
sunLight.shadow.camera.bottom = -d;
scene.add(sunLight);
scene.add(sunLight.target);

// Sky gradient backdrop sphere
const skyGeo = new THREE.SphereGeometry(260, 24, 16);
const skyMat = new THREE.ShaderMaterial({
  side: THREE.BackSide,
  depthWrite: false,
  uniforms: {
    topColor: { value: new THREE.Color(0x3b6fa0) },
    bottomColor: { value: new THREE.Color(0xdcebf7) },
  },
  vertexShader: `
    varying vec3 vWorldPos;
    void main() {
      vec4 wp = modelMatrix * vec4(position, 1.0);
      vWorldPos = wp.xyz;
      gl_Position = projectionMatrix * viewMatrix * wp;
    }
  `,
  fragmentShader: `
    uniform vec3 topColor;
    uniform vec3 bottomColor;
    varying vec3 vWorldPos;
    void main() {
      float h = normalize(vWorldPos).y * 0.5 + 0.5;
      gl_FragColor = vec4(mix(bottomColor, topColor, clamp(pow(h, 1.3), 0.0, 1.0)), 1.0);
    }
  `,
});
const skyDome = new THREE.Mesh(skyGeo, skyMat);
scene.add(skyDome);

window.addEventListener('resize', () => {
  camera.aspect = window.innerWidth / window.innerHeight;
  camera.updateProjectionMatrix();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

// ============================================================
// SCENE GROUPS
// ============================================================
const worldGroup = new THREE.Group();
scene.add(worldGroup);

const pickupGroup = new THREE.Group();
scene.add(pickupGroup);

const vehicleGroup = new THREE.Group();
scene.add(vehicleGroup);

const weatherGroup = new THREE.Group();
scene.add(weatherGroup);

// ============================================================
// HELPERS
// ============================================================
function getWorld(id) {
  return WORLDS.find((w) => w.id === id) || WORLDS[0];
}

function getVehicle(id) {
  return VEHICLES.find((v) => v.id === id) || VEHICLES[0];
}

function getVehicleColor(v) {
  return save.paints[v.id] !== undefined ? save.paints[v.id] : v.defaultColor;
}

function getVehicleUpgrades(vId) {
  if (!save.upgrades[vId]) {
    save.upgrades[vId] = { engine: 0, suspension: 0, tires: 0, nitro: 0, fuel: 0 };
  }
  return save.upgrades[vId];
}

function clearGroup(g) {
  while (g.children.length > 0) {
    const obj = g.children.pop();
    if (obj.geometry) obj.geometry.dispose();
    if (obj.material) {
      if (Array.isArray(obj.material)) obj.material.forEach((m) => m.dispose());
      else obj.material.dispose();
    }
  }
}

// ============================================================
// VEHICLE MESH BUILDER
// ============================================================
let vehicleParts = null;

function buildVehicleMesh(v) {
  clearGroup(vehicleGroup);

  const root = new THREE.Group();
  const bodyColor = getVehicleColor(v);

  const bodyMat = new THREE.MeshStandardMaterial({
    color: bodyColor,
    metalness: 0.45,
    roughness: 0.32,
  });
  const darkMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    metalness: 0.3,
    roughness: 0.65,
  });
  const glassMat = new THREE.MeshStandardMaterial({
    color: 0x0f172a,
    metalness: 0.85,
    roughness: 0.15,
  });
  const tireMat = new THREE.MeshStandardMaterial({
    color: 0x111827,
    roughness: 0.92,
  });
  const rimMat = new THREE.MeshStandardMaterial({
    color: 0xcbd5e1,
    metalness: 0.78,
    roughness: 0.25,
  });
  const lightFrontMat = new THREE.MeshBasicMaterial({ color: 0xfef9c3 });
  const lightBackMat = new THREE.MeshBasicMaterial({ color: 0xef4444 });

  // Lower chassis
  const chassis = new THREE.Mesh(
    new THREE.BoxGeometry(v.bodyLength, v.bodyHeight, 2.05),
    bodyMat
  );
  chassis.position.set(0, v.wheelRadius + v.bodyHeight * 0.55, 0);
  chassis.castShadow = true;
  chassis.receiveShadow = true;
  root.add(chassis);

  // Cabin
  const cabin = new THREE.Mesh(
    new THREE.BoxGeometry(v.cabinLength, v.cabinHeight, 1.85),
    bodyMat
  );
  cabin.position.set(
    v.cabinOffset,
    chassis.position.y + v.bodyHeight * 0.5 + v.cabinHeight * 0.46,
    0
  );
  cabin.castShadow = true;
  root.add(cabin);

  // Windshield block
  const wind = new THREE.Mesh(
    new THREE.BoxGeometry(v.cabinLength + 0.08, v.cabinHeight * 0.62, 1.9),
    glassMat
  );
  wind.position.copy(cabin.position);
  wind.position.y += 0.04;
  root.add(wind);

  // Bumpers
  const frontBumper = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.34, 2.15), darkMat);
  frontBumper.position.set(v.bodyLength * 0.5 + 0.08, chassis.position.y - 0.18, 0);
  root.add(frontBumper);

  const rearBumper = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.34, 2.15), darkMat);
  rearBumper.position.set(-v.bodyLength * 0.5 - 0.08, chassis.position.y - 0.18, 0);
  root.add(rearBumper);

  // Headlights & taillights
  [-0.65, 0.65].forEach((zOff) => {
    const hl = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.2, 0.35), lightFrontMat);
    hl.position.set(v.bodyLength * 0.5 + 0.02, chassis.position.y + 0.12, zOff);
    root.add(hl);

    const tl = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.18, 0.38), lightBackMat);
    tl.position.set(-v.bodyLength * 0.5 - 0.02, chassis.position.y + 0.12, zOff);
    root.add(tl);
  });

  // Roof lightbar
  const bar = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.14, 1.3), darkMat);
  bar.position.set(cabin.position.x + v.cabinLength * 0.35, cabin.position.y + v.cabinHeight * 0.56, 0);
  root.add(bar);

  // Wheels (front & rear, left & right)
  const wheels = [];
  const halfWB = v.wheelBase * 0.5;
  const wheelGeo = new THREE.CylinderGeometry(v.wheelRadius, v.wheelRadius, 0.54, 18);
  wheelGeo.rotateX(Math.PI / 2);
  const rimGeo = new THREE.CylinderGeometry(v.wheelRadius * 0.52, v.wheelRadius * 0.52, 0.58, 12);
  rimGeo.rotateX(Math.PI / 2);

  [
    { x: halfWB, z: 1.08, front: true },
    { x: halfWB, z: -1.08, front: true },
    { x: -halfWB, z: 1.08, front: false },
    { x: -halfWB, z: -1.08, front: false },
  ].forEach((cfg) => {
    const wg = new THREE.Group();
    const tire = new THREE.Mesh(wheelGeo, tireMat);
    tire.castShadow = true;
    const rim = new THREE.Mesh(rimGeo, rimMat);
    wg.add(tire);
    wg.add(rim);
    wg.position.set(cfg.x, v.wheelRadius, cfg.z);
    root.add(wg);
    wheels.push({ mesh: wg, baseY: v.wheelRadius, front: cfg.front });
  });

  vehicleGroup.add(root);
  vehicleParts = { root, bodyMat, wheels, chassis };
}

// ============================================================
// WORLD & TERRAIN BUILDER
// ============================================================
let currentWorld = getWorld(save.selectedWorld);
let coinsList = [];
let fuelList = [];
let checkpoints = [];
let weatherPoints = null;

function createProp(type) {
  const g = new THREE.Group();
  if (type === 'pine') {
    const trunk = new THREE.Mesh(
      new THREE.CylinderGeometry(0.28, 0.4, 2.2, 6),
      new THREE.MeshStandardMaterial({ color: 0x5c3d2e, roughness: 0.9 })
    );
    trunk.position.y = 1.1;
    const c1 = new THREE.Mesh(
      new THREE.ConeGeometry(1.9, 3.8, 7),
      new THREE.MeshStandardMaterial({ color: 0x1e4d38, roughness: 0.85 })
    );
    c1.position.y = 3.2;
    const c2 = new THREE.Mesh(
      new THREE.ConeGeometry(1.35, 3.0, 7),
      new THREE.MeshStandardMaterial({ color: 0x246146, roughness: 0.85 })
    );
    c2.position.y = 5.1;
    g.add(trunk, c1, c2);
  } else if (type === 'palm') {
    const trunk = new THREE.Mesh(
      new THREE.CylinderGeometry(0.22, 0.36, 5.2, 6),
      new THREE.MeshStandardMaterial({ color: 0x7c5332, roughness: 0.9 })
    );
    trunk.position.y = 2.6;
    const crown = new THREE.Mesh(
      new THREE.DodecahedronGeometry(1.8, 0),
      new THREE.MeshStandardMaterial({ color: 0x2e7d32, roughness: 0.8 })
    );
    crown.scale.set(1.4, 0.55, 1.4);
    crown.position.y = 5.4;
    g.add(trunk, crown);
  } else if (type === 'cactus') {
    const mat = new THREE.MeshStandardMaterial({ color: 0x2f6f3e, roughness: 0.85 });
    const stem = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.36, 3.8, 7), mat);
    stem.position.y = 1.9;
    const arm = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.22, 1.5, 6), mat);
    arm.position.set(0.65, 2.3, 0);
    arm.rotation.z = -0.7;
    g.add(stem, arm);
  } else if (type === 'lavaRock') {
    const rock = new THREE.Mesh(
      new THREE.DodecahedronGeometry(1.6, 0),
      new THREE.MeshStandardMaterial({ color: 0x2b2124, roughness: 0.95 })
    );
    rock.position.y = 1.0;
    const glow = new THREE.Mesh(
      new THREE.BoxGeometry(1.8, 0.35, 1.8),
      new THREE.MeshBasicMaterial({ color: 0xff4500 })
    );
    glow.position.y = 0.2;
    g.add(rock, glow);
  } else {
    const rock = new THREE.Mesh(
      new THREE.DodecahedronGeometry(2.0, 0),
      new THREE.MeshStandardMaterial({ color: 0x5c6970, roughness: 0.9 })
    );
    rock.scale.set(1.2, 1.4, 0.9);
    rock.position.y = 1.2;
    g.add(rock);
  }
  return g;
}

function buildWeather(world) {
  clearGroup(weatherGroup);
  weatherPoints = null;
  if (!save.weather || world.weather === 'clear') return;

  const count = 420;
  const positions = new Float32Array(count * 3);
  for (let i = 0; i < count; i++) {
    positions[i * 3] = (Math.random() - 0.5) * 90;
    positions[i * 3 + 1] = Math.random() * 42;
    positions[i * 3 + 2] = (Math.random() - 0.5) * 50;
  }

  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.BufferAttribute(positions, 3));

  let color = 0xffffff;
  let size = 0.35;
  if (world.weather === 'rain') { color = 0xbbe6ff; size = 0.24; }
  else if (world.weather === 'sand') { color = 0xf4c089; size = 0.38; }
  else if (world.weather === 'ash') { color = 0xd6d3d1; size = 0.3; }

  const mat = new THREE.PointsMaterial({
    color,
    size,
    transparent: true,
    opacity: 0.72,
    depthWrite: false,
  });
  weatherPoints = new THREE.Points(geo, mat);
  weatherGroup.add(weatherPoints);
}

function buildWorld(world) {
  currentWorld = world;
  clearGroup(worldGroup);
  clearGroup(pickupGroup);
  coinsList = [];
  fuelList = [];
  checkpoints = [];

  // Atmosphere
  skyMat.uniforms.topColor.value.setHex(world.skyTop);
  skyMat.uniforms.bottomColor.value.setHex(world.skyBottom);
  scene.fog = new THREE.FogExp2(world.fogColor, world.fogDensity);
  sunLight.color.setHex(world.sunColor);
  sunLight.intensity = world.sunIntensity;
  ambientLight.color.setHex(world.ambientColor);

  const length = world.length + 120;
  const step = 2.0;
  const startX = -35;
  const roadHalfW = 5.6;

  const verts = [];
  const indices = [];
  const sideVerts = [];
  const sideIndices = [];

  const samples = Math.floor((length - startX) / step);
  for (let i = 0; i <= samples; i++) {
    const x = startX + i * step;
    const y = world.heightFn(x);

    // Top road ribbon
    verts.push(x, y, -roadHalfW);
    verts.push(x, y, roadHalfW);
    if (i < samples) {
      const a = i * 2;
      const b = a + 1;
      const c = a + 2;
      const dIdx = a + 3;
      indices.push(a, b, c, b, dIdx, c);
    }

    // Front cliff skirt for 2.5D depth
    const bottomY = y - 28;
    sideVerts.push(x, y, roadHalfW);
    sideVerts.push(x, bottomY, roadHalfW);
    if (i < samples) {
      const a = i * 2;
      const b = a + 1;
      const c = a + 2;
      const dIdx = a + 3;
      sideIndices.push(a, b, c, b, dIdx, c);
    }

    // Environmental props along background edge
    if (x > -10 && i % 9 === 0) {
      const prop = createProp(world.propType);
      prop.position.set(x + (Math.random() - 0.5) * 4, y - 0.2, -roadHalfW - 2.6 - Math.random() * 8);
      const s = 0.8 + Math.random() * 0.65;
      prop.scale.set(s, s, s);
      prop.rotation.y = Math.random() * Math.PI * 2;
      worldGroup.add(prop);
    }
  }

  const roadGeo = new THREE.BufferGeometry();
  roadGeo.setAttribute('position', new THREE.Float32BufferAttribute(verts, 3));
  roadGeo.setIndex(indices);
  roadGeo.computeVertexNormals();

  const roadMat = new THREE.MeshStandardMaterial({
    color: world.groundColor,
    roughness: 0.88,
    metalness: 0.05,
  });
  const roadMesh = new THREE.Mesh(roadGeo, roadMat);
  roadMesh.receiveShadow = true;
  worldGroup.add(roadMesh);

  const sideGeo = new THREE.BufferGeometry();
  sideGeo.setAttribute('position', new THREE.Float32BufferAttribute(sideVerts, 3));
  sideGeo.setIndex(sideIndices);
  sideGeo.computeVertexNormals();

  const sideMat = new THREE.MeshStandardMaterial({
    color: world.groundSideColor,
    roughness: 0.96,
  });
  worldGroup.add(new THREE.Mesh(sideGeo, sideMat));

  // Coins & Fuel Cans
  const coinGeo = new THREE.CylinderGeometry(0.62, 0.62, 0.18, 16);
  coinGeo.rotateX(Math.PI / 2);
  const coinMat = new THREE.MeshStandardMaterial({
    color: 0xfacc15,
    emissive: 0xca8a04,
    emissiveIntensity: 0.35,
    metalness: 0.8,
    roughness: 0.2,
  });

  for (let x = 22; x < world.length - 20; x += 14) {
    if (Math.random() < 0.72) {
      const mesh = new THREE.Mesh(coinGeo, coinMat);
      mesh.position.set(x, world.heightFn(x) + 1.85, 0);
      pickupGroup.add(mesh);
      coinsList.push({ x, y: mesh.position.y, mesh, collected: false });
    }
  }

  const fuelGeo = new THREE.BoxGeometry(0.95, 1.15, 0.62);
  const fuelMat = new THREE.MeshStandardMaterial({
    color: 0xef4444,
    emissive: 0x991b1b,
    emissiveIntensity: 0.35,
    roughness: 0.4,
  });

  for (let x = 95; x < world.length - 30; x += 120) {
    const mesh = new THREE.Mesh(fuelGeo, fuelMat);
    mesh.position.set(x, world.heightFn(x) + 1.5, 0);
    pickupGroup.add(mesh);
    fuelList.push({ x, y: mesh.position.y, mesh, collected: false });
  }

  // Checkpoints every 300m
  const postGeo = new THREE.BoxGeometry(0.35, 6.2, 0.35);
  const cpMat = new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x0284c7, emissiveIntensity: 0.4 });
  for (let x = 300; x < world.length; x += 300) {
    const y = world.heightFn(x);
    const p1 = new THREE.Mesh(postGeo, cpMat);
    p1.position.set(x, y + 3.1, -roadHalfW + 0.5);
    const p2 = new THREE.Mesh(postGeo, cpMat);
    p2.position.set(x, y + 3.1, roadHalfW - 0.5);
    const bar = new THREE.Mesh(new THREE.BoxGeometry(0.4, 0.55, roadHalfW * 2 - 0.8), cpMat);
    bar.position.set(x, y + 6.0, 0);
    worldGroup.add(p1, p2, bar);
    checkpoints.push({ x, reached: false });
  }

  // Finish arch
  const fx = world.length;
  const fy = world.heightFn(fx);
  const finMat = new THREE.MeshStandardMaterial({ color: 0xfacc15, emissive: 0xea580c, emissiveIntensity: 0.45 });
  const fp1 = new THREE.Mesh(new THREE.BoxGeometry(0.55, 8, 0.55), finMat);
  fp1.position.set(fx, fy + 4, -roadHalfW + 0.5);
  const fp2 = new THREE.Mesh(new THREE.BoxGeometry(0.55, 8, 0.55), finMat);
  fp2.position.set(fx, fy + 4, roadHalfW - 0.5);
  const fbar = new THREE.Mesh(new THREE.BoxGeometry(0.65, 1.1, roadHalfW * 2 - 0.8), finMat);
  fbar.position.set(fx, fy + 7.6, 0);
  worldGroup.add(fp1, fp2, fbar);

  buildWeather(world);
}

// ============================================================
// GAME STATE & PHYSICS
// ============================================================
let mode = 'home'; // 'home' | 'worlds' | 'garage' | 'playing' | 'paused' | 'result'
let cameraMode = 0; // 0 = side chase, 1 = dynamic 3/4, 2 = low follow
let showcaseAngle = 0.55;
let garageIndex = VEHICLES.findIndex((v) => v.id === save.selectedVehicle);
if (garageIndex < 0) garageIndex = 0;

const input = { gas: false, brake: false, nitro: false, pitchUp: false, pitchDown: false };

const car = {
  x: 0,
  y: 0,
  vx: 0,
  vy: 0,
  angle: 0,
  angVel: 0,
  wheelRot: 0,
  fuel: 100,
  fuelMax: 100,
  nitro: 100,
  rpm: 0.1,
  gear: 1,
  grounded: true,
  flipTimer: 0,
  runCoins: 0,
  maxDist: 0,
  stats: null,
};

function resetRun() {
  const v = getVehicle(save.selectedVehicle);
  const w = getWorld(save.selectedWorld);
  car.stats = computeEffectiveStats(v, getVehicleUpgrades(v.id));
  car.x = 4;
  car.y = w.heightFn(4) + 0.6;
  car.vx = 0;
  car.vy = 0;
  car.angle = 0;
  car.angVel = 0;
  car.wheelRot = 0;
  car.fuelMax = car.stats.fuelCap;
  car.fuel = car.fuelMax;
  car.nitro = 100;
  car.rpm = 0.1;
  car.gear = 1;
  car.grounded = true;
  car.flipTimer = 0;
  car.runCoins = 0;
  car.maxDist = 0;

  buildVehicleMesh(v);
  buildWorld(w);
  updateHUD();
}

let toastTimer = 0;
function showToast(msg) {
  const el = document.getElementById('hud-toast');
  el.textContent = msg;
  el.classList.remove('hidden');
  toastTimer = 1.6;
}

function finishRun(reason) {
  if (mode === 'result') return;
  mode = 'result';
  sound.updateEngine(0, false, false);

  const dist = Math.max(0, Math.floor(car.maxDist));
  const prevBest = save.bestDist[currentWorld.id] || 0;
  if (dist > prevBest) save.bestDist[currentWorld.id] = dist;

  let bonus = 0;
  let tag = 'RUN ENDED';
  let title = 'TRY AGAIN';
  if (reason === 'finish') {
    bonus = 200;
    tag = 'VICTORY!';
    title = 'PEAK CONQUERED';
    sound.playCheckpoint();
  } else if (reason === 'flip') {
    tag = 'CRASHED';
    title = 'VEHICLE FLIPPED';
    sound.playCrash();
  } else if (reason === 'fuel') {
    tag = 'EMPTY TANK';
    title = 'OUT OF FUEL';
  }

  save.coins += car.runCoins + bonus;
  persistSave();
  refreshCurrency();

  document.getElementById('res-tag').textContent = tag;
  document.getElementById('res-title').textContent = title;
  document.getElementById('res-dist').textContent = `${dist}m`;
  document.getElementById('res-coins').textContent = `+${car.runCoins}`;
  document.getElementById('res-bonus').textContent = `+${bonus}`;
  document.getElementById('hud').classList.add('hidden');
  document.getElementById('modal-result').classList.remove('hidden');
}

function stepPhysics(dt) {
  const w = currentWorld;
  const v = getVehicle(save.selectedVehicle);
  const surf = SURFACES[w.surface] || SURFACES.snow;
  const grip = surf.grip * w.gripMultiplier * car.stats.grip;

  const halfWB = v.wheelBase * 0.5;
  const frontX = car.x + Math.cos(car.angle) * halfWB;
  const rearX = car.x - Math.cos(car.angle) * halfWB;
  const frontGround = w.heightFn(frontX);
  const rearGround = w.heightFn(rearX);
  const avgGround = (frontGround + rearGround) * 0.5;
  const slopeAngle = Math.atan2(frontGround - rearGround, Math.max(0.1, frontX - rearX));

  // Gravity
  car.vy -= 26.0 * dt;

  // Ground contact & suspension
  const minCenterY = avgGround;
  if (car.y <= minCenterY + 0.35 && car.vy <= 2.5) {
    if (car.y < minCenterY) {
      car.y = minCenterY;
      if (car.vy < 0) car.vy *= -0.12;
    }
    car.grounded = true;
    const targetAng = slopeAngle;
    const springStrength = 10.5 * car.stats.suspension;
    car.angVel += (targetAng - car.angle) * springStrength * dt;
    car.angVel *= Math.pow(0.08, dt);
  } else {
    car.grounded = false;
    // Airborne pitch control
    if (input.gas || input.pitchUp) car.angVel += 2.8 * dt;
    if (input.brake || input.pitchDown) car.angVel -= 2.8 * dt;
    car.angVel *= Math.pow(0.45, dt);
  }

  // Throttle, Brake, Nitro
  const usingNitro = input.nitro && car.nitro > 1 && car.fuel > 0;
  if (usingNitro) {
    car.nitro = Math.max(0, car.nitro - 28 * dt);
  } else {
    car.nitro = Math.min(100, car.nitro + 7.5 * dt);
  }

  if (car.grounded && car.fuel > 0) {
    if (input.gas) {
      const accel = (car.stats.power * 0.72 * grip) / car.stats.weight;
      car.vx += accel * dt;
    }
    if (input.brake) {
      const brakeForce = car.vx > 0.5 ? 28.0 : 18.0;
      car.vx -= brakeForce * grip * dt;
    }
    // Slope gravity effect along road
    car.vx -= Math.sin(slopeAngle) * 14.5 * dt;
    // Surface rolling drag
    car.vx *= Math.pow(1 - surf.drag * 2.2, dt * 6);
  }

  if (usingNitro && car.fuel > 0) {
    car.vx += car.stats.nitroPower * 0.9 * dt;
  }

  // Clamp speed
  const maxSpd = car.stats.maxSpeed + (usingNitro ? 10 : 0);
  car.vx = Math.max(-14, Math.min(maxSpd, car.vx));

  // Integrate
  car.x += car.vx * dt;
  car.y += car.vy * dt;
  car.angle += car.angVel * dt;

  // Keep vehicle from going behind start wall
  if (car.x < -12) {
    car.x = -12;
    car.vx = Math.max(0, car.vx);
  }

  // Prevent falling through terrain
  const groundAtCenter = w.heightFn(car.x);
  if (car.y < groundAtCenter) {
    car.y = groundAtCenter;
    if (car.vy < 0) car.vy = 0;
  }

  // Wheel rotation
  car.wheelRot -= (car.vx / Math.max(0.3, v.wheelRadius)) * dt;

  // Fuel drain
  const drain = (input.gas ? 4.4 : 0.9) + (usingNitro ? 2.5 : 0);
  car.fuel = Math.max(0, car.fuel - drain * dt);

  // RPM & Gear
  const spdRatio = Math.min(1, Math.abs(car.vx) / Math.max(10, car.stats.maxSpeed));
  car.gear = Math.min(6, Math.max(1, Math.floor(spdRatio * 6) + 1));
  car.rpm = Math.min(1, 0.14 + (spdRatio * 6 - (car.gear - 1)) * 0.72 + (input.gas ? 0.14 : 0));
  sound.updateEngine(car.rpm, true, usingNitro);

  // Distance tracking
  if (car.x > car.maxDist) car.maxDist = car.x;

  // Pickups
  coinsList.forEach((c) => {
    if (!c.collected && Math.hypot(car.x - c.x, car.y + 1.2 - c.y) < 2.6) {
      c.collected = true;
      c.mesh.visible = false;
      car.runCoins += 10;
      sound.playCoin();
    }
  });

  fuelList.forEach((f) => {
    if (!f.collected && Math.hypot(car.x - f.x, car.y + 1.2 - f.y) < 2.8) {
      f.collected = true;
      f.mesh.visible = false;
      car.fuel = Math.min(car.fuelMax, car.fuel + car.fuelMax * 0.55);
      showToast('FUEL REFILLED!');
      sound.playFuel();
    }
  });

  checkpoints.forEach((cp) => {
    if (!cp.reached && car.x >= cp.x) {
      cp.reached = true;
      car.runCoins += 40;
      showToast('CHECKPOINT! +40');
      sound.playCheckpoint();
    }
  });

  // Finish line
  if (car.x >= w.length) {
    finishRun('finish');
    return;
  }

  // Flip detection
  const normAng = Math.abs(Math.atan2(Math.sin(car.angle), Math.cos(car.angle)));
  if (normAng > 2.25 && Math.abs(car.vx) < 2.5) {
    car.flipTimer += dt;
    if (car.flipTimer > 1.2) {
      finishRun('flip');
      return;
    }
  } else {
    car.flipTimer = 0;
  }

  // Out of fuel
  if (car.fuel <= 0 && Math.abs(car.vx) < 0.8) {
    finishRun('fuel');
  }

  // Apply to 3D mesh
  if (vehicleParts) {
    vehicleParts.root.position.set(car.x, car.y, 0);
    vehicleParts.root.rotation.set(0, 0, car.angle);
    vehicleParts.wheels.forEach((wh) => {
      wh.mesh.rotation.z = car.wheelRot;
    });
  }

  sunLight.position.set(car.x + 25, car.y + 45, 28);
  sunLight.target.position.set(car.x, car.y, 0);
}

// ============================================================
// HUD & UI
// ============================================================
function refreshCurrency() {
  document.getElementById('home-coins').textContent = save.coins;
  document.getElementById('top-coins').textContent = save.coins;
  document.getElementById('hud-coins').textContent = save.coins + car.runCoins;
}

function updateHUD() {
  document.getElementById('hud-dist').textContent = `${Math.max(0, Math.floor(car.x))}m`;
  document.getElementById('hud-best').textContent = `${save.bestDist[currentWorld.id] || 0}m`;
  document.getElementById('hud-coins').textContent = save.coins + car.runCoins;
  document.getElementById('hud-world-name').textContent = currentWorld.name;
  document.getElementById('hud-weather-badge').textContent = currentWorld.weatherLabel;

  const pct = Math.max(0, Math.min(100, (car.x / currentWorld.length) * 100));
  document.getElementById('hud-progress-fill').style.width = `${pct}%`;

  const kmh = Math.round(Math.abs(car.vx) * 3.2);
  document.getElementById('hud-speed').textContent = kmh;
  document.getElementById('hud-gear').textContent = car.vx < -0.5 ? 'R' : car.gear;
  document.getElementById('bar-fuel').style.width = `${(car.fuel / car.fuelMax) * 100}%`;
  document.getElementById('bar-nitro').style.width = `${car.nitro}%`;
  document.getElementById('bar-rpm').style.width = `${car.rpm * 100}%`;
}

function showScreen(name) {
  mode = name;
  document.querySelectorAll('.screen').forEach((s) => s.classList.remove('active'));
  document.getElementById('hud').classList.add('hidden');
  document.getElementById('modal-pause').classList.add('hidden');
  document.getElementById('modal-result').classList.add('hidden');

  const topBar = document.getElementById('top-bar');
  if (name === 'home') {
    topBar.classList.add('hidden');
    document.getElementById('screen-home').classList.add('active');
    const w = getWorld(save.selectedWorld);
    const v = getVehicle(save.selectedVehicle);
    document.getElementById('home-active-info').textContent = `${w.name} • ${v.name}`;
    buildWorld(w);
    buildVehicleMesh(v);
    sound.updateEngine(0, false, false);
  } else if (name === 'worlds') {
    topBar.classList.remove('hidden');
    document.getElementById('screen-title').textContent = 'SELECT WORLD';
    document.getElementById('screen-worlds').classList.add('active');
    renderWorlds();
  } else if (name === 'garage') {
    topBar.classList.remove('hidden');
    document.getElementById('screen-title').textContent = 'GARAGE';
    document.getElementById('screen-garage').classList.add('active');
    renderGarage();
  } else if (name === 'settings') {
    topBar.classList.remove('hidden');
    document.getElementById('screen-title').textContent = 'SETTINGS';
    document.getElementById('screen-settings').classList.add('active');
  } else if (name === 'playing') {
    topBar.classList.add('hidden');
    document.getElementById('hud').classList.remove('hidden');
  }
  refreshCurrency();
}

function renderWorlds() {
  const grid = document.getElementById('worlds-grid');
  grid.innerHTML = '';
  WORLDS.forEach((w) => {
    const unlocked = save.unlockedWorlds.includes(w.id);
    const selected = save.selectedWorld === w.id;
    const best = save.bestDist[w.id] || 0;

    const card = document.createElement('div');
    card.className = `world-card ${selected ? 'selected' : ''}`;
    card.innerHTML = `
      <div>
        <div class="world-badge" style="color:${w.accentColor}">${w.badge}</div>
        <div class="world-name">${w.name}</div>
        <div class="world-sub">${w.subtitle}</div>
      </div>
      <div class="world-meta">
        <span class="meta-chip">${w.weatherLabel}</span>
        <span class="meta-chip">${w.length}m</span>
        <span class="meta-chip">Best: ${best}m</span>
      </div>
      <button class="${unlocked ? (selected ? 'btn-secondary' : 'btn-primary small') : 'btn-primary small'}">
        ${unlocked ? (selected ? 'SELECTED' : 'SELECT') : `UNLOCK • ${w.unlockCost}`}
      </button>
    `;
    const btn = card.querySelector('button');
    btn.addEventListener('click', () => {
      sound.unlock();
      sound.playClick();
      if (unlocked) {
        save.selectedWorld = w.id;
        persistSave();
        renderWorlds();
      } else if (save.coins >= w.unlockCost) {
        save.coins -= w.unlockCost;
        save.unlockedWorlds.push(w.id);
        save.selectedWorld = w.id;
        persistSave();
        refreshCurrency();
        renderWorlds();
      }
    });
    grid.appendChild(card);
  });
}

function renderGarage() {
  const v = VEHICLES[garageIndex];
  const unlocked = save.unlockedVehicles.includes(v.id);
  const selected = save.selectedVehicle === v.id;
  const upgs = getVehicleUpgrades(v.id);
  const eff = computeEffectiveStats(v, upgs);

  buildVehicleMesh(v);
  document.getElementById('garage-v-cat').textContent = v.category.toUpperCase();
  document.getElementById('garage-v-name').textContent = v.name;

  // Paint swatches
  const paintRow = document.getElementById('paint-row');
  paintRow.innerHTML = '';
  const activeColor = getVehicleColor(v);
  PAINT_COLORS.forEach((p) => {
    const sw = document.createElement('button');
    sw.className = `paint-swatch ${activeColor === p.hex ? 'active' : ''}`;
    sw.style.background = `#${p.hex.toString(16).padStart(6, '0')}`;
    sw.title = p.name;
    sw.addEventListener('click', () => {
      sound.unlock();
      sound.playClick();
      save.paints[v.id] = p.hex;
      persistSave();
      renderGarage();
    });
    paintRow.appendChild(sw);
  });

  // Select / Unlock button
  const selBtn = document.getElementById('btn-select-vehicle');
  if (unlocked) {
    selBtn.textContent = selected ? 'SELECTED' : 'SELECT VEHICLE';
    selBtn.disabled = selected;
  } else {
    selBtn.textContent = `UNLOCK • ${v.unlockCost}`;
    selBtn.disabled = save.coins < v.unlockCost;
  }
  selBtn.onclick = () => {
    sound.unlock();
    sound.playClick();
    if (unlocked) {
      save.selectedVehicle = v.id;
      persistSave();
      renderGarage();
    } else if (save.coins >= v.unlockCost) {
      save.coins -= v.unlockCost;
      save.unlockedVehicles.push(v.id);
      save.selectedVehicle = v.id;
      persistSave();
      refreshCurrency();
      renderGarage();
    }
  };

  // Stats
  const statsEl = document.getElementById('garage-stats');
  const rows = [
    ['Power', eff.power, 80],
    ['Grip', eff.grip * 50, 100],
    ['Suspension', eff.suspension * 50, 110],
    ['Top Speed', eff.maxSpeed * 3.2, 220],
    ['Fuel Tank', eff.fuelCap, 280],
  ];
  statsEl.innerHTML = rows
    .map(
      ([label, val, max]) => `
      <div class="stat-item">
        <div class="stat-head"><span>${label}</span><span>${Math.round(val)}</span></div>
        <div class="stat-track"><div class="stat-fill" style="width:${Math.min(100, (val / max) * 100)}%"></div></div>
      </div>`
    )
    .join('');

  // Upgrades
  const upgEl = document.getElementById('garage-upgrades');
  upgEl.innerHTML = '';
  UPGRADE_DEFS.forEach((def) => {
    const lvl = upgs[def.key] || 0;
    const isMax = lvl >= def.maxLevel;
    const cost = getUpgradeCost(def, lvl);
    const row = document.createElement('div');
    row.className = 'upgrade-row';
    row.innerHTML = `
      <div>
        <div class="upgrade-name">${def.label}</div>
        <div class="upgrade-lvl">Level ${lvl} / ${def.maxLevel}</div>
      </div>
      <button class="upgrade-btn" ${!unlocked || isMax || save.coins < cost ? 'disabled' : ''}>
        ${isMax ? 'MAX' : `${cost}`}
      </button>
    `;
    row.querySelector('button').addEventListener('click', () => {
      if (!unlocked || isMax || save.coins < cost) return;
      sound.unlock();
      sound.playCoin();
      save.coins -= cost;
      upgs[def.key] = lvl + 1;
      persistSave();
      refreshCurrency();
      renderGarage();
    });
    upgEl.appendChild(row);
  });
}

// ============================================================
// EVENT WIRING
// ============================================================
document.getElementById('btn-play').addEventListener('click', () => {
  sound.unlock();
  sound.playClick();
  resetRun();
  showScreen('playing');
});
document.getElementById('btn-worlds').addEventListener('click', () => {
  sound.unlock(); sound.playClick(); showScreen('worlds');
});
document.getElementById('btn-garage').addEventListener('click', () => {
  sound.unlock(); sound.playClick(); showScreen('garage');
});
document.getElementById('btn-settings').addEventListener('click', () => {
  sound.unlock(); sound.playClick(); showScreen('settings');
});
document.getElementById('btn-back').addEventListener('click', () => {
  sound.unlock(); sound.playClick(); showScreen('home');
});

document.getElementById('garage-prev').addEventListener('click', () => {
  sound.unlock(); sound.playClick();
  garageIndex = (garageIndex - 1 + VEHICLES.length) % VEHICLES.length;
  renderGarage();
});
document.getElementById('garage-next').addEventListener('click', () => {
  sound.unlock(); sound.playClick();
  garageIndex = (garageIndex + 1) % VEHICLES.length;
  renderGarage();
});

// Settings
const toggleSound = document.getElementById('toggle-sound');
const toggleWeather = document.getElementById('toggle-weather');
toggleSound.classList.toggle('on', save.sound);
toggleSound.textContent = save.sound ? 'ON' : 'OFF';
toggleWeather.classList.toggle('on', save.weather);
toggleWeather.textContent = save.weather ? 'ON' : 'OFF';

toggleSound.addEventListener('click', () => {
  save.sound = !save.sound;
  sound.setMuted(!save.sound);
  toggleSound.classList.toggle('on', save.sound);
  toggleSound.textContent = save.sound ? 'ON' : 'OFF';
  persistSave();
});

toggleWeather.addEventListener('click', () => {
  save.weather = !save.weather;
  toggleWeather.classList.toggle('on', save.weather);
  toggleWeather.textContent = save.weather ? 'ON' : 'OFF';
  persistSave();
  buildWeather(currentWorld);
});

document.getElementById('btn-reset-save').addEventListener('click', () => {
  save = defaultSave();
  persistSave();
  refreshCurrency();
  showScreen('home');
});

// HUD Buttons
document.getElementById('btn-cam').addEventListener('click', () => {
  cameraMode = (cameraMode + 1) % 3;
});
document.getElementById('btn-reset-run').addEventListener('click', () => {
  resetRun();
  mode = 'playing';
});
document.getElementById('btn-pause').addEventListener('click', () => {
  mode = 'paused';
  sound.updateEngine(0, false, false);
  document.getElementById('modal-pause').classList.remove('hidden');
});
document.getElementById('btn-resume').addEventListener('click', () => {
  mode = 'playing';
  document.getElementById('modal-pause').classList.add('hidden');
});
document.getElementById('btn-pause-restart').addEventListener('click', () => {
  document.getElementById('modal-pause').classList.add('hidden');
  resetRun();
  mode = 'playing';
});
document.getElementById('btn-pause-home').addEventListener('click', () => {
  showScreen('home');
});

document.getElementById('btn-result-retry').addEventListener('click', () => {
  document.getElementById('modal-result').classList.add('hidden');
  resetRun();
  mode = 'playing';
});
document.getElementById('btn-result-garage').addEventListener('click', () => {
  document.getElementById('modal-result').classList.add('hidden');
  showScreen('garage');
});
document.getElementById('btn-result-home').addEventListener('click', () => {
  document.getElementById('modal-result').classList.add('hidden');
  showScreen('home');
});

// Keyboard Controls
window.addEventListener('keydown', (e) => {
  if (e.code === 'ArrowRight' || e.code === 'KeyD' || e.code === 'KeyW') input.gas = true;
  if (e.code === 'ArrowLeft' || e.code === 'KeyA' || e.code === 'KeyS') input.brake = true;
  if (e.code === 'ShiftLeft' || e.code === 'ShiftRight' || e.code === 'Space') input.nitro = true;
  if (e.code === 'ArrowUp' || e.code === 'KeyQ') input.pitchUp = true;
  if (e.code === 'ArrowDown' || e.code === 'KeyE') input.pitchDown = true;
  if (e.code === 'KeyC' && mode === 'playing') cameraMode = (cameraMode + 1) % 3;
  if (e.code === 'KeyR' && mode === 'playing') resetRun();
  if (e.code === 'Escape' && mode === 'playing') {
    mode = 'paused';
    document.getElementById('modal-pause').classList.remove('hidden');
  }
});

window.addEventListener('keyup', (e) => {
  if (e.code === 'ArrowRight' || e.code === 'KeyD' || e.code === 'KeyW') input.gas = false;
  if (e.code === 'ArrowLeft' || e.code === 'KeyA' || e.code === 'KeyS') input.brake = false;
  if (e.code === 'ShiftLeft' || e.code === 'ShiftRight' || e.code === 'Space') input.nitro = false;
  if (e.code === 'ArrowUp' || e.code === 'KeyQ') input.pitchUp = false;
  if (e.code === 'ArrowDown' || e.code === 'KeyE') input.pitchDown = false;
});

// Touch / Mouse Pedals
function bindPedal(id, key) {
  const el = document.getElementById(id);
  const down = (e) => { e.preventDefault(); sound.unlock(); input[key] = true; el.classList.add('active'); };
  const up = (e) => { e.preventDefault(); input[key] = false; el.classList.remove('active'); };
  el.addEventListener('pointerdown', down);
  el.addEventListener('pointerup', up);
  el.addEventListener('pointerleave', up);
  el.addEventListener('pointercancel', up);
}
bindPedal('ctrl-gas', 'gas');
bindPedal('ctrl-brake', 'brake');
bindPedal('ctrl-nitro', 'nitro');

// ============================================================
// MAIN LOOP
// ============================================================
let lastTime = performance.now();

function animate(now) {
  requestAnimationFrame(animate);
  const dt = Math.min(0.05, (now - lastTime) / 1000);
  lastTime = now;

  // Spin coins
  coinsList.forEach((c) => {
    if (!c.collected) c.mesh.rotation.y += 2.6 * dt;
  });

  // Animate weather
  if (weatherPoints) {
    const pos = weatherPoints.geometry.attributes.position;
    const fallSpeed = currentWorld.weather === 'rain' ? 28 : currentWorld.weather === 'sand' ? 6 : 9;
    const drift = currentWorld.weather === 'sand' ? -22 : -3;
    for (let i = 0; i < pos.count; i++) {
      let x = pos.getX(i) + drift * dt;
      let y = pos.getY(i) - fallSpeed * dt;
      if (y < -4) y = 36;
      if (x < -45) x = 45;
      pos.setX(i, x);
      pos.setY(i, y);
    }
    pos.needsUpdate = true;
    weatherPoints.position.set(car.x, car.y, 0);
  }

  if (mode === 'playing') {
    stepPhysics(dt);
    updateHUD();

    if (toastTimer > 0) {
      toastTimer -= dt;
      if (toastTimer <= 0) document.getElementById('hud-toast').classList.add('hidden');
    }

    // Camera modes
    const target = new THREE.Vector3();
    const look = new THREE.Vector3(car.x + 4, car.y + 1.6, 0);
    if (cameraMode === 0) {
      target.set(car.x + 1.5, car.y + 4.8, 22);
    } else if (cameraMode === 1) {
      target.set(car.x - 10, car.y + 6.5, 16);
      look.set(car.x + 6, car.y + 1.2, 0);
    } else {
      target.set(car.x - 5.5, car.y + 2.8, 8.5);
      look.set(car.x + 9, car.y + 1.2, 0);
    }
    camera.position.lerp(target, 1 - Math.exp(-6.5 * dt));
    camera.lookAt(look);
  } else {
    // Showcase turntable for Home & Garage
    showcaseAngle += 0.35 * dt;
    if (vehicleParts) {
      const gy = currentWorld.heightFn(0);
      vehicleParts.root.position.set(0, gy + 0.05, 0);
      vehicleParts.root.rotation.set(0, showcaseAngle, 0);
    }
    const camX = mode === 'garage' ? 2.5 : 0;
    const dist = mode === 'garage' ? 10.5 : 12.0;
    camera.position.lerp(new THREE.Vector3(camX, currentWorld.heightFn(0) + 4.0, dist), 0.08);
    camera.lookAt(mode === 'garage' ? 1.4 : 0, currentWorld.heightFn(0) + 1.6, 0);
  }

  skyDome.position.copy(camera.position);
  renderer.render(scene, camera);
}

// Init
showScreen('home');
animate(performance.now());
