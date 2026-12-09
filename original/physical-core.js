/* Pure mapping from artistic actions to bounded low-voltage output envelopes. */
'use strict';
(() => {
 const presets={resonance:{fan:95,light:145,duration:1400},gather:{fan:0,light:220,duration:2600},dash:{fan:150,light:170,duration:1200},shield:{fan:0,light:105,duration:2200}};
 class PhysicalEnvelope {
  constructor(){this.stop();}
  trigger(action,now){if(!presets[action])return false;this.effect={...presets[action],action,start:now};return true;}
  stop(){this.effect=null;}
  sample(now){if(!this.effect)return {fan:0,light:0};const e=this.effect,age=now-e.start;if(age<0||age>=e.duration){this.stop();return {fan:0,light:0};}const p=age/e.duration,fade=Math.min(1,age/180,(e.duration-age)/350);return {fan:Math.round(e.fan*Math.max(0,fade)),light:Math.round(e.light*Math.max(0,fade)*(e.action==='shield'?.8+.2*Math.sin(p*Math.PI*2)**2:1))};}
 }
 function packet(seq,levels){const fan=Math.max(0,Math.min(160,Math.round(Number(levels.fan)||0))),light=Math.max(0,Math.min(220,Math.round(Number(levels.light)||0)));return `EOL1 SET ${seq} ${fan} ${light} 1800\n`;}
 globalThis.PhysicalCore={PhysicalEnvelope,presets,packet};
})();
