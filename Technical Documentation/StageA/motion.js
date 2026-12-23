// 时间单位 ms。演示中只用时钟复现事件，实装时必须接收 WeaponBase 的完成或取消事件。
const el=id=>document.getElementById(id);
const clamp=x=>Math.max(0,Math.min(1,x));
const ease=x=>{x=clamp(x);return x*x*(3-2*x)};
const names=['强化装填','脏血不足','切枪中断'];
function state(mode,t,cut=false){
  const cancel=(mode===2 && t>=960)||(cut && t<1800);
  const paid=mode===0 && t>=1800;
  const done=mode!==2 && t>=1800;
  const progress=cancel?1-ease((t-960)/115):1;
  const pressure=ease((t-600)/1120)*progress*(1-ease((t-1860)/150));
  const fill=paid?ease((t-1870)/70):0;
  const lock=paid?ease((t-1940)/90):0;
  const eject=(ease((t-35)/185)-ease((t-350)/230))*progress;
  let phase,note;
  if(cancel){phase='切枪中断';note='原枪保留余弹，未消耗脏血'}
  else if(t<600){phase=t<280?'松开压扣':'推入弹匣';note='旧匣退出，新匣尚未结算'}
  else if(!done){phase='预备加压';note='压力上升，脏血暂不扣除'}
  else if(!paid){phase=t<1920?'机械闭锁':'普通就绪';note='脏血不足，补满普通弹匣'}
  else if(t<1940){phase='注入脏血';note='已扣除 3 点，弹量恢复至 8 发'}
  else if(t<2030){phase='压扣闭锁';note='供血接通，锁定储液窗'}
  else{phase='强化就绪';note='供血已接通，可立即开火'}
  if(cut){
    phase='原枪已收起';
    note=done?'已结算，保留本次装填结果':'结算前中断，保留原有弹量';
  }
  return {t,mode,cancel,paid,done,pressure,lock,fill,eject,phase,note,ammo:done?8:5,
    blood:mode===1?2:paid?3:6,bolt:cancel?0:ease(t/95)*(1-ease((t-(paid?1940:1800))/90))};
}
function apparatus(s){
  const {t,pressure,lock,fill,eject,bolt,cancel,paid}=s;
  const delta=paid?Math.round(3*(1-ease((t-1940)/75))*ease((t-1920)/20)):0;
  const cartridge=path('M3 0H17V23H19V26H0V23H2Z',C.ink)+box(4,2,11,20,'#667b7c')
    +box(6,4,7,16,'#1c383d')+box(2,23,15,2,t<300?'#829492':C.paper)
    +Array.from({length:t<300?5:8},(_,i)=>box(7,5+i*2,5,1,C.paper)).join('');
  // 先以薄荷色显示压力。只有在扣血之后，红色液柱才移动。
  const gauge=box(0,0,13,48,C.ink)+box(3,3,7,42,'#466463')+
    Array.from({length:10},(_,i)=>box(4,40-i*4,5,3,i<Math.floor(pressure*10)?C.mint:'#203539')).join('')
    +box(-2,0,17,3,C.paper)+box(-2,45,17,3,C.paper);
  const pipe='M110 308V156Q110 99 167 99H369Q396 99 396 126V168';
  const line=(w,c,dash='')=>`<path d="${pipe}" fill="none" stroke="${c}" stroke-width="${w}" ${dash} shape-rendering="geometricPrecision"/>`;
  let layers=box(0,0,862,5,'#7bb19e')+
    line(24,C.ink)+line(16,'#547978')+line(8,'#cce8dc')+
    (paid?line(10,'#e53852','pathLength="100" stroke-dasharray="'+(100*ease((t-1800)/70))+' 101"'):'')+
    box(166,82,12,34,C.ink)+box(169,84,6,30,C.paper)+box(324,82,12,34,C.ink)+box(327,84,6,30,C.paper)+
    at(77,164,gauge,5)+box(85,143,50,15,C.ink)+box(85,403,50,12,C.ink);
  // 机械匣闩与供血扣分开，普通装填也要落闩。
  const drop=Math.round(eject*16),shift=t<300?-Math.round(eject*4):Math.round(eject*5);
  const latch=box(3,27,9,6,C.ink)+box(4,27,6,4,'#64787b')+box(5,28,4,2,C.mint);
  const assembly=at(10+shift,28+drop,cartridge)
    +box(0,7,15,17,C.ink)+gun(lock,fill,pressure)
    +box(6,25,12,6,C.ink)+at(-Math.round(4*bolt),0,latch)
    +box(63,25,1,3,C.ink)
    +box(39,3,9,5,C.ink)+box(41,3,5,4,paid&&t>=1865?'#ff5365':C.paper)
    +box(29,28,3,10,'#677d7d')+box(24,34,3,5,C.ink)
    +box(73,8,6,2,C.ink)+box(74,8,4,1,C.mint);
  const baseY=112+delta;
  layers+=at(179,baseY,assembly,5);
  layers+=Array.from({length:16},(_,i)=>box(496+i*19,413,15,13,i<Math.round(pressure*16)?C.ink:'#6ca996')).join('');
  layers+=`<g font-family="Pixel" font-size="18" fill="#12272a"><text x="47" y="49">DE　/　回流式手枪</text>
    <text x="800" y="49" text-anchor="end">装填压力　${String(Math.round(pressure*100)).padStart(3,'0')}%</text>
    <text x="496" y="459">${cancel?'取消　/　原枪状态':paid?'闭合供血回路':s.done?'普通弹匣　/　供血断开':'等待结算　/　压力指示'}</text></g>`;
  return svg(862,486,layers);
}
function paint(mode,t,cut=false){
  const s=state(mode,t,cut);
  const marks=document.querySelectorAll('.tick');
  marks[2].textContent=mode===2?'960　中断':'1800　结算';
  marks[2].style.left=mode===2?'32%':'60%';
  marks[3].style.left=mode===0?'67.667%':'64%';
  marks[3].textContent=mode===0?'2030　强化闭锁':'1920　普通闭锁';
  el('mode').innerHTML='<span>0'+(mode+1)+'　/　'+names[mode]+'</span><span>DE</span>';
  el('phase').textContent=s.phase;
  el('note').textContent=s.note;
  el('ammo').textContent='0'+s.ammo;
  el('blood').textContent='00'+s.blood;
  el('blood').style.color=s.paid?'#ff98a5':C.paper;
  // 手动切走时撤下旧枪动画，只留原枪结算结果，拖动可返回时间轴。
  el('rig').innerHTML=cut?svg(862,486,at(178,88,gun(s.paid?1:0),5)+
    '<text x="431" y="424" text-anchor="middle" font-family="Pixel" font-size="24" fill="#101c20">原枪归档　/　已停止播放</text>'):apparatus(s);
  el('bottom').innerHTML=svg(32,16,coupler(s.paid?1:0))+'<strong>'+(s.paid?'强化匣':'普通匣')+'</strong><span>'+
    (s.cancel||cut?'原枪已收起':s.done?'可以开火':'可以中断')+'</span>';
  el('clock').innerHTML=(t/1000).toFixed(3)+' s<small>换弹基准　1.800 s</small>';
  el('progress').style.width=(100*(s.cancel?960:t)/3000)+'%';
  el('head').style.left=(100*t/3000)+'%';
  marks[3].style.display=mode===2?'none':'block';
  el('edge').innerHTML=s.cancel?'960 ms　切走原枪<span>中断后不再结算</span>':
     s.done?'结算完成<span>余下动效不阻塞开火或切枪</span>':'结算前可切枪取消<span>当前仍保留 5 发</span>';
  if(cut){
    el('progress').style.width=100*t/3000+'%';
    el('edge').textContent=s.done?'切枪只中断演出，保留已结算结果':'已中断，不扣血也不补弹';
  }
  el('seek').value=Math.floor(t);
  document.querySelectorAll('[data-mode]').forEach(b=>b.setAttribute('aria-pressed',+b.dataset.mode===mode));
  return s;
}
el('mark').innerHTML=flower();
const exporting=new URLSearchParams(location.search).has('export');
let mode=0,time=0,last,playing=!exporting,sound=false,audio;
function fit(){
  const k=Math.min(1,window.innerWidth/1280);
  el('stage').style.transform='scale('+k+')';
  el('wrap').style.width=1280*k+'px';el('wrap').style.height=720*k+'px';
}
fit();window.addEventListener('resize',fit);
function start(m,t=0,run=true){
  mode=m;time=t;last=performance.now();playing=run;
  el('play').textContent=run?'暂停':'播放';paint(m,t);
}
function frame(now){
  if(playing){
    const prev=time;
    time+=Math.max(0,now-last);
    if(time>=3000){mode=(mode+1)%3;time%=3000}
    if(sound)for(const [ms,hz] of hits(mode))if((prev>time||prev<ms)&&time>=ms)tick(hz);
    paint(mode,time);
  }
  last=now;requestAnimationFrame(frame);
}
function hits(m){return [[45,490],[545,310],[625,750],...(m===2?[[960,220]]:m===0?[[1800,360],[1940,850],[2030,255]]:[[1800,300],[1890,240]])]}
function tick(hz){
  const buf=audio.createBuffer(1,Math.floor(audio.sampleRate*.09),audio.sampleRate);
  const pcm=buf.getChannelData(0);for(let i=0;i<pcm.length;i++)pcm[i]=pulse(i/audio.sampleRate,hz);
  const node=audio.createBufferSource();node.buffer=buf;node.connect(audio.destination);node.start();
}
function pulse(t,hz){
  return Math.exp(-58*t)*(.24*Math.sin(6.283185*hz*t)+.15*Math.sin(6.283185*hz*2.78*t)+.12*Math.sin(6.283185*hz*5.35*t));
}
if(exporting){el('buttons').hidden=true;el('buttons').style.display='none';paint(0,0)}
else{
  el('play').onclick=()=>start(mode,time,!playing);
  el('again').onclick=()=>start(mode);
  el('cut').onclick=()=>{
    playing=false;
    el('play').textContent='继续预览';
    paint(mode,time,true);
  };
  el('seek').oninput=e=>start(mode,+e.target.value,false);
  document.querySelectorAll('[data-mode]').forEach(b=>b.onclick=()=>start(+b.dataset.mode));
  el('sound').onclick=()=>{audio??=new AudioContext();audio.resume();sound=!sound;el('sound').setAttribute('aria-pressed',sound)};
  start(0);requestAnimationFrame(frame);
}
