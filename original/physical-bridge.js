/* EOL1 serial adapter. Preview is default; an explicit enable is required after
 * every reconnect. ACK timeout disables output. Browser disappearance is covered
 * independently by the microcontroller command lease.
 */
'use strict';
(() => {
 const $=s=>document.querySelector(s),envelope=new PhysicalCore.PhysicalEnvelope();
 let port,writer,reader,reading,seq=0,lastAck=0,ready=false,enabled=false,busy=false,closing=false,lastAction='—',buffer='',connectedAt=0;
 const encoder=new TextEncoder(),decoder=new TextDecoder();
 function message(text){$('#device-state').textContent=text;}
 function disable(){enabled=false;$('#device-enable').checked=false;envelope.stop();}
 function preview(){const levels=envelope.sample(performance.now());$('#fan-preview').value=levels.fan;$('#light-preview').value=levels.light;$('#output-label').textContent=`风 ${levels.fan}/160 · 灯 ${levels.light}/220 · ${lastAction}`;return levels;}
 async function send(text){if(!writer||busy)return false;busy=true;try{await writer.write(encoder.encode(text));return true;}catch(e){disable();ready=false;message('串口发送失败：'+e.message);return false;}finally{busy=false;}}
 async function tick(){
  const levels=preview();if(!writer||closing)return;
  if(!ready){await send('HELLO\n');if(performance.now()-connectedAt>10000)message('设备未确认 EOL1 固件，请检查固件、串口与波特率。');return;}
  if(enabled&&performance.now()-lastAck>1600){disable();message('设备回执超时，已停用输出。检查连接后重新启用。');}
  const next=seq+1;if(await send(PhysicalCore.packet(next,enabled?levels:{fan:0,light:0}))){seq=next;}
 }
 async function readLoop(){
  try{reader=port.readable.getReader();while(true){const {value,done}=await reader.read();if(done)break;buffer+=decoder.decode(value,{stream:true});if(buffer.length>2048){buffer='';disable();message('回执数据异常，输出已停用。');}let n;while((n=buffer.indexOf('\n'))>=0){const line=buffer.slice(0,n).trim();buffer=buffer.slice(n+1);if(line==='EOL1 READY'){disable();ready=true;lastAck=performance.now();message('设备已就绪，当前仅预览。');}else{const ack=/^EOL1 ACK (\d+) (\d+) (\d+)$/.exec(line);if(ack&&Number(ack[1])<=seq&&Number(ack[1])>0&&Number(ack[1])>lastAcknowledged){lastAcknowledged=Number(ack[1]);lastAck=performance.now();$('#device-ack').textContent=`#${ack[1]} · 风 ${ack[2]} · 灯 ${ack[3]}`;}}}}
  }catch(e){if(!closing)message('设备读取中断：'+e.message);}finally{reader?.releaseLock();reader=null;disable();ready=false;if(!closing)message('设备已断开，输出已停用。');}
 }
 let lastAcknowledged=0;
 async function disconnect(){
  if(closing)return;closing=true;disable();
  // Let an in-flight write finish, then send a final zero command where possible.
  const start=performance.now();while(busy&&performance.now()-start<500)await new Promise(r=>setTimeout(r,20));
  if(writer&&!busy)await send(PhysicalCore.packet(++seq,{fan:0,light:0}));
  try{await reader?.cancel();await reading;}catch{}
  try{writer?.releaseLock();await port?.close();}catch{}
  writer=null;port=null;ready=false;closing=false;$('#device-connect').disabled=false;message('实体设备未连接 · 仅预览');
 }
 async function connect(){
  if(writer)return;$('#device-connect').disabled=true;
  try{if(!isSecureContext||!navigator.serial)throw new Error('请使用支持 Web Serial 的 Chrome／Edge，并通过 localhost 或 HTTPS 打开。');port=await navigator.serial.requestPort();await port.open({baudRate:115200});writer=port.writable.getWriter();seq=0;lastAcknowledged=0;ready=false;buffer='';disable();connectedAt=performance.now();reading=readLoop();message('串口已连接，等待固件确认…');await tick();}
  catch(e){await disconnect();message(e.name==='NotFoundError'?'未选择设备，保持预览。':'连接失败：'+e.message);}
 }
 $('#device-connect').onclick=connect;$('#device-disconnect').onclick=disconnect;
 $('#device-enable').onchange=e=>{if(!ready){e.target.checked=false;message('请先连接并等待设备就绪。');return;}enabled=e.target.checked;envelope.stop();lastAck=performance.now();message(enabled?'实体输出已启用 · 下一次真实手势生效':'仅预览 · 实体输出已停用');tick();};
 $('#device-stop').onclick=()=>{disable();lastAction='紧急停止';message('已停用所有实体输出，重新勾选后才能恢复。');tick();};
 window.physicalFeedback={handleAction(action,source){if(!envelope.trigger(action,performance.now()))return;lastAction=action+(source==='scene'?' · 场景触碰':source==='camera'?' · 真实手势':' · 模拟');
   // Simulation never drives hardware, including when the enable box is checked.
   if(!['camera','scene'].includes(source)&&enabled){disable();envelope.trigger(action,performance.now());message('模拟动作仅预览，实体输出已停用。');}preview();},stop(){disable();tick();}};
 document.addEventListener('visibilitychange',()=>{if(document.hidden){disable();tick();}});
 addEventListener('pagehide',()=>{disable();});
 setInterval(tick,400);preview();
})();
