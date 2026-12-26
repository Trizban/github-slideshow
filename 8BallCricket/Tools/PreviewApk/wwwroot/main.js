import * as T from './three/three.module.js';
import { dotnet } from './_framework/dotnet.js';

const load = document.getElementById('load');
const fail = e => { load.style.display = 'flex'; load.style.fontSize = '16px'; load.textContent = 'Something went wrong.\n' + (e && (e.message || e)); console.error(e); };
addEventListener('error', e => fail(e.error || e.message));
addEventListener('unhandledrejection', e => fail(e.reason));

const HEADER = 9, STRIDE = 11;
const { getAssemblyExports, getConfig, runMain } = await dotnet.create();
const game = (await getAssemblyExports(getConfig().mainAssemblyName)).Preview;
await runMain(getConfig().mainAssemblyName, []);

const canvas = document.getElementById('view');
const renderer = new T.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.shadowMap.enabled = true;
const scene = new T.Scene();
const rgb = c => new T.Color().setRGB(c[0], c[1], c[2], T.SRGBColorSpace);
scene.background = rgb([0.53, 0.74, 0.9]);
scene.add(new T.AmbientLight(0xccd6e6, 1.7));
const sun = new T.DirectionalLight(0xfff2d6, 2.4);
sun.castShadow = true;
sun.shadow.mapSize.set(1024, 1024);
sun.shadow.bias = -0.0008;
Object.assign(sun.shadow.camera, { left: -9, right: 9, top: 9, bottom: -9, near: 1, far: 90 });
scene.add(sun, sun.target);
const camera = new T.PerspectiveCamera(50, 1, 0.2, 260);

// Unity order: sphere, capsule, cylinder, cube. Unity is left-handed, so Z is flipped below.
const shapes = [new T.SphereGeometry(0.5, 18, 12), new T.CapsuleGeometry(0.5, 1, 5, 12), new T.CylinderGeometry(0.5, 0.5, 2, 32), new T.BoxGeometry(1, 1, 1)];
const scale = () => Math.min(devicePixelRatio || 1, 2);
let width = 0, height = 0;
function resize() {
  width = Math.round(innerWidth * scale()); height = Math.round(innerHeight * scale());
  renderer.setPixelRatio(scale());
  renderer.setSize(innerWidth, innerHeight, false);
  camera.aspect = width / height;
}
resize();
game.Start(width, height);
addEventListener('resize', () => { resize(); game.Resize(width, height); });

const parts = JSON.parse(game.Parts());
for (let kind = 0; kind < 4; kind++) {
  const list = parts.statics.filter(p => p[0] === kind);
  if (!list.length) continue;
  const mesh = new T.InstancedMesh(shapes[kind], new T.MeshLambertMaterial(), list.length);
  const m = new T.Matrix4();
  list.forEach(([, c, p, q, s], i) => {
    m.compose(new T.Vector3(p[0], p[1], -p[2]), new T.Quaternion(-q[0], -q[1], q[2], q[3]), new T.Vector3(...s));
    mesh.setMatrixAt(i, m); mesh.setColorAt(i, rgb(c));
  });
  mesh.frustumCulled = false; mesh.receiveShadow = true;
  scene.add(mesh);
}
const movers = parts.movers.map(([kind, c]) => {
  const mesh = new T.Mesh(shapes[kind], new T.MeshLambertMaterial({ color: rgb(c) }));
  mesh.castShadow = mesh.receiveShadow = true;
  scene.add(mesh);
  return mesh;
});

const TRAIL = 14;
const trail = Array.from({ length: TRAIL }, (_, i) => {
  const mesh = new T.Mesh(shapes[0], new T.MeshBasicMaterial({ color: 0xffffff, transparent: true, depthWrite: false, opacity: 0.4 * (1 - i / TRAIL) }));
  mesh.visible = false;
  scene.add(mesh);
  return mesh;
});
let history = [];

let finger = null;
const send = (phase, e) => game.Pointer(phase, e.clientX * scale(), (innerHeight - e.clientY) * scale());
addEventListener('pointerdown', e => { if (finger === null) { finger = e.pointerId; send(0, e); } });
addEventListener('pointermove', e => { if (e.pointerId === finger) send(1, e); });
addEventListener('pointerup', e => { if (e.pointerId === finger) { finger = null; send(2, e); } });
addEventListener('pointercancel', e => { if (e.pointerId === finger) { finger = null; send(3, e); } });
addEventListener('contextmenu', e => e.preventDefault());

const ui = document.getElementById('ui');
const css = c => `rgba(${c.slice(0, 3).map(v => Math.round(v * 255))},${c[3]})`;
const boxes = [];
function drawUi(items) {
  const k = 1 / scale();
  while (boxes.length < items.length) boxes.push(ui.appendChild(document.createElement('div')));
  boxes.forEach((d, i) => {
    const e = items[i];
    d.style.display = e ? 'flex' : 'none';
    if (!e) return;
    const [x0, y0, x1, y1] = e.r, s = d.style;
    s.left = x0 * k + 'px'; s.top = (height - y1) * k + 'px';
    s.width = (x1 - x0) * k + 'px'; s.height = (y1 - y0) * k + 'px';
    s.transformOrigin = `${e.pv[0] * 100}% ${(1 - e.pv[1]) * 100}%`;
    s.transform = e.a ? `rotate(${-e.a}deg)` : '';
    const text = e.t !== undefined;
    s.background = text ? 'none' : css(e.c);
    if (d.textContent !== (e.t || '')) d.textContent = e.t || '';
    if (!text) return;
    s.color = css(e.c); s.fontSize = e.s * k + 'px';
    s.justifyContent = ['flex-start', 'center', 'flex-end'][e.al];
    s.textAlign = ['left', 'center', 'right'][e.al];
    s.textShadow = e.o ? `0 1px 3px rgba(0,0,0,${0.7 * e.c[3]})` : 'none';
  });
}

let last = performance.now();
function tick(now) {
  requestAnimationFrame(tick);
  const dt = Math.min((now - last) / 1000, 0.05);
  last = now;
  if (dt <= 0) return;
  const f = window.lastFrame = game.Frame(dt); // kept on window for test.js
  camera.position.set(f[0], f[1], -f[2]);
  camera.quaternion.set(-f[3], -f[4], f[5], f[6]);
  camera.fov = f[7];
  camera.updateProjectionMatrix();
  movers.forEach((m, n) => {
    const i = HEADER + n * STRIDE;
    m.visible = f[i] === 1;
    m.position.set(f[i + 1], f[i + 2], -f[i + 3]);
    m.quaternion.set(-f[i + 4], -f[i + 5], f[i + 6], f[i + 7]);
    m.scale.set(f[i + 8], f[i + 9], f[i + 10]);
  });

  const ball = movers[parts.ball];
  if (f[8] === 1) history.unshift(ball.position.clone()); else history = [];
  history.length = Math.min(history.length, TRAIL + 1);
  trail.forEach((m, i) => {
    m.visible = i + 1 < history.length;
    if (!m.visible) return;
    m.position.copy(history[i + 1]);
    m.scale.copy(ball.scale).multiplyScalar(0.8 * (1 - i / TRAIL));
  });

  // The sun's shadow box follows the action: the batsman, or whatever the camera is near.
  const z = Math.max(-34, Math.min(-3, camera.position.z - 5));
  sun.target.position.set(0, 0, z);
  sun.position.set(-15, 32, z + 18);
  renderer.render(scene, camera);
  const changed = game.Ui();
  if (changed) drawUi(JSON.parse(changed));
}
requestAnimationFrame(tick);
load.style.display = 'none';
