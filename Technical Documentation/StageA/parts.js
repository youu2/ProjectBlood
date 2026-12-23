// A2 与 A4 共用的画面元件。所有坐标均为设计稿像素。
const C={ink:'#101c20',paper:'#f3f4e9',mint:'#86edca',acid:'#c5ff32',armor:'#54ebeb',
  dirty:'#ff8799',red:'#d73250',bullet:'#ff2b42',warn:'#ffe543',xp:'#74f533',focus:'#f6fff7'};
function svg(w,h,body) {
  return '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 '+w+' '+h+'" style="display:block" shape-rendering="crispEdges">'+body+'</svg>';
}
function box(x,y,w,h,color){
  return `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${color}"/>`;
}
function path(d,color){return `<path d="${d}" fill="${color}"/>`}
function at(x,y,shape,scale=1){
  return `<g transform="translate(${x} ${y}) scale(${scale})">${shape}</g>`;
}
function flower(){
  return svg(48,48,[0,90,180,270].map(angle=>`<path transform="rotate(${angle} 24 24)" fill="currentColor" d="M24 21C22 21 17 13 17 9A7 7 0 1 1 31 9C31 13 26 21 24 21Z"/>`).join(''));
}
// 32 × 16。中间的桥接段仅在接通时出现，外框永远保留。
function coupler(lock,fill=lock,metal=C.paper){
  const gap=Math.round(4*(1-lock)), left=4-gap,right=22+gap;
  return box(left,0,6,16,metal)+box(right,0,6,16,metal)+
    box(left+6,2,4,3,metal)+box(left+6,11,4,3,metal)+
    box(right-4,2,4,3,metal)+box(right-4,11,4,3,metal)+
    (lock===1?box(14,2,4,3,metal)+box(14,11,4,3,metal):'')+
    box(left+6,6,Math.round((right-left-6)*fill),4,'#ff5365');
}
function gun(lock,fill=lock,pressure=0){
  // 侧面结构图，枪管朝右。滑套、压扣、储液窗各自运动。
  const slip=Math.round(5*pressure);
  const body=path('M4 8H10V3H17V7H83V4H91V8H96V25H75V29H54V41H32L29 51H6L12 29H4Z',C.ink)
    +path('M17 26H35L29 46H11Z','#50696a')+path('M18 30H30L26 43H14Z','#263b40')
    +path('M36 29H50V37H34Z','#8ca7a2')+path('M38 29H41V34H44V35H38Z',C.ink)
    +box(81,12,15,10,'#394e52')+box(90,12,3,10,'#829896')+box(94,14,2,5,C.ink)
    +box(14,44,12,2,C.mint)+[0,1,2,3].map(i=>box(18-i,32+i*3,8,1,'#466266')).join('');
  const slide=path('M6 8H13V5H16V8H81V6H87V10H89V21H79V24H8V19H6Z',C.paper)
    +path('M8 19H26V22H79V19H89V22H81V25H8Z','#97ada9')+box(9,9,77,2,'white')
    +[0,1,2,3].map(i=>box(12+i*3,12,2,6,'#687b7e')).join('')
    +box(65,13,14,4,C.ink)+box(67,14,Math.round(10*pressure),2,C.mint);
  return body+at(-slip,0,slide)+box(25,7,38,21,C.ink)+at(28,9,coupler(lock,fill))
    +[0,1,2].map(i=>box(58+i*5,25,4,3,fill>i/3?'#ff5365':'#506469')).join('');
}
function hatch(on){
  return path('M7 52V11L16 2H80L89 11V52Z',C.ink)
    +path('M9 51V12L17 4H79L87 12V51H81V14L76 10H20L15 15V51Z',C.paper)
    +box(16,15,31,34,'#385158')+box(49,15,31,34,'#385158')
    +path('M16 16H47V22H22V45H16ZM49 16H80V45H74V22H49Z','#566c6f')
    +box(29,20,38,20,C.ink)+at(32,22,coupler(on))
    +box(9,24,4,12,C.mint)+box(83,24,4,12,C.mint)+box(38,5,20,3,C.mint)
    +Array.from({length:10},(_,i)=>at(14+i*7,48,path('M0 3L3 0H7L4 3Z',C.paper))).join('');
}
function panel(on,ammo=5){
  return `<div class="hud"><div class="mag">${svg(32,16,coupler(on))}<b>${on?'强化':'普通'}</b></div>
    <div class="rounds"><strong>0${ammo}</strong> / 08</div><div class="bank">脏血　<span>006 / 100</span></div></div>`;
}
function mast(code,title,sub){
  return `<header><div class="logo">${flower()}</div><h1>${title}</h1><div class="sub">${sub}</div><div class="code">PB　/　${code}</div></header>`;
}
