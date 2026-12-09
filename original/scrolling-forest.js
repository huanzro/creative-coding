/* ARTISTIC RATIONALE
 * A fixed central light journeys through a moving world. Three AI-assisted wide
 * plates carry organic detail; independent scroll speeds, drifting light shafts,
 * fog, river shimmer and responding flowers make the passage tangible. Mirrored
 * tile pairs join identical image edges for continuous travel without blank resets.
 * This is an authored background study, not sensor-driven gameplay.
 */
'use strict';
(() => {
 const W=1672,H=941,canvas=document.querySelector('#forest'),ctx=canvas.getContext('2d',{alpha:false});
 const ui=s=>document.querySelector(s),images={};
 const state={time:0,speed:1,playing:!matchMedia('(prefers-reduced-motion: reduce)').matches,wakeMode:'auto',hero:true,ready:false};
 const smooth=(a,b,x)=>{const q=Math.max(0,Math.min(1,(x-a)/(b-a)));return q*q*(3-2*q);};
 const mod=(x,n)=>((x%n)+n)%n;
 let last=0,wake=0,lastUI=-1;
 const gestureWaves=[];
 addEventListener('message',event=>{
  if(window.parent===window||event.source!==window.parent)return;
  if(event.data?.type!=='echoes-gesture'||!['resonance','gather','dash','shield'].includes(event.data?.action))return;
  gestureWaves.push({stamp:performance.now()/1000,action:event.data.action});if(gestureWaves.length>6)gestureWaves.shift();
 });
 function drawGestureWaves(){
  const now=performance.now()/1000;ctx.save();ctx.globalCompositeOperation='screen';
  for(const effect of gestureWaves){const age=now-effect.stamp;if(age<0||age>3.5)continue;
   if(effect.action==='gather'){
    const progress=Math.min(1,age/2.6),fade=Math.sin(progress*Math.PI);
    for(let i=0;i<32;i++){const angle=i*2.4+age*.2,radius=(1-progress)*(150+i%6*35),x=W/2+Math.cos(angle)*radius,y=H/2+Math.sin(angle)*radius;glow(x,y,6,'241,204,132',fade*.65);}glow(W/2,H/2,55,'247,215,151',Math.sin(age/3.5*Math.PI)*.3);continue;
   }
   if(effect.action==='shield'){
    const fade=Math.sin(age/3.5*Math.PI);ctx.strokeStyle=`rgba(141,228,222,${fade*.6})`;ctx.lineWidth=1.8;ctx.beginPath();for(let i=0;i<=6;i++){const angle=i*Math.PI/3-Math.PI/2,x=W/2+Math.cos(angle)*68,y=H/2+Math.sin(angle)*68;i?ctx.lineTo(x,y):ctx.moveTo(x,y);}ctx.stroke();glow(W/2,H/2,85,'121,217,213',fade*.2);continue;
   }
   if(effect.action==='dash'){
    const fade=Math.sin(age/3.5*Math.PI);ctx.strokeStyle=`rgba(182,172,252,${fade*.45})`;ctx.lineWidth=1.2;for(let i=0;i<10;i++){const x=W/2-20-i*22,y=H/2+Math.sin(i*2.3)*32;ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(x-70*fade,y);ctx.stroke();}glow(W/2,H/2,85,'196,177,248',fade*.2);continue;
   }
   const a=(1-age/3.5)*.55,r=12+age*145;
   ctx.strokeStyle=`rgba(143,203,255,${a})`;ctx.lineWidth=2;ctx.beginPath();ctx.arc(W/2,H/2,r,0,Math.PI*2);ctx.stroke();
   glow(W/2,H/2,95+age*50,'132,193,248',a*.2);
   for(let i=0;i<14;i++){const angle=i*Math.PI*2/14,x=W/2+Math.cos(angle)*r,y=H/2+Math.sin(angle)*r;glow(x,y,8,'186,221,255',a*.6);}
  }ctx.restore();
 }
 function resize(){const d=Math.min(devicePixelRatio||1,2);canvas.width=Math.round(innerWidth*d);canvas.height=Math.round(innerHeight*d);}
 addEventListener('resize',resize);resize();
 function glow(x,y,r,color,a){const g=ctx.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,`rgba(${color},${a})`);g.addColorStop(.25,`rgba(${color},${a*.45})`);g.addColorStop(1,`rgba(${color},0)`);ctx.fillStyle=g;ctx.fillRect(x-r,y-r,r*2,r*2);}
 function tiles(key,speed,height,y,phase=0,alpha=1,visit){
  const img=images[key],width=height*img.width/img.height,offset=state.time*speed+phase;
  ctx.save();ctx.globalAlpha=alpha;
  for(let i=Math.floor(offset/width)-1;i<=Math.floor((offset+W)/width)+1;i++){
   const x=i*width-offset,flip=mod(i,2)===1;
   ctx.save();ctx.translate(x+(flip?width:0),y);if(flip)ctx.scale(-1,1);ctx.drawImage(img,0,0,width,height);ctx.restore();
   if(visit)visit(x,width,flip);
  }ctx.restore();
 }
 function shafts(t){
  ctx.save();ctx.globalCompositeOperation='screen';
  for(let i=0;i<5;i++){
   const x=mod(i*570-t*23,2850)-350;ctx.save();ctx.translate(x,-140);ctx.rotate(.36);
   const g=ctx.createLinearGradient(-70,0,95,0);g.addColorStop(0,'rgba(119,205,211,0)');g.addColorStop(.45,`rgba(119,205,211,${(.018+wake*.075)*(1+.18*Math.sin(t*.17+i))})`);g.addColorStop(1,'rgba(119,205,211,0)');ctx.fillStyle=g;ctx.fillRect(-70,0,165,1250);ctx.restore();
  }glow(mod(1520-t*12,2800)-200,400,540,'106,185,193',wake*.12);ctx.restore();
 }
 function mist(t,front=false){
  ctx.save();ctx.globalCompositeOperation='screen';
  for(let i=0;i<7;i++){const x=mod(i*393-t*(front?45:17),2751)-420,y=(front?790:660)+Math.sin(t*.09+i)*38;ctx.save();ctx.translate(x,y);ctx.scale(1,.21);glow(0,0,440,front?'99,156,159':'88,157,178',(front?.042:.062)*(1+wake*.4));ctx.restore();}ctx.restore();
 }
 const blooms=[[190,425],[500,540],[790,588],[1470,588],[1820,548],[2080,475]];
 function foreground(t){
  tiles('front',69,H*1.035,-H*.035,240,1,(x,width,flip)=>{
   if(wake<=0)return;ctx.save();ctx.globalCompositeOperation='screen';const scale=width/images.front.width;
   for(const [px,py] of blooms){const bx=x+(flip?width-px*scale:px*scale),by=-H*.035+py*scale;if(bx< -130||bx>W+130)continue;const passed=1-smooth(W*.5-240,W*.5+200,bx),a=wake*(.12+passed*.30);glow(bx,by,65,'247,185,86',a);glow(bx,by,10,'255,223,153',a*.8);}ctx.restore();
  });
 }
 function smallLife(t){
  ctx.save();ctx.globalCompositeOperation='screen';
  for(let i=0;i<65;i++){const x=mod(i*157.7-t*(12+i%4*7),W+180)-90,y=140+mod(i*91.3,640)+Math.sin(t*.3+i)*15,a=(.08+wake*.19)*(.6+.4*Math.sin(t*.65+i)**2);glow(x,y,5,'231,209,146',a);ctx.fillStyle=`rgba(246,225,168,${a})`;ctx.fillRect(x,y,1.1,1.1);}
  for(let i=0;i<12;i++){const a=smooth(.12+i*.025,.55+i*.025,wake);if(!a)continue;const x=mod(i*213-t*36,2300)-160,y=590+Math.sin(t*.22+i*2)*65+i%3*30,f=.2+.8*Math.abs(Math.sin(t*3.8+i));ctx.fillStyle=`rgba(184,192,146,${a*.42})`;for(const side of [-1,1]){ctx.beginPath();ctx.ellipse(x+side*2*f,y,2.8*f,4,side*.3,0,Math.PI*2);ctx.fill();}}ctx.restore();
 }
 function hero(t){
  if(!state.hero)return;const x=W/2,y=H/2;ctx.save();ctx.globalCompositeOperation='screen';
  for(let i=1;i<35;i++)glow(x-i*7,y+Math.sin(t*.7-i/7)*4,2.7,'229,211,147',.14*(1-i/35));
  glow(x,y,58,'215,235,202',.20);ctx.translate(x,y);ctx.fillStyle='rgba(219,237,208,.88)';ctx.beginPath();ctx.ellipse(0,-5,8,10,0,0,Math.PI*2);ctx.fill();
  ctx.beginPath();ctx.moveTo(-6,2);ctx.bezierCurveTo(-10,10,-8,17,-12,23);ctx.quadraticCurveTo(0,18,10,23);ctx.bezierCurveTo(8,13,10,7,5,2);ctx.fill();
  for(const side of [-1,1]){ctx.beginPath();ctx.moveTo(side*3,-12);ctx.quadraticCurveTo(side*13,-24,side*12,-11);ctx.quadraticCurveTo(side*9,-6,side*3,-12);ctx.fill();}
  ctx.strokeStyle='rgba(220,237,210,.75)';ctx.lineWidth=1.8;ctx.lineCap='round';for(const side of [-1,1]){ctx.beginPath();ctx.moveTo(side*6,7);ctx.quadraticCurveTo(side*12,8+Math.sin(t*.8)*2,side*15,4);ctx.stroke();}
  ctx.globalCompositeOperation='source-over';ctx.fillStyle='#456365';for(const dx of [-2.7,2.7]){ctx.beginPath();ctx.ellipse(dx,-5,.9,1.5,0,0,Math.PI*2);ctx.fill();}ctx.restore();
 }
 function render(){
  const t=state.time;wake=state.wakeMode==='sleep'?0:state.wakeMode==='awake'?1:smooth(6,34,t);
  ctx.setTransform(1,0,0,1,0,0);ctx.fillStyle='#030910';ctx.fillRect(0,0,canvas.width,canvas.height);
  const scale=Math.min(canvas.width/W,canvas.height/H);ctx.save();ctx.translate((canvas.width-W*scale)/2,(canvas.height-H*scale)/2);ctx.scale(scale,scale);ctx.beginPath();ctx.rect(0,0,W,H);ctx.clip();
  tiles('far',15,H*1.04,-H*.02);if(window.chapterWorld){window.chapterWorld.draw(ctx,t,wake,glow);mist(t);}else{shafts(t);mist(t);tiles('mid',36,H*.97,-H*.05,920,.76);mist(t+22);
  ctx.save();ctx.globalCompositeOperation='screen';for(let i=0;i<22;i++){const x=mod(i*139-t*18,2500)-200,y=855+i%6*9;ctx.fillStyle=`rgba(133,205,204,${(.025+wake*.045)*(1+Math.sin(t*.4+i)*.3)})`;ctx.fillRect(x,y,35+i%4*20,.7);}ctx.restore();
  foreground(t);smallLife(t);mist(t,true);}ctx.fillStyle=`rgba(1,6,15,${.56-wake*.40})`;ctx.fillRect(0,0,W,H);
  ctx.save();ctx.globalCompositeOperation='screen';glow(mod(1700-t*20,3000)-200,470,460,'114,182,187',wake*.07);ctx.restore();hero(t);drawGestureWaves();
  const v=ctx.createRadialGradient(W*.5,H*.48,220,W*.5,H*.5,980);v.addColorStop(0,'rgba(0,5,12,0)');v.addColorStop(1,'rgba(0,5,12,.48)');ctx.fillStyle=v;ctx.fillRect(0,0,W,H);ctx.restore();
 }
 function updateUI(force=false){wake=state.wakeMode==='sleep'?0:state.wakeMode==='awake'?1:smooth(6,34,state.time);const sec=Math.floor(state.time);if(!force&&sec===lastUI)return;lastUI=sec;ui('#film-time').textContent=`${String(Math.floor(sec/60)).padStart(2,'0')}:${String(sec%60).padStart(2,'0')}`;ui('#film-seek').max=Math.max(240,Math.ceil(state.time/60)*60);ui('#film-seek').value=state.time;ui('#film-play').textContent=state.playing?'暂停':'播放';ui('#film-phase').textContent=wake<.2?(window.chapterWorld?'沉寂世界':'沉睡密林'):wake<.85?'微光苏醒':(window.chapterWorld?window.chapterWorld.names:['流光花岸','树拱深处','雾谷透光','幽蓝回廊'])[Math.floor(state.time/32)%4];}
 function frame(ms){const dt=Math.min((ms-last)/1000,.05);last=ms;if(state.ready){if(state.playing)state.time+=dt*state.speed*(1+gestureWaves.reduce((boost,e)=>e.action==='dash'?Math.max(boost,Math.max(0,1-(performance.now()/1000-e.stamp)/2.5)*.75):boost,0));render();updateUI();}requestAnimationFrame(frame);}
 ui('#film-play').onclick=()=>{state.playing=!state.playing;updateUI(true);};ui('#film-restart').onclick=()=>{state.time=0;state.playing=true;updateUI(true);};ui('#film-seek').oninput=e=>{state.time=Number(e.target.value);updateUI(true);};ui('#scroll-speed').oninput=e=>state.speed=Number(e.target.value);
 ui('#wake-toggle').onclick=()=>{state.wakeMode=state.wakeMode==='auto'?'awake':state.wakeMode==='awake'?'sleep':'auto';ui('#wake-toggle').textContent={auto:'自动唤醒',awake:'保持苏醒',sleep:'保持沉睡'}[state.wakeMode];};
 ui('#hero-toggle').onclick=()=>{state.hero=!state.hero;ui('#hero-toggle').textContent=state.hero?'隐藏人物':'显示人物';};
 ui('#film-fullscreen').onclick=async()=>{try{document.fullscreenElement?await document.exitFullscreen():await document.documentElement.requestFullscreen();}catch{ui('#status').hidden=false;ui('#status').textContent='当前窗口不支持全屏，请在浏览器中打开。';}};
 addEventListener('keydown',e=>{if(/INPUT|BUTTON|A/.test(e.target.tagName))return;if(e.code==='Space'){e.preventDefault();ui('#film-play').click();}if(e.key.toLowerCase()==='h'){document.body.classList.toggle('film-clean');ui('#journey-label').hidden=document.body.classList.contains('film-clean');}});
 Promise.all(Object.entries(window.chapterWorld?{far:window.chapterWorld.file}:{far:'distant-valley.png',mid:'ancient-arches.png',front:'flower-banks.png'}).map(([key,file])=>new Promise((resolve,reject)=>{const img=new Image();img.onload=()=>{images[key]=img;resolve();};img.onerror=()=>reject(new Error(file));img.src='assets/backgrounds/panorama/'+file;}))).then(()=>{state.ready=true;ui('#status').hidden=true;updateUI(true);}).catch(e=>ui('#status').textContent='宽幅图层加载失败：'+e.message);
 requestAnimationFrame(frame);
})();

