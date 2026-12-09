/* ARTISTIC RATIONALE
 * Presence is an 82-second authored animation, not a recording of a visitor.
 * A small original light spirit discovers that its presence changes a sleeping
 * forest. Each flight impulse leaves a warm trace and awakens a nearby flower.
 * The closing light opens toward Recognition, without showing a final-project
 * constellation prematurely. One deterministic timeline supports seeking,
 * replay, pause and reduced-motion. No game or sensor results are implied.
 */
'use strict';
(() => {
 const duration=82,scene=window.forestScene.state;
 const film={time:0,playing:!matchMedia('(prefers-reduced-motion: reduce)').matches};
 const smooth=(a,b,x)=>{const p=Math.max(0,Math.min(1,(x-a)/(b-a)));return p*p*(3-2*p);};
 const envelope=(a,b,c,d,t)=>smooth(a,b,t)*(1-smooth(c,d,t));
 const beats=[19,25,31,37,43,49,55,61];
 const phases=[{end:8,name:'沉睡'},{end:18,name:'初见'},{end:38,name:'回应'},{end:57,name:'同行'},{end:70,name:'苏醒'},{end:82,name:'前往下一章'}];
 const card=document.querySelector('#chapter-card'),caption=document.querySelector('#chapter-caption');
 const play=document.querySelector('#film-play'),seek=document.querySelector('#film-seek');
 const format=t=>`${String(Math.floor(t/60)).padStart(2,'0')}:${String(Math.floor(t%60)).padStart(2,'0')}`;
 function hero(t){
  const progress=smooth(13,69,t);
  let y=526+Math.sin(t*.22)*14;
  // Soft upward impulses with gradual falling, rather than sudden positional jumps.
  for(const beat of beats){const age=t-beat;if(age>=0&&age<7)y-=53*Math.sin(Math.PI*age/7)*Math.exp(-age*.07);}
  return {x:190+progress*1200,y:y-55*smooth(61,72,t)};
 }
 function setTime(t){film.time=Math.max(0,Math.min(duration,t));scene.time=film.time;renderUI();}
 function renderUI(){
  seek.value=film.time;document.querySelector('#film-time').textContent=`${format(film.time)} / 01:22`;
  document.querySelector('#film-phase').textContent=phases.find(p=>film.time<p.end)?.name||'章节结束';
  play.textContent=film.time>=duration?'从头播放':film.playing?'暂停':'播放';
  const t=film.time,start=envelope(0,1.8,5.8,8,t),end=smooth(71,74,t);
  card.style.opacity=Math.max(start,end);
  document.querySelector('#chapter-kicker').textContent=t<40?'ECHOES OF LIGHT · CHAPTER I':'THE JOURNEY CONTINUES';
  document.querySelector('#chapter-title').textContent=t<40?'Presence':'Recognition';
  document.querySelector('#chapter-subtitle').textContent=t<40?'存在 · 微光从一次靠近开始':'下一章 · 你看见我了吗';
  let text='',alpha=0;
  for(const cue of [{a:9,b:16,text:'在尚未回应的世界里，有一束微光。'},{a:20,b:29,text:'一次靠近，让沉睡开始松动。'},{a:40,b:49,text:'你留下的痕迹，正在被世界接住。'},{a:59,b:68,text:'我在这里。'}]){
   if(t>=cue.a&&t<=cue.b){text=cue.text;alpha=envelope(cue.a,cue.a+1.5,cue.b-1.5,cue.b,t);}
  }
  caption.textContent=text;caption.style.opacity=alpha;
 }
 window.chapterOne={
  update(dt,state){
   // Wait for raster loading (the host calls this only after ready).
   if(film.playing){film.time=Math.min(duration,film.time+dt);if(film.time===duration)film.playing=false;}
   state.time=film.time;state.wake=smooth(12,39,film.time);state.targetWake=state.wake;
   // Slow authored camera, consistent when seeking in either direction.
   state.camera.x=Math.sin(film.time*.036)*.65;state.camera.y=Math.sin(film.time*.024)*.24;
   renderUI();
  },
  draw(ctx,state,glow){
   const t=film.time,p=hero(t),visible=envelope(7,12,68,72,t);
   ctx.save();
   // Action-derived visual response is authored here for the demonstration.
   const flowerSites=[{x:212,y:510,beat:19},{x:379,y:640,beat:25},{x:621,y:660,beat:37}];
   ctx.globalCompositeOperation='screen';
   for(const f of flowerSites){const a=smooth(f.beat,f.beat+5,t)*(1-smooth(70,76,t));const x=-1672*.045+f.x*1.09+state.camera.x*22,y=-941*.045+f.y*1.09+state.camera.y*11;glow(x,y,95,'244,186,90',a*.16);}
   // A path builds progressively behind the spirit; no prepainted trail.
   if(t>13){
    const end=Math.min(t,69),start=Math.max(13,end-21);
    for(let s=start;s<end;s+=.22){const a=hero(s),b=hero(Math.min(end,s+.22)),fade=(s-start)/21;
     ctx.strokeStyle=`rgba(229,185,105,${fade*.22*(1-smooth(67,73,t))})`;ctx.lineWidth=1.2;ctx.beginPath();ctx.moveTo(a.x,a.y);ctx.lineTo(b.x,b.y);ctx.stroke();
    }
   }
   for(const beat of beats){const age=t-beat;if(age<0||age>3.5)continue;const bp=hero(beat),a=Math.sin(age/3.5*Math.PI)*.18;
    glow(bp.x,bp.y,18+age*20,'246,200,112',a);
    for(let i=0;i<7;i++){const angle=i*2.4;glow(bp.x+Math.cos(angle)*age*15,bp.y+Math.sin(angle)*age*9+age*3,2.3,'255,215,145',a*2);}
   }
   if(visible>0){
    ctx.globalAlpha=visible;const lift=beats.reduce((v,b)=>Math.max(v,envelope(b,b+.35,b+1,b+2,t)),0);
    glow(p.x,p.y,54+lift*12,'226,233,191',.19+lift*.09);
    ctx.translate(p.x,p.y);ctx.rotate(Math.sin(t*.8)*.06);ctx.scale(1,1+lift*.08);
    // Original small leaf-crowned humanoid silhouette, readable against dark trees.
    ctx.fillStyle='rgba(223,240,211,.8)';ctx.beginPath();ctx.moveTo(-7,3);ctx.bezierCurveTo(-14,11,-12,23,-17,31);ctx.quadraticCurveTo(0,23,14,30);ctx.bezierCurveTo(10,19,12,10,6,3);ctx.closePath();ctx.fill();
    ctx.beginPath();ctx.ellipse(0,-3,10,12,0,0,Math.PI*2);ctx.fill();
    for(const side of [-1,1]){ctx.beginPath();ctx.moveTo(side*4,-10);ctx.quadraticCurveTo(side*18,-29,side*14,-11);ctx.quadraticCurveTo(side*10,-4,side*4,-10);ctx.fill();}
    ctx.strokeStyle='rgba(220,238,204,.65)';ctx.lineWidth=2.2;ctx.lineCap='round';
    for(const side of [-1,1]){ctx.beginPath();ctx.moveTo(side*6,9);ctx.quadraticCurveTo(side*15,10-lift*6,side*19,6-lift*6);ctx.stroke();}
    ctx.globalCompositeOperation='source-over';ctx.fillStyle='#42656a';for(const x of [-3.5,3.5]){ctx.beginPath();ctx.ellipse(x,-3,1.15,1.9,0,0,Math.PI*2);ctx.fill();}
   }
   ctx.restore();
   // Warm marks slowly resolve into cool geometric hints before the next chapter.
   ctx.save();const transition=smooth(67,76,t);
   if(transition>0){ctx.globalCompositeOperation='screen';for(let i=0;i<12;i++){const x=1170+i*32,y=300+Math.sin(i*.65)*110;ctx.strokeStyle=`rgba(142,186,213,${transition*.22})`;ctx.lineWidth=1;ctx.strokeRect(x,y,8+i%3*4,8+i%3*4);}glow(1490,430,350,'130,189,209',transition*.12);}
   const fade=smooth(70,76,t);ctx.globalCompositeOperation='source-over';ctx.fillStyle=`rgba(2,8,15,${fade*.88})`;ctx.fillRect(0,0,1672,941);ctx.restore();
  },
  sample:hero,duration
 };
 function toggle(){if(film.time>=duration)setTime(0);film.playing=!film.playing;renderUI();}
 play.onclick=toggle;
 document.querySelector('#film-restart').onclick=()=>{setTime(0);film.playing=true;};
 seek.oninput=e=>setTime(Number(e.target.value));
 document.querySelector('#film-fullscreen').onclick=()=>document.querySelector('#fullscreen').click();
 // Scene pause is disabled here; the timeline is the single source of time.
 scene.paused=true;
 addEventListener('keydown',e=>{if(/INPUT|BUTTON/.test(e.target.tagName))return;if(e.code==='Space'){e.preventDefault();toggle();}if(e.key.toLowerCase()==='h')document.body.classList.toggle('film-clean');});
 renderUI();
})();

