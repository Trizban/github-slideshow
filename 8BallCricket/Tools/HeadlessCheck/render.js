// Renders frames written by "HeadlessCheck frames <dir>" to PNG, using three.js as a stand-in renderer.
// Usage: node render.js <framesDir> <outDir> <path to three/build/three.module.js> [frame numbers...]
// Needs Playwright with Chromium. Lighting only approximates Unity's.
const fs = require('fs'), path = require('path'), http = require('http');
const { chromium } = require('playwright');
const [framesDir, outDir, three, ...wanted] = process.argv.slice(2);
const threeDir = path.dirname(path.resolve(three));
const page_ = `<body style="margin:0;overflow:hidden"><canvas id=c style="position:absolute"></canvas><div id=u></div><script type=module>
import * as T from '/three/three.module.js';
const r=new T.WebGLRenderer({canvas:document.getElementById('c'),antialias:true,preserveDrawingBuffer:true});
r.shadowMap.enabled=true;r.setPixelRatio(.5);
const geo=[new T.SphereGeometry(.5,20,14),new T.CapsuleGeometry(.5,1,6,14),new T.CylinderGeometry(.5,.5,2,24),new T.BoxGeometry(1,1,1)];
const css=c=>'rgba('+c.slice(0,3).map(v=>Math.round(v*255))+','+c[3]+')';
window.draw=f=>{
 const s=new T.Scene();s.background=new T.Color().setRGB(.53,.74,.9,T.SRGBColorSpace);
 r.setSize(f.w,f.h);
 s.add(new T.AmbientLight(0xccd6e6,1.7));const L=new T.DirectionalLight(0xfff2d6,2.4);L.position.set(-15,32,-8);
 const n=f.shot=='BallFollow'||f.shot=='Boundary'?50:16;L.target.position.set(0,0,-10);L.castShadow=true;L.shadow.mapSize.set(2048,2048);Object.assign(L.shadow.camera,{left:-n,right:n,top:n,bottom:-n,far:120});L.shadow.bias=-.0005;s.add(L,L.target);
 for(const [k,p,q,z,c] of f.p){const m=new T.Mesh(geo[k],new T.MeshLambertMaterial({color:new T.Color().setRGB(c[0],c[1],c[2],T.SRGBColorSpace)}));
  m.position.set(p[0],p[1],-p[2]);m.quaternion.set(-q[0],-q[1],q[2],q[3]);m.scale.set(...z);m.castShadow=m.receiveShadow=true;s.add(m);}
 const cam=new T.PerspectiveCamera(f.fov,f.w/f.h,.2,260);cam.position.set(f.cp[0],f.cp[1],-f.cp[2]);const q=f.cr;cam.quaternion.set(-q[0],-q[1],q[2],q[3]);
 r.render(s,cam);
 const u=document.getElementById('u');u.innerHTML='';
 for(const e of f.ui){const d=document.createElement('div'),[a,b,c,g]=e.r;
  d.style.cssText='position:absolute;left:'+a+'px;top:'+(f.h-g)+'px;width:'+(c-a)+'px;height:'+(g-b)+'px;transform-origin:'+e.pv[0]*100+'% '+(1-e.pv[1])*100+'%;transform:rotate('+-e.a+'deg);';
  if(e.t===undefined)d.style.background=css(e.c);else{d.style.cssText+='display:flex;align-items:center;white-space:pre-wrap;font:bold '+e.s+'px Liberation Sans,Arial;line-height:1.15;color:'+css(e.c)+';justify-content:'+['flex-start','center','flex-end'][e.al]+';text-align:'+['left','center','right'][e.al];d.textContent=e.t;}
  u.append(d);}
};window.ready=1</script>`;
(async () => {
  fs.mkdirSync(outDir, { recursive: true });
  const server = http.createServer((q, s) => {
    if (!q.url.startsWith('/three/')) { s.setHeader('content-type', 'text/html'); return s.end(page_); }
    s.setHeader('content-type', 'text/javascript'); s.end(fs.readFileSync(path.join(threeDir, path.basename(q.url))));
  }).listen(0);
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  const page = await browser.newPage({ viewport: { width: 1080, height: 1920 } });
  page.on('pageerror', e => console.error(e));
  await page.goto('http://localhost:' + server.address().port);
  await page.waitForFunction('window.ready');
  const files = fs.readdirSync(framesDir).filter(f => f.endsWith('.json') && (!wanted.length || wanted.includes(String(parseInt(f)))));
  for (const f of files) {
    const frame = JSON.parse(fs.readFileSync(path.join(framesDir, f)));
    await page.setViewportSize({ width: frame.w, height: frame.h });
    await page.evaluate(x => window.draw(x), frame);
    await page.screenshot({ path: path.join(outDir, f.replace('.json', '.png')) });
  }
  await browser.close(); server.close();
})();
