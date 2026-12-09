const assert=require('node:assert/strict');
require('../gesture-core.js');
const {GestureGate,classify}=globalThis.GestureCore;
const gate=new GestureGate();
function hold(kind,a,b){let fired=0;for(let t=a;t<=b;t+=50)if(gate.update(kind,t))fired++;return fired;}
assert.equal(hold('OPEN',0,1000),0,'unarmed open must not fire');
assert.equal(hold('FIST',1100,1450),0);assert.equal(gate.armed,true);
assert.equal(hold('OPEN',1500,4000),1,'held palm fires only once');
assert.equal(hold('FIST',4100,4450),0);assert.equal(hold('OPEN',4500,5100),1);
hold('FIST',5200,5550);gate.update('NO_HAND',5600);
assert.equal(gate.armed,false);assert.equal(hold('OPEN',5650,6500),0,'hand recovery requires fist');
hold('FIST',6600,6950);hold('OPEN',7000,7250);gate.update('UNKNOWN',7300);
assert.equal(hold('OPEN',7350,7700),0,'ambiguous frames reset dwell');
assert.equal(hold('OPEN',7750,7900),1);
gate.reset();assert.equal(gate.count,0);assert.equal(gate.armed,false);
assert.equal(classify(null),'NO_HAND');assert.equal(classify([]),'NO_HAND');
// Four straight fingers versus four deliberately folded finger chains.
function hand(folded=false){const p=Array.from({length:21},()=>({x:0,y:0,z:0}));for(const i of [5,9,13,17]){p[i]={x:i/30,y:.7,z:0};p[i+1]={x:i/30,y:.5,z:0};p[i+2]={x:i/30,y:folded?.6:.4,z:0};p[i+3]={x:i/30,y:folded?.68:.25,z:0};}return p;}
assert.equal(classify(hand()),'OPEN');assert.equal(classify(hand(true)),'FIST');
console.log('PASS: stable recognition gate, no repeat, recovery, ambiguity, reset and finger geometry.');
