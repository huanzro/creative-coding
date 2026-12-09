/* Camera is opt-in. Model/WASM are fetched, but frames are processed locally.
 * MediaPipe Hand Landmarker 0.10.14; reference:
 * https://developers.google.com/edge/mediapipe/solutions/vision/hand_landmarker/web_js
 */
'use strict';
(() => {
 const $=s=>document.querySelector(s),video=$('#video'),canvas=$('#skeleton'),ctx=canvas.getContext('2d');
 const gate=new GestureCore.GestureGate();let detector,stream,active=false,token=0,lastVideo=-1,lastDetect=0,sessionCount=0;
 const links=[[0,1],[1,2],[2,3],[3,4],[0,5],[5,6],[6,7],[7,8],[5,9],[9,10],[10,11],[11,12],[9,13],[13,14],[14,15],[15,16],[13,17],[0,17],[17,18],[18,19],[19,20]];
 let lastLabel='';
 function feedback(kind){const text=gate.state;if(text!==lastLabel){$('#state').textContent=text;lastLabel=text;}$('#stable').value=gate.progress;$('#raw').textContent={OPEN:'张开手掌',PINCH:'拇指食指捏合',VICTORY:'V 手势',POINT:'食指竖起',FIST:'握拳',UNKNOWN:'不确定',NO_HAND:'没有手'}[kind]||'—';$('#armed').textContent=gate.armed?'已准备':'未准备';$('#count').textContent=sessionCount;}
 function pulse(source,action='resonance'){window.physicalFeedback?.handleAction(action,source);$('#scene').contentWindow.postMessage({type:'echoes-gesture',action,source},'*');}
 function draw(points){ctx.clearRect(0,0,canvas.width,canvas.height);if(!points)return;ctx.strokeStyle=gate.armed?'#cdbf88':'#83b8ee';ctx.lineWidth=2;for(const [a,b] of links){ctx.beginPath();ctx.moveTo(points[a].x*canvas.width,points[a].y*canvas.height);ctx.lineTo(points[b].x*canvas.width,points[b].y*canvas.height);ctx.stroke();}ctx.fillStyle='#e1efff';for(const p of points){ctx.beginPath();ctx.arc(p.x*canvas.width,p.y*canvas.height,3,0,Math.PI*2);ctx.fill();}}
 function stop(){window.physicalFeedback?.stop();token++;active=false;if(stream)stream.getTracks().forEach(t=>t.stop());stream=null;video.srcObject=null;gate.reset();draw();feedback('NO_HAND');$('#start').disabled=false;$('#stop').disabled=true;$('#message').textContent='摄像头已停止，已释放设备。';}
 async function start(){
  const mine=++token;$('#start').disabled=true;$('#stop').disabled=false;
  try{
   if(!isSecureContext||!navigator.mediaDevices?.getUserMedia)throw new Error('当前页面无法使用摄像头，请用 Chrome／Edge 打开，或通过 localhost／HTTPS 运行。');
   $('#message').textContent='正在请求摄像头权限…';
   const incoming=await navigator.mediaDevices.getUserMedia({video:{width:{ideal:640},height:{ideal:480},facingMode:'user'},audio:false});
   if(mine!==token){incoming.getTracks().forEach(t=>t.stop());return;}
   stream=incoming;video.srcObject=stream;await video.play();
   $('#message').textContent='正在下载手部识别模型，首次启动可能需要等待…';
   if(!detector){
    const {HandLandmarker,FilesetResolver}=await import('https://cdn.jsdelivr.net/npm/@mediapipe/tasks-vision@0.10.14/vision_bundle.mjs');
    const runtime=await FilesetResolver.forVisionTasks('https://cdn.jsdelivr.net/npm/@mediapipe/tasks-vision@0.10.14/wasm');
    const loaded=await HandLandmarker.createFromOptions(runtime,{baseOptions:{modelAssetPath:'https://storage.googleapis.com/mediapipe-models/hand_landmarker/hand_landmarker/float16/1/hand_landmarker.task',delegate:'CPU'},runningMode:'VIDEO',numHands:1,minHandDetectionConfidence:.65,minHandPresenceConfidence:.65,minTrackingConfidence:.65});
    if(mine!==token){loaded.close();return;}detector=loaded;
   }
   if(mine!==token)return;
   active=true;gate.reset();lastVideo=-1;lastDetect=0;$('#message').textContent='识别已启动。先握拳准备，再选择张手、捏合、V 或单指动作。';
   stream.getVideoTracks()[0].addEventListener('ended',()=>{if(mine===token)stop();},{once:true});loop();
  }catch(error){if(mine!==token)return;stop();$('#message').textContent=error.name==='NotAllowedError'?'摄像头权限未获允许。请在浏览器设置中允许后重试。':error.name==='NotFoundError'?'没有找到摄像头，请连接设备后重试。':'启动失败：'+error.message+' 若模型下载失败，请检查网络后重试。';}
 }
 function loop(){if(!active)return;const now=performance.now();
  if(now-lastDetect>=70&&video.readyState>=2&&video.currentTime!==lastVideo){
   const elapsed=now-lastDetect;lastVideo=video.currentTime;lastDetect=now;
   try{const result=detector.detectForVideo(video,now);const points=result.landmarks?.[0];const kind=GestureCore.classify(points);if(gate.update(kind,now)){sessionCount++;pulse('camera',gate.action);}feedback(kind);draw(points);$('#fps').textContent=elapsed<1000?(1000/elapsed).toFixed(0)+' 次/秒':'—';}
   catch(error){stop();$('#message').textContent='识别中断：'+error.message;return;}
  }requestAnimationFrame(loop);
 }
 $('#start').onclick=start;$('#stop').onclick=stop;$('#demo').onclick=()=>pulse('demo');document.querySelectorAll('[data-demo]').forEach(button=>button.onclick=()=>pulse('demo',button.dataset.demo));$('#reset-count').onclick=()=>{sessionCount=0;gate.reset();feedback('NO_HAND');};
 document.addEventListener('visibilitychange',()=>{if(document.hidden&&active){stop();$('#message').textContent='页面已隐藏，摄像头已停止。回来后请重新开启。';}});
 addEventListener('pagehide',()=>{if(stream)stream.getTracks().forEach(t=>t.stop());detector?.close();});
})();

