// 从仓库根目录执行 node Tools/Rook.cjs。48px 原生部件，坐标向右、向下。
// 图集仅存头盔、胸甲、鞋和刀。姿势在 Unity 的 Rook 控制器和动画片段中编辑。
const fs = require('node:fs'), z = require('node:zlib'), crypto = require('node:crypto')
if (require('node:child_process').execFileSync('git',['branch','--show-current']).toString().trim() !== 'Al-autonomous-development') throw Error('branch')
const palette = {
  '#':'090d19', k:'141829', d:'24293e', s:'383f57', m:'555e76', a:'79869f',
  b:'a9bdd2', h:'ddf5ff', w:'ffffff', r:'8d213d', R:'ff3345', P:'ff9a85',
  o:'ee5425', O:'ffad49', c:'35dbe6', C:'a8ffff'
}
const W=144,H=192, data=Buffer.alloc((W*4+1)*H), poses=[]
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
function part(x,y,dir,start,end){
  const side=dir===1||dir===2
  for(let j=start;j<end;j++){
    let line=dir>=2 && j>=9 && j<=32 ? rear[j-9] : shell[j]
    if(side && j>=9 && j<=20){
      const band=['#########','#aabbbba#','#msOmOmd#','#mmsOOsd#','#msOmOmd#','#########'][j-10]
      line=('#sdd'+line.slice(1,20)+'#')
      if(band)line=band+line.slice(9)
    }
    if(side && j>=22 && j<32)line='#ams'+line.slice(1,20)+'#'
    stamp(x-12,y+j,[line])
  }
}
// 头盔支点在颈缘，胸甲上端多留一行暗衬，低头时不透底。
for(let d=0;d<4;d++){
  pose(0,d,'helmet_'+d,24,25)
  part(24,4,d,0,21)
  pose(1,d,'body_'+d,24,30)
  bar(14,23,20,2,'#')
  part(24,4,d,21,31)
  bar(13,34,22,1,'#')
}
pose(2,0,'boot',24,35)
stamp(19,35,foot)
pose(2,1,'heel',24,35)
stamp(19,35,foot)
bar(21,42,6,1,'d');bar(22,39,3,1,'o')
pose(2,2,'hilt',20,23)
stamp(14,20,['.###########','#bbaaabaabb#','#msoOOOosdk#','#sdk#####kk#','#kdsaasmdsk#','.##kkkkkk##'])
pose(2,3,'edge',12,23)
for(let u=0;u<24;u++){
  const r=u<18?3:u<22?2:1
  bar(12+u,23-r,1,r*2+1,'#');bar(12+u,24-r,1,r*2-1,'c')
  dot(12+u,24-r,'w');if(r===3)dot(12+u,23,'C')
}
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(type,b){const raw=Buffer.concat([Buffer.from(type),b]);return Buffer.concat([u32(b.length),raw,u32(z.crc32(raw))])}
const out='Assets/Resources/Reclaimer/Rook.png'
function png(w,h,buf){
  return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(buf)),chunk('IEND',Buffer.alloc(0))])
}
fs.writeFileSync(out,png(W,H,data))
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
