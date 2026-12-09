/* ARTISTIC RATIONALE
 * Recognition reduces continuous space to distinct geometric signals; Expression
 * sends pulses into a wide field that gradually answers. These authored visual
 * rhythms demonstrate future interaction mappings without pretending to detect
 * gestures, speech or emotion. All animation derives from the common scene clock.
 */
'use strict';
(() => {
 const type=document.body.dataset.chapter;
 if(!type)return;
 const mod=(x,n)=>((x%n)+n)%n;
 const smooth=(a,b,x)=>{const p=Math.max(0,Math.min(1,(x-a)/(b-a)));return p*p*(3-2*p);};
 const world={file:type==='2'?'recognition-world.png':'expression-world.png',names:type==='2'?['悬浮门廊','几何回廊','连接光场','紫蓝深境']:['幽暗星海','声环回响','群星回应','光的连接']};
 world.draw=(ctx,t,wake,glow)=>{
  ctx.save();
  if(type==='2'){
   // Three depths of portals retain different travel speeds and scales.
   for(let layer=0;layer<3;layer++){
    const speed=[14,31,58][layer],spacing=[310,460,720][layer],size=[44,110,220][layer];
    for(let i=-1;i<7;i++){
     const x=mod(i*spacing-t*speed,spacing*7)-spacing,y=175+mod(i*139+layer*177,550),s=size*(.8+.2*Math.sin(i));
     ctx.save();ctx.translate(x,y);ctx.rotate(Math.sin(t*.06+i)*.1);
     ctx.fillStyle=`rgba(7,13,43,${.07+layer*.04})`;ctx.fillRect(-s*.5,-s*.7,s,s*1.4);
     ctx.strokeStyle=`rgba(${layer===2?'111,136,221':'120,161,225'},${(.035+wake*.16)*(1-layer*.12)})`;ctx.lineWidth=.8+layer*.35;ctx.strokeRect(-s*.5,-s*.7,s,s*1.4);
     ctx.beginPath();ctx.moveTo(-s*.5,-s*.7);ctx.lineTo(-s*.5+s*.16,-s*.7-s*.16);ctx.lineTo(s*.5+s*.16,-s*.7-s*.16);ctx.lineTo(s*.5,s*-.7);ctx.stroke();ctx.restore();
    }
   }
   ctx.globalCompositeOperation='screen';
   const points=[];
   for(let i=0;i<19;i++){
    const x=mod(i*131-t*25,2200)-240,y=470+Math.sin(i*1.27)*210;
    const a=smooth(.12+i*.022,.6+i*.018,wake);points.push({x,y,a});
    glow(x,y,18,'123,170,244',a*.22);ctx.fillStyle=`rgba(169,203,255,${a*.65})`;ctx.fillRect(x-1.5,y-1.5,3,3);
    if(i&&Math.abs(points[i-1].x-x)<180){ctx.strokeStyle=`rgba(117,164,229,${a*.12})`;ctx.lineWidth=.7;ctx.beginPath();ctx.moveTo(points[i-1].x,points[i-1].y);ctx.lineTo(x,y);ctx.stroke();}
   }
   // Discrete blue marks scroll behind the centered figure.
   ctx.strokeStyle=`rgba(138,181,249,${wake*.36})`;ctx.lineWidth=1;
   for(let i=0;i<9;i++){const x=836-mod(t*28+i*39,370),y=470+Math.sin(i*.9)*9;ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(x-15,y+9);ctx.lineTo(x-28,y+9);ctx.stroke();}
   for(let i=0;i<4;i++){const x=685-i*47+Math.sin(t*.22+i)*14,y=470+Math.sin(t*.3+i)*30;glow(x,y,19,'143,192,246',smooth(.45+i*.08,.72+i*.07,wake)*.24);}
  }else{
   // Distinct star depths slide past the fixed observer, never moving the hero.
   ctx.globalCompositeOperation='screen';
   const stars=[];
   for(let i=0;i<110;i++){
    const depth=i%3,x=mod(i*157.73-t*[8,19,42][depth],1850)-90,y=75+mod(i*113.71,790);
    const a=(.10+wake*.39)*(.6+.4*Math.sin(t*.38+i)**2),r=[.7,1.1,1.6][depth];
    glow(x,y,r*5,'180,209,241',a*.28);ctx.fillStyle=`rgba(212,230,250,${a})`;ctx.beginPath();ctx.arc(x,y,r,0,Math.PI*2);ctx.fill();if(i%7===0)stars.push({x,y});
   }
   // Periodic amplitude-pulse demonstration, not actual microphone analysis.
   for(let j=0;j<3;j++){
    const age=mod(t-8-j*4.8,14.4);if(t<8+j*4.8)continue;
    const r=age*48,a=Math.sin(Math.min(1,age/1.5)*Math.PI*.5)*(1-smooth(6,11,age))*wake;
    ctx.strokeStyle=`rgba(208,231,245,${a*.24})`;ctx.lineWidth=1.2;ctx.beginPath();ctx.arc(836-age*13,470,r,0,Math.PI*2);ctx.stroke();
    for(const p of stars){const d=Math.hypot(p.x-(836-age*13),p.y-470),response=Math.max(0,1-Math.abs(d-r)/48)*a;glow(p.x,p.y,25,'208,231,245',response*.22);}
   }
   for(let i=1;i<stars.length;i++){const a=stars[i-1],b=stars[i];if(Math.hypot(a.x-b.x,a.y-b.y)>330)continue;ctx.strokeStyle=`rgba(159,199,235,${wake*.075})`;ctx.lineWidth=.65;ctx.beginPath();ctx.moveTo(a.x,a.y);ctx.lineTo(b.x,b.y);ctx.stroke();}
   // Slow celestial arcs drift along the borders without obscuring the flight lane.
   for(let i=0;i<3;i++){const x=mod(i*810-t*29,2430)-270;ctx.strokeStyle=`rgba(119,165,204,${.025+wake*.055})`;ctx.lineWidth=7-i*2;ctx.beginPath();ctx.ellipse(x,860,250+i*65,170+i*40,Math.sin(i)*.3,Math.PI,Math.PI*1.9);ctx.stroke();}
  }
  ctx.restore();
 };
 window.chapterWorld=world;
})();
