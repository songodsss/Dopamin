// ===================== 도파민게임 프로토타입 =====================
// 위의 chars 블록(grad, toon, part, S, eyes, B...)을 그대로 씀.

// ---------- 설정 ----------
const CFG = {
  rounds: 5, roundSec: 120,
  startCoins: 500, bagCap: 24,
  o2Village: 0.45, o2Waste: 1.5, o2Run: 1.0, o2Charge: 30, o2Penalty: 15, // 초당 / 패널티 초
  missileCost: 400, missileDmg: 15, gachaCost: 300, scannerCost: 400,
  spotCooldown: 40,
};
const WORLD_R = 190, VILLAGE_R = 52;

// ---------- 유틸 ----------
const rand = (a, b) => a + Math.random() * (b - a);
const ri = (a, b) => Math.floor(rand(a, b + 1));
const pick = a => a[Math.floor(Math.random() * a.length)];
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const sstep = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const shuffle = a => { for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };
function wpick(obj) { let s = 0; for (const k in obj) s += Math.max(0, obj[k]); let r = Math.random() * s; for (const k in obj) { r -= Math.max(0, obj[k]); if (r <= 0) return k; } return Object.keys(obj)[0]; }
const V3 = THREE.Vector3;
const $ = s => document.querySelector(s);
const fmtT = s => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
const hex = c => '#' + c.toString(16).padStart(6, '0');

// ---------- 소리 (아주 단순한 삑삑) ----------
let AC = null;
function beep(f = 440, d = 0.08, type = 'square', v = 0.05, slide = 0) {
  try {
    if (!AC) AC = new (window.AudioContext || window.webkitAudioContext)();
    const o = AC.createOscillator(), g = AC.createGain();
    o.type = type; o.frequency.value = f; if (slide) o.frequency.linearRampToValueAtTime(f + slide, AC.currentTime + d);
    g.gain.value = v; g.gain.exponentialRampToValueAtTime(0.0001, AC.currentTime + d);
    o.connect(g); g.connect(AC.destination); o.start(); o.stop(AC.currentTime + d);
  } catch (e) { }
}
const sfx = {
  coin: () => { beep(988, 0.07, 'square', 0.04); setTimeout(() => beep(1319, 0.12, 'square', 0.04), 70); },
  tick: () => beep(660, 0.03, 'square', 0.025),
  stop: () => beep(330, 0.08, 'triangle', 0.08),
  win: () => [523, 659, 784, 1047].forEach((f, i) => setTimeout(() => beep(f, 0.12, 'square', 0.05), i * 90)),
  bad: () => beep(200, 0.25, 'sawtooth', 0.05, -80),
  boom: () => beep(90, 0.5, 'sawtooth', 0.09, -60),
  pick: () => beep(880, 0.05, 'sine', 0.06, 300),
};

// ---------- 데이터 ----------
const RACES = [
  { id: 'rock', name: '바위족', col: 0x8f8478, abil: '광맥 감각', desc: '슬롯 돌릴 때 가끔 희귀 광석(별빛석)이 덤으로 나옴' },
  { id: 'jelly', name: '젤리족', col: 0x6ee36a, abil: '말랑 주머니', desc: '가방이 50% 더 큼' },
  { id: 'robot', name: '기계족', col: 0xff9a3c, abil: '시세 분석', desc: '상인에게서 다음 시세가 오를지 내릴지 화살표로 보임' },
  { id: 'shroom', name: '버섯족', col: 0xe8505b, abil: '포자 탐지', desc: '유성 파편 위치가 지도와 화면에 보임 (스캐너 없이)' },
  { id: 'shell', name: '소라족', col: 0xff8fa3, abil: '흥정', desc: '내가 팔고 난 뒤 시세가 절반만 떨어짐' },
  { id: 'fluff', name: '솜털족', col: 0xffd76a, abil: '높이뛰기', desc: '아주 높이 뜀. 언덕 지름길' },
  { id: 'star', name: '별족', col: 0xffc93c, abil: '별의 행운', desc: '가챠에서 좋은 게 더 잘 나옴' },
  { id: 'cactus', name: '선인장족', col: 0x5cb85c, abil: '산소 저장', desc: '산소가 1/3 속도로 닳음. 황무지 멀리 탐사' },
  { id: 'flame', name: '불꽃족', col: 0xff7a2e, abil: '불꽃 질주', desc: '달리면 불길 자국이 남음. 밟은 사람은 누구나 잠깐 빨라짐' },
  { id: 'planet', name: '행성족', col: 0x5b7cfa, abil: '중력 끌기', desc: '주변의 작은 광석·파편을 끌어당김' },
  { id: 'owl', name: '부엉이족', col: 0xa0714f, abil: '밤눈', desc: '황무지에서 시야가 훨씬 넓음' },
  { id: 'ghost', name: '유령족', col: 0xb9a6ff, abil: '유령 걸음', desc: '30% 빠르지만 가방이 작음' },
];
const RACE = Object.fromEntries(RACES.map(r => [r.id, r]));

const ORES = {
  cu: { name: '구리', col: 0xe08a4a, base: 50 },
  ag: { name: '은', col: 0xa4adbb, base: 110 },
  au: { name: '금', col: 0xffcf3a, base: 240 },
  sap: { name: '사파이어', col: 0x3a6bff, base: 360 },
  eme: { name: '에메랄드', col: 0x2ee07a, base: 480 },
  dia: { name: '다이아', col: 0xe6fbff, base: 750 },
  rare: { name: '별빛석', col: 0xff8cf0, base: 900 },
  met: { name: '운석', col: 0xff5a2a, base: 300 },
  stone: { name: '돌멩이', col: 0x9a9088, base: 20 },
};
const ORE_KEYS = Object.keys(ORES);
const SLOT_SYMS = ['cu', 'ag', 'au', 'sap', 'eme', 'dia'];

// ---------- 렌더러/씬 ----------
const cv = $('#cv');
const renderer = new THREE.WebGLRenderer({ canvas: cv, antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
const scene = new THREE.Scene();
const FOG_COL = 0xc8786c;
scene.fog = new THREE.Fog(FOG_COL, 70, 230);
scene.background = new THREE.Color(FOG_COL);
const camera = new THREE.PerspectiveCamera(55, 1, 0.1, 900);

scene.add(new THREE.AmbientLight(0xbfb3ff, 0.38));
scene.add(new THREE.HemisphereLight(0xfff1dd, 0x5a3a6a, 0.3));
const sun = new THREE.DirectionalLight(0xfff4e0, 0.8); sun.position.set(-60, 90, 50); scene.add(sun);

// 하늘: 그라데이션 돔 + 별 + 큰 행성
{
  const g = new THREE.SphereGeometry(700, 32, 16), col = [], c = new THREE.Color();
  const top = new THREE.Color(0x14112a), mid = new THREE.Color(0x3b2a6b), hor = new THREE.Color(FOG_COL);
  for (let i = 0; i < g.attributes.position.count; i++) {
    const y = g.attributes.position.getY(i) / 700;
    if (y > 0.25) c.copy(mid).lerp(top, clamp((y - 0.25) / 0.6, 0, 1)); else c.copy(hor).lerp(mid, clamp((y + 0.02) / 0.27, 0, 1));
    col.push(c.r, c.g, c.b);
  }
  g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
  scene.add(new THREE.Mesh(g, new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.BackSide, fog: false, depthWrite: false })));
  const sp = [];
  for (let i = 0; i < 900; i++) { const u = Math.random(), v = rand(0.25, 1), a = u * Math.PI * 2, r = Math.sqrt(1 - v * v); sp.push(Math.cos(a) * r * 650, v * 650, Math.sin(a) * r * 650); }
  const sg = new THREE.BufferGeometry(); sg.setAttribute('position', new THREE.Float32BufferAttribute(sp, 3));
  scene.add(new THREE.Points(sg, new THREE.PointsMaterial({ color: 0xffffff, size: 1.6, fog: false, transparent: true, opacity: 0.8 })));
  const pl = new THREE.Mesh(new THREE.SphereGeometry(70, 40, 24), toon(0x7a8cff, { fog: false })); pl.position.set(-260, 260, -480); scene.add(pl);
  const ring = new THREE.Mesh(new THREE.TorusGeometry(115, 6, 6, 80), toon(0xffd36b, { fog: false })); ring.position.copy(pl.position); ring.rotation.set(1.2, 0.3, 0.4); ring.scale.z = 0.3; scene.add(ring);
}

// ---------- 지형 (언덕/내리막) ----------
function hills(x, z) {
  return 5.5 * Math.sin(x * 0.018 + 1.3) * Math.cos(z * 0.015 + 0.4) + 3.2 * Math.sin(x * 0.043 + z * 0.037)
    + 1.8 * Math.sin(z * 0.081 - x * 0.029 + 2) + 0.7 * Math.sin(x * 0.15 + z * 0.12);
}
function H(x, z) {
  const r = Math.hypot(x, z);
  const t = sstep(VILLAGE_R - 6, VILLAGE_R + 28, r);
  let h = (hills(x, z) * (0.9 + r / 140) + 4) * t;
  h += (1 - t) * 0.35 * Math.sin(x * 0.07) * Math.cos(z * 0.06);
  h += sstep(WORLD_R - 15, WORLD_R + 25, r) * 35;
  return h;
}
const isWaste = (x, z) => Math.hypot(x, z) > VILLAGE_R + 6;
{
  const SZ = 460, N = 230;
  const g = new THREE.PlaneGeometry(SZ, SZ, N, N); g.rotateX(-Math.PI / 2);
  const p = g.attributes.position, col = [], c = new THREE.Color();
  const lo = new THREE.Color(0x6e3a3e), hi = new THREE.Color(0xd98f5c), plaza = new THREE.Color(0x9c6a62);
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), z = p.getZ(i), h = H(x, z); p.setY(i, h);
    const r = Math.hypot(x, z);
    c.copy(lo).lerp(hi, clamp((h + 6) / 22, 0, 1));
    // 잔무늬
    c.offsetHSL(0, 0, Math.sin(x * 0.9) * Math.sin(z * 0.8) * 0.02);
    c.lerp(plaza, 1 - sstep(VILLAGE_R - 10, VILLAGE_R + 4, r));
    col.push(c.r, c.g, c.b);
  }
  g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
  g.computeVertexNormals();
  scene.add(new THREE.Mesh(g, toon(0xffffff, { vertexColors: true })));
  // 마을 경계 링(길)
  const ring = new THREE.Mesh(new THREE.RingGeometry(VILLAGE_R - 1, VILLAGE_R + 1, 96), new THREE.MeshBasicMaterial({ color: 0xffd9a0, transparent: true, opacity: 0.25, depthWrite: false }));
  ring.rotation.x = -Math.PI / 2; ring.position.y = 0.6; scene.add(ring);
}

// ---------- 충돌체 / 상호작용 / 라벨 ----------
const COLL = []; // {x,z,r}
const INTER = []; // {x,z,r,text:()=>string,act:()=>void,show:()=>bool}
const LABELS = []; // {el,obj|pos,yOff,maxD,update?}
const labelsEl = $('#labels');
function addLabel(text, pos, yOff = 0, maxD = 140, cls = '') {
  const el = document.createElement('div'); el.className = 'lab ' + cls; el.innerHTML = text; labelsEl.appendChild(el);
  const L = { el, pos, yOff, maxD }; LABELS.push(L); return L;
}
function place(obj, x, z, rotY = 0) { obj.position.set(x, H(x, z), z); obj.rotation.y = rotY; scene.add(obj); return obj; }
const P = (geo, mat, ol = 0.06) => part(geo, mat, ol);
const faceCenter = (x, z) => Math.atan2(-x, -z);

// ---------- 건물 ----------
const SITES = {
  mine: { x: 0, z: -30, name: '광산' },
  merchant: { x: 17, z: -24, name: '상인' },
  lab: { x: 30, z: 4, name: '연구소' },
  launch: { x: -30, z: 4, name: '발사대' },
  lounge: { x: 0, z: 30, name: '베팅 라운지' },
};
const anim = []; // 매 프레임 호출 (t,dt)

function buildMine() {
  const s = SITES.mine, g = new THREE.Group();
  const hill = P(new THREE.DodecahedronGeometry(9, 1), toon(0x8a5a4a), 0.12); hill.scale.set(1.4, 0.75, 1); hill.position.set(0, 1, -5); g.add(hill);
  const arch = P(new THREE.TorusGeometry(3, 0.6, 8, 20, Math.PI), toon(0x6b4a3a), 0.08); arch.position.set(0, 0, 2.2); g.add(arch);
  const hole = new THREE.Mesh(new THREE.CircleGeometry(2.5, 20, 0, Math.PI), new THREE.MeshBasicMaterial({ color: 0x120a14 })); hole.position.set(0, 0.01, 2.1); g.add(hole);
  // 드릴 탑
  const tower = new THREE.Group(); tower.position.set(-6, 0, 3); g.add(tower);
  for (const [x, z] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) { const l = P(new THREE.CylinderGeometry(0.18, 0.18, 8, 6), toon(0x9aa0b5), 0.05); l.position.set(x * 1.2, 4, z * 1.2); l.rotation.set(z * -0.08, 0, x * 0.08); tower.add(l); }
  const top = P(new THREE.BoxGeometry(2.4, 0.6, 2.4), toon(0xffb347), 0.06); top.position.y = 8; tower.add(top);
  const bit = P(new THREE.ConeGeometry(0.9, 3, 8), toon(0xd8dde8), 0.06); bit.rotation.x = Math.PI; bit.position.y = 1.6; tower.add(bit);
  anim.push(t => { bit.rotation.y = t * 8; bit.position.y = 1.6 + Math.sin(t * 6) * 0.25; });
  // 슬롯 기계
  const cab = new THREE.Group(); cab.position.set(3.5, 0, 5.5); cab.rotation.y = -0.25; g.add(cab);
  const body = P(new THREE.BoxGeometry(3.2, 3.6, 1.6), toon(0xe8505b), 0.06); body.position.y = 1.8; cab.add(body);
  const top2 = P(new THREE.CylinderGeometry(1.6, 1.6, 1.6, 20, 1, false, 0, Math.PI), toon(0xffc93c), 0.06); top2.rotation.set(0, 0, Math.PI / 2); top2.rotation.set(Math.PI / 2, 0, -Math.PI / 2); top2.position.y = 3.6; cab.add(top2);
  const win = []; for (let i = 0; i < 3; i++) { const w = new THREE.Mesh(new THREE.PlaneGeometry(0.75, 1), new THREE.MeshBasicMaterial({ color: 0xffffff })); w.position.set(-0.9 + i * 0.9, 2.2, 0.81); cab.add(w); win.push(w); }
  const lever = new THREE.Group(); lever.position.set(1.75, 2, 0); cab.add(lever);
  const stick = P(new THREE.CylinderGeometry(0.08, 0.08, 1.4, 6), toon(0xcccccc), 0.03); stick.position.y = 0.7; lever.add(stick);
  const knob = P(S(0.25), toon(0xff2a4a), 0.04); knob.position.y = 1.45; lever.add(knob);
  anim.push(t => { win.forEach((w, i) => w.material.color.setHSL(((t * 0.3 + i * 0.33) % 1), 0.8, 0.6)); lever.rotation.x = slotSpinning ? Math.sin(t * 20) * 0.6 : 0; });
  // 광석 수레
  const cart = P(new THREE.BoxGeometry(2, 1.1, 1.3), toon(0x6b6f7d), 0.05); cart.position.set(-3, 0.8, 7); g.add(cart);
  for (let i = 0; i < 6; i++) { const o = new THREE.Mesh(new THREE.OctahedronGeometry(0.3), toon(ORES[pick(SLOT_SYMS)].col)); o.position.set(-3.6 + (i % 3) * 0.5, 1.5, 6.8 + (i > 2 ? 0.4 : 0)); g.add(o); }
  place(g, s.x, s.z, 0);
  COLL.push({ x: s.x, z: s.z - 5, r: 10 }, { x: s.x - 6, z: s.z + 3, r: 2 });
  const cabW = new V3(3.5, 0, 5.5).applyAxisAngle(new V3(0, 1, 0), 0).add(g.position);
  COLL.push({ x: cabW.x, z: cabW.z, r: 1.8 });
  INTER.push({ x: cabW.x, z: cabW.z + 2.5, r: 4.5, text: () => '광산 슬롯 돌리기', act: () => openPanel('slot') });
  addLabel('⛏ 광산', new V3(s.x, H(s.x, s.z) + 12, s.z - 3));
}
function buildMerchant() {
  const s = SITES.merchant, g = new THREE.Group();
  const counter = P(new THREE.BoxGeometry(6, 1.6, 2.2), toon(0x9b6b4a), 0.06); counter.position.y = 0.8; g.add(counter);
  for (const x of [-2.8, 2.8]) { const p = P(new THREE.CylinderGeometry(0.15, 0.15, 4.2, 6), toon(0x7a5236), 0.04); p.position.set(x, 2.1, -0.9); g.add(p); }
  for (let i = 0; i < 6; i++) { const a = P(new THREE.BoxGeometry(1.05, 0.15, 3), toon(i % 2 ? 0xfff0dc : 0x3fb8a8), 0.03); a.position.set(-2.6 + i * 1.04, 4.3, 0); a.rotation.x = 0.25; g.add(a); }
  // 상인 NPC (둥근 소라 느낌)
  const npc = new THREE.Group(); npc.position.set(0, 1.6, -1.5); g.add(npc);
  const nb = P(S(0.9), toon(0xffe0a0), 0.05); nb.scale.y = 0.9; npc.add(nb);
  eyes(npc, 0.15, 0.78, 0.3, 0.17);
  const hat = P(new THREE.CylinderGeometry(0.55, 0.7, 0.6, 16), toon(0x3a2f70), 0.04); hat.position.y = 0.95; npc.add(hat);
  const brim = P(new THREE.CylinderGeometry(1.0, 1.0, 0.08, 20), toon(0x3a2f70), 0.03); brim.position.y = 0.68; npc.add(brim);
  anim.push(t => { npc.position.y = 1.6 + Math.abs(Math.sin(t * 2.2)) * 0.25; npc.rotation.z = Math.sin(t * 1.3) * 0.08; });
  // 시세판
  const board = P(new THREE.BoxGeometry(3.4, 2, 0.2), toon(0x1d2433), 0.05); board.position.set(4.6, 2.6, -0.5); board.rotation.y = -0.4; g.add(board);
  const stand = P(new THREE.CylinderGeometry(0.1, 0.1, 2, 6), toon(0x555), 0.03); stand.position.set(4.6, 0.9, -0.5); g.add(stand);
  const rot = faceCenter(s.x, s.z);
  place(g, s.x, s.z, rot);
  COLL.push({ x: s.x, z: s.z, r: 3.6 });
  const front = new V3(0, 0, 3).applyAxisAngle(new V3(0, 1, 0), rot);
  INTER.push({ x: s.x + front.x, z: s.z + front.z, r: 4.5, text: () => '상인에게 광석 팔기', act: () => openPanel('merchant') });
  addLabel('💰 상인', new V3(s.x, H(s.x, s.z) + 6.5, s.z));
}
function buildLab() {
  const s = SITES.lab, g = new THREE.Group();
  const dome = P(new THREE.SphereGeometry(6, 32, 16, 0, Math.PI * 2, 0, Math.PI / 2), toon(0xe6e9f5), 0.1); g.add(dome);
  const band = P(new THREE.CylinderGeometry(6.1, 6.1, 0.8, 32, 1, true), toon(0x5b7cfa), 0.05); band.position.y = 0.4; g.add(band);
  const door = new THREE.Mesh(new THREE.PlaneGeometry(2.4, 3), new THREE.MeshBasicMaterial({ color: 0x2a2350 })); door.position.set(0, 1.5, 5.75); g.add(door);
  const ant = P(new THREE.CylinderGeometry(0.1, 0.1, 4, 6), toon(0x9aa0b5), 0.03); ant.position.y = 7.5; g.add(ant);
  const dish = P(new THREE.SphereGeometry(1.4, 16, 8, 0, Math.PI * 2, 0, Math.PI / 3), toon(0xffffff, { side: THREE.DoubleSide }), 0.04); dish.position.set(0, 9.2, 0); dish.rotation.x = Math.PI; g.add(dish);
  anim.push(t => { dish.rotation.z = Math.sin(t * 0.7) * 0.5; });
  // 가챠 기계 (밖)
  const gm = new THREE.Group(); gm.position.set(3.5, 0, 6.5); g.add(gm);
  const base = P(new THREE.CylinderGeometry(1, 1.2, 1.6, 16), toon(0xff7eb6), 0.05); base.position.y = 0.8; gm.add(base);
  const glass = new THREE.Mesh(S(1.1), new THREE.MeshToonMaterial({ color: 0xbfefff, transparent: true, opacity: 0.45, gradientMap: grad })); glass.position.y = 2.5; gm.add(glass);
  const caps = []; for (let i = 0; i < 7; i++) { const c = new THREE.Mesh(S(0.28, 12, 8), toon([0xff7eb6, 0xffc93c, 0x7ff0ff, 0x7dffa8][i % 4])); gm.add(c); caps.push(c); }
  anim.push(t => caps.forEach((c, i) => c.position.set(Math.cos(t * (gachaSpin ? 9 : 0.8) + i) * 0.6, 2.2 + Math.sin(i * 1.7 + t * (gachaSpin ? 7 : 0.5)) * 0.35, Math.sin(t * (gachaSpin ? 9 : 0.8) + i) * 0.6)));
  const rot = faceCenter(s.x, s.z);
  place(g, s.x, s.z, rot);
  COLL.push({ x: s.x, z: s.z, r: 6.2 });
  const w = new V3(3.5, 0, 6.5).applyAxisAngle(new V3(0, 1, 0), rot);
  COLL.push({ x: s.x + w.x, z: s.z + w.z, r: 1.3 });
  const f = new V3(3.5, 0, 9).applyAxisAngle(new V3(0, 1, 0), rot);
  INTER.push({ x: s.x + f.x, z: s.z + f.z, r: 4, text: () => `연구소 가챠 (${CFG.gachaCost}코인)`, act: () => openPanel('gacha') });
  addLabel('🧪 연구소', new V3(s.x, H(s.x, s.z) + 11.5, s.z));
}
let padMissile, padPos;
function buildLaunch() {
  const s = SITES.launch, g = new THREE.Group();
  const pad = P(new THREE.CylinderGeometry(5, 5.4, 0.8, 24), toon(0x6b6f7d), 0.08); pad.position.y = 0.4; g.add(pad);
  const mark = new THREE.Mesh(new THREE.RingGeometry(2.6, 3.2, 32), new THREE.MeshBasicMaterial({ color: 0xffc93c })); mark.rotation.x = -Math.PI / 2; mark.position.y = 0.82; g.add(mark);
  for (let i = 0; i < 2; i++) { const t = P(new THREE.BoxGeometry(0.5, 9, 0.5), toon(0xe8505b), 0.04); t.position.set(-3 + i * 0.01, 4.5, -2.5 + i * 5); g.add(t); }
  padMissile = makeMissileMesh(1.6); padMissile.position.set(0, 0.8, 0); g.add(padMissile);
  // 조작 콘솔
  const con = P(new THREE.BoxGeometry(1.6, 1.4, 1), toon(0x3a2f70), 0.05); con.position.set(4, 0.7, 4.5); g.add(con);
  const btn = new THREE.Mesh(S(0.25), new THREE.MeshBasicMaterial({ color: 0xff2a4a })); btn.position.set(4, 1.5, 4.5); g.add(btn);
  anim.push(t => btn.material.color.setHSL(0, 1, Math.sin(t * 5) > 0 ? 0.55 : 0.3));
  const rot = faceCenter(s.x, s.z);
  place(g, s.x, s.z, rot);
  padPos = g.position.clone();
  COLL.push({ x: s.x, z: s.z, r: 5.4 });
  const f = new V3(4, 0, 6.5).applyAxisAngle(new V3(0, 1, 0), rot);
  INTER.push({ x: s.x + f.x, z: s.z + f.z, r: 4, text: () => `미사일 발사 (${CFG.missileCost}코인)`, act: () => openPanel('launch') });
  addLabel('🚀 발사대', new V3(s.x, H(s.x, s.z) + 11, s.z));
}
function buildLounge() {
  const s = SITES.lounge, g = new THREE.Group();
  const b = P(new THREE.BoxGeometry(11, 5, 7), toon(0x3a2f70), 0.1); b.position.y = 2.5; g.add(b);
  const roof = P(new THREE.BoxGeometry(12, 0.6, 8), toon(0xffc93c), 0.06); roof.position.y = 5.3; g.add(roof);
  const door = new THREE.Mesh(new THREE.PlaneGeometry(2.6, 3.4), new THREE.MeshBasicMaterial({ color: 0xff7eb6 })); door.position.set(0, 1.7, 3.51); g.add(door);
  // 지붕 위 룰렛
  const wheel = new THREE.Group(); wheel.position.set(0, 8.5, 0); g.add(wheel);
  for (let i = 0; i < 12; i++) { const seg = new THREE.Mesh(new THREE.CircleGeometry(2.6, 4, i / 12 * Math.PI * 2, Math.PI * 2 / 12), new THREE.MeshBasicMaterial({ color: i === 0 ? 0x2ecc71 : i % 2 ? 0xe8505b : 0x1a1426, side: THREE.DoubleSide })); wheel.add(seg); }
  const rim = P(new THREE.TorusGeometry(2.6, 0.18, 8, 40), toon(0xffc93c), 0.03); wheel.add(rim);
  const post = P(new THREE.CylinderGeometry(0.15, 0.15, 3, 6), toon(0x999), 0.03); post.position.y = 6.8; g.add(post);
  // 네온 전구
  const bulbs = []; for (let i = 0; i < 14; i++) { const bl = new THREE.Mesh(S(0.15, 8, 6), new THREE.MeshBasicMaterial({ color: 0xffffff })); bl.position.set(-5.2 + i * 0.8, 4.8, 3.6); g.add(bl); bulbs.push(bl); }
  anim.push(t => { wheel.rotation.z = t * 1.2; bulbs.forEach((bl, i) => bl.material.color.setHSL(((i * 0.07 + t * 0.6) % 1), 1, (Math.floor(t * 6) + i) % 2 ? 0.7 : 0.35)); });
  const rot = faceCenter(s.x, s.z);
  place(g, s.x, s.z, rot);
  COLL.push({ x: s.x, z: s.z, r: 5.8 });
  const f = new V3(0, 0, 5.5).applyAxisAngle(new V3(0, 1, 0), rot);
  INTER.push({ x: s.x + f.x, z: s.z + f.z, r: 4, text: () => '베팅 라운지 (룰렛/주사위/라운드 베팅)', act: () => openPanel('lounge') });
  addLabel('🎰 베팅 라운지', new V3(s.x, H(s.x, s.z) + 12, s.z));
}

// 기지 (마을 가장자리에 모여 있음)
const BASE_POS = [[33, 26], [-33, 26], [-33, -22], [33, -16], [18, 40], [-18, 40]];
function buildBase(i, color) {
  const [x, z] = BASE_POS[i], g = new THREE.Group();
  const dome = P(new THREE.SphereGeometry(3.4, 24, 12, 0, Math.PI * 2, 0, Math.PI / 2), toon(0xf4f0ff), 0.08); g.add(dome);
  const band = P(new THREE.CylinderGeometry(3.45, 3.45, 0.7, 24, 1, true), toon(color), 0.04); band.position.y = 0.35; g.add(band);
  const tank = P(new THREE.CylinderGeometry(0.8, 0.8, 2.6, 12), toon(0x6fd6ff), 0.05); tank.position.set(3.8, 1.3, 1); g.add(tank);
  const cap = P(S(0.8, 12, 8), toon(0x6fd6ff), 0.04); cap.position.set(3.8, 2.6, 1); g.add(cap);
  const pole = P(new THREE.CylinderGeometry(0.08, 0.08, 5, 6), toon(0xcccccc), 0.03); pole.position.set(-2.6, 2.5, -1.5); g.add(pole);
  const flag = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 1), new THREE.MeshBasicMaterial({ color, side: THREE.DoubleSide })); flag.position.set(-1.8, 4.4, -1.5); g.add(flag);
  anim.push(t => { flag.rotation.y = Math.sin(t * 3 + i) * 0.3; });
  place(g, x, z, faceCenter(x, z));
  COLL.push({ x, z, r: 3.6 });
  return { i, x, z, group: g, pos: g.position.clone() };
}

// 황무지 탐사 지점 6곳
const SPOTS = [
  { id: 'wreck', name: '우주선 잔해', a: 0.4, d: 110 },
  { id: 'ice', name: '얼음 동굴', a: 1.5, d: 150 },
  { id: 'ruin', name: '고대 유적', a: 2.6, d: 120 },
  { id: 'geyser', name: '간헐천', a: 3.6, d: 95 },
  { id: 'vein', name: '노천 광맥', a: 4.6, d: 140 },
  { id: 'shroomf', name: '버섯 숲', a: 5.6, d: 115 },
];
function buildSpots() {
  for (const sp of SPOTS) {
    sp.x = Math.cos(sp.a) * sp.d; sp.z = Math.sin(sp.a) * sp.d; sp.cd = 0;
    const g = new THREE.Group();
    if (sp.id === 'wreck') {
      const hull = P(new THREE.CylinderGeometry(2.5, 3.2, 14, 10), toon(0x9aa0b5), 0.1); hull.rotation.set(0.3, 0, 1.25); hull.position.y = 2; g.add(hull);
      const nose = P(new THREE.ConeGeometry(2.5, 5, 10), toon(0xe8505b), 0.08); nose.rotation.z = -1.85; nose.position.set(8.5, 3.6, 0); g.add(nose);
      const fin = P(new THREE.BoxGeometry(0.4, 4, 5), toon(0x6b6f7d), 0.05); fin.position.set(-6, 2.5, 2); fin.rotation.x = 0.5; g.add(fin);
    } else if (sp.id === 'ice') {
      for (let i = 0; i < 9; i++) { const c = P(new THREE.ConeGeometry(rand(0.8, 2), rand(4, 10), 5), toon(0xbff6ff, { emissive: 0x1a4a5a }), 0.06); const a = i / 9 * Math.PI * 2; c.position.set(Math.cos(a) * 5, 2, Math.sin(a) * 5); c.rotation.set(rand(-.3, .3), 0, rand(-.3, .3)); g.add(c); }
      const cave = new THREE.Mesh(new THREE.CircleGeometry(2.5, 16), new THREE.MeshBasicMaterial({ color: 0x0b2030 })); cave.position.set(0, 2, 0); g.add(cave);
    } else if (sp.id === 'ruin') {
      for (let i = 0; i < 7; i++) { const a = i / 7 * Math.PI * 2; const c = P(new THREE.BoxGeometry(1.4, rand(3, 8), 1.4), toon(0xb8a48a), 0.06); c.position.set(Math.cos(a) * 6, 2, Math.sin(a) * 6); c.rotation.z = rand(-.15, .15); g.add(c); }
      const core = new THREE.Mesh(new THREE.OctahedronGeometry(1.2), toon(0xff8cf0, { emissive: 0x6a1a5a })); core.position.y = 3; g.add(core);
      anim.push(t => { core.rotation.y = t; core.position.y = H(sp.x, sp.z) * 0 + 3 + Math.sin(t * 2) * 0.4; });
    } else if (sp.id === 'geyser') {
      const pool = new THREE.Mesh(new THREE.CircleGeometry(4, 24), new THREE.MeshBasicMaterial({ color: 0x6fd6ff })); pool.rotation.x = -Math.PI / 2; pool.position.y = 0.3; g.add(pool);
      const jet = new THREE.Mesh(new THREE.CylinderGeometry(0.6, 1.4, 1, 12, 1, true), new THREE.MeshBasicMaterial({ color: 0xe6fbff, transparent: true, opacity: 0.6 })); g.add(jet);
      anim.push(t => { const k = Math.max(0, Math.sin(t * 0.8)); jet.scale.y = 0.1 + k * 14; jet.position.y = jet.scale.y / 2; jet.material.opacity = 0.2 + k * 0.5; });
    } else if (sp.id === 'vein') {
      for (let i = 0; i < 10; i++) { const o = P(new THREE.OctahedronGeometry(rand(0.6, 1.5)), toon(pick([0xffcf3a, 0xd5deea, 0xe08a4a]), { emissive: 0x332200 }), 0.05); o.position.set(rand(-5, 5), rand(0.3, 2), rand(-5, 5)); o.rotation.set(rand(0, 3), rand(0, 3), 0); g.add(o); }
      const rk = P(new THREE.DodecahedronGeometry(4, 0), toon(0x7a4a3a), 0.08); rk.position.set(0, 0, -5); g.add(rk);
    } else {
      for (let i = 0; i < 8; i++) { const sh = new THREE.Group(); const h = rand(2, 6); const st = P(new THREE.CylinderGeometry(0.4, 0.6, h, 8), toon(0xf3e3c3), 0.05); st.position.y = h / 2; sh.add(st); const cp = P(new THREE.SphereGeometry(rand(1.5, 3), 16, 8, 0, Math.PI * 2, 0, Math.PI / 2), toon(pick([0xe8505b, 0x9b6bff, 0x3fb8a8])), 0.06); cp.position.y = h; sh.add(cp); const a = i / 8 * Math.PI * 2; sh.position.set(Math.cos(a) * rand(3, 7), 0, Math.sin(a) * rand(3, 7)); g.add(sh); }
    }
    place(g, sp.x, sp.z, rand(0, 6));
    COLL.push({ x: sp.x, z: sp.z, r: sp.id === 'wreck' ? 4 : 3 });
    sp.label = addLabel('🔭 ' + sp.name, new V3(sp.x, H(sp.x, sp.z) + 11, sp.z), 0, 400);
    INTER.push({ x: sp.x, z: sp.z, r: 9, text: () => sp.cd > 0 ? `${sp.name} — 다시 탐사 가능까지 ${Math.ceil(sp.cd)}초` : `${sp.name} 탐사하기`, act: () => explore(me, sp) });
  }
}

// 바위 장식
{
  const rm = toon(0xa86a4a), rm2 = toon(0x8a5a4a);
  for (let i = 0; i < 170; i++) {
    const a = rand(0, Math.PI * 2), d = i < 25 ? rand(VILLAGE_R - 6, VILLAGE_R + 6) : rand(VILLAGE_R + 10, WORLD_R - 8);
    const x = Math.cos(a) * d, z = Math.sin(a) * d;
    if (SPOTS.some(s => Math.hypot(Math.cos(s.a) * s.d - x, Math.sin(s.a) * s.d - z) < 14)) continue;
    const sc = Math.random() < 0.15 ? rand(2, 4) : rand(0.3, 1.4);
    const r = P(new THREE.DodecahedronGeometry(sc, 0), Math.random() < 0.5 ? rm : rm2, sc > 1.5 ? 0.1 : 0.05);
    r.rotation.set(rand(0, 3), rand(0, 3), rand(0, 3)); r.position.set(x, H(x, z) + sc * 0.2, z); scene.add(r);
    if (sc > 1.5) COLL.push({ x, z, r: sc * 0.9 });
  }
}

// ---------- 미사일 메쉬 ----------
function makeMissileMesh(s = 1) {
  const g = new THREE.Group();
  const b = P(new THREE.CylinderGeometry(0.5 * s, 0.5 * s, 3 * s, 12), toon(0xf4f0ff), 0.04); b.position.y = 1.5 * s; g.add(b);
  const n = P(new THREE.ConeGeometry(0.5 * s, 1.2 * s, 12), toon(0xe8505b), 0.04); n.position.y = 3.6 * s; g.add(n);
  for (let i = 0; i < 3; i++) { const f = P(new THREE.BoxGeometry(0.08 * s, 0.9 * s, 0.7 * s), toon(0xe8505b), 0.03); const a = i / 3 * Math.PI * 2; f.position.set(Math.cos(a) * 0.5 * s, 0.4 * s, Math.sin(a) * 0.5 * s); f.rotation.y = -a; g.add(f); }
  return g;
}

// ---------- 파티클 ----------
const FX = [];
const fxGeo = S(1, 10, 8);
function puff(pos, col, size = 0.5, life = 0.8, vel = null, grow = 1.5) {
  const m = new THREE.Mesh(fxGeo, new THREE.MeshBasicMaterial({ color: col, transparent: true, depthWrite: false }));
  m.position.copy(pos); m.scale.setScalar(size); scene.add(m);
  FX.push({ m, life, max: life, vel: vel || new V3(), size, grow });
}
function updFX(dt) {
  for (let i = FX.length - 1; i >= 0; i--) {
    const f = FX[i]; f.life -= dt;
    if (f.life <= 0) { scene.remove(f.m); f.m.material.dispose(); FX.splice(i, 1); continue; }
    const k = 1 - f.life / f.max;
    f.m.position.addScaledVector(f.vel, dt);
    f.m.scale.setScalar(f.size * (1 + k * f.grow));
    f.m.material.opacity = 1 - k;
  }
}
function boom(pos, big = 1) {
  sfx.boom();
  for (let i = 0; i < 18 * big; i++) puff(pos, pick([0xffc04d, 0xff6a1a, 0xffe066, 0x5a3a4a]), rand(0.6, 1.4) * big, rand(0.5, 1.2), new V3(rand(-8, 8), rand(2, 12), rand(-8, 8)).multiplyScalar(big * 0.8), 2);
  const flash = new THREE.Mesh(fxGeo, new THREE.MeshBasicMaterial({ color: 0xfff2c0, transparent: true, depthWrite: false }));
  flash.position.copy(pos); scene.add(flash); FX.push({ m: flash, life: 0.4, max: 0.4, vel: new V3(), size: 2 * big, grow: 4 });
  const d = pos.distanceTo(me.pos); if (d < 80) shake = Math.max(shake, (1 - d / 80) * 1.2 * big);
}
let shake = 0;

// ---------- 시장 ----------
const MK = {};
for (const k of ORE_KEYS) MK[k] = { price: ORES[k].base, pressure: 0, trend: 0, nextTrend: rand(-0.04, 0.04), hist: [] };
function mkTarget(k, pressure, trend) { return Math.max(ORES[k].base * 0.25, ORES[k].base * (1 - pressure + trend)); }
let mkAcc = 0, histAcc = 0;
function updMarket(dt) {
  mkAcc += dt; histAcc += dt;
  while (mkAcc >= 1) {
    mkAcc -= 1;
    for (const k of ORE_KEYS) {
      const m = MK[k];
      m.pressure *= 0.986; // 안 팔리면 서서히 회복
      m.trend = m.nextTrend; m.nextTrend = clamp(m.trend * 0.85 + rand(-0.035, 0.035), -0.2, 0.2);
      const tgt = mkTarget(k, m.pressure, m.trend);
      m.price += (tgt - m.price) * 0.15; // 판매 후 '서서히' 떨어짐
    }
  }
  if (histAcc >= 2) { histAcc = 0; for (const k of ORE_KEYS) { const h = MK[k].hist; h.push(MK[k].price); if (h.length > 40) h.shift(); } }
}
function predictDir(k) { const m = MK[k]; const tgt = mkTarget(k, m.pressure * 0.986, m.nextTrend); return (tgt - m.price) * 0.15; }
function sell(p, k, n) {
  n = Math.min(n, p.bag[k] || 0); if (n <= 0) return 0;
  const got = Math.round(n * MK[k].price);
  p.bag[k] -= n; p.coins += got; p.roundEarn += got;
  MK[k].pressure += n * 0.025 * (p.race.id === 'shell' ? 0.5 : 1);
  return got;
}

// ---------- 플레이어 ----------
const PLAYERS = [];
let me = null;
const shadowGeo = new THREE.CircleGeometry(0.75, 24);
function makePlayer(raceId, isBot, baseIdx) {
  const race = RACE[raceId];
  const ch = B[raceId](); scene.add(ch.root);
  const sh = new THREE.Mesh(shadowGeo, shadowMat); sh.rotation.x = -Math.PI / 2; scene.add(sh);
  let cap = CFG.bagCap; if (raceId === 'jelly') cap = Math.round(cap * 1.5); if (raceId === 'ghost') cap = Math.round(cap * 0.7);
  const base = buildBase(baseIdx, race.col);
  const p = {
    race, isBot, name: isBot ? race.name : '나', coins: CFG.startCoins, bag: {}, cap, baseHP: 100, base, ch, sh,
    pos: new V3(), yaw: 0, vy: 0, onGround: true, o2: 100, stun: 0, boost: 0, moving: 0,
    slotW: { cu: 44, ag: 26, au: 14, sap: 8, eme: 5, dia: 3 }, charges: 5, maxCh: 5, chTime: 4, chAcc: 0,
    scanner: false, targets: 0, roundEarn: 0, k: Math.random() * 3, trailAcc: 0,
  };
  const out = new V3(base.x, 0, base.z).normalize().multiplyScalar(-16);
  p.pos.set(base.x + out.x, 0, base.z + out.z); p.pos.y = H(p.pos.x, p.pos.z);
  p.tag = addLabel(isBot ? race.name : '나', null, 0, 160, isBot ? '' : 'me'); p.tag.player = p;
  p.baseTag = addLabel('', new V3(base.x, H(base.x, base.z) + 5.5, base.z), 0, 140); p.baseTag.base = p;
  PLAYERS.push(p);
  return p;
}
const bagCount = p => ORE_KEYS.reduce((s, k) => s + (p.bag[k] || 0), 0);
function addOre(p, k, n) { const take = Math.max(0, Math.min(n, p.cap - bagCount(p))); p.bag[k] = (p.bag[k] || 0) + take; return take; }
const score = p => p.coins + p.baseHP * 20;

// ---------- 입력 ----------
const keys = {};
let camYaw = Math.PI, camPitch = 0.38, camDist = 15, dragging = false, lastX = 0, lastY = 0;
addEventListener('keydown', e => {
  if (!started) return;
  const k = e.key.toLowerCase(); keys[k] = true; keys[e.code] = true;
  if (k === ' ' || e.code === 'Space') e.preventDefault();
  if (panelOpen) {
    if (e.key === 'Escape' || (k === 'e' && panel.type !== 'lounge')) closePanel();
    else if ((e.code === 'Space') && panel.type === 'slot') { e.preventDefault(); doSpin(); }
    return;
  }
  if (k === 'e' && nearInter) nearInter.act();
});
addEventListener('keyup', e => { keys[e.key.toLowerCase()] = false; keys[e.code] = false; });
addEventListener('blur', () => { for (const k in keys) keys[k] = false; });
cv.addEventListener('pointerdown', e => { dragging = true; lastX = e.clientX; lastY = e.clientY; cv.setPointerCapture(e.pointerId); });
cv.addEventListener('pointerup', () => dragging = false);
cv.addEventListener('pointermove', e => {
  if (!dragging) return;
  camYaw -= (e.clientX - lastX) * 0.006; camPitch = clamp(camPitch + (e.clientY - lastY) * 0.004, 0.05, 1.2);
  lastX = e.clientX; lastY = e.clientY;
});
cv.addEventListener('wheel', e => { camDist = clamp(camDist + e.deltaY * 0.01, 7, 40); e.preventDefault(); }, { passive: false });

// ---------- 토스트 ----------
function toast(msg, cls = '') {
  const el = document.createElement('div'); el.className = 'toast ' + cls; el.textContent = msg;
  const box = $('#toasts'); box.appendChild(el); while (box.children.length > 5) box.firstChild.remove();
  setTimeout(() => { el.style.opacity = 0; setTimeout(() => el.remove(), 400); }, 3200);
}

// ---------- 이동 ----------
function pushOut(pos, rad = 0.7) {
  for (const c of COLL) {
    const dx = pos.x - c.x, dz = pos.z - c.z, d = Math.hypot(dx, dz), m = c.r + rad;
    if (d < m && d > 0.0001) { pos.x = c.x + dx / d * m; pos.z = c.z + dz / d * m; }
  }
  const r = Math.hypot(pos.x, pos.z); if (r > WORLD_R - 8) { pos.x *= (WORLD_R - 8) / r; pos.z *= (WORLD_R - 8) / r; }
}
function movePlayer(p, dx, dz, run, jump, dt) {
  const len = Math.hypot(dx, dz);
  let spd = 9 * (p.race.id === 'ghost' ? 1.3 : 1) * (run ? 1.65 : 1) * (p.boost > 0 ? 1.45 : 1);
  if (len > 0.01) {
    dx /= len; dz /= len;
    // 오르막은 살짝 느리게
    const ahead = H(p.pos.x + dx, p.pos.z + dz) - H(p.pos.x, p.pos.z);
    spd *= clamp(1 - ahead * 0.25, 0.55, 1.25);
    p.pos.x += dx * spd * dt; p.pos.z += dz * spd * dt;
    const ty = Math.atan2(dx, dz); let d = ty - p.yaw; d = Math.atan2(Math.sin(d), Math.cos(d)); p.yaw += d * Math.min(1, dt * 12);
    p.moving = Math.min(1, p.moving + dt * 5);
  } else p.moving = Math.max(0, p.moving - dt * 5);
  pushOut(p.pos);
  const gy = H(p.pos.x, p.pos.z);
  if (jump && p.onGround) { p.vy = p.race.id === 'fluff' ? 19 : 11; p.onGround = false; if (p === me) beep(520, 0.08, 'sine', 0.04, 300); }
  if (!p.onGround) { p.vy -= 32 * dt; p.pos.y += p.vy * dt; if (p.pos.y <= gy) { p.pos.y = gy; p.onGround = true; p.vy = 0; } }
  else p.pos.y = gy;
  // 불꽃족 불길 자국
  if (p.race.id === 'flame' && run && len > 0.01) { p.trailAcc += dt; if (p.trailAcc > 0.12) { p.trailAcc = 0; addTrail(p.pos); } }
}
function placeChar(p, t) {
  const hop = p.ch.update(t * (1 + p.moving * 0.8), p.k) || 0;
  p.ch.root.position.copy(p.pos);
  p.ch.root.rotation.set(p.moving * 0.18, p.yaw, 0, 'YXZ');
  if (p.stun > 0) p.ch.root.rotation.z = Math.sin(t * 3) * 0.3;
  p.sh.position.set(p.pos.x, H(p.pos.x, p.pos.z) + 0.05, p.pos.z);
  const air = p.pos.y - H(p.pos.x, p.pos.z) + hop; p.sh.scale.setScalar(clamp(1 - air * 0.08, 0.4, 1));
}

// 불꽃 자국
const TRAILS = [];
const trailGeo = new THREE.CircleGeometry(1.1, 12);
function addTrail(pos) {
  const m = new THREE.Mesh(trailGeo, new THREE.MeshBasicMaterial({ color: 0xff7a2e, transparent: true, opacity: 0.8, depthWrite: false }));
  m.rotation.x = -Math.PI / 2; m.position.set(pos.x, H(pos.x, pos.z) + 0.12, pos.z); scene.add(m);
  TRAILS.push({ m, life: 4 });
  if (Math.random() < 0.6) puff(m.position.clone().add(new V3(0, 0.3, 0)), 0xffc04d, 0.25, 0.6, new V3(0, 3, 0));
}
function updTrails(dt) {
  for (let i = TRAILS.length - 1; i >= 0; i--) {
    const tr = TRAILS[i]; tr.life -= dt; tr.m.material.opacity = Math.min(0.8, tr.life / 2);
    if (tr.life <= 0) { scene.remove(tr.m); tr.m.material.dispose(); TRAILS.splice(i, 1); continue; }
    for (const p of PLAYERS) if (Math.hypot(p.pos.x - tr.m.position.x, p.pos.z - tr.m.position.z) < 1.4 && p.onGround) p.boost = 1.5;
  }
}

// ---------- 산소 ----------
function updO2(p, dt, running) {
  const atBase = Math.hypot(p.pos.x - p.base.x, p.pos.z - p.base.z) < 8;
  if (atBase) { p.o2 = Math.min(100, p.o2 + CFG.o2Charge * dt); return atBase; }
  let drain = isWaste(p.pos.x, p.pos.z) ? CFG.o2Waste : CFG.o2Village;
  if (running) drain += CFG.o2Run;
  if (p.race.id === 'cactus') drain /= 3;
  p.o2 = Math.max(0, p.o2 - drain * dt);
  if (p.o2 <= 0 && p.stun <= 0) o2Out(p);
  return atBase;
}
function o2Out(p) {
  const goHome = () => {
    const out = new V3(p.base.x, 0, p.base.z).normalize().multiplyScalar(-7);
    p.pos.set(p.base.x + out.x, 0, p.base.z + out.z); p.pos.y = H(p.pos.x, p.pos.z); p.vy = 0; p.onGround = true;
    p.stun = CFG.o2Penalty; p.o2 = 0;
  };
  if (p === me) {
    closePanel(); sfx.bad();
    const f = $('#fade'); f.textContent = '산소 부족! 기지로 텔레포트…'; f.style.opacity = 1;
    p.stun = 99; // 연출 중 이동 금지
    setTimeout(() => { goHome(); f.style.opacity = 0; toast(`산소 바닥 패널티: ${CFG.o2Penalty}초 동안 못 움직여요`, 'warn'); }, 900);
  } else { goHome(); toast(`${p.name} 산소 바닥 → 기지로 텔레포트`, ''); }
}

// ---------- 황무지 광석 노드 ----------
const NODES = [];
const nodeGeo = new THREE.OctahedronGeometry(0.55);
function spawnNode(n) {
  const a = rand(0, Math.PI * 2), d = rand(VILLAGE_R + 12, WORLD_R - 14);
  const k = wpick({ cu: 45, ag: 30, au: 15, sap: 6, eme: 3, dia: 1 });
  n = n || { m: new THREE.Mesh(nodeGeo, null) };
  n.k = k; n.m.material = toon(ORES[k].col, { emissive: new THREE.Color(ORES[k].col).multiplyScalar(0.35) });
  n.m.position.set(Math.cos(a) * d, 0, Math.sin(a) * d); n.m.position.y = H(n.m.position.x, n.m.position.z) + 0.8;
  n.alive = true; n.m.visible = true; n.respawn = 0;
  if (!n.added) { scene.add(n.m); NODES.push(n); n.added = true; }
  return n;
}
for (let i = 0; i < 45; i++) spawnNode();
function updNodes(dt, t) {
  for (const n of NODES) {
    if (!n.alive) { n.respawn -= dt; if (n.respawn <= 0) spawnNode(n); continue; }
    n.m.rotation.y = t * 1.5; n.m.position.y = H(n.m.position.x, n.m.position.z) + 0.8 + Math.sin(t * 2 + n.m.position.x) * 0.15;
    for (const p of PLAYERS) {
      const dx = p.pos.x - n.m.position.x, dz = p.pos.z - n.m.position.z, d = Math.hypot(dx, dz);
      if (p.race.id === 'planet' && d < 9 && d > 0.5) { n.m.position.x += dx / d * 6 * dt; n.m.position.z += dz / d * 6 * dt; }
      if (d < 1.6) {
        if (addOre(p, n.k, 1)) { n.alive = false; n.m.visible = false; n.respawn = 60; if (p === me) { sfx.pick(); toast(`+1 ${ORES[n.k].name}`); } }
        else if (p === me && !n.warned) { n.warned = 1; toast('가방이 꽉 찼어요. 상인에게 팔고 오세요', 'warn'); setTimeout(() => n.warned = 0, 4000); }
      }
    }
  }
}

// ---------- 탐사 ----------
function explore(p, sp) {
  if (sp.cd > 0) { if (p === me) toast(`${sp.name}: 누가 이미 뒤졌어요. ${Math.ceil(sp.cd)}초 뒤 다시`, 'warn'); return; }
  sp.cd = CFG.spotCooldown;
  const got = [];
  const give = (k, n) => { const t = addOre(p, k, n); if (t) got.push(`${ORES[k].name} ${t}`); };
  switch (sp.id) {
    case 'wreck': { const c = ri(15, 35) * 10; p.coins += c; p.roundEarn += c; got.push(`${c}코인`); if (Math.random() < 0.35) { p.targets++; got.push('타겟 심볼'); } break; }
    case 'ice': give('sap', ri(1, 3)); give('ag', ri(1, 2)); break;
    case 'ruin': if (Math.random() < 0.5) give('rare', 1); if (Math.random() < 0.3) give('dia', 1); give('au', ri(1, 2)); break;
    case 'geyser': p.o2 = 100; got.push('산소 가득'); give('ag', ri(1, 3)); break;
    case 'vein': give('au', ri(2, 4)); give('eme', ri(0, 2)); break;
    default: give(pick(['cu', 'ag', 'au', 'sap']), ri(2, 4)); if (Math.random() < 0.3) { p.o2 = Math.min(100, p.o2 + 40); got.push('산소 +40'); } break;
  }
  if (p === me) { sfx.win(); toast(`${sp.name} 탐사: ${got.join(', ') || '가방이 꽉 차서 못 담음'}`, 'gold'); }
  for (let i = 0; i < 10; i++) puff(new V3(sp.x, H(sp.x, sp.z) + 2, sp.z), 0xffe066, 0.4, 1, new V3(rand(-4, 4), rand(3, 8), rand(-4, 4)));
}

// ---------- 유성 ----------
const CHUNKS = [];
let meteor = null; // 떨어지는 중
const chunkGeoB = new THREE.DodecahedronGeometry(1.1, 0), chunkGeoS = new THREE.DodecahedronGeometry(0.5, 0);
function startMeteor() {
  const a = rand(0, Math.PI * 2), d = rand(75, 165);
  const tx = Math.cos(a) * d, tz = Math.sin(a) * d;
  const g = new THREE.Group();
  g.add(P(new THREE.DodecahedronGeometry(3, 0), toon(0x5a3a3a, { emissive: 0x6a1a00 }), 0.15));
  const glow = new THREE.Mesh(S(4.5), new THREE.MeshBasicMaterial({ color: 0xff8a3a, transparent: true, opacity: 0.45, fog: false })); g.add(glow);
  const from = new V3(tx + rand(-120, 120), 260, tz + rand(-120, 120));
  g.position.copy(from); scene.add(g);
  meteor = { g, from, to: new V3(tx, H(tx, tz), tz), t: 0, dur: 6 };
  toast('☄ 유성 낙하! 하늘을 봐요', 'gold'); sfx.bad();
}
function updMeteor(dt) {
  if (!meteor) return;
  meteor.t += dt; const k = Math.min(1, meteor.t / meteor.dur), e = k * k;
  meteor.g.position.lerpVectors(meteor.from, meteor.to, e);
  meteor.g.rotation.x += dt * 2; meteor.g.rotation.z += dt * 1.3;
  puff(meteor.g.position.clone(), pick([0xffc04d, 0xff6a1a, 0xffe9b0]), rand(1.5, 3), 1.6, new V3(rand(-1, 1), rand(-1, 1), rand(-1, 1)), 1.2);
  if (k >= 1) {
    const c = meteor.to; scene.remove(meteor.g); meteor = null;
    boom(c.clone().add(new V3(0, 1, 0)), 2.2);
    for (let i = 0; i < 25; i++) puff(c.clone().add(new V3(rand(-3, 3), 1, rand(-3, 3))), 0x6a4a4a, rand(1.5, 3), rand(3, 6), new V3(rand(-1, 1), rand(4, 9), rand(-1, 1)), 3);
    // 큰 덩이 3개 + 작은 덩이 7개, 빈 돌 없음
    const big = 3, small = 7;
    for (let i = 0; i < big + small; i++) {
      const isBig = i < big, a = rand(0, Math.PI * 2), d = isBig ? rand(0, 4) : rand(3, 10);
      const x = c.x + Math.cos(a) * d, z = c.z + Math.sin(a) * d;
      const m = P(isBig ? chunkGeoB : chunkGeoS, toon(0xff5a2a, { emissive: 0x7a1a00 }), 0.06);
      m.position.set(x, H(x, z) + (isBig ? 1 : 0.5), z); m.rotation.set(rand(0, 3), rand(0, 3), 0); scene.add(m);
      CHUNKS.push({ m, n: isBig ? 4 : 1, big: isBig });
    }
    const seer = me.scanner || me.race.id === 'shroom';
    toast(seer ? '유성 착지! 위치가 지도에 표시됐어요' : '유성 착지! 어디 떨어졌는지 기억나요?', 'gold');
    PLAYERS.forEach(p => { if (p.isBot && Math.random() < 0.55) p.ai = { s: 'meteor', tx: c.x + rand(-3, 3), tz: c.z + rand(-3, 3), wait: 0 }; });
  }
}
function updChunks(dt, t) {
  for (let i = CHUNKS.length - 1; i >= 0; i--) {
    const ck = CHUNKS[i];
    ck.m.position.y = H(ck.m.position.x, ck.m.position.z) + (ck.big ? 1 : 0.5) + Math.sin(t * 3 + i) * 0.1;
    if (Math.random() < dt * 2) puff(ck.m.position.clone(), 0xffa060, 0.2, 1.2, new V3(0, 2, 0));
    for (const p of PLAYERS) {
      const dx = p.pos.x - ck.m.position.x, dz = p.pos.z - ck.m.position.z, d = Math.hypot(dx, dz);
      if (p.race.id === 'planet' && !ck.big && d < 10 && d > 0.5) { ck.m.position.x += dx / d * 7 * dt; ck.m.position.z += dz / d * 7 * dt; }
      if (d < (ck.big ? 2.4 : 1.7)) {
        const got = addOre(p, 'met', ck.n);
        if (got > 0) {
          ck.n -= got;
          if (p === me) { sfx.coin(); toast(`운석 ${got}개 획득!`, 'gold'); }
          else if (Math.hypot(me.pos.x - p.pos.x, me.pos.z - p.pos.z) < 60) toast(`${p.name}이(가) 운석을 주웠어요`);
          if (ck.n <= 0) { scene.remove(ck.m); CHUNKS.splice(i, 1); break; }
        } else if (p === me && !ck.warned) { ck.warned = 1; toast('가방 꽉 참! 운석을 못 담아요', 'warn'); setTimeout(() => ck.warned = 0, 4000); }
      }
    }
  }
}

// ---------- 미사일 ----------
const MISSILES = [];
function launchMissile(from, target) {
  const m = makeMissileMesh(1); scene.add(m);
  const a = padPos.clone().add(new V3(0, 2, 0)), b = target.base.pos.clone().add(new V3(0, 2, 0));
  const ctrl = a.clone().lerp(b, 0.5); ctrl.y += 70;
  MISSILES.push({ m, a, b, ctrl, t: 0, dur: 3.5, from, target });
  padMissile.visible = false; setTimeout(() => padMissile.visible = true, 2500);
  for (let i = 0; i < 20; i++) puff(a.clone(), 0xd8d0e0, rand(1, 2), rand(1, 2), new V3(rand(-5, 5), rand(0, 3), rand(-5, 5)), 2.5);
  const who = target === me ? '내 기지' : `${target.name} 기지`;
  toast(`🚀 ${from === me ? '내가' : from.name + '이(가)'} 미사일 발사 → ${who}`, target === me ? 'warn' : '');
  beep(150, 0.6, 'sawtooth', 0.05, 400);
}
const bez = (a, c, b, t) => new V3().copy(a).multiplyScalar((1 - t) ** 2).addScaledVector(c, 2 * (1 - t) * t).addScaledVector(b, t * t);
function updMissiles(dt) {
  for (let i = MISSILES.length - 1; i >= 0; i--) {
    const ms = MISSILES[i]; ms.t += dt; const k = Math.min(1, ms.t / ms.dur);
    const p = bez(ms.a, ms.ctrl, ms.b, k), p2 = bez(ms.a, ms.ctrl, ms.b, Math.min(1, k + 0.01));
    ms.m.position.copy(p);
    const dir = p2.sub(p).normalize(); if (dir.lengthSq() > 0) ms.m.quaternion.setFromUnitVectors(new V3(0, 1, 0), dir);
    puff(p.clone(), pick([0xffc04d, 0xdcd4e8]), 0.6, 1, new V3(), 2);
    if (k >= 1) {
      scene.remove(ms.m); MISSILES.splice(i, 1);
      boom(ms.b, 1.2);
      ms.target.baseHP = Math.max(0, ms.target.baseHP - CFG.missileDmg);
      toast(`💥 ${ms.target === me ? '내 기지' : ms.target.name + ' 기지'} 체력 -${CFG.missileDmg}`, ms.target === me ? 'warn' : '');
    }
  }
}

// ---------- 봇 AI (똑똑하게) ----------
// 판단 기준: 산소(돌아올 만큼 남았나), 유성(쫓아갈 가치), 시세(좋을 때 팔기), 코인(가챠/미사일/베팅), 드릴 충전(슬롯)
const dxz = (p, x, z) => Math.hypot(p.pos.x - x, p.pos.z - z);
const botSpd = p => 9 * (p.race.id === 'ghost' ? 1.3 : 1);
function o2Rate(p, waste) { return (waste ? CFG.o2Waste : CFG.o2Village) / (p.race.id === 'cactus' ? 3 : 1); }
// 지금 위치에서 (x,z) 들렀다가 기지까지 가는 데 드는 산소
function o2Trip(p, x, z) {
  const d1 = dxz(p, x, z), d2 = Math.hypot(x - p.base.x, z - p.base.z);
  return (d1 + d2) / botSpd(p) * o2Rate(p, isWaste(x, z) || isWaste(p.pos.x, p.pos.z)) + 12;
}
const o2Home = p => dxz(p, p.base.x, p.base.z) / botSpd(p) * o2Rate(p, isWaste(p.pos.x, p.pos.z)) + 10;
function goodPrice(p, k) {
  const m = MK[k], ratio = m.price / ORES[k].base;
  if (p.race.id === 'robot' && predictDir(k) > 0.4 && ratio < 1.15) return false; // 기계족: 오를 것 같으면 기다림
  return ratio >= 0.93;
}
const bagValue = p => ORE_KEYS.reduce((s, k) => s + (p.bag[k] || 0) * MK[k].price, 0);
function botThink(p) {
  const bc = bagCount(p), full = bc >= p.cap;
  // 1) 산소: 돌아갈 만큼만 남으면 기지로
  if (p.o2 < o2Home(p) + 8 || (p.o2 < 45 && dxz(p, p.base.x, p.base.z) < 25)) return { s: 'home', tx: p.base.x, tz: p.base.z };
  // 2) 유성 파편: 갈 수 있고 가방에 자리 있으면 쫓아감
  if (CHUNKS.length && !full) {
    let best = null, bv = -1;
    for (const c of CHUNKS) { const x = c.m.position.x, z = c.m.position.z; if (p.o2 < o2Trip(p, x, z)) continue; const v = c.n / (dxz(p, x, z) + 20); if (v > bv) { bv = v; best = c; } }
    if (best) return { s: 'meteor', tx: best.m.position.x, tz: best.m.position.z };
  }
  // 3) 팔기: 가방이 꽤 찼고 시세가 괜찮을 때 (꽉 차면 무조건)
  const sellable = ORE_KEYS.filter(k => (p.bag[k] || 0) > 0 && goodPrice(p, k));
  if (full || (bc >= p.cap * 0.7 && sellable.length) || (bagValue(p) > 2500 && sellable.length)) { const s = SITES.merchant; return { s: 'sell', tx: s.x + rand(-3, 3), tz: s.z + 6 }; }
  // 4) 코인 쓰기
  const others = PLAYERS.filter(q => q !== p), leader = others.reduce((a, b) => score(b) > score(a) ? b : a, others[0]);
  const behind = score(leader) - score(p);
  if (p.coins >= CFG.missileCost + 300 && (behind > 600 || p.targets > 0) && T - (p.lastMissile || -99) > 40 && Math.random() < 0.6) { const s = SITES.launch; return { s: 'launch', tx: s.x + 7, tz: s.z + 5 }; }
  if (round <= 3 && p.coins >= CFG.gachaCost + 400 && (p.gachas || 0) < 2 + round && Math.random() < 0.5) { const s = SITES.lab; return { s: 'gacha', tx: s.x - 9, tz: s.z + 4 }; }
  if (!roundBets[p.name] && roundT < 45 && p.coins > 400) { const s = SITES.lounge; return { s: 'bet', tx: s.x + rand(-4, 4), tz: s.z - 8 }; }
  // 5) 드릴이 충전돼 있으면 광산
  if (p.charges >= 2) { const s = SITES.mine; return { s: 'mine', tx: s.x + rand(-6, 9), tz: s.z + rand(10, 13) }; }
  // 6) 충전 기다리는 동안: 가까운 황무지 광석 or 탐사
  let node = null, nd = 1e9;
  for (const n of NODES) { if (!n.alive) continue; const d = dxz(p, n.m.position.x, n.m.position.z); if (d < 45 && d < nd && p.o2 > o2Trip(p, n.m.position.x, n.m.position.z)) { nd = d; node = n; } }
  const spots = SPOTS.filter(sp => sp.cd <= 0 && p.o2 > o2Trip(p, sp.x, sp.z)).sort((a, b) => dxz(p, a.x, a.z) - dxz(p, b.x, b.z));
  if (spots.length && Math.random() < 0.55) { const sp = spots[0]; return { s: 'explore', tx: sp.x, tz: sp.z, sp }; }
  if (node) return { s: 'node', tx: node.m.position.x, tz: node.m.position.z, node };
  const s = SITES.mine; return { s: 'mine', tx: s.x + rand(-6, 9), tz: s.z + rand(10, 13) };
}
function botSlot(p) {
  p.charges--;
  const { win } = slotPayout([0, 1, 2].map(() => wpick(p.slotW)));
  for (const k in win) addOre(p, k, win[k]);
  if (p.race.id === 'rock' && Math.random() < 0.15) addOre(p, 'rare', 1);
}
function updBot(p, dt) {
  if (p.stun > 0) return;
  if (!p.ai) p.ai = botThink(p);
  let ai = p.ai;
  // 이동 중에도 산소가 위험하면 바로 귀환
  if (ai.s !== 'home' && p.o2 < o2Home(p) + 4) ai = p.ai = { s: 'home', tx: p.base.x, tz: p.base.z };
  // 유성 떨어지면 하던 일 멈추고 판단 다시 (팔기/귀환 중 제외)
  if (CHUNKS.length && !['meteor', 'home', 'sell'].includes(ai.s) && !ai.metChecked) { ai.metChecked = 1; const n = botThink(p); if (n.s === 'meteor') ai = p.ai = n; }
  if (ai.s === 'meteor') {
    if (!CHUNKS.length || bagCount(p) >= p.cap) { p.ai = null; return; }
    let best = null, bd = 1e9; for (const c of CHUNKS) { const d = dxz(p, c.m.position.x, c.m.position.z); if (d < bd) { bd = d; best = c; } }
    ai.tx = best.m.position.x; ai.tz = best.m.position.z;
  }
  if (ai.s === 'node') { if (!ai.node.alive) { p.ai = null; return; } ai.tx = ai.node.m.position.x; ai.tz = ai.node.m.position.z; }
  const dx = ai.tx - p.pos.x, dz = ai.tz - p.pos.z, d = Math.hypot(dx, dz);
  const reach = ai.s === 'meteor' || ai.s === 'node' ? 0.8 : 2.2;
  if (d > reach) {
    let mx = dx / d, mz = dz / d;
    for (const c of COLL) { const ox = c.x - p.pos.x, oz = c.z - p.pos.z, od = Math.hypot(ox, oz); if (od < c.r + 3 && (ox * mx + oz * mz) > 0) { mx += -oz / od * 0.9; mz += ox / od * 0.9; } }
    const before = p.pos.clone();
    // 유성은 달려서 (산소 넉넉할 때만)
    movePlayer(p, mx, mz, ai.s === 'meteor' && p.o2 > o2Home(p) + 25, false, dt);
    ai.stuck = (ai.stuck || 0) + (before.distanceTo(p.pos) < 0.02 ? dt : -dt * 0.5);
    if (ai.stuck > 1.5) { ai.stuck = 0; movePlayer(p, 0, 0, false, true, dt); }
    return;
  }
  movePlayer(p, 0, 0, false, false, dt);
  ai.wait = (ai.wait || 0) + dt;
  switch (ai.s) {
    case 'home': if (p.o2 >= 95) p.ai = null; return;
    case 'mine':
      if (ai.wait < 1.3) return;
      ai.wait = 0;
      if (p.charges > 0 && bagCount(p) < p.cap) botSlot(p);
      if (p.charges <= 0 || bagCount(p) >= p.cap * 0.8) p.ai = null;
      return;
    case 'meteor': case 'node': p.ai = null; return;
  }
  if (ai.wait < 1.5) return;
  switch (ai.s) {
    case 'sell': {
      const full = bagCount(p) >= p.cap * 0.95; let tot = 0;
      for (const k of ORE_KEYS) if ((p.bag[k] || 0) > 0 && (goodPrice(p, k) || full || k === 'stone')) tot += sell(p, k, p.bag[k]);
      if (tot && dxz(p, me.pos.x, me.pos.z) < 50) toast(`${p.name}이(가) 광석을 팔았어요 (+${tot})`);
      break;
    }
    case 'launch': if (p.coins >= CFG.missileCost) {
      const others = PLAYERS.filter(q => q !== p), leader = others.reduce((a, b) => score(b) > score(a) ? b : a, others[0]);
      let target;
      if (p.targets > 0) { p.targets--; target = leader; } else target = pick(others); // 타겟 심볼 있으면 1등 저격
      p.coins -= CFG.missileCost; p.lastMissile = T; launchMissile(p, target);
    } break;
    case 'gacha': if (p.coins >= CFG.gachaCost) {
      p.coins -= CFG.gachaCost; p.gachas = (p.gachas || 0) + 1;
      const r = Math.random();
      if (r < 0.3) { p.slotW.au += 8; p.slotW.cu = Math.max(6, p.slotW.cu - 8); }
      else if (r < 0.5) { p.slotW.sap += 3; p.slotW.eme += 2; p.slotW.dia += 2; p.slotW.cu = Math.max(6, p.slotW.cu - 7); }
      else if (r < 0.65) { p.chTime *= 0.75; p.maxCh++; }
      else if (r < 0.8) p.cap += 8;
      else if (r < 0.92) p.targets++;
      else { const c = ri(15, 40) * 10; p.coins += c; }
    } break;
    case 'bet': {
      // 라운드 우승 베팅: 지금 이번 라운드 수익 1등에게
      if (!roundBets[p.name]) { const top = [...PLAYERS].sort((a, b) => b.roundEarn - a.roundEarn)[0]; const amt = Math.min(p.coins - 300, 500); if (amt > 0) { p.coins -= amt; roundBets[p.name] = { on: top.name, amt }; } }
      // 가끔 룰렛 한 판 (사람처럼)
      if (Math.random() < 0.25 && p.coins > 600) { const amt = 100; if (Math.random() < 0.48) { p.coins += amt; p.roundEarn += amt; } else p.coins -= amt; }
      break;
    }
    case 'explore': explore(p, ai.sp); break;
  }
  p.ai = null;
}

// ---------- 패널 ----------
const panelWrap = $('#panelWrap'), panelEl = $('#panel');
let panelOpen = false, panel = {}, slotSpinning = false, gachaSpin = false;
function openPanel(type) {
  if (me.stun > 0) return;
  panelOpen = true; panel = { type }; panelWrap.style.display = 'grid'; renderPanel(); sfx.tick();
}
function closePanel() { if (slotSpinning || gachaSpin) return; panelOpen = false; panelWrap.style.display = 'none'; }
panelWrap.addEventListener('click', e => { if (e.target === panelWrap) closePanel(); });
const coinsLine = () => `<span class="jua" style="color:var(--accent)">${me.coins} 코인</span>`;
function renderPanel() {
  const T = panel.type; let h = '<button class="x" data-a="close" aria-label="닫기">×</button>';
  if (T === 'slot') {
    h += `<h2>⛏ 광산 슬롯</h2><p class="sub">3개 같으면 대박(그 광석 9개), 2개 같으면 그 광석 2개, 다 다르면 꽝(돌멩이 2개). 드릴 충전 1개 소모. ${me.race.id === 'rock' ? '<b style="color:var(--accent)">바위족: 가끔 별빛석 덤!</b>' : ''}</p>
    <div class="reels">${[0, 1, 2].map(i => `<div class="reel" id="reel${i}"><div class="in">${symHTML(panel.res ? panel.res[i] : SLOT_SYMS[i])}</div></div>`).join('')}</div>
    <div class="slotres" id="slotRes">${panel.msg || ''}</div>
    <div class="btns" style="justify-content:center"><button class="b pri" data-a="spin" id="spinBtn">돌리기 (Space)</button><span>드릴 충전 <b id="pCh">${me.charges}/${me.maxCh}</b></span><span>가방 <b id="pBag">${bagCount(me)}/${me.cap}</b></span></div>
    <p class="note">내 슬롯 확률: ${SLOT_SYMS.map(k => `${ORES[k].name} ${Math.round(me.slotW[k] / Object.values(me.slotW).reduce((a, b) => a + b, 0) * 100)}%`).join(' · ')} (연구소 가챠로 바꿀 수 있음)</p>`;
  } else if (T === 'merchant') {
    const isBot = me.race.id === 'robot';
    h += `<h2>💰 상인</h2><p class="sub">팔면 전량 지금 가격으로 받고, 그 뒤 판 만큼 시세가 서서히 떨어져요. 안 팔리면 천천히 회복. 다른 광부가 팔아도 떨어져요. ${coinsLine()}</p>
    <table class="mk"><tr><th>광석</th><th>보유</th><th>시세</th><th>최근 흐름</th>${isBot ? '<th>예측</th>' : ''}<th></th></tr>`;
    for (const k of ORE_KEYS) {
      const m = MK[k], n = me.bag[k] || 0, pc = m.price / ORES[k].base;
      const dir = predictDir(k);
      h += `<tr><td><span style="color:${hex(ORES[k].col)}">◆</span> ${ORES[k].name}</td><td>${n}</td><td id="mp_${k}" class="${pc >= 1 ? 'up' : 'down'}">${m.price.toFixed(0)}</td><td id="ms_${k}">${spark(m.hist, ORES[k].base)}</td>${isBot ? `<td id="md_${k}" class="${dir >= 0 ? 'up' : 'down'}">${Math.abs(dir) < 0.05 ? '–' : dir > 0 ? '▲' : '▼'}</td>` : ''}<td><button class="b" id="mb_${k}" data-a="sell" data-k="${k}" ${n ? '' : 'disabled'}>${n ? `팔기 +${Math.round(n * m.price)}` : '팔기'}</button></td></tr>`;
    }
    h += `</table><div class="btns" style="margin-top:12px"><button class="b pri" data-a="sellall" ${bagCount(me) ? '' : 'disabled'}>전부 팔기</button>
    <button class="b" data-a="scanner" ${me.scanner || me.coins < CFG.scannerCost ? 'disabled' : ''}>${me.scanner ? '스캐너 보유 중' : `유성 스캐너 사기 (${CFG.scannerCost}코인)`}</button></div>
    ${isBot ? '<p class="note">기계족 시세 분석: ▲▼ 는 다음 시세 움직임 예측</p>' : '<p class="note">기계족이면 다음 시세가 오를지 내릴지 화살표로 보여요</p>'}`;
  } else if (T === 'gacha') {
    h += `<h2>🧪 연구소 가챠</h2><p class="sub">한 번 ${CFG.gachaCost}코인. 판이 끝나면 초기화. ${me.race.id === 'star' ? '<b style="color:var(--accent)">별족: 좋은 거 확률 UP</b>' : ''} ${coinsLine()}</p>
    <div class="cap ${gachaSpin ? 'shake' : ''}" id="capsule">?</div><div class="result" id="gRes">${panel.msg || ''}</div>
    <div class="btns" style="justify-content:center"><button class="b pri" data-a="pull" ${me.coins < CFG.gachaCost || gachaSpin ? 'disabled' : ''}>뽑기</button></div>
    <p class="note">나올 수 있는 것: 황금 심볼(슬롯 금↑) · 보석 심볼(슬롯 사파이어·에메랄드·다이아↑) · 드릴 부품(충전 빨라짐, 최대 +1) · 큰 가방(+8) · 타겟 심볼(미사일 지정) · 유성 스캐너 · 코인 주머니</p>`;
  } else if (T === 'launch') {
    const opp = PLAYERS.filter(q => q !== me);
    h += `<h2>🚀 발사대</h2><p class="sub">미사일 ${CFG.missileCost}코인. 상대 기지 체력 -${CFG.missileDmg}. 기본은 랜덤 상대, 타겟 심볼이 있으면 지정 가능. ${coinsLine()} · 타겟 심볼 ${me.targets}개</p>
    <div class="btns"><button class="b pri" data-a="fire" ${me.coins < CFG.missileCost ? 'disabled' : ''}>랜덤 발사</button></div>
    <p class="sub" style="margin-top:14px">지정 공격 (타겟 심볼 1개 사용)</p>
    <div class="btns">${opp.map(q => `<button class="b" data-a="fireAt" data-n="${q.name}" ${me.coins < CFG.missileCost || !me.targets ? 'disabled' : ''}>${q.name} (체력 ${q.baseHP})</button>`).join('')}</div>
    <p class="note">기지 체력은 점수에 들어가요 (임시: 점수 = 코인 + 기지 체력×20)</p>`;
  } else if (T === 'lounge') {
    const tab = panel.tab || 'roulette'; const amt = panel.amt || 100;
    h += `<h2>🎰 베팅 라운지</h2><p class="sub">${coinsLine()}</p>
    <div class="tabs">${[['roulette', '룰렛'], ['dice', '주사위'], ['round', '라운드 우승 베팅']].map(([k, n]) => `<button class="b" data-a="tab" data-k="${k}" aria-pressed="${tab === k}">${n}</button>`).join('')}</div>
    <div class="btns" style="margin-bottom:8px"><span>건 금액</span>${[100, 250, 500, 1000].map(v => `<button class="b" data-a="amt" data-v="${v}" aria-pressed="${amt === v}">${v}</button>`).join('')}</div>`;
    if (tab === 'roulette') {
      const segs = []; for (let i = 0; i < 25; i++) segs.push(`${i === 0 ? '#2ecc71' : i % 2 ? '#e8505b' : '#1a1426'} ${i * 14.4}deg ${(i + 1) * 14.4}deg`);
      h += `<div class="pin"></div><div class="wheel" id="wheel" style="background:conic-gradient(${segs.join(',')});transform:rotate(${panel.rot || 0}deg)"></div>
      <div class="result" id="lRes">${panel.msg || ''}</div>
      <div class="btns" style="justify-content:center"><button class="b" data-a="rou" data-v="red" style="background:#e8505b">빨강 ×2</button><button class="b" data-a="rou" data-v="black" style="background:#1a1426">검정 ×2</button><button class="b" data-a="rou" data-v="green" style="background:#2ecc71;color:#05200f">초록 ×20</button></div>`;
    } else if (tab === 'dice') {
      h += `<div class="dice" id="dice">${panel.dice ? panel.dice.map(d => '⚀⚁⚂⚃⚄⚅'[d - 1]).join('') : '⚂⚃'}</div><div class="result" id="lRes">${panel.msg || ''}</div>
      <div class="btns" style="justify-content:center"><button class="b" data-a="dice" data-v="low">낮음 2~6 ×2.2</button><button class="b" data-a="dice" data-v="seven">딱 7 ×5</button><button class="b" data-a="dice" data-v="high">높음 8~12 ×2.2</button></div>`;
    } else {
      const mine = roundBets['나'];
      h += `<p>이번 라운드에 <b>코인을 가장 많이 번 사람</b>을 맞히면 건 돈의 ×3. 라운드당 한 번.</p>
      ${mine ? `<p class="result">${mine.on}에게 ${mine.amt}코인 걸었어요</p>` : `<div class="btns">${PLAYERS.map(q => `<button class="b" data-a="rbet" data-n="${q.name}">${q.name} (이번 라운드 +${q.roundEarn})</button>`).join('')}</div>`}
      <p class="note">다른 광부들이 누구한테 걸었는지는 말로 떠보세요. (부엉이족 엿보기 능력은 나중에)</p>`;
    }
  }
  panelEl.innerHTML = h;
}
const symHTML = k => `<div class="gem" style="background:${hex(ORES[k].col)}"></div>${ORES[k].name}`;
function spark(hist, base) {
  if (hist.length < 2) return '<small style="color:var(--dim)">…</small>';
  const mx = Math.max(base * 1.3, ...hist), mn = Math.min(base * 0.5, ...hist), w = 90, hh = 26;
  const pts = hist.map((v, i) => `${(i / (hist.length - 1) * w).toFixed(1)},${(hh - (v - mn) / (mx - mn) * hh).toFixed(1)}`).join(' ');
  const by = hh - (base - mn) / (mx - mn) * hh;
  return `<svg width="${w}" height="${hh}" viewBox="0 0 ${w} ${hh}"><line x1="0" x2="${w}" y1="${by}" y2="${by}" stroke="#ffffff33" stroke-dasharray="2 3"/><polyline fill="none" stroke="#ffb347" stroke-width="2" points="${pts}"/></svg>`;
}
panelEl.addEventListener('click', e => {
  const b = e.target.closest('[data-a]'); if (!b || b.disabled) return;
  const a = b.dataset.a;
  if (a === 'close') closePanel();
  else if (a === 'spin') doSpin();
  else if (a === 'sell') { const got = sell(me, b.dataset.k, me.bag[b.dataset.k]); if (got) { sfx.coin(); toast(`+${got} 코인`, 'gold'); } renderPanel(); }
  else if (a === 'sellall') { let t = 0; for (const k of ORE_KEYS) t += sell(me, k, me.bag[k] || 0); if (t) { sfx.coin(); toast(`+${t} 코인`, 'gold'); } renderPanel(); }
  else if (a === 'scanner') { if (me.coins >= CFG.scannerCost && !me.scanner) { me.coins -= CFG.scannerCost; me.scanner = true; sfx.win(); toast('유성 스캐너 장착! 운석 위치가 보여요', 'gold'); } renderPanel(); }
  else if (a === 'pull') doGacha();
  else if (a === 'fire') { if (me.coins >= CFG.missileCost) { me.coins -= CFG.missileCost; launchMissile(me, pick(PLAYERS.filter(q => q !== me))); closePanel(); } }
  else if (a === 'fireAt') { const q = PLAYERS.find(q => q.name === b.dataset.n); if (q && me.targets && me.coins >= CFG.missileCost) { me.coins -= CFG.missileCost; me.targets--; launchMissile(me, q); closePanel(); } }
  else if (a === 'tab') { panel.tab = b.dataset.k; panel.msg = ''; renderPanel(); }
  else if (a === 'amt') { panel.amt = +b.dataset.v; renderPanel(); }
  else if (a === 'rou') doRoulette(b.dataset.v);
  else if (a === 'dice') doDice(b.dataset.v);
  else if (a === 'rbet') { const amt = Math.min(panel.amt || 100, me.coins); if (amt <= 0) return; me.coins -= amt; roundBets['나'] = { on: b.dataset.n, amt }; sfx.coin(); renderPanel(); }
});

// 슬롯 결과: 3개 같으면 대박(9개), 2개 같으면 그 광물 2개, 다 다르면 꽝 → 제일 싼 돌멩이 2개
function slotPayout(res) {
  const cnt = {}; res.forEach(k => cnt[k] = (cnt[k] || 0) + 1);
  const max = Math.max(...Object.values(cnt));
  const k = Object.keys(cnt).find(x => cnt[x] === max);
  if (max === 3) return { win: { [k]: 9 }, max };
  if (max === 2) return { win: { [k]: 2 }, max };
  return { win: { stone: 2 }, max: 1 };
}
// 슬롯
function doSpin() {
  if (slotSpinning) return;
  if (me.charges < 1) { panel.msg = `드릴 충전 중… ${Math.ceil(me.chTime - me.chAcc)}초`; renderPanel(); sfx.bad(); return; }
  me.charges--; slotSpinning = true;
  const res = [0, 1, 2].map(() => wpick(me.slotW));
  panel.res = null; panel.msg = ''; renderPanel();
  document.querySelectorAll('.reel').forEach(r => r.classList.add('spin'));
  const reels = [0, 1, 2].map(i => $('#reel' + i));
  let tick = 0;
  const iv = setInterval(() => { tick++; reels.forEach((r, i) => { if (r.classList.contains('spin')) r.firstChild.innerHTML = symHTML(SLOT_SYMS[(tick + i * 2) % SLOT_SYMS.length]); }); sfx.tick(); }, 70);
  [0, 1, 2].forEach(i => setTimeout(() => {
    reels[i].classList.remove('spin'); reels[i].firstChild.innerHTML = symHTML(res[i]); sfx.stop();
    if (i === 2) {
      clearInterval(iv); slotSpinning = false;
      const cnt = {}; res.forEach(k => cnt[k] = (cnt[k] || 0) + 1);
      const { win } = slotPayout(res);
      if (me.race.id === 'rock' && Math.random() < 0.15) win.rare = 1;
      let lost = 0; const parts = [];
      for (const k in win) { const t = addOre(me, k, win[k]); lost += win[k] - t; if (t) parts.push(`${ORES[k].name} ${t}`); }
      const max = Math.max(...Object.values(cnt));
      if (max >= 2) { res.forEach((k, j) => { if (cnt[k] === max) reels[j].classList.add('win'); }); }
      if (max === 3) { sfx.win(); panel.msg = `🎉 잭팟! ${parts.join(', ')}`; }
      else if (max === 2) { sfx.coin(); panel.msg = `두 개 일치! ${parts.join(', ')}`; }
      else { sfx.bad(); panel.msg = `꽝… ${parts.join(', ') || '돌멩이'}`; }
      if (win.rare) panel.msg += ' · 광맥 감각: 별빛석!';
      if (lost) panel.msg += ` (가방 꽉 차서 ${lost}개 버림)`;
      panel.res = res;
      $('#slotRes').textContent = panel.msg; $('#pCh').textContent = `${me.charges}/${me.maxCh}`; $('#pBag').textContent = `${bagCount(me)}/${me.cap}`;
    }
  }, 600 + i * 350));
}
// 가챠
const GACHA = [
  { id: 'gold', name: '황금 심볼', w: 18, rare: 0 },
  { id: 'crys', name: '보석 심볼', w: 9, rare: 1 },
  { id: 'drill', name: '드릴 부품', w: 15, rare: 1 },
  { id: 'bag', name: '큰 가방', w: 14, rare: 0 },
  { id: 'target', name: '타겟 심볼', w: 14, rare: 0 },
  { id: 'scan', name: '유성 스캐너', w: 7, rare: 1 },
  { id: 'coin', name: '코인 주머니', w: 23, rare: 0 },
];
function doGacha() {
  if (gachaSpin || me.coins < CFG.gachaCost) return;
  me.coins -= CFG.gachaCost; gachaSpin = true; panel.msg = ''; renderPanel();
  const w = {}; for (const g of GACHA) w[g.id] = g.w * (me.race.id === 'star' ? (g.rare ? 1.9 : g.id === 'coin' ? 0.5 : 1) : 1);
  const id = wpick(w), g = GACHA.find(x => x.id === id);
  let i = 0; const iv = setInterval(() => { sfx.tick(); if (++i > 14) clearInterval(iv); }, 90);
  setTimeout(() => {
    gachaSpin = false; let d = '';
    switch (id) {
      case 'gold': me.slotW.au += 8; me.slotW.cu = Math.max(6, me.slotW.cu - 8); d = '슬롯에서 금이 더 잘 나와요'; break;
      case 'crys': me.slotW.sap += 3; me.slotW.eme += 2; me.slotW.dia += 2; me.slotW.cu = Math.max(6, me.slotW.cu - 7); d = '슬롯에서 보석이 더 잘 나와요'; break;
      case 'drill': me.chTime *= 0.75; me.maxCh += 1; me.charges++; d = '드릴 충전 빨라짐, 최대 +1'; break;
      case 'bag': me.cap += 8; d = `가방 ${me.cap}칸`; break;
      case 'target': me.targets++; d = '미사일 지정 공격 1회'; break;
      case 'scan': if (me.scanner) { me.coins += 250; d = '이미 있어서 250코인으로 바꿈'; } else { me.scanner = true; d = '유성 위치가 보여요'; } break;
      case 'coin': { const c = ri(15, 40) * 10; me.coins += c; d = `+${c}코인`; break; }
    }
    panel.msg = `✨ ${g.name}! ${d}`; (g.rare ? sfx.win : sfx.coin)(); renderPanel();
    $('#capsule').textContent = g.rare ? '★' : '!';
  }, 1400);
}
// 룰렛
function doRoulette(v) {
  const amt = Math.min(panel.amt || 100, me.coins); if (amt <= 0 || panel.busy) return;
  me.coins -= amt; panel.busy = true;
  const n = ri(0, 24); const col = n === 0 ? 'green' : n % 2 ? 'red' : 'black';
  // 휠을 n 칸이 바늘(위) 아래 오게 회전
  const target = 360 * 5 + (360 - (n * 14.4 + 7.2));
  panel.rot = (Math.floor((panel.rot || 0) / 360) + 1) * 360 + target;
  panel.msg = ''; renderPanel(); beep(400, 1.5, 'triangle', 0.03, 400);
  setTimeout(() => {
    panel.busy = false;
    const name = { red: '빨강', black: '검정', green: '초록' }[col];
    if (col === v) { const w = amt * (v === 'green' ? 20 : 2); me.coins += w; me.roundEarn += w - amt; sfx.win(); panel.msg = `${name}! +${w} 코인`; }
    else { sfx.bad(); panel.msg = `${name}… -${amt}`; }
    const r = panel.rot; renderPanel(); $('#wheel').style.transition = 'none'; $('#wheel').style.transform = `rotate(${r}deg)`;
  }, 2300);
}
function doDice(v) {
  const amt = Math.min(panel.amt || 100, me.coins); if (amt <= 0 || panel.busy) return;
  me.coins -= amt; panel.busy = true; let i = 0;
  const iv = setInterval(() => { panel.dice = [ri(1, 6), ri(1, 6)]; $('#dice').textContent = panel.dice.map(d => '⚀⚁⚂⚃⚄⚅'[d - 1]).join(''); sfx.tick(); if (++i > 12) { clearInterval(iv); fin(); } }, 80);
  function fin() {
    panel.busy = false; const s = panel.dice[0] + panel.dice[1];
    const ok = (v === 'low' && s <= 6) || (v === 'high' && s >= 8) || (v === 'seven' && s === 7);
    if (ok) { const w = Math.round(amt * (v === 'seven' ? 5 : 2.2)); me.coins += w; me.roundEarn += w - amt; sfx.win(); panel.msg = `합 ${s}! +${w} 코인`; }
    else { sfx.bad(); panel.msg = `합 ${s}… -${amt}`; }
    renderPanel();
  }
}

// ---------- 라운드 ----------
let round = 1, roundT = CFG.roundSec, meteorAt = 0, meteorDone = false, paused = true, started = false;
let roundBets = {};
function newRound() {
  roundT = CFG.roundSec; meteorAt = rand(25, 75); meteorDone = false; roundBets = {};
  PLAYERS.forEach(p => p.roundEarn = 0);
  toast(`라운드 ${round} 시작!`, 'gold');
}
function endRound() {
  paused = true; closePanelForce();
  const ranked = [...PLAYERS].sort((a, b) => b.roundEarn - a.roundEarn);
  const top = ranked[0];
  let betLines = '';
  for (const [who, bet] of Object.entries(roundBets)) {
    const p = PLAYERS.find(q => q.name === who); if (!p) continue;
    const win = bet.on === top.name;
    if (win) p.coins += bet.amt * 3;
    betLines += `<li>${who}: ${bet.on}에게 ${bet.amt} → ${win ? `<span class="up">+${bet.amt * 3}</span>` : '<span class="down">꽝</span>'}</li>`;
  }
  const last = round >= CFG.rounds;
  const standings = [...PLAYERS].sort((a, b) => score(b) - score(a));
  let h = `<h2>${last ? '🏁 게임 끝!' : `라운드 ${round} 끝`}</h2>
  <p class="sub">이번 라운드 최고 수익: <b>${top.name}</b> (+${top.roundEarn})</p>
  ${betLines ? `<p class="sub">라운드 우승 베팅</p><ul>${betLines}</ul>` : ''}
  <table class="mk"><tr><th>순위</th><th>광부</th><th>코인</th><th>기지 체력</th><th>점수</th></tr>
  ${standings.map((p, i) => `<tr${p === me ? ' style="color:var(--accent)"' : ''}><td>${i + 1}</td><td>${p.name}</td><td>${p.coins}</td><td>${p.baseHP}</td><td><b>${score(p)}</b></td></tr>`).join('')}</table>
  <p class="note">점수 = 코인 + 기지 체력×20 (임시 공식)</p>
  <div class="btns" style="margin-top:14px;justify-content:center">${last ? `<button class="b pri" id="again">${standings[0] === me ? '🎉 내가 1등! 다시 하기' : '다시 하기'}</button>` : '<button class="b pri" id="next">다음 라운드</button>'}</div>`;
  panelOpen = true; panel = { type: 'round' }; panelEl.innerHTML = h; panelWrap.style.display = 'grid';
  if (last) { $('#again').onclick = () => location.reload(); (standings[0] === me ? sfx.win : sfx.bad)(); }
  else $('#next').onclick = () => { round++; panelOpen = false; panelWrap.style.display = 'none'; newRound(); paused = false; };
}
function closePanelForce() { slotSpinning = false; gachaSpin = false; panelOpen = false; panelWrap.style.display = 'none'; }

// ---------- HUD ----------
const mm = $('#mm'), mmx = mm.getContext('2d');
function drawMinimap() {
  const W = mm.width, c = W / 2, sc = (W / 2 - 6) / WORLD_R;
  mmx.clearRect(0, 0, W, W);
  mmx.save(); mmx.beginPath(); mmx.arc(c, c, c - 2, 0, Math.PI * 2); mmx.clip();
  mmx.fillStyle = '#5a3040'; mmx.fillRect(0, 0, W, W);
  mmx.fillStyle = '#8a5a5a'; mmx.beginPath(); mmx.arc(c, c, VILLAGE_R * sc, 0, Math.PI * 2); mmx.fill();
  const X = x => c + x * sc, Z = z => c + z * sc;
  mmx.font = 'bold 18px Jua, sans-serif'; mmx.textAlign = 'center'; mmx.textBaseline = 'middle';
  for (const k in SITES) { const s = SITES[k]; mmx.fillStyle = '#ffe0a8'; mmx.beginPath(); mmx.arc(X(s.x), Z(s.z), 6, 0, 7); mmx.fill(); }
  for (const sp of SPOTS) { mmx.fillStyle = sp.cd > 0 ? '#ffffff55' : '#fff'; mmx.save(); mmx.translate(X(sp.x), Z(sp.z)); mmx.rotate(Math.PI / 4); mmx.fillRect(-5, -5, 10, 10); mmx.restore(); }
  const seer = me.scanner || me.race.id === 'shroom';
  if (seer) for (const ck of CHUNKS) { mmx.fillStyle = '#ff5a2a'; mmx.beginPath(); mmx.arc(X(ck.m.position.x), Z(ck.m.position.z), ck.big ? 6 : 3.5, 0, 7); mmx.fill(); }
  for (const p of PLAYERS) {
    mmx.fillStyle = hex(p.race.col); mmx.fillRect(X(p.base.x) - 6, Z(p.base.z) - 6, 12, 12);
    if (p === me) continue;
    mmx.beginPath(); mmx.arc(X(p.pos.x), Z(p.pos.z), 5, 0, 7); mmx.fill(); mmx.strokeStyle = '#000'; mmx.lineWidth = 2; mmx.stroke();
  }
  mmx.save(); mmx.translate(X(me.pos.x), Z(me.pos.z)); mmx.rotate(-me.yaw + Math.PI);
  mmx.fillStyle = '#ffb347'; mmx.strokeStyle = '#2a1700'; mmx.lineWidth = 2;
  mmx.beginPath(); mmx.moveTo(0, -11); mmx.lineTo(8, 8); mmx.lineTo(0, 4); mmx.lineTo(-8, 8); mmx.closePath(); mmx.fill(); mmx.stroke(); mmx.restore();
  // 카메라 방향
  mmx.restore();
}
let hudAcc = 0;
function updHUD() {
  $('#hCoins').textContent = `${me.coins} 코인`;
  $('#hO2t').textContent = me.stun > 0 && me.stun < 50 ? `패널티 ${Math.ceil(me.stun)}초` : Math.round(me.o2);
  const ob = $('#o2bar'); ob.firstElementChild.style.width = me.o2 + '%'; ob.classList.toggle('low', me.o2 < 25);
  const bc = bagCount(me); $('#hBagT').textContent = `${bc}/${me.cap}`;
  $('#bagList').innerHTML = bc ? ORE_KEYS.filter(k => me.bag[k]).map(k => `<span style="color:${hex(ORES[k].col)}">◆</span>${ORES[k].name} ${me.bag[k]}`).join(' · ') : '비어 있음';
  $('#hCh').textContent = `${me.charges}/${me.maxCh}${me.charges < me.maxCh ? ` (${Math.ceil(me.chTime - me.chAcc)}초)` : ''}`;
  const items = []; if (me.scanner) items.push('스캐너'); if (me.targets) items.push(`타겟 심볼 ×${me.targets}`); $('#hItems').textContent = items.join(' · ');
  $('#rLab').textContent = `라운드 ${round}/${CFG.rounds}`; $('#rTime').textContent = fmtT(Math.max(0, roundT));
  $('#board').innerHTML = [...PLAYERS].sort((a, b) => score(b) - score(a)).map(p => `<div class="p"><span class="dot" style="background:${hex(p.race.col)}"></span><span>${p.name}${p.isBot ? '' : ' ★'} <small>${p.race.abil}</small></span><b>${score(p)}</b><span class="hp" title="기지 체력"><i style="width:${p.baseHP}%;${p.baseHP < 40 ? 'background:var(--bad)' : ''}"></i></span></div>`).join('') + '<small>점수 = 코인 + 기지 체력×20 · 막대 = 기지 체력</small>';
  if (panelOpen && panel.type === 'merchant') for (const k of ORE_KEYS) {
    const m = MK[k], n = me.bag[k] || 0, e = $('#mp_' + k); if (!e) break;
    e.textContent = m.price.toFixed(0); e.className = m.price >= ORES[k].base ? 'up' : 'down';
    $('#ms_' + k).innerHTML = spark(m.hist, ORES[k].base);
    const d = $('#md_' + k); if (d) { const v = predictDir(k); d.className = v >= 0 ? 'up' : 'down'; d.textContent = Math.abs(v) < 0.05 ? '–' : v > 0 ? '▲' : '▼'; }
    if (n) $('#mb_' + k).textContent = `팔기 +${Math.round(n * m.price)}`;
  }
  if (panelOpen && panel.type === 'slot' && !slotSpinning) { const e = $('#pCh'); if (e) e.textContent = `${me.charges}/${me.maxCh}`; }
}
const tmpV = new V3();
function project(pos) { tmpV.copy(pos).project(camera); return { x: (tmpV.x + 1) / 2 * innerWidth, y: (1 - tmpV.y) / 2 * innerHeight, vis: tmpV.z < 1 && tmpV.z > -1 }; }
function updLabels() {
  for (const L of LABELS) {
    let pos = L.pos;
    if (L.player) { pos = tmpPos.copy(L.player.pos); pos.y += 2.6; }
    const d = camera.position.distanceTo(pos);
    const s = project(pos);
    if (!s.vis || d > L.maxD) { L.el.style.display = 'none'; continue; }
    L.el.style.display = ''; L.el.style.left = s.x + 'px'; L.el.style.top = s.y + 'px';
    L.el.style.opacity = d > L.maxD * 0.7 ? 0.6 : 1;
    if (L.base) { const p = L.base; L.el.innerHTML = `${p === me ? '내 기지' : p.name + ' 기지'}<span class="hp"><i style="width:${p.baseHP}%;${p.baseHP < 40 ? 'background:var(--bad)' : ''}"></i></span>`; }
  }
  // 유성 마커 (스캐너/버섯족)
  const mk = $('#marker'), seer = me.scanner || me.race.id === 'shroom';
  if (seer && CHUNKS.length) {
    let best = null, bd = 1e9; for (const c of CHUNKS) { const d = c.m.position.distanceTo(me.pos); if (d < bd) { bd = d; best = c; } }
    placeEdge(mk, best.m.position, `☄ 운석 ${Math.round(bd)}m`);
  } else mk.style.display = 'none';
  const ha = $('#homeArrow');
  if (me.o2 < 30 && me.stun <= 0) placeEdge(ha, me.base.pos.clone().add(new V3(0, 4, 0)), `산소! 기지 ${Math.round(me.pos.distanceTo(me.base.pos))}m`); else ha.style.display = 'none';
}
const tmpPos = new V3();
function placeEdge(el, pos, text) {
  const s = project(pos); let { x, y } = s;
  tmpV.copy(pos).applyMatrix4(camera.matrixWorldInverse); const behind = tmpV.z > 0;
  if (behind) { x = innerWidth - x; y = innerHeight - 40; }
  x = clamp(x, 280, innerWidth - 300); y = clamp(y, 220, innerHeight - 170);
  el.style.display = 'block'; el.style.left = x + 'px'; el.style.top = y + 'px'; el.firstElementChild.textContent = text;
}

// ---------- 메인 루프 ----------
let nearInter = null;
const clock = new THREE.Clock(); let T = 0;
function resize() { renderer.setSize(innerWidth, innerHeight, false); camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix(); }
addEventListener('resize', resize); resize();

function loop() {
  requestAnimationFrame(loop);
  const dt = Math.min(0.05, clock.getDelta()); T += dt;
  for (const f of anim) f(T, dt);
  if (started && !paused) step(dt);
  for (const p of PLAYERS) placeChar(p, T);
  updFX(dt);
  // 카메라
  if (me) {
    const tgt = me.pos.clone().add(new V3(0, 1.6, 0));
    const off = new V3(Math.sin(camYaw) * Math.cos(camPitch), Math.sin(camPitch), Math.cos(camYaw) * Math.cos(camPitch)).multiplyScalar(camDist);
    // 카메라가 건물 속으로 들어가지 않게 당겨옴
    let cd = camDist;
    for (let i = 1; i <= 10; i++) {
      const q = tgt.clone().addScaledVector(off, i / 10), gh = H(q.x, q.z);
      if (COLL.some(c => c.r > 2.5 && Math.hypot(q.x - c.x, q.z - c.z) < c.r + 0.5 && q.y < gh + c.r * 0.9)) { cd = Math.max(3, camDist * (i - 1) / 10); break; }
    }
    const cp = tgt.clone().addScaledVector(off, cd / camDist); cp.y = Math.max(cp.y, H(cp.x, cp.z) + 1.2);
    camera.position.lerp(cp, Math.min(1, dt * 10));
    if (shake > 0) { camera.position.add(new V3(rand(-1, 1), rand(-1, 1), rand(-1, 1)).multiplyScalar(shake * 0.5)); shake = Math.max(0, shake - dt * 1.5); }
    camera.lookAt(tgt);
    // 안개: 황무지는 시야 좁음, 부엉이는 넓음
    const w = sstep(VILLAGE_R, VILLAGE_R + 40, Math.hypot(me.pos.x, me.pos.z));
    const far = me.race.id === 'owl' ? 260 : 230 - w * 110, near = me.race.id === 'owl' ? 80 : 70 - w * 45;
    scene.fog.far += (far - scene.fog.far) * dt * 2; scene.fog.near += (near - scene.fog.near) * dt * 2;
    updLabels();
    hudAcc += dt; if (hudAcc > 0.2 && started) { hudAcc = 0; updHUD(); drawMinimap(); }
  } else {
    camera.position.set(Math.sin(T * 0.05) * 90, 45, Math.cos(T * 0.05) * 90); camera.lookAt(0, 0, 0);
  }
  renderer.render(scene, camera);
}
function step(dt) {
  roundT -= dt;
  if (!meteorDone && CFG.roundSec - roundT >= meteorAt) { meteorDone = true; startMeteor(); }
  if (roundT <= 0) { endRound(); return; }
  updMarket(dt);
  for (const sp of SPOTS) sp.cd = Math.max(0, sp.cd - dt);
  // 내 이동
  let dx = 0, dz = 0;
  if (!panelOpen && me.stun <= 0) {
    const f = (keys.w || keys.arrowup ? 1 : 0) - (keys.s || keys.arrowdown ? 1 : 0), r = (keys.d || keys.arrowright ? 1 : 0) - (keys.a || keys.arrowleft ? 1 : 0);
    // 카메라 기준: 앞 = 카메라가 보는 방향
    const fx = -Math.sin(camYaw), fz = -Math.cos(camYaw), rx = -fz, rz = fx;
    dx = fx * f + rx * r; dz = fz * f + rz * r;
  }
  const running = !!keys.shift && (dx || dz) && me.stun <= 0 && !panelOpen;
  movePlayer(me, dx, dz, running, !panelOpen && me.stun <= 0 && (keys[' '] || keys.Space), dt);
  for (const p of PLAYERS) {
    if (p.stun > 0) p.stun = Math.max(0, p.stun - dt);
    p.boost = Math.max(0, p.boost - dt);
    // 드릴 충전
    if (p.charges < p.maxCh) { p.chAcc += dt; if (p.chAcc >= p.chTime) { p.chAcc = 0; p.charges++; } } else p.chAcc = 0;
    if (p.isBot) { updBot(p, dt); updO2(p, dt, p.ai && p.ai.s === 'meteor'); }
  }
  const atBase = updO2(me, dt, running);
  if (atBase && me.o2 < 100 && !me._chMsg) { me._chMsg = 1; toast('기지에서 산소 충전 중'); } if (!atBase) me._chMsg = 0;
  updTrails(dt); updNodes(dt, T); updMeteor(dt); updChunks(dt, T); updMissiles(dt);
  // 상호작용
  nearInter = null; let bd = 1e9;
  for (const it of INTER) { const d = Math.hypot(me.pos.x - it.x, me.pos.z - it.z); if (d < it.r && d < bd) { bd = d; nearInter = it; } }
  const pr = $('#prompt');
  if (me.stun > 0 && me.stun < 50) { pr.style.display = 'block'; pr.innerHTML = `😵 산소 바닥 패널티… ${Math.ceil(me.stun)}초`; }
  else if (nearInter && !panelOpen) { pr.style.display = 'block'; pr.innerHTML = `<b>E</b>${nearInter.text()}`; }
  else pr.style.display = 'none';
}

// ---------- 시작 화면 ----------
let pickIds = shuffle(RACES.map(r => r.id)).slice(0, 2), rerolled = false;
function renderPicks() {
  $('#picks').innerHTML = pickIds.map(id => { const r = RACE[id]; return `<div class="pick" data-id="${id}"><h3><span class="sw" style="background:${hex(r.col)}"></span>${r.name}</h3><p><b>${r.abil}</b>: ${r.desc}</p></div>`; }).join('');
}
renderPicks();
let botCount = 3;
function renderBots() { $('#botBtns').innerHTML = [1, 2, 3, 4, 5].map(n => `<button class="b" data-n="${n}" aria-pressed="${n === botCount}">${n}</button>`).join(''); }
renderBots();
$('#botBtns').addEventListener('click', e => { const b = e.target.closest('[data-n]'); if (b) { botCount = +b.dataset.n; renderBots(); } });
$('#reroll').onclick = () => { if (rerolled) return; rerolled = true; pickIds = shuffle(RACES.map(r => r.id).filter(id => !pickIds.includes(id))).slice(0, 2); renderPicks(); $('#reroll').disabled = true; };
$('#picks').addEventListener('click', e => {
  const c = e.target.closest('.pick'); if (!c) return;
  startGame(c.dataset.id);
});
function startGame(raceId) {
  buildMine(); buildMerchant(); buildLab(); buildLaunch(); buildLounge(); buildSpots();
  me = makePlayer(raceId, false, 0);
  const others = shuffle(RACES.map(r => r.id).filter(id => id !== raceId)).slice(0, botCount);
  others.forEach((id, i) => makePlayer(id, true, i + 1));
  camYaw = Math.atan2(me.pos.x, me.pos.z); // 마을 중심을 보게
  $('#start').style.display = 'none'; $('#hud').style.display = '';
  started = true; paused = false; newRound(); sfx.win();
  toast(`${me.race.name}로 시작! 능력: ${me.race.abil}`, 'gold');
  setTimeout(() => toast('광산에서 슬롯을 돌려 광석을 캐 보세요 (E)'), 1500);
}
// 디버그/테스트용 훅
window.__game = { get me() { return me; }, PLAYERS, MK, CHUNKS, startGame, startMeteor, get round() { return round; }, CFG, setRoundT: v => roundT = v, openPanel };
loop();
