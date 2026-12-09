const assert=require('node:assert/strict');require('../physical-core.js');
const {PhysicalEnvelope,presets,packet}=globalThis.PhysicalCore;
for(const [name,p] of Object.entries(presets)){
 const env=new PhysicalEnvelope();assert(env.trigger(name,1000));
 for(let t=1000;t<1000+p.duration;t+=20){const v=env.sample(t);assert(v.fan>=0&&v.fan<=160);assert(v.light>=0&&v.light<=220);}
 assert.deepEqual(env.sample(1000+p.duration),{fan:0,light:0});
}
const e=new PhysicalEnvelope();e.trigger('dash',0);e.stop();assert.deepEqual(e.sample(400),{fan:0,light:0});assert.equal(e.trigger('unknown',500),false);
assert.equal(packet(7,{fan:999,light:-20}),'EOL1 SET 7 160 0 1800\n');
assert.equal(packet(8,{fan:NaN,light:Infinity}),'EOL1 SET 8 0 220 1800\n');
console.log('PASS: bounded outputs, automatic expiry, stop and serial framing.');
