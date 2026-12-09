/* Pure gesture gate: one stable open palm -> one action; stable fist rearms.
 * Losing tracking disarms. Ambiguous samples cannot maintain a candidate timer.
 */
'use strict';
(() => {
 const actions={OPEN:{action:'resonance',label:'共鸣波'},PINCH:{action:'gather',label:'聚光'},VICTORY:{action:'dash',label:'光跃冲刺'},POINT:{action:'shield',label:'光盾'}};
 class GestureGate {
  constructor(){this.reset();}
  reset(){this.armed=false;this.candidate='';this.since=0;this.lastFire=-Infinity;this.count=0;this.progress=0;this.action=null;this.state='等待握拳准备';}
  update(kind,now){
   if(kind==='NO_HAND'){this.armed=false;this.candidate='';this.progress=0;this.state='未检测到手 · 握拳重新准备';return false;}
   if(kind!=='FIST'&&!actions[kind]){this.candidate='';this.progress=0;this.state=this.armed?'已准备 · 请选择动作':'手势不明确 · 请握拳';return false;}
   if(kind!==this.candidate){this.candidate=kind;this.since=now;}
   const dwell=kind==='FIST'?300:kind==='PINCH'?550:450;this.progress=Math.min(1,(now-this.since)/dwell);
   if(this.progress<1){this.state=kind==='FIST'?'正在确认握拳…':'正在确认'+actions[kind].label+'…';return false;}
   if(kind==='FIST'){this.armed=true;this.state='已准备 · 请选择动作';return false;}
   if(this.armed&&now-this.lastFire>=1600){this.armed=false;this.lastFire=now;this.count++;this.action=actions[kind].action;this.state=actions[kind].label+'已触发 · 握拳重新准备';return true;}
   this.state=this.armed?'冷却中 · 稍候张手':'请握拳重新准备';return false;
  }
 }
 // Finger angles use all three coordinates and normalized bone geometry.
 function classify(points){
  if(!points||points.length!==21)return 'NO_HAND';
  const angle=(a,b,c)=>{const u=[a.x-b.x,a.y-b.y,(a.z||0)-(b.z||0)],v=[c.x-b.x,c.y-b.y,(c.z||0)-(b.z||0)];const norm=Math.hypot(...u)*Math.hypot(...v);return norm?Math.acos(Math.max(-1,Math.min(1,u.reduce((s,x,i)=>s+x*v[i],0)/norm)))*180/Math.PI:0;};
  const angles=[5,9,13,17].map(i=>angle(points[i],points[i+1],points[i+3]));
  if(angles.every(a=>a<120))return 'FIST';
  const dist=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y,(a.z||0)-(b.z||0));
  const palm=dist(points[0],points[9]);
  if(palm>.025&&dist(points[4],points[8])/palm<.32&&angles[1]>150)return 'PINCH';
  if(angles.every(a=>a>155))return 'OPEN';
  if(angles[0]>155&&angles[1]>155&&angles[2]<120&&angles[3]<120)return 'VICTORY';
  if(angles[0]>155&&angles.slice(1).every(a=>a<120))return 'POINT';
  return 'UNKNOWN';
 }
 globalThis.GestureCore={GestureGate,classify,actions};
})();
