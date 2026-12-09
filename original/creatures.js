/* ARTISTIC RATIONALE
 * Inhabitants emerge gradually from flowers and shadow, then follow long, flowing
 * routes rather than orbiting fixed anchors. Distance affects scale, contrast and
 * occlusion. Each animal has a separate smooth awakening envelope. All motion is
 * analytic scene time: pause, reset and fading back to sleep remain deterministic.
 */
'use strict';
(() => {
 const smooth=(a,b,x)=>{const v=Math.max(0,Math.min(1,(x-a)/(b-a)));return v*v*(3-2*v);};
 const mix=(a,b,t)=>a+(b-a)*t;
 // Closed Catmull-Rom routes have continuous velocity at every waypoint and seam.
 function route(points,u){
  const n=points.length,v=((u%n)+n)%n,k=Math.floor(v),f=v-k;
  const p0=points[(k+n-1)%n],p1=points[k],p2=points[(k+1)%n],p3=points[(k+2)%n];
  const axis=j=>.5*((2*p1[j])+(-p0[j]+p2[j])*f+(2*p0[j]-5*p1[j]+4*p2[j]-p3[j])*f*f+(-p0[j]+3*p1[j]-3*p2[j]+p3[j])*f*f*f);
  return {x:axis(0),y:axis(1)};
 }
 const butterflyRoutes=[
  [[230,565],[370,500],[610,560],[810,450],[1020,490],[880,610],[550,640],[310,620]],
  [[390,650],[530,570],[760,610],[1070,530],[1330,610],[1140,710],[760,690],[510,680]],
  [[620,685],[850,590],[1150,610],[1450,490],[1520,390],[1200,460],[920,520],[710,620]]
 ];
 const spiritRoutes=[
  [[1510,730],[1310,650],[1100,540],[880,580],[660,470],[860,390],[1190,450],[1430,570]],
  [[1580,400],[1380,360],[1180,470],[960,520],[790,620],[1040,700],[1380,660],[1540,540]],
  [[480,690],[680,620],[940,660],[1270,600],[1410,430],[1110,350],[800,430],[560,560]],
  [[1470,770],[1230,730],[1000,590],[740,550],[980,440],[1240,510],[1490,570],[1570,650]]
 ];
 function butterflyPosition(i,t,wake){
  t*=.5;
  const progress=smooth(.08+i*.035,.38+i*.035,wake);
  const path=butterflyRoutes[i%3],u=t*(.064+i*.003)+i*.73;
  const p=route(path,u);
  return {x:p.x,y:p.y+(1-progress)*14-Math.sin(t*2.1+i)*2*progress};
 }
 function spiritPosition(i,t,wake){
  t*=.45;
  const emerge=smooth(.32+i*.065,.72+i*.065,wake);
  const p=route(spiritRoutes[i],t*(.052+i*.006)+i*.63);
  return {x:p.x+(1-emerge)*18,y:p.y+(1-emerge)*20+Math.sin(t*.9+i)*4*emerge};
 }
 window.drawForestCreatures=function(ctx,state,glow,pass){
  const t=state.time,wake=state.wake;
  ctx.save();
  if(pass==='distant'){
   for(let i=0;i<7;i++){
    const alpha=smooth(.24+i*.028,.6+i*.028,wake);
    if(alpha<.001)continue;
    const p=route([[1480,300],[1320,230],[1110,270],[1270,350],[1490,370],[1570,260]],t*.0275+i*.06);
    const size=3.8+i%3*1.3,wing=Math.sin(t*3+i*.9)*size*.8;
    ctx.strokeStyle=`rgba(36,84,103,${alpha*.65})`;ctx.lineCap='round';ctx.lineWidth=1.4;
    ctx.beginPath();ctx.moveTo(p.x-size,p.y-wing);ctx.quadraticCurveTo(p.x-size*.4,p.y-2,p.x,p.y+1);ctx.quadraticCurveTo(p.x+size*.4,p.y-2,p.x+size,p.y-wing);ctx.stroke();
   }
   // Smaller cool spirits are actually occluded by the tree-arch layer.
   for(let i=1;i<4;i+=2)drawSpirit(i,.64,.4);
   ctx.restore();return;
  }
  for(let i=0;i<10;i++){
   const phase=t*(.018+i*.0007)+i*.137,cycle=phase-Math.floor(phase);
   ctx.save();ctx.translate(110+((i*173)%1450)+Math.sin(t*.47+i)*24,-25+cycle*1020);ctx.rotate(Math.sin(t*.65+i)*1.3+cycle*3);
   ctx.globalAlpha=(.16+wake*.12)*Math.sin(cycle*Math.PI);ctx.fillStyle='#8aaf9a';ctx.beginPath();ctx.ellipse(0,0,3.7,1.3,0,0,Math.PI*2);ctx.fill();ctx.restore();
  }
  for(let i=0;i<10;i++){
   const alpha=smooth(.08+i*.035,.38+i*.035,wake);
   if(alpha<.001)continue;
   const p=butterflyPosition(i,t,wake),next=butterflyPosition(i,t+.08,wake);
   const dx=next.x-p.x,dy=next.y-p.y;
   const flap=.12+.88*Math.abs(Math.sin(t*(4.8+i*.1)+i));
   const scale=(.45+i%3*.13)*(.8+smooth(.12,.7,wake)*.2);
   ctx.save();ctx.translate(p.x+state.camera.x*14,p.y+state.camera.y*7);ctx.rotate(Math.atan2(dy,Math.abs(dx)+.001)*.35+Math.sin(t*1.05+i)*.12);ctx.scale(scale,scale);
   ctx.globalAlpha=alpha*(.42+i%3*.09);
   // Solid translucent blue/ochre wings accept the forest palette; no white stickers.
   ctx.fillStyle=i%3===0?'#82b8bf':'#bba77a';
   for(const side of [-1,1]){ctx.beginPath();ctx.ellipse(side*4.2*flap,-2,4.7*flap,6.5,side*.4,0,Math.PI*2);ctx.fill();ctx.beginPath();ctx.ellipse(side*3*flap,4,3.3*flap,3.5,side*-.2,0,Math.PI*2);ctx.fill();}
   ctx.strokeStyle='#809b93';ctx.lineWidth=1;ctx.beginPath();ctx.moveTo(0,-5);ctx.lineTo(0,6);ctx.stroke();
   ctx.globalCompositeOperation='screen';glow(0,0,15,'220,191,126',.065);ctx.restore();
  }
  for(let i=0;i<4;i+=2)drawSpirit(i,.85,.62);
  ctx.globalCompositeOperation='screen';
  for(let i=0;i<24;i++){
   const cycle=(t*.027+i/24)%1,phase=t*.36+i*2.4;
   const alpha=smooth(.04+i*.014,.38+i*.014,wake)*Math.sin(cycle*Math.PI)*.45;
   const x=350+i%4*290+Math.sin(phase)*(18+cycle*35),y=810-cycle*240;
   glow(x,y,12,'229,208,130',alpha*.3);ctx.fillStyle=`rgba(255,232,168,${alpha})`;ctx.beginPath();ctx.arc(x,y,1.1,0,Math.PI*2);ctx.fill();
  }
  ctx.restore();
  function drawSpirit(i,size,opacity){
   const alpha=smooth(.32+i*.065,.72+i*.065,wake);
   if(alpha<.001)return;
   const p=spiritPosition(i,t,wake),color=i%2?'118,183,198':'193,208,169';
   const depth=i%2?5:13,ox=state.camera.x*depth,oy=state.camera.y*depth*.5;
   ctx.save();ctx.globalAlpha=alpha*opacity;ctx.globalCompositeOperation='screen';
   // Sample the actual previous path: filaments trail behind the direction of travel.
   for(let j=0;j<2;j++){
    ctx.strokeStyle=`rgba(${color},${.14-j*.045})`;ctx.lineWidth=(2.4-j*.8)*size;ctx.beginPath();
    for(let k=0;k<25;k++){const old=spiritPosition(i,Math.max(0,t-k*.065),wake),x=old.x+ox,y=old.y+oy+Math.sin(t*1.2-k*.2+j)*k*.1;k?ctx.lineTo(x,y):ctx.moveTo(x,y);}ctx.stroke();
   }
   ctx.translate(p.x+ox,p.y+oy);ctx.scale(size,size);glow(0,0,33,color,.12);
   const body=ctx.createRadialGradient(-1,-2,0,0,0,10);body.addColorStop(0,`rgba(${color},.65)`);body.addColorStop(.35,`rgba(${color},.27)`);body.addColorStop(1,`rgba(${color},0)`);ctx.fillStyle=body;ctx.beginPath();ctx.ellipse(0,0,8,10+Math.sin(t*1.6+i)*.5,0,0,Math.PI*2);ctx.fill();
   // Tiny darker eyes are deliberately subordinate to the soft luminous body.
   ctx.globalCompositeOperation='source-over';ctx.fillStyle='rgba(27,65,70,.35)';for(const dx of [-2,2]){ctx.beginPath();ctx.ellipse(dx,-1,.6,.9,0,0,Math.PI*2);ctx.fill();}ctx.restore();
  }
 };
 // Readable deterministic sampling also supports checking real travel distances.
 window.forestCreaturePaths={butterflyPosition,spiritPosition,smooth};
})();

