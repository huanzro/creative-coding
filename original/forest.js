/* ARTISTIC RATIONALE
 * A sleeping forest responds gradually to presence. Reconstructed raster layers
 * carry the forest's material detail; restrained parallax, moving mist and amber
 * light make depth and awakening visible. No raw input or personal data is stored.
 * This is a visual prototype, not gameplay. Image layers are AI-assisted edits of
 * our Presence concept frame. Canvas uses normalized 1672 x 941 scene coordinates.
 */
'use strict';
const canvas = document.querySelector('#forest');
const ctx = canvas.getContext('2d', {alpha:false});
const W=1672,H=941;
const state={time:0,paused:matchMedia('(prefers-reduced-motion: reduce)').matches,motion:1,fog:.45,wake:0,targetWake:0,pointer:{x:0,y:0},camera:{x:0,y:0},layers:{far:true,mid:true,front:true,atmosphere:true,life:true,creatures:true}};
const images={};
let viewport={width:innerWidth,height:innerHeight},lastTime=0,ready=false;
// Deterministic particles preserve the composition between visits.
let seed=1521;function random(){seed=(seed*1664525+1013904223)>>>0;return seed/4294967296;}
const motes=Array.from({length:46},()=>({x:random()*W,y:random()*H,r:.65+random()*1.45,phase:random()*6.28,speed:3+random()*7}));
const flowers=[{x:212,y:510},{x:379,y:640},{x:621,y:660}];
const pulses=[];
function resize(){viewport={width:innerWidth,height:innerHeight};const dpr=Math.min(devicePixelRatio||1,2);canvas.width=Math.round(viewport.width*dpr);canvas.height=Math.round(viewport.height*dpr);}
addEventListener('resize',resize);resize();
function transform(depth){const t=state.time,m=state.motion;return{x:state.camera.x*depth+Math.sin(t*.12)*depth*.28*m,y:state.camera.y*depth*.5+Math.cos(t*.1)*depth*.1*m};}
function layer(name,depth){if(!state.layers[name])return;const p=transform(depth);ctx.drawImage(images[name],-W*.045+p.x,-H*.045+p.y,W*1.09,H*1.09);}
function glow(x,y,r,color,alpha){const g=ctx.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,`rgba(${color},${alpha})`);g.addColorStop(.22,`rgba(${color},${alpha*.45})`);g.addColorStop(1,`rgba(${color},0)`);ctx.fillStyle=g;ctx.fillRect(x-r,y-r,r*2,r*2);}
function atmosphere(){if(!state.layers.atmosphere)return;const t=state.time;
  ctx.save();ctx.globalCompositeOperation='screen';
  for(let i=0;i<6;i++){const x=((i*389+t*(4+i*.6)*state.motion)%(W+700))-350;glow(x,620+Math.sin(t*.13+i)*65,310,'103,162,177',state.fog*.075);}
  // Broad softly feathered shafts; no hard beam edges across the flight lane.
  const breath=.5+.5*Math.sin(t*.22);
  const awake=state.wake*state.wake*(3-2*state.wake);
  glow(1380,150,560,'130,210,217',.015+breath*.015+awake*.15);
  glow(1260,490,490,'106,183,187',awake*.07);
  glow(430,650,390,'225,175,100',awake*.065);
  ctx.restore();
}
function life(){if(!state.layers.life)return;const t=state.time;
 ctx.save();ctx.globalCompositeOperation='screen';
 for(const p of motes){const x=(p.x+t*p.speed*state.motion)%(W+30)-15,y=p.y+Math.sin(t*.35+p.phase)*14;const a=(.12+.17*(1+Math.sin(t*.7+p.phase)))*(1+state.wake*.7);glow(x,y,p.r*5,'238,202,125',a*.25);ctx.fillStyle=`rgba(246,218,156,${a})`;ctx.beginPath();ctx.arc(x,y,p.r,0,Math.PI*2);ctx.fill();}
 const offset=transform(22);
 for(let i=0;i<flowers.length;i++){const p=flowers[i],x=-W*.045+p.x*1.09+offset.x,y=-H*.045+p.y*1.09+offset.y;const a=(.24+state.wake*.7)*(.9+.1*Math.sin(t*.7+i));glow(x,y,42+state.wake*58,'255,181,70',a*.5);glow(x,y,8,'255,218,145',a);}
 for(const p of pulses){const age=t-p.time;if(age<0||age>3)continue;ctx.strokeStyle=`rgba(226,200,131,${(1-age/3)*.22})`;ctx.lineWidth=1.3;ctx.beginPath();ctx.arc(p.x,p.y,14+age*43,0,Math.PI*2);ctx.stroke();glow(p.x,p.y,60+age*30,'246,200,112',(1-age/3)*.1);}
 ctx.restore();
}
function nightExposure(){
 // A cool shadow veil preserves silhouettes while separating sleep from waking.
 // Applied after compositing so baked-in light also responds to the same state.
 const awake=state.wake*state.wake*(3-2*state.wake);
 ctx.save();ctx.globalCompositeOperation='source-over';
 ctx.fillStyle=`rgba(1,6,15,${.57-awake*.43})`;
 ctx.fillRect(0,0,W,H);ctx.restore();
}
function draw(){const sx=canvas.width/W,sy=canvas.height/H,scale=Math.min(sx,sy);ctx.setTransform(1,0,0,1,0,0);ctx.fillStyle='#030a10';ctx.fillRect(0,0,canvas.width,canvas.height);ctx.translate((canvas.width-W*scale)/2,(canvas.height-H*scale)/2);ctx.scale(scale,scale);ctx.beginPath();ctx.rect(0,0,W,H);ctx.clip();layer('far',3);if(state.layers.creatures)window.drawForestCreatures(ctx,state,glow,'distant');layer('mid',11);atmosphere();layer('front',22);life();if(state.layers.creatures)window.drawForestCreatures(ctx,state,glow,'near');nightExposure();if(window.chapterOne)window.chapterOne.draw(ctx,state,glow);ctx.setTransform(1,0,0,1,0,0);}
function tick(ms){const dt=Math.min((ms-lastTime)/1000,.05);lastTime=ms;if(!state.paused){state.time+=dt;const ease=1-Math.exp(-dt*2);state.camera.x+=(state.pointer.x*state.motion-state.camera.x)*ease;state.camera.y+=(state.pointer.y*state.motion-state.camera.y)*ease;state.wake+=(state.targetWake-state.wake)*(1-Math.exp(-dt*(state.targetWake>state.wake?.18:.32)));}if(ready){if(window.chapterOne)window.chapterOne.update(dt,state);ctx.save();draw();ctx.restore();}requestAnimationFrame(tick);}
function awaken(){state.targetWake=state.targetWake===1?0:1;document.querySelector('#awaken').textContent=state.targetWake?'让森林沉睡':'唤醒森林';}
canvas.addEventListener('pointermove',e=>{state.pointer.x=(e.clientX/viewport.width-.5)*2;state.pointer.y=(e.clientY/viewport.height-.5)*2;});
canvas.addEventListener('pointerleave',()=>{state.pointer.x=0;state.pointer.y=0;});
canvas.addEventListener('click',e=>{if(window.chapterOne||state.paused)return;state.targetWake=1;document.querySelector('#awaken').textContent='让森林沉睡';const scale=Math.min(viewport.width/W,viewport.height/H);pulses.push({x:(e.clientX-(viewport.width-W*scale)/2)/scale,y:(e.clientY-(viewport.height-H*scale)/2)/scale,time:state.time});if(pulses.length>8)pulses.shift();});
function pause(){state.paused=!state.paused;document.querySelector('#pause').textContent=state.paused?'继续':'暂停';}
function toggleControls(){const clean=document.body.classList.toggle('clean');document.querySelector('#show-controls').textContent=clean?'显示面板':'隐藏面板';document.querySelector('#show-controls').setAttribute('aria-expanded',String(!clean));}
async function fullscreen(){try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen();}catch{document.querySelector('#status').hidden=false;document.querySelector('#status').textContent='当前窗口不支持全屏，可在浏览器中打开。';}}
document.querySelector('#pause').textContent=state.paused?'继续':'暂停';
document.querySelector('#pause').onclick=pause;document.querySelector('#show-controls').onclick=toggleControls;document.querySelector('#awaken').onclick=awaken;document.querySelector('#fullscreen').onclick=fullscreen;
document.querySelector('#reset').onclick=()=>{state.time=0;state.wake=0;state.targetWake=0;state.camera={x:0,y:0};state.pointer={x:0,y:0};pulses.length=0;document.querySelector('#awaken').textContent='唤醒森林';};
for(const id of ['motion','fog'])document.querySelector('#'+id).oninput=e=>{state[id]=Number(e.target.value);};
document.querySelectorAll('[data-layer]').forEach(el=>el.onchange=()=>{state.layers[el.dataset.layer]=el.checked;});
addEventListener('keydown',e=>{if(/INPUT|BUTTON/.test(e.target.tagName))return;if(e.code==='Space'){e.preventDefault();pause();}if(e.key.toLowerCase()==='h')toggleControls();if(e.key.toLowerCase()==='f')fullscreen();});
// Future game code can call setPresence(0..1), without duplicating rendering.
window.forestScene={state,setPresence(value){state.targetWake=Math.max(0,Math.min(1,value));}};
Promise.all(Object.entries({far:'01-distant-forest.png',mid:'02-tree-arches.png',front:'03-foreground.png'}).map(([key,file])=>new Promise((resolve,reject)=>{const img=new Image();img.onload=()=>{images[key]=img;resolve();};img.onerror=()=>reject(new Error(file));img.src='assets/backgrounds/layers/'+file;}))).then(()=>{ready=true;document.querySelector('#status').hidden=true;}).catch(error=>{document.querySelector('#status').textContent='图层加载失败：'+error.message+'。请保留 assets 文件夹与页面的相对位置。';});
document.addEventListener('visibilitychange',()=>{lastTime=performance.now();});
requestAnimationFrame(tick);


