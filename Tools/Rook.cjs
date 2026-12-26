// 从仓库根目录执行 node Tools/Rook.cjs。48px 原生部件，坐标向右、向下。
// 每行十格。前四行依次为四向待机、移动躯干与独立脚部。其下是翻滚、袖剑、刀刃与上下刺击。
const fs = require('node:fs'), z = require('node:zlib'), crypto = require('node:crypto')
if (require('node:child_process').execFileSync('git',['branch','--show-current']).toString().trim() !== 'Al-autonomous-development') throw Error('branch')
const palette = {
  '#':'090d19', k:'141829', d:'24293e', s:'383f57', m:'555e76', a:'79869f',
  b:'a9bdd2', h:'ddf5ff', w:'ffffff', r:'8d213d', R:'ff3345', P:'ff9a85',
  o:'ee5425', O:'ffad49', c:'35dbe6', C:'a8ffff'
}
const W=480,H=432, data=Buffer.alloc((W*4+1)*H), poses=[]
let col,row
function pose(x,y,name,px=24,py=44) {
  col=x; row=y
  poses.push({name:'Rook_'+name,x:x*48,y:H-48-y*48,px:px/48,py:1-py/48})
}
function dot(x,y,c){
  if(!palette[c])return
  if(x<0||x>=48||y<0||y>=48)throw Error([col,row,x,y])
  data.writeUInt32BE(parseInt(palette[c]+'ff',16),(y+row*48)*(W*4+1)+1+4*(x+col*48))
}
function stamp(x,y,lines,mirror=false){
  lines.forEach((l,j)=>[...l].forEach((c,i)=>dot(x+(mirror?-i:i),y+j,c)))
}
function bar(x,y,w,h,c){for(let j=0;j<h;j++)for(let i=0;i<w;i++)dot(x+i,y+j,c)}
const shell=[
'........########........',
'......##bhhhhhba##......',
'....##bhwwwhbbaamm##....',
'...#bwwhhbaaaammmsss#...',
'..#bhhbaammmmmmmssssd#..',
'.#bhbaammmmmmmssssssda#.',
'.#baammmmmssssssssdddb#.',
'#bbaammssssssddddddkkab#',
'#baamssssddddkkkkkkkkdb#',
'##########ddd###########',
'#abbasdd#drRrd#dddsaaab#',
'#amsdk###drRrd###kkdsma#',
'#msdk####drRrd####kkdsm#',
'#msk#ddddsrRrsdddd#kkds#',
'#ddk#rRRRRRPRRRRRr#kkdd#',
'#kkk#rrrrrrRrrrrrr#kkkk#',
'#sdk#ddddkrRrkdddd#kkds#',
'#adkk#kk#drRrd#kk#kkkda#',
'#mbsd##k#drRrd#k##kdsam#',
'#dmahba##drRrd##abbbamd#',
'#kdsmmms##ddd##smmmmsdk#',
'########################',
'#bbbaaaasoOOOOosaaababb#',
'#aammmsso######osssmama#',
'#amssdsmo#d#d#dosddsssm#',
'#msddksmo#d#d#dosdcccds#',
'#msddkso##d#d#d#osccdds#',
'#sddkso##kd#d#dk#osdkds#',
'#ddkso##smmommasd#oskkd#',
'#kkso##sbaaoammmdd#oskk#',
'#do##kdsbamommmsddk##od#',
'#kkkdkdsmamommsddkkdkkk#',
'#amsdk##dssossdk##kdsma#',
'#sssdkk##########kkddss#',
'#dkk#ammmssssssmmma#kkd#',
'#kkk#dssssssssssssd#kkk#',
'##########....##########']
const foot=['#bammssd#','#msdkkkd#','#dkk###k#','#abaaass#','#bsdddkd#','#mskkkdd#','#sbbamsd##','#RPdRrkkk#','##########']
const rear=[
 '#bammmssssssssssssssmab#',
 '#asdk##############kdsa#',
 '#msdkbbaaaaaaaammmdkdsm#',
 '#ddkkssddddddddddskkkdd#',
 '#amdk##############kdma#',
 '#msdk#sdddddddddds#kdsm#',
 '#ddkk#kkkksbbskkkk#kkdd#',
 '#kkk##ddkkdaadkkdd##kkk#',
 '#dkd##smskkddkksms##dkd#',
 '#ammmssaabbbbbbaassmmma#',
 '#baaamsd######dsmaaamab#',
 '#ammssd##kddk##dssmmmma#',
 '########################',
 '#hbbbaaa#dbbd#aaabbbbba#',
 '#baammmm#dhhd#mmmmmaamb#',
 '#aamsdam#dbbd#masdamaaa#',
 '#ammmmmmm####mmmmmmmmma#',
 '#msmmmmmsoooosmmmmmmssm#',
 '#sdddddo#d#d#d#odddddds#',
 '#dkkkkko#s#s#s#okkkkkkd#',
 '#dkkkkko#k#k#k#okkkkkkd#',
 '#dkkkkko#k#k#k#okkkkkkd#',
 '#kkkdddo#######odddkkkk#',
 '#msddkk##saas##kkkddssm#']
function body(x,y,dir,lean=0,tuck=0){
  const side=dir===1||dir===2
  for(let j=0;j<shell.length-tuck;j++){
    const dx=Math.round(lean*Math.max(0,1-j/32))
    let line=dir>=2 && j>=9 && j<=32 ? rear[j-9] : shell[j]
    if(side && j>=9 && j<=20){
      const band=['#########','#aabbbba#','#msOmOmd#','#mmsOOsd#','#msOmOmd#','#########'][j-10]
      line=('#sdd'+line.slice(1,20)+'#')
      if(band)line=band+line.slice(9)
    }
    if(side && j>=22 && j<32)line='#ams'+line.slice(1,20)+'#'
    stamp(x-12+dx,y+j,[line])
  }
}
function feet(a,b,y1,y2,dir){
  const side=dir===1||dir===2
  stamp(b+4,y2,foot,true)
  if(side)stamp(a+4,y1,foot,true)
  else stamp(a-5,y1,foot)
  if(dir>=2){
    for(const [x,y] of [[a,y1],[b,y2]]){bar(x-3,y+7,6,1,'d');bar(x-2,y+4,3,1,'o')}
  }
}
// 原版 PlayerMove 驱动两只刚性鞋和躯干。移动时仅切朝向，不重画鞋的形状。
for(let d=0;d<4;d++){
  for(let i=0;i<2;i++){
    pose(i,d,'idle_'+d+'_'+i)
    body(24,4+i,d)
    feet(17,31,35,35,d)
  }
  pose(2,d,'walk_'+d)
  body(24,4,d,0,6)
}
pose(3,0,'boot',24,35)
stamp(19,35,foot)
pose(3,1,'heel',24,35)
stamp(19,35,foot)
bar(21,42,6,1,'d');bar(22,39,3,1,'o')
// 收身、蹬地、过肩、抱膝、伸脚。收身深度和重心沿各自的轨迹变化。
const rollKeys=[
 [0,25,2,0],[30,24,4,3],[72,24,6,7],[111,24,8,8],
 [155,24,9,9],[205,24,9,9],[250,24,8,8],[300,24,6,7],
 [342,24,4,3],[360,24,1,0]]
rollKeys.forEach(([deg,cy,t,lift],i)=>{
  pose(i,4,'roll_'+i,24,24)
  body(23,4+t,1,3,t+1)
  feet(18+Math.floor(t/2),30,35-lift,35-lift,1)
  const a=deg*Math.PI/180, c=Math.cos(a),s=Math.sin(a)
  const lines=Array.from({length:48},(_,j)=>data.subarray((j+row*48)*(W*4+1)+1+col*192))
  const src=lines.map(l=>Buffer.from(l.subarray(0,192)))
  for(let j=0;j<48;j++)for(let k=0;k<48;k++){
    const u=Math.round(24+(k-24)*c+(j-cy)*s),v=Math.round(24-(k-24)*s+(j-cy)*c)
    const p=src[v]&&u>=0&&u<48?src[v].readUInt32BE(u*4):0
    if(p&&(j===0||j===47||k===0||k===47))throw Error('roll edge '+i)
    lines[j].writeUInt32BE(p,k*4)
  }
})
// 身体与刃分层。左右共用镜像，朝上回刺露出背部检修口。
const stabKeys=[[0,2,4,6],[1,3,6,8],[-2,2,-2,7],[-2,1,-1,6],[1,0,2,7],[4,2,5,9],[3,2,4,8],[1,1,2,6]]
for(const [rowIndex,dir,prefix] of [[5,1,'blade_'],[7,3,'north_'],[8,0,'south_']]){
  stabKeys.forEach(([dx,dy,lean,spread],i)=>{
    pose(i,rowIndex,prefix+i)
    const side=dir===1
    body(24+(side?dx:0),4+dy,dir,side?lean:0,dy+1)
    feet(24-spread,24+spread,35-(i===1?4:0),35,dir)
  })
}
// 独立伸缩的腕刃模块，无手掌、手臂。
for(let i=0;i<5;i++){
  pose(4+i,6,'edge_'+i,4,24)
  const x=[16,18,20,22,21][i],len=[0,5,12,24,19][i]
  stamp(x-10,20,['.###########','#bbaaabaabb#','#msoOOOosdk#','#sdk#####kk#','#kdsaasmdsk#','.##kkkkkk##'])
  for(let u=0;u<len;u++){
    const r=u<len-6?3:u<len-2?2:1
    bar(x+u,23-r,1,r*2+1,'#');bar(x+u,24-r,1,r*2-1,'c')
    dot(x+u,24-r,'w');if(r===3)dot(x+u,23,'C')
  }
}
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(type,b){const raw=Buffer.concat([Buffer.from(type),b]);return Buffer.concat([u32(b.length),raw,u32(z.crc32(raw))])}
const out='Assets/Resources/Reclaimer/Rook.png'
function png(w,h,buf){
  return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(buf)),chunk('IEND',Buffer.alloc(0))])
}
fs.writeFileSync(out,png(W,H,data))
// 旧路径在两场景与 UI 图集中共享。沿用 GUID，按 Face 的宽高比取胸像。
const portrait=Buffer.alloc(193*54)
for(let j=0;j<32;j++)
  data.copy(portrait,(j+6)*193+1+15*4,(j+4)*(W*4+1)+1+12*4,(j+4)*(W*4+1)+1+36*4)
fs.writeFileSync('Assets/Art/Sprites/UI/Amongus.png',png(48,54,portrait))
// 仅首次导入前创建切片，按名称稳定生成 ID，后续重绘保留手调参数。
if(!fs.existsSync(out+'.meta') || process.argv.includes('--reset-slices')){
  const template=fs.readFileSync('Assets/Resources/Reclaimer/player_idle.png.meta','utf8')
  let slices='',ids=''
  for(const {name,x,y,px,py} of poses){
    const id=z.crc32(Buffer.from(name)),guid=crypto.createHash('md5').update(name).digest('hex')
    ids+='\n      '+name+': '+id
    slices+='\n    - serializedVersion: 2\n      name: '+name+'\n      rect:\n        serializedVersion: 2\n        x: '+x+'\n        y: '+y+'\n        width: 48\n        height: 48\n      alignment: 9\n      pivot: {x: '+px+', y: '+py+'}\n      border: {x: 0, y: 0, z: 0, w: 0}\n      outline: []\n      physicsShape: []\n      tessellationDetail: 0\n      bones: []\n      spriteID: '+guid+'\n      internalID: '+id+'\n      vertices: []\n      indices:\n      edges: []\n      weights: []'
  }
  fs.writeFileSync(out+'.meta',template.replace(/guid: \w+/,'guid: 5cd04ada0d5f42b9ac713a105cf65549')
    .replace('spriteMode: 1','spriteMode: 2').replace('spritePixelsToUnits: 29.25','spritePixelsToUnits: 46')
    .replace('sprites: []','sprites:'+slices).replace('nameFileIdTable: {}','nameFileIdTable:'+ids))
}
