const grad=new THREE.DataTexture(new Uint8Array([70,70,70,255,160,160,160,255,255,255,255,255]),3,1,THREE.RGBAFormat);
grad.minFilter=grad.magFilter=THREE.NearestFilter;grad.generateMipmaps=false;grad.needsUpdate=true;
const toon=(c,o={})=>new THREE.MeshToonMaterial(Object.assign({color:c,gradientMap:grad},o));
const OUT=new THREE.MeshBasicMaterial({color:0x1a1426,side:THREE.BackSide});
const rim=c=>new THREE.MeshBasicMaterial({color:c,side:THREE.BackSide});
function part(geo,mat,ol=0.06){
  const g=new THREE.Group(),m=new THREE.Mesh(geo,mat);g.add(m);
  if(ol){geo.computeBoundingSphere();const r=geo.boundingSphere.radius||1;const o=new THREE.Mesh(geo,OUT);o.scale.setScalar(1+ol*0.4/r);g.add(o);}
  return g;
}
const S=(r,w=32,h=24)=>new THREE.SphereGeometry(r,w,h);
const WHITE=toon(0xffffff),BLACK=new THREE.MeshBasicMaterial({color:0x14101e}),SHINE=new THREE.MeshBasicMaterial({color:0xffffff});
function eye(size,slit){
  const g=new THREE.Group();
  g.add(part(S(size),WHITE,0.05));
  const p=new THREE.Mesh(S(size*0.58),BLACK);p.position.z=size*0.55;if(slit)p.scale.x=0.38;g.add(p);
  const h=new THREE.Mesh(S(size*0.18,12,8),SHINE);h.position.set(size*0.22,size*0.25,size*0.98);g.add(h);
  return g;
}
function eyes(parent,y,z,spread,size){
  const arr=[];for(const s of [-1,1]){const e=eye(size);e.position.set(s*spread,y,z);parent.add(e);arr.push(e);}return arr;
}
const shadowMat=new THREE.MeshBasicMaterial({color:0x2a0f2a,transparent:true,opacity:0.35,depthWrite:false});

// ---------- characters ----------
const B={};
B.rock=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const geo=new THREE.IcosahedronGeometry(0.78,0);
  const b=part(geo,toon(0x8f8478,),0.05);b.scale.set(1.05,0.85,1);b.position.y=0.66;b.rotation.y=0.3;body.add(b);
  const cm=toon(0x5ff0ff,{emissive:0x1a8a9a});
  [[0,1.32,-0.05,0,0.0,1],[0.28,1.2,0.05,0.3,-0.5,0.7],[-0.26,1.22,-0.12,-0.2,0.5,0.8]].forEach(([x,y,z,rx,rz,s])=>{const c=part(new THREE.OctahedronGeometry(0.16,0),cm,0.05);c.scale.set(s,s*2.1,s);c.position.set(x,y,z);c.rotation.set(rx,0,rz);body.add(c);});
  const ey=eyes(body,0.74,0.6,0.22,0.13);
  return {root,body,ey,update(t,k){const p=(t*0.55+k)%1;let y=0,sq=1;if(p<0.28){y=Math.sin(p/0.28*Math.PI)*0.28;sq=1+y*0.25;}else if(p<0.38){sq=1-Math.sin((p-0.28)/0.1*Math.PI)*0.16;}else sq=1+Math.sin(t*2)*0.012;body.position.y=y;body.scale.set(1/Math.sqrt(sq),sq,1/Math.sqrt(sq));return y;}};
};
B.jelly=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const geo=S(0.8,48,32);const pos=geo.attributes.position;
  for(let i=0;i<pos.count;i++){let y=pos.getY(i);if(y<-0.25){const f=1+(-0.25-y)*0.9;pos.setX(i,pos.getX(i)*f);pos.setZ(i,pos.getZ(i)*f);pos.setY(i,-0.25+(y+0.25)*0.35);}}
  geo.computeVertexNormals();
  const core=new THREE.Mesh(new THREE.OctahedronGeometry(0.2,0),toon(0xffe45c,{emissive:0x8a6a00}));core.position.set(0.05,0.42,-0.05);body.add(core);
  const b=new THREE.Group();b.add(new THREE.Mesh(geo,toon(0x6ee36a,{transparent:true,opacity:0.72,emissive:0x0c3a10})));const jr=new THREE.Mesh(geo,rim(0x1f6a2a));jr.scale.setScalar(1.03);b.add(jr);b.position.y=0.42;body.add(b);
  const ey=eyes(body,0.78,0.6,0.24,0.14);
  const hi=new THREE.Mesh(S(0.09,12,8),SHINE);hi.scale.set(1,1.6,0.5);hi.position.set(-0.45,1.0,0.35);body.add(hi);
  return {root,body,ey,update(t,k){const s=Math.sin(t*3.2+k*6);const sq=1+s*0.09;body.scale.set(1/Math.sqrt(sq)*(1+Math.sin(t*5.3+k)*0.015),sq,1/Math.sqrt(sq));core.rotation.y=t;core.position.y=0.42+Math.sin(t*1.7)*0.06;return 0;}};
};
B.robot=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const bm=toon(0xf07a1a);
  const geo=new THREE.BoxGeometry(1.1,0.95,0.9,4,4,4);const p=geo.attributes.position,v=new THREE.Vector3();
  for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i);const c=new THREE.Vector3(Math.max(-0.37,Math.min(0.37,v.x)),Math.max(-0.29,Math.min(0.29,v.y)),Math.max(-0.27,Math.min(0.27,v.z)));const d=v.clone().sub(c);if(d.length()>0)d.setLength(0.18);v.copy(c.add(d));p.setXYZ(i,v.x,v.y,v.z);}
  geo.computeVertexNormals();
  const b=part(geo,bm,0.05);b.position.y=0.85;body.add(b);
  const scr=part(new THREE.BoxGeometry(0.78,0.5,0.06),toon(0x1d2433),0.03);scr.position.set(0,0.9,0.44);body.add(scr);
  const em=new THREE.MeshBasicMaterial({color:0x7ff9ff});const ey=[];
  for(const s of [-1,1]){const e=new THREE.Mesh(S(0.08,16,12),em);e.scale.set(1,1.5,0.4);e.position.set(s*0.17,0.92,0.48);body.add(e);ey.push(e);}
  const mouth=new THREE.Mesh(new THREE.TorusGeometry(0.06,0.015,6,16,Math.PI),em);mouth.rotation.z=Math.PI;mouth.position.set(0,0.78,0.48);body.add(mouth);
  for(const s of [-1,1]){const bolt=part(new THREE.CylinderGeometry(0.1,0.1,0.12,16),toon(0xc9ccd6),0.04);bolt.rotation.z=Math.PI/2;bolt.position.set(s*0.6,0.85,0);body.add(bolt);}
  const ant=new THREE.Group();ant.position.set(0.18,1.32,0);body.add(ant);
  const stick=part(new THREE.CylinderGeometry(0.025,0.025,0.32,8),toon(0x6b6f7d),0.03);stick.position.y=0.16;ant.add(stick);
  const bulbM=toon(0xff4d6d,{emissive:0xff1040});const bulb=part(S(0.08),bulbM,0.04);bulb.position.y=0.36;ant.add(bulb);
  const ring=new THREE.Mesh(new THREE.TorusGeometry(0.34,0.06,10,32),new THREE.MeshBasicMaterial({color:0x7ff9ff,transparent:true,opacity:0.8}));ring.rotation.x=Math.PI/2;ring.position.y=0.2;body.add(ring);
  return {root,body,ey,update(t,k){const y=0.12+Math.sin(t*2.2+k)*0.06;body.position.y=y;body.rotation.z=Math.sin(t*1.6+k)*0.12;ant.rotation.z=Math.sin(t*3.1+k)*0.3;bulbM.emissiveIntensity=(Math.sin(t*6)>0)?1:0.15;ring.material.opacity=0.5+Math.sin(t*5)*0.3;return y;}};
};
B.shroom=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const pts=[[0,0],[0.4,0],[0.5,0.18],[0.52,0.45],[0.45,0.75],[0.32,0.9],[0,0.92]].map(([x,y])=>new THREE.Vector2(x,y));
  const stem=part(new THREE.LatheGeometry(pts,32),toon(0xf3e3c3),0.05);body.add(stem);
  const cap=new THREE.Group();cap.position.y=0.86;body.add(cap);
  const cg=new THREE.SphereGeometry(0.8,40,20,0,Math.PI*2,0,Math.PI/2);
  const c=part(cg,toon(0xe8505b,{side:THREE.DoubleSide}),0.05);c.scale.set(1,0.72,1);cap.add(c);
  const gill=new THREE.Mesh(new THREE.CircleGeometry(0.8,40),toon(0xb8636a,{side:THREE.DoubleSide}));gill.rotation.x=Math.PI/2;cap.add(gill);
  const sm=toon(0xfff3d6);
  const spotG=new THREE.Group();spotG.scale.y=0.72;cap.add(spotG);
  [[0,0,0.22],[0.9,0.85,0.2],[2.1,1.0,0.2],[3.3,0.9,0.17],[4.4,0.8,0.2],[5.4,1.05,0.17],[1.5,1.25,0.13],[3.9,1.25,0.13]].forEach(([a,phi,r])=>{
    const sp=new THREE.Mesh(S(r,16,10),sm);const n=new THREE.Vector3(Math.sin(phi)*Math.cos(a),Math.cos(phi),Math.sin(phi)*Math.sin(a));
    sp.position.copy(n).multiplyScalar(0.79);sp.quaternion.setFromUnitVectors(new THREE.Vector3(0,0,1),n);sp.scale.z=0.2;spotG.add(sp);});
  const ey=eyes(body,0.48,0.47,0.19,0.12);
  const spores=[];const spm=new THREE.MeshBasicMaterial({color:0xfff6a8,transparent:true});
  for(let i=0;i<8;i++){const s=new THREE.Mesh(S(0.045,8,6),spm.clone());s.userData={o:i/8,a:i*2.4};body.add(s);spores.push(s);}
  return {root,body,ey,update(t,k){body.rotation.z=Math.sin(t*1.8+k)*0.08;cap.rotation.z=Math.sin(t*1.8+k-0.6)*0.06;const hop=Math.max(0,Math.sin(t*2.4+k))**8*0.12;body.position.y=hop;
    spores.forEach(s=>{const p=(t*0.35+s.userData.o)%1;s.position.set(Math.cos(s.userData.a)*(0.3+p*0.5),1.25+p*0.9,Math.sin(s.userData.a)*(0.3+p*0.5));s.material.opacity=Math.sin(p*Math.PI)*0.9;});return hop;}};
};
B.shell=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const soft=new THREE.Group();body.add(soft);
  const sb=part(S(0.5),toon(0x8fd8ff),0.05);sb.scale.set(1.05,0.95,1.1);sb.position.set(0,0.5,0.2);soft.add(sb);
  const ey=eyes(soft,0.62,0.66,0.19,0.13);
  const blush=toon(0xff9fb8);for(const x of [-1,1]){const c=new THREE.Mesh(S(0.06,12,8),blush);c.scale.set(1.3,0.7,0.4);c.position.set(x*0.33,0.46,0.7);soft.add(c);}
  const shell=new THREE.Group();shell.position.set(0,0.62,-0.32);body.add(shell);
  const cA=toon(0xff8fa3),cB=toon(0xfff0dc);let tip;
  for(let i=0;i<6;i++){const r=0.62*Math.pow(0.74,i),a=i*1.25;const m=part(S(r,28,20),i%2?cB:cA,0.05);m.position.set(Math.cos(a)*0.18*(1-i/7),i*0.27-(i?0.05:0),-0.1+Math.sin(a)*0.18*(1-i/7)-i*0.03);shell.add(m);tip=m.position;}
  const coin=part(new THREE.CylinderGeometry(0.11,0.11,0.035,24),toon(0xffd84a,{emissive:0x553300}),0.04);coin.rotation.x=Math.PI/2;coin.position.set(tip.x,tip.y+0.22,tip.z);shell.add(coin);
  return {root,body,ey,update(t,k){const p=Math.sin(t*1.3+k);soft.position.z=p>0?p*0.08:p*0.18;soft.scale.setScalar(1+Math.min(0,p)*0.08);body.rotation.z=Math.sin(t*1.7+k)*0.05;coin.rotation.z=t*2.5;coin.position.y=tip.y+0.22+Math.sin(t*3)*0.04;const hop=Math.max(0,Math.sin(t*1.9+k))**10*0.08;body.position.y=hop;return hop;}};
};
B.fluff=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const m=toon(0xffd76a),puffs=[];
  const core=part(S(0.6),m,0.0);core.position.y=0.72;body.add(core);
  const N=22;for(let i=0;i<N;i++){const y=1-2*(i+0.5)/N,r=Math.sqrt(1-y*y),a=i*2.399;const n=new THREE.Vector3(Math.cos(a)*r,y,Math.sin(a)*r);if(n.z>0.55&&Math.abs(n.y)<0.5)continue;
    const p=part(S(0.27,20,14),m,0.06);p.position.copy(n).multiplyScalar(0.55).add(new THREE.Vector3(0,0.72,0));p.userData.b=p.position.clone();p.userData.ph=i;body.add(p);puffs.push(p);}
  const face=part(S(0.5),toon(0xffe9a8),0.03);face.scale.set(1,0.85,0.45);face.position.set(0,0.7,0.42);body.add(face);
  const ey=eyes(body,0.76,0.64,0.18,0.12);
  const ants=[];for(const s of [-1,1]){const g=new THREE.Group();g.position.set(s*0.22,1.25,0.05);g.rotation.z=-s*0.35;body.add(g);const st=part(new THREE.CylinderGeometry(0.02,0.02,0.32,8),toon(0x8a6a2a),0.03);st.position.y=0.16;g.add(st);const tipm=part(new THREE.OctahedronGeometry(0.09,0),toon(0xfff27a,{emissive:0x8a7000}),0.04);tipm.position.y=0.36;g.add(tipm);ants.push(g);}
  return {root,body,ey,update(t,k){const p=(t*0.9+k)%1;let y=0,sq=1;if(p<0.45){y=Math.sin(p/0.45*Math.PI)*0.45;sq=1+Math.sin(p/0.45*Math.PI)*0.1;}else if(p<0.58){sq=1-Math.sin((p-0.45)/0.13*Math.PI)*0.18;}
    body.position.y=y;body.scale.set(1/Math.sqrt(sq),sq,1/Math.sqrt(sq));puffs.forEach(q=>{const w=1+Math.sin(t*6+q.userData.ph)*0.03;q.position.copy(q.userData.b);q.scale.setScalar(w);});ants.forEach((g,j)=>g.rotation.x=Math.sin(t*5+j)*0.2);return y;}};
};
B.star=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const sh=new THREE.Shape();for(let i=0;i<10;i++){const a=Math.PI/2+i*Math.PI/5,r=i%2?0.42:0.78;const x=Math.cos(a)*r,y=Math.sin(a)*r;i?sh.lineTo(x,y):sh.moveTo(x,y);}
  const geo=new THREE.ExtrudeGeometry(sh,{depth:0.22,bevelEnabled:true,bevelThickness:0.16,bevelSize:0.14,bevelSegments:5,curveSegments:4});geo.center();geo.computeVertexNormals();
  const st=part(geo,toon(0xffc93c,{emissive:0x4a2a00}),0.05);st.position.y=0.86;body.add(st);
  const ey=eyes(body,0.9,0.3,0.15,0.11);
  const mouth=new THREE.Mesh(new THREE.TorusGeometry(0.06,0.015,6,16,Math.PI),BLACK);mouth.rotation.z=Math.PI;mouth.position.set(0,0.76,0.29);body.add(mouth);
  const blush=toon(0xff8a5a);for(const x of [-1,1]){const c=new THREE.Mesh(S(0.05,12,8),blush);c.scale.set(1.4,0.7,0.3);c.position.set(x*0.27,0.8,0.29);body.add(c);}
  const orb=new THREE.Group();orb.position.y=0.86;root.add(orb);const cm=toon(0xfff1a0,{emissive:0x6a5a00});
  for(let i=0;i<3;i++){const c=new THREE.Mesh(new THREE.CylinderGeometry(0.07,0.07,0.02,16),cm);c.userData.a=i*Math.PI*2/3;orb.add(c);}
  return {root,body,ey,update(t,k){body.rotation.z=Math.sin(t*1.6+k)*0.14;const sp=(t*0.25+k)%1;body.rotation.y=sp>0.85?(sp-0.85)/0.15*Math.PI*2:0;const hop=Math.abs(Math.sin(t*1.6+k))*0.06;body.position.y=hop;
    orb.children.forEach(c=>{const a=c.userData.a+t*1.4;c.position.set(Math.cos(a)*0.95,Math.sin(a*2)*0.15,Math.sin(a)*0.5);c.rotation.set(t*3,0,t*2);});return hop;}};
};
B.cactus=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const pts=[];for(let i=0;i<=8;i++){const a=i/8*Math.PI/2;pts.push(new THREE.Vector2(0.48+Math.sin(a)*0.04-(1-Math.cos(a))*0.0,a*0));}
  const prof=[[0,0],[0.4,0],[0.5,0.12],[0.52,0.4],[0.52,0.8],[0.48,1.05],[0.36,1.22],[0.18,1.3],[0,1.32]].map(([x,y])=>new THREE.Vector2(x,y));
  const geo=new THREE.LatheGeometry(prof,10);geo.computeVertexNormals();
  const b=part(geo,toon(0x5cb85c),0.05);body.add(b);
  const rib=toon(0x3f9a45);for(let i=0;i<10;i++){const a=i/10*Math.PI*2+Math.PI/10;const r=new THREE.Mesh(new THREE.CylinderGeometry(0.035,0.035,0.95,6),rib);r.position.set(Math.sin(a)*0.5,0.62,Math.cos(a)*0.5);if(Math.abs(Math.sin(a))<0.45&&Math.cos(a)>0)continue;body.add(r);}
  const sp=toon(0xfff6d8);for(let i=0;i<26;i++){const a=i*2.399,y=0.2+((i*0.37)%1)*0.95;if(Math.cos(a)>0.75&&y>0.45&&y<0.95)continue;const c=new THREE.Mesh(new THREE.ConeGeometry(0.02,0.1,5),sp);const n=new THREE.Vector3(Math.sin(a),0,Math.cos(a));c.position.copy(n).multiplyScalar(0.53).setY(y);c.quaternion.setFromUnitVectors(new THREE.Vector3(0,1,0),n);body.add(c);}
  const flower=new THREE.Group();flower.position.set(0.08,1.32,0);flower.rotation.z=-0.2;body.add(flower);
  const pm=toon(0xff7eb6);for(let i=0;i<5;i++){const a=i/5*Math.PI*2;const p=part(S(0.11,14,10),pm,0.04);p.scale.set(1,0.45,0.7);p.position.set(Math.cos(a)*0.12,0.04,Math.sin(a)*0.12);p.rotation.y=-a;flower.add(p);}
  const fc=part(S(0.07,12,8),toon(0xffe45c),0.04);fc.position.y=0.08;flower.add(fc);
  const ey=eyes(body,0.78,0.5,0.18,0.12);
  return {root,body,ey,update(t,k){flower.rotation.z=-0.2+Math.sin(t*2.3+k)*0.15;flower.rotation.y=t*0.5;const sh=((t+k*3)%4)<0.35;body.rotation.z=sh?Math.sin(t*60)*0.04:Math.sin(t*1.2+k)*0.04;const hop=Math.max(0,Math.sin(t*1.7+k))**12*0.08;body.position.y=hop;return hop;}};
};
B.flame=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const base=part(new THREE.CylinderGeometry(0.42,0.5,0.22,9),toon(0x3a3340),0.05);base.position.y=0.11;root.add(base);
  const glowM=new THREE.MeshBasicMaterial({color:0xff6a1a});for(let i=0;i<5;i++){const e=new THREE.Mesh(S(0.05,8,6),glowM);const a=i*1.3;e.position.set(Math.cos(a)*0.36,0.2,Math.sin(a)*0.36);root.add(e);}
  const prof=[];for(let i=0;i<=16;i++){const u=i/16;const y=u*1.25;const r=Math.sin(Math.min(1,u*1.6)*Math.PI*0.5)*0.48*(1-Math.pow(u,1.6))+0.0;prof.push(new THREE.Vector2(Math.max(0.001,r),y));}
  prof[0]=new THREE.Vector2(0,0);
  const geo=new THREE.LatheGeometry(prof,32);
  const fl=new THREE.Group();fl.position.y=0.18;body.add(fl);
  const outer=part(geo,toon(0xff7a2e,{emissive:0x8a2000}),0.04);fl.add(outer);
  const inner=new THREE.Mesh(geo,new THREE.MeshBasicMaterial({color:0xffe066}));inner.scale.set(0.55,0.6,0.55);inner.position.set(0,0.02,0.1);fl.add(inner);
  const ey=eyes(fl,0.42,0.38,0.15,0.11);
  const sparks=[];const sm=new THREE.MeshBasicMaterial({color:0xffc04d,transparent:true});
  for(let i=0;i<6;i++){const s=new THREE.Mesh(S(0.035,8,6),sm.clone());s.userData={o:i/6,a:i*2.1};root.add(s);sparks.push(s);}
  return {root,body,ey,update(t,k){const f=Math.sin(t*9+k)*0.04+Math.sin(t*13.7)*0.03;fl.scale.set(1-f*0.6,1+f,1-f*0.6);fl.rotation.z=Math.sin(t*3.1+k)*0.08;inner.position.x=Math.sin(t*7)*0.02;
    sparks.forEach(s=>{const p=(t*0.6+s.userData.o)%1;s.position.set(Math.cos(s.userData.a)*0.25+Math.sin(p*9)*0.05,1.2+p*0.9,Math.sin(s.userData.a)*0.25);s.material.opacity=1-p;});return 0;}};
};
B.planet=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const ball=new THREE.Group();ball.position.y=0.9;body.add(ball);
  ball.add(part(S(0.58,40,28),toon(0x5b7cfa),0.05));
  const bandM=toon(0x8fb0ff);[[0.28,0.08],[-0.2,0.06]].forEach(([y,h])=>{const r=Math.sqrt(0.58**2-y**2)+0.005;const band=new THREE.Mesh(new THREE.CylinderGeometry(r,r,h,40,1,true),bandM);band.position.y=y;ball.add(band);});
  const crater=toon(0x4a63d6);[[0.6,-0.3,1],[2.5,0.1,0.8],[4,-0.35,0.7]].forEach(([a,y,s])=>{const c=new THREE.Mesh(S(0.08*s,12,8),crater);const n=new THREE.Vector3(Math.sin(a),y,Math.cos(a)).normalize();c.position.copy(n).multiplyScalar(0.56);c.quaternion.setFromUnitVectors(new THREE.Vector3(0,0,1),n);c.scale.z=0.3;ball.add(c);});
  const ringG=new THREE.Group();ringG.rotation.set(1.25,0,0.3);ball.add(ringG);
  const ring=new THREE.Mesh(new THREE.TorusGeometry(0.88,0.07,8,64),toon(0xffd36b));ring.scale.z=0.35;ringG.add(ring);
  const ringO=new THREE.Mesh(new THREE.TorusGeometry(0.88,0.07,8,64),OUT);ringO.scale.set(1.0,1.0,0.35*1.4);ringO.scale.multiplyScalar(1.02);ringG.add(ringO);
  const ey=eyes(ball,0.05,0.52,0.18,0.12);
  const moon=part(S(0.12,16,12),toon(0xd9d4e8),0.04);body.add(moon);
  return {root,body,ey,update(t,k){const y=0.12+Math.sin(t*1.3+k)*0.08;body.position.y=y;ringG.rotation.z=0.3+Math.sin(t*0.9)*0.08;const a=t*1.2+k;moon.position.set(Math.cos(a)*1.05,0.9+Math.sin(a*0.7)*0.25,Math.sin(a)*1.05);return y;}};
};
B.owl=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const bm=toon(0xa0714f);
  const b=part(S(0.66),bm,0.05);b.scale.set(1,1.12,0.92);b.position.y=0.74;body.add(b);
  const head=new THREE.Group();head.position.y=0.95;body.add(head);
  const face=new THREE.Mesh(S(0.5),toon(0xf2dcc0));face.scale.set(1.08,0.72,0.42);face.position.set(0,0.0,0.43);head.add(face);
  const ey=[];for(const s of [-1,1]){const e=eye(0.17);e.position.set(s*0.23,0.03,0.58);head.add(e);ey.push(e);const ring=new THREE.Mesh(new THREE.TorusGeometry(0.19,0.03,8,24),toon(0x7a5236));ring.position.set(s*0.23,0.03,0.6);head.add(ring);}
  const beak=part(new THREE.ConeGeometry(0.06,0.14,4),toon(0xffb347),0.04);beak.rotation.x=Math.PI;beak.position.set(0,-0.14,0.68);head.add(beak);
  for(const s of [-1,1]){const t=part(new THREE.ConeGeometry(0.1,0.3,6),bm,0.05);t.position.set(s*0.4,0.48,0);t.rotation.z=-s*0.4;head.add(t);}
  const vm=toon(0x7a5236);[[0,0.5],[-0.16,0.42],[0.16,0.42],[-0.08,0.3],[0.08,0.3]].forEach(([x,y])=>{const v=new THREE.Mesh(new THREE.TorusGeometry(0.05,0.015,4,8,Math.PI),vm);v.rotation.z=Math.PI;v.position.set(x,y,0.6);body.add(v);});
  for(const s of [-1,1]){const w=new THREE.Mesh(S(0.3,16,12),toon(0x8a5d3e));w.scale.set(0.35,0.8,0.7);w.position.set(s*0.6,0.65,-0.05);body.add(w);}
  return {root,body,ey,head,update(t,k){const p=(t*0.3+k)%1;head.rotation.z=p<0.15?Math.sin(p/0.15*Math.PI)*0.3:0;head.rotation.y=Math.sin(t*0.6+k)*0.12;const hop=Math.max(0,Math.sin(t*1.5+k))**14*0.08;body.position.y=hop;return hop;}};
};
B.ghost=()=>{
  const root=new THREE.Group(),body=new THREE.Group();root.add(body);
  const pts=[];for(let i=0;i<=10;i++){const a=i/10*Math.PI/2;pts.push(new THREE.Vector2(Math.sin(a)*0.62,0.55+Math.cos(a)*0.55));}
  pts.reverse();pts.unshift(new THREE.Vector2(0.66,-0.2),new THREE.Vector2(0.64,0.1));
  const geo=new THREE.LatheGeometry(pts,48);const p=geo.attributes.position;
  for(let i=0;i<p.count;i++){const y=p.getY(i);if(y<0.15){const a=Math.atan2(p.getZ(i),p.getX(i));p.setY(i,y+Math.sin(a*7)*0.08*((0.15-y)/0.35));}}
  geo.computeVertexNormals();
  const m=toon(0xb9a6ff,{transparent:true,opacity:0.8,emissive:0x2a1d70});
  const b=new THREE.Mesh(geo,m);body.add(b);
  const inner=new THREE.Mesh(geo,new THREE.MeshBasicMaterial({color:0x6a55c8,side:THREE.BackSide}));body.add(inner);const ol=new THREE.Mesh(geo,rim(0x3a2a7a));ol.scale.setScalar(1.035);body.add(ol);
  const e=eye(0.22);e.position.set(0,0.62,0.52);body.add(e);
  const orbs=[];for(const s of [-1,1]){const o=part(S(0.08),toon(0x9cf7ff,{emissive:0x2a9aaa}),0.04);body.add(o);orbs.push([o,s]);}
  return {root,body,ey:[e],update(t,k){const y=0.45+Math.sin(t*1.5+k)*0.15;body.position.y=y;body.rotation.y=Math.sin(t*0.8+k)*0.15;body.rotation.z=Math.sin(t*1.2+k)*0.06;
    orbs.forEach(([o,s])=>o.position.set(s*0.42+Math.sin(t*2+s)*0.04,1.3+Math.sin(t*2.5+s)*0.08,0));return y;},float:true};
};

