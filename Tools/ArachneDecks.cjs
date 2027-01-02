// 根目录执行 node Tools/ArachneDecks.cjs，Node 22.2+。单位均为原生像素，坐标从左上计。
// --sample 只输出 Logs 内的首件，正式导出不覆盖已有导入设置。
const fs = require('node:fs'), z = require('node:zlib')
const {execFileSync} = require('node:child_process')
if (execFileSync('git', ['branch','--show-current'], {encoding:'utf8'}).trim() !== 'Al-autonomous-development')
    throw Error('请在开发分支生成资源')
const sample = process.argv.includes('--sample')
const root = 'Assets/Resources/', dir = root+'Arachne03/'
if (!sample) fs.mkdirSync(dir,{recursive:true})
let W,H,buf
function init(w,h) {
    W=w; H=h; buf=Buffer.alloc((4*w+1)*h)
}
function r(x,y,w,h,c,a=255) {
    if(x<0||y<0||x+w>W||y+h>H||!Number.isInteger(x+y+w+h)) throw Error([x,y,w,h,W,H])
    const rgba=parseInt(c,16)*256+a
    for(let j=y;j<y+h;j++) for(let i=x;i<x+w;i++) buf.writeUInt32BE(rgba,1+i*4+j*(4*W+1))
}
function cut(x,y,w,h,n,c) {
    for(let i=0;i<h;i++){
        const d=Math.max(0,n-Math.min(i,h-1-i))
        r(x+d,y+i,w-d*2,1,c)
    }
}
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(tag,data) {
    const body=Buffer.concat([Buffer.from(tag),data])
    return Buffer.concat([u32(data.length),body,u32(z.crc32(body))])
}
function save(key,dungeon=false) {
    if(sample && !['Bulkheads','Line11','Dock1','Products','ReactorGateH','ReactorGateV','LowerDeck','DriftField','FrostRim','Vapour','CaseMotion','CaseFlare','StandReady','StandEmpty'].includes(key)) return
    const file=(sample?'Logs/Arachne-':dungeon?root+'Dungeons/':dir)+key+'.png'
    const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([u32(W),u32(H),Buffer.from([8,6,0,0,0])])),
        chunk('IDAT',z.deflateSync(buf,{level:9})),chunk('IEND',Buffer.alloc(0))])
    if(!fs.existsSync(file)||!fs.readFileSync(file).equals(png)) fs.writeFileSync(file,png)
    if(!sample&&!fs.existsSync(file+'.meta')) {
        let meta=fs.readFileSync(root+'Clinic01/SterileDeck.png.meta','utf8')
        if(key==='DriftField'||key==='FrostRim')meta=meta.replace('sRGBTexture: 1','sRGBTexture: 0')
        if(key==='DriftField')meta=meta.replace('filterMode: 0','filterMode: 1')
            .replace('wrapU: 1','wrapU: 0').replace('wrapV: 1','wrapV: 0')
        fs.writeFileSync(file+'.meta',meta.replace(/guid: \w+/,'guid: '+require('node:crypto').randomUUID().replaceAll('-','')))
    }
}

// 与第一章共用 4×7 像素字形。
const font = {
    A:'699f999', B:'e99e99e', C:'7888887', D:'e99999e', E:'f88e88f', F:'f88e888', G:'788b997',
    H:'999f999', I:'e44444e', J:'7222296', K:'99aca99', L:'888888f', M:'9ff9999', N:'9ddbb99',
    O:'6999996', P:'e99e888', Q:'69999b7', R:'e99ea99', S:'788611e', T:'f222222', U:'9999996',
    V:'9999966', W:'9999ff9', X:'9966699', Y:'9996222', Z:'f11248f', ' ':'0000000', '-':'000f000',
    0:'6999996', 1:'2622227', 2:'691248f', 3:'e11611e', 4:'1359f11', 5:'f88e11e', 6:'688e996',
    7:'f112244', 8:'6996996', 9:'6997116'
}
function type(x,y,s,c,k=1,lean=false) {
    for(const ch of s) {
        for(let j=0;j<7*k;j++) for(let i=0;i<4;i++)
            if(parseInt(font[ch][Math.floor(j/k)],16)&(8>>i)) r(x+k*i+(lean?Math.floor((7*k-j)/4):0),y+j,k,1,c)
        x+=5*k
    }
}

// 冷眠舱。冷白搪瓷、钴蓝绝热层、朱红封条、偏青的状态灯。
const ink='090e20',night='131c39',lapis='223577',mid='3e54a1',edge='627fc5',
    haze='829ed0',frost='b4d5eb',white='e4e7ef',cyan='77e5f0',
    wine='501532',blood='93203b',red='d52d46',rose='ff6264'
function line(x,y,u,v,c,t=1){
    const n=Math.max(Math.abs(u-x),Math.abs(v-y),1)
    for(let i=0;i<=n;i++)r(Math.round(x+(u-x)*i/n),Math.round(y+(v-y)*i/n),t,t,c)
}
// 图 09 的三段内凹和向下的尖端。两档独立控制负形。
function seal(x,y,c,big=false){
    const step=big?14:8, bar=big?4:2, stem=big?16:9
    r(x,y,step*2+bar,bar,c)
    for(let i=0;i<3;i++){
        const a=x+i*step
        r(a,y,bar,stem,c)
        const rows=big?[[0,6],[0,7],[0,8],[4,4],[4,4],[4,4],[0,8],[0,7],[0,6],[0,4],[0,3],[0,2],[0,1]]:
            [[0,4],[0,5],[2,3],[0,5],[0,4],[0,2],[0,1]]
        rows.forEach(([l,w],j)=>r(a+l,y+stem+j,w,1,c))
    }
}
function halo(x,y,R,c){
    for(let j=-R;j<=R;j++)for(let i=-R;i<=R;i++){
        const d=Math.hypot(i,j)/R,a=(Math.atan2(j,i)/Math.PI*10+11+(d>.82?.12:0))%1
        if(d>=.52 && (d<.64 || (d<1 && a<.6-(d-.62)*1.3))) r(x+i,y+j,1,1,c)
    }
}
function knife(x,y,c,flip=false){
    const q=(a,b,w,h)=>r(x+(flip?42-a-w:a),y+b,w,h,c)
    q(0,3,42,1);q(4,2,36,1);q(10,1,16,1);q(22,0,4,6);q(29,1,9,1);q(30,4,8,1);q(39,1,2,4)
}
function icon(x,y,id,c){
    if(id%3===0)seal(x-10,y-8,c)
    if(id%3===1)halo(x,y,11,c)
    if(id%3===2){knife(x-21,y-7,c);knife(x-21,y+1,c,true)}
}
function face(x,y,i){
    r(x,y,32,16,ink);r(x+1,y+1,30,12,night)
    r(x+1,y+1,30,2,mid);r(x+2,y+3,28,1,lapis)
    if(i%3===0){
        for(let j=0;j<6;j++){r(x+4+j*4,y+5,3,7,ink);r(x+4+j*4,y+5,1,5,lapis)}
        r(x+12,y+6,8,1,cyan)
    }else{
        cut(x+3,y+4,26,8,2,lapis);r(x+5,y+5,8,1,edge)
        r(x+19,y+5,7,5,ink);r(x+20,y+6,2,2,i%2?cyan:red)
    }
    for(let j=0;j<4;j++)r(x+2+((j*7+i*5)%28),y,1,1+(i+j*7)%5,haze)
}
function strap(x,y,w,h){
    r(x,y,w,h,wine);r(x+1,y,w-2,h,blood);r(x+1,y,w-3,h-3,red);r(x+2,y,1,h-4,rose)
    for(let j=0;j<3;j++)r(x+3,y+4+j*3,w-6,1,wine)
    r(x+1,y+h-9,w-2,4,ink);r(x+2,y+h-9,w-4,1,haze)
}
function frostRim(x,y,w,seed){
    for(let j=0;j<w;j++){
        let d=Math.max(0,Math.round(2*Math.sin(j*.22+seed)+(j*53+seed*3)%7*.55-1))
        if(d)r(x+j,y,1,d,haze)
        if(d>2)r(x+j,y,1,d-2,frost)
        if(seed%3===1 && j<w-2 && j>0){
            const len=Math.floor((.5+.5*Math.cos(j*.47+seed))*(3+((j*17+seed)%8)))
            if(len>0)r(x+j,y,1,len,haze)
            if(len>2)r(x+j,y,1,len-2,frost)
            if(len>4)r(x+j,y,1,len-4,white)
        }
    }
}
function wall(x,y,i){
    r(x,y,32,32,ink);face(x,y+32,i)
    const vertical=i>=7&&i<=13
    if(vertical){
        r(x+1,y,30,32,mid)
        for(const a of [2,26]){r(x+a,y,4,32,lapis);r(x+a,y,1,32,haze)}
        r(x+7,y,18,32,night)
        for(const a of [8,16,21]){r(x+a,y,3,32,mid);r(x+a,y,1,32,edge)}
        if(i===11){cut(x+3,y+2,26,28,4,ink);seal(x+6,y+8,frost);return}
        if(i===7||i===13)strap(x+9,y,12,32)
        else if(i===9){
            cut(x+3,y+1,26,30,4,night);cut(x+5,y+2,22,26,5,mid)
            for(let j=0;j<3;j++){
                r(x+8+j*6,y+5,4,19,lapis);r(x+9+j*6,y+6,2,15,haze)
            }
            frostRim(x+5,y+2,21,i)
        }else if(i===12){
            cut(x+4,y+1,24,30,3,haze);cut(x+5,y+2,22,25,3,edge)
            r(x+7,y+5,18,3,frost);r(x+7,y+22,18,3,mid)
            type(x+11,y+12,'03',night)
        }
        else{
            cut(x+3,y+6,26,18,4,ink);cut(x+4,y+7,24,14,3,edge)
            r(x+5,y+8,22,2,frost);r(x+8,y+12,16,6,lapis)
            if(i===8)r(x+10,y+13,12,2,cyan)
            else for(let a=10;a<=20;a+=4)r(x+a,y+12,2,6,night)
        }
        return
    }
    cut(x+1,y+1,30,30,3,mid);cut(x+2,y+2,28,26,3,edge)
    r(x+4,y+3,24,2,haze);r(x,y+28,32,2,lapis)
    if(i===3){
        cut(x+3,y+4,26,23,3,night);seal(x+6,y+7,frost)
    }else if(i===0||i===5){
        for(const a of [7,17]){
            r(x,y+a,32,9,night);r(x,y+a+1,32,6,lapis);r(x,y+a+2,32,2,haze)
        }
        if(i===5)strap(x+14,y,12,32)
    }else if(i===14||i===1){
        cut(x+4,y+5,24,21,5,lapis);cut(x+5,y+6,22,18,4,i===14?mid:night)
        if(i===14)type(x+7,y+8,'01',frost,2)
        else for(let k=0;k<5;k++){r(x+8,y+8+k*3,16,2,mid);r(x+8,y+8+k*3,12,1,haze)}
    }else if(i===4||i===15){
        cut(x+4,y+6,24,20,3,haze);r(x+6,y+8,20,1,frost)
        for(const a of [6,23])r(x+a,y+21,3,2,lapis)
        if(i===4)strap(x+7,y,10,32)
        else{r(x+17,y+11,9,7,night);r(x+19,y+13,5,1,cyan)}
    }else{
        cut(x+5,y+5,22,21,4,ink);cut(x+7,y+6,18,17,4,lapis)
        for(let j=0;j<4;j++)r(x+9+j*3,y+8,2,10-j,mid)
        r(x+9,y+20,14,1,cyan)
    }
    frostRim(x+3,y+2,26,i)
}
function chamber(y){
    r(0,y,160,32,ink)
    for(let j=0;j<5;j++)face(j*32,y+32,j)
    for(let j=0;j<3;j++){
        const x=j*49+7
        cut(x,y,48,31,6,mid);cut(x+1,y+1,46,27,5,haze)
        cut(x+3,y+3,42,23,5,frost);cut(x+4,y+4,40,20,5,night)
        cut(x+6,y+5,36,17,5,lapis)
        // 冰下头枕、面罩和右侧肩托，束带穿过锁扣。
        cut(x+24,y+7,13,13,4,night);cut(x+25,y+7,10,10,3,haze)
        r(x+25,y+12,10,4,mid);r(x+27,y+13,7,1,cyan)
        cut(x+7,y+6,17,15,3,edge);strap(x+10,y,12,32)
        frostRim(x+23,y+4,16,j);r(x+25,y+25,12,2,white)
    }
}
const prints=require('./ArachnePrints.cjs')({r,cut,type,face,halo,knife,ink,red,rose,mid})
const words=['ARACHNE','SILENCE','MORS','LEAVE BLUE','CRYOSLEEP','SEE RED','SUM QUOD ERIS','ARACHNE','MORS VINCIT OMNIA']
function screen(y,i){
    const bg=[ink,wine,red][i%3],fg=i%3===2?ink:white,accent=i%3===0?red:frost
    r(0,y,224,32,ink);cut(1,y+1,222,29,3,mid);cut(2,y+2,220,26,2,bg)
    for(let j=0;j<7;j++)face(j*32,y+32,i+j)
    const title=words[i],k=title.length>10?1:i===0||i===2||i===5?3:2
    const left=i%2?76:11
    type(left,y+(k===1?6:k===3?4:5),title,fg,k)
    if(k===1)type(left,y+15,'ARACHNE',accent)
    else if(k===2)for(let j=0;j<24;j++)r(left+3*j,y+22,1+(j%2),2,accent)
    const x=i%2?37:185
    if(i%3===1){
        halo(x,y+15,13,accent)
        for(let j of [-1,1])halo(x+j*21,y+15,6,red)
    }else if(i===6){
        for(let j=-1;j<=1;j++)seal(x+j*22-10,y+7,j===0?white:red)
    }else if(i%3===0){
        seal(x-10,y+7,white)
        for(let a of [-1,1])for(let j=0;j<5;j++)
            r(x+a*(16+j*3),y+5+j*2,2,21-4*j,red)
    }else for(let j=-1;j<=1;j++)knife(x-21,y+12+j*8,ink,j===0)
    const a=i%2?184:120
    for(let j=0;j<7;j++)for(let h=0;h<6;h++)if((j+h+i)%3===0)r(a+j*5,y+5+h*4,2,1,accent)
    if(i===4)type(110,y+10,'0'+(i+1),fg)
}
init(224,288)
screen(0,0);screen(48,1);screen(240,2)
for(let i=0;i<14;i++)wall(i%7*32,96+48*Math.floor(i/7),i)
chamber(192);wall(160,192,14);wall(192,192,15)
save('Bulkheads')
init(224,576)
for(let i=3;i<9;i++)screen((i-3)*48,i)
for(let i=0;i<6;i++)prints.screen((i+6)*48,i)
save('Products')
for(let i=0;i<6;i++){init(32,48);wall(0,0,[0,1,2,4,14,15][i]);save('ReactorWall'+i,true)}

// 隔热地板。只在边缘开孔，冰晶集中在外围，中央保持安静。
const deck='25335a',lip='354878',seam='172043',cool='455f91',dye='783956'
function tile(x,y,i){
    r(x,y,32,32,seam);cut(x+1,y+1,31,31,2,lip)
    cut(x+1,y+2,31,30,2,[deck,'27385e','233257','25365d',deck,'29385d'][i])
    r(x+4,y+30,24,1,'232f4e')
    for(const u of [3,28])for(const v of [3,28])r(x+u,y+v,1,1,seam)
    if(i===2||i===4){
        for(let a=0;a<3;a++)r(x+6+a*3,y+5,2,1,lip)
        r(x+18,y+5,8,1,lip)
    }
    if(i===3)for(let a=6;a<25;a+=4)r(x+a,y+26,2,2,seam)
    if(i===5)for(let a=0;a<6;a++)r(x+6+a*3,y+6,2,4,lip)
}
for(let i=0;i<6;i++){init(32,32);tile(0,0,i);save('ReactorFloor'+i,true)}
for(let i=0;i<6;i++){
    init(64,32);prints.badge(i);save('Product'+(9+i))
    init(144,48);prints.spray(i);save('Spray'+(10+i))
}
for(let i=0;i<9;i++){
    init(64,32);r(0,0,64,32,seam);cut(1,1,62,30,3,mid);cut(2,2,60,28,3,lapis)
    icon(25,16,i,haze)
    if(i%3===2)r(48,4,1,24,edge)
    type(50,12,''+(i+1),haze)
    save('Product'+i)
}
for(let i=0;i<10;i++){
    init(144,48)
    const label=['ARACHNE','CRYO','MORS','SILENCE','SLEEP','LEAVE','SEE RED','VINCIT','OMNIA','ARACHNE'][i]
    if(i%3===0)seal(7,8,cool,true)
    if(i%3===1)halo(27,23,21,cool)
    if(i%3===2)for(let j=0;j<3;j++)knife(5,10+j*11,cool,j===1)
    type(57,13,label,cool,2)
    for(let a=0;a<15;a++)r(57+a*5,32,3,2,a<4?dye:cool)
    save('Spray'+i)
}
// 喷线逐像素保留砖缝和螺钉，四角可独立切向、错位和断开。
function zone(corner,id){
    const sx=corner===1||corner===2,sy=corner>=2
    const paint=(u,v,c)=>{
        let x=sx?W-u-1:u,y=sy?H-v-1:v
        if(x%32 && y%32 && buf.readUInt8(1+x*4+y*(4*W+1))!==25)r(x,y,1,1,c)
    }
    const a=64+(id%3)*13,b=62+(id%2)*20,n=26+id*5
    for(let u=0;u<n+100+(id%4)*18;u++)for(let t=0;t<4;t++){
        const v=Math.max(0,n-u)
        if(id!==2&&id!==5)paint(a+u,b+v+t,id%3===0?dye:cool)
        if(id!==3&&id!==6)paint(a+v+t,b+u,cool)
        if(id%2===0&&u<n+72)paint(a+u,b+v+t+9,lip)
    }
    for(let k=0;k<6;k++)for(let j=0;j<8;j++)for(let t=0;t<4;t++)
        paint(118+k*9+j,45+t+j,id%2?cool:lip)
    for(let k=0;k<4;k++)for(let j=0;j<6;j++)for(let t=0;t<2;t++)for(let d=0;d<8;d++)
        paint(47+d,132+k*32+j*4+t,seam)
}
for(let stage=1;stage<=3;stage++){
    const keys=['Dock','Cargo','Trade','Shaft'].map(name=>name+stage)
    for(let j=1;j<=6;j++)keys.push('Line'+stage+j)
    for(const [slot,key] of keys.entries()){
        const size=slot===3?736:608
        init(size,size)
        let seed=stage*762+slot*154
        for(let y=0;y<H;y+=32)for(let x=0;x<W;x+=32){
            seed=(Math.imul(seed,1664525)+1013904223)>>>0
            const near=Math.min(x,y,W-x-32,H-y-32)<96
            tile(x,y,near?0:[0,1,0,2,0,4,2,3,0,1,0,5,3,0,4,0][seed>>>28])
        }
        const id=slot+(stage-1)*10
        for(let j=0;j<4;j++)zone(j,((id+1)*(j+2)+stage+j*j)%7)
        // 外墙冷凝物沿接缝向中央消散，避开铭牌与中线。
        for(let j=0;j<4;j++){
            const m=36+(id+j*3)%5*24
            for(let a=0;a<93;a++){
                const reach=5+Math.floor(16*Math.pow(Math.sin((a+id)*.055),2))
                for(let d=0;d<reach;d++){
                    seed=(Math.imul(seed,1664525)+1013904223)>>>0
                    const x=j<2?32+d:W-33-d,y=j%2?H-m-a:m+a
                    if(x%32&&y%32&&seed/4294967296<.65*(1-d/reach))
                        r(x,y,1,1,d<3?edge:d<7?cool:lip)
                }
            }
        }
        const x=id%2?W-179:106,y=H/2+(id%4<2?53:-81)
        type(x,y,'0'+stage+'-'+slot,cool,3)
        for(let a=0;a<6;a++)r(x+a*10,y+25,8,2,a<stage?dye:lip)
        if(slot===3){
            for(const a of [128,W-192]){
                cut(a,H-160,64,64,5,seam);cut(a+2,H-158,60,60,4,lapis)
                halo(a+32,H-128,25,edge)
            }
        }
        if(slot===0||slot===3){
            const cx=W/2,cy=H/2-135,base=Buffer.from(buf)
            prints.mural((slot===0?0:3)+stage-1,cx,cy)
            for(let v=cy-56;v<cy+56;v++)for(let u=cx-121;u<cx+121;u++){
                const k=v*(W*4+1)+u*4+1
                const opacity=base[k]===25 ? .42 : .84
                for(let n=0;n<3;n++)buf[k+n]=Math.round(base[k+n]*(1-opacity)+buf[k+n]*opacity)
            }
        }
        save(key)
    }
}
for(const v of [false,true]){
    init(96,96)
    const mark=(x,y,w,h,c)=>v?r(y,x,h,w,c):r(x,y,w,h,c)
    for(const y of [9,84]){
        mark(0,y,96,3,cool)
        for(let j=0;j<6;j++)mark(4+j*16,y-1,5,5,seam)
    }
    for(let j=-12;j<=12;j++)for(const d of [-1,1])mark(45+d*(19-Math.abs(j)),48+j,6,1,cool)
    save(v?'LinkV':'LinkH')
}
// 通道双扇：冻结的白瓷门套和青色切口，双菱形沿用三章共用的像素中心。
function diamond(x,y){
    for(let j=-7;j<=7;j++){
        const d=7-Math.abs(j)
        for(const p of [-d,d])r(x+p-1,y+j,3,1,white)
    }
}
for(const v of [false,true]){
    init(v?96:112,v?112:144)
    const q=(x,y,w,h,c)=>v?r(y,x,h,w,c):r(x,y,w,h,c)
    for(const x of [8,56]){
        q(x,0,48,32,ink);q(x+1,1,46,29,mid);q(x+2,2,44,25,frost)
        q(x+4,3,40,3,white);q(x+3,23,42,3,haze)
        for(let j=-8;j<=8;j++)for(const t of [0,11])
            q(x+(x===8?32-t-Math.abs(j):9+t+Math.abs(j)),15+j,7,1,night)
        q(x+(x===8?43:2),4,3,21,blood)
        if(!v){
            q(x,32,48,16,ink);q(x+1,33,46,12,lapis)
            for(let j=0;j<9;j++)q(x+4+j*4,35,2,8,night)
            q(x+40,36,4,3,cyan)
        }
    }
    for(const a of [0,102]){
        const y=v?64:96
        q(a,y,10,v?32:48,ink);q(a+1,y+1,8,29,haze)
        q(a+2,y+3,6,24,lapis);q(a+3,y+6,4,18,cyan)
        if(!v)q(a+2,y+33,6,8,red)
    }
    const y=v?32:56
    q(8,y,96,32,night)
    for(let j=0;j<12;j++)q(9+j*8,y+3,4,26,lapis)
    for(const a of [0,29])q(8,y+a,96,3,haze)
    for(const a of [37,74])v?diamond(48,a):diamond(a,72)
    save('ReactorGate'+(v?'V':'H'),true)
}
init(32,16)
for(let y=0;y<16;y++)r(0,y,32,1,ink,Math.round(120*(1-y/16)**2))
save('Contact')
init(144,52)
for(let y=0;y<H;y++)for(let x=0;x<W;x++)r(x,y,1,1,'bfceff',Math.round(95*Math.max(0,1-((x-72)/72)**2-(y/52)**2)**2))
save('LightPool')

// 下层低温井。绕过脊柱的宽扁管线、层叠挂架和冷却塔，边缘只保留贯通管道。
init(768,768)
r(0,0,W,H,'080d20')
for(let x=0;x<W;x+=96)for(let y=0;y<H;y+=96){
    cut(x+1,y+1,94,94,9,'0d1531')
    for(let j=0;j<8;j++)r(x+8,y+6+j*5,80,2,'0a1027')
    for(let j=0;j<3;j++)r(x+10+j*26,y+57,21,24,'0a112a')
}
for(const y of [67,279,490,675]){
    r(0,y,W,48,'050b1c')
    for(let j=0;j<3;j++){
        r(0,y+j*15+1,W,12,'131c3d');r(0,y+j*15+3,W,2,'1a2752')
    }
    for(let x=21;x<W;x+=64){r(x,y-4,12,55,ink);r(x+1,y-3,7,47,lapis)}
}
for(let j=0;j<4;j++){
    const x=106+j*186,y=j%2?490:218
    cut(x-67,y-114,134,228,25,ink);cut(x-60,y-109,120,196,22,'172351')
    for(let a=-50;a<=50;a+=10){
        cut(x+a,y-86,8,150,3,ink);r(x+a+1,y-74,2,113,'233462')
    }
    for(let i=0;i<2;i++){
        const offset=2.3*j+i*2
        for(let b=0;b<H;b++){
            const dx=Math.round(32*Math.sin(b*Math.PI/192+offset)+17*Math.cos(b*Math.PI/96))
            const u=x+dx+i*32-26
            r(u-6,b,33,1,'080c1c');r(u,b,23,1,'36162f');r(u+1,b,17,1,'5e1b39',i?160:128)
            r(u+3,b,3,1,'732243',i?160:128)
            if((b+32*j)%96<7)r(u-3,b,28,1,ink)
        }
    }
    for(const a of [-74,46]){
        cut(x+a,y-75,32,163,8,ink)
        for(let k=0;k<10;k++){
            cut(x+a+2,y-71+k*15,27,13,3,'1b2a53')
            r(x+a+6,y-68+k*15,18,6,night)
            if(k===2)r(x+a+6,y-68+k*15,10,2,'356083',200)
        }
    }
    cut(x-53,y-26,106,57,9,ink);cut(x-49,y-23,98,47,8,'203161')
    cut(x-44,y-20,88,40,6,night);type(x-34,y-12,'0'+(j+1),'344b7b',3)
    seal(x+8,y-8,'466082')
}
// 管路的 alpha 128、160 区分流向，200 标出机灯。材质最终按不透明表面受光。
// 井口双活塞位于 192×256 单元内。每个喷口内缘与材质中的喷雾源一致。
for(let x=96;x<W;x+=192)for(let y=38+[18,-16,7,-4][(x-96)/192];y<H;y+=256){
    cut(x-48,y-12,96,35,7,ink)
    cut(x-45,y-11,90,29,5,'23345c')
    cut(x-42,y-9,84,24,4,'131d3d')
    for(const dx of [-39,10]){
        r(x+dx,y-6,29,17,'080d20')
        r(x+dx,y-2,29,8,'263a61');r(x+dx,y-2,29,2,'38527e')
        r(x+dx+2,y+9,25,1,lapis)
    }
    cut(x-11,y-14,22,32,6,ink);cut(x-9,y-12,18,27,4,'344d78')
    r(x-7,y-10,14,10,night)
    for(let k=0;k<3;k++)r(x-5,y-8+3*k,10,1,'5386a1')
    r(x-5,y+4,10,6,ink);r(x-3,y+5,6,2,'356083',200)
}
save('LowerDeck')

// 48 帧低温排气。两次脉冲各自卷起、膨胀、破碎后消散，粒子跨循环边界保留年龄。
// 原生 128×96，左上角起算，喷口 (24,82)。仅 alpha 存密度，颜色由材质决定。
init(1024,576)
let state=43609
function random(){state=(Math.imul(state,1664525)+1013904223)>>>0;return state/4294967296}
const curls=Array.from({length:94},(_,j)=>({
    birth:(j%2?.36:0)+random()*.24, life:.29+random()*.31,
    vx:23+random()*47, vy:24+random()*34, spin:random()*6.28,
    radius:3+random()*12, scale:.35+random()*.54
}))
for(let f=0;f<48;f++){
    const density=new Float32Array(128*96)
    for(const c of curls){
        const t=((f/48-c.birth+1)%1)/c.life
        if(t>=1)continue
        const angle=c.spin+5*t
        const x=24+c.vx*t*t+Math.sin(angle)*(3+11*t)
        const y=82-c.vy*t+Math.cos(angle)*(2+10*t)
        const w=c.radius*(.35+t*1.4),h=w*c.scale
        const fade=Math.min(1,t*9)*(1-t)**1.6
        for(let b=Math.max(0,Math.floor(y-h));b<=Math.min(95,y+h);b++)
        for(let a=Math.max(0,Math.floor(x-w));a<=Math.min(127,x+w);a++){
            const d=((a-x)/w)**2+((b-y)/h)**2
            if(d<1)density[b*128+a]+=fade*(1-d)**1.4
        }
    }
    for(let b=0;b<96;b++)for(let a=0;a<128;a++){
        const feather=Math.min(1,a/9,b/9,(127-a)/9,(95-b)/9)
        const alpha=Math.round(14*feather*(1-Math.exp(-density[b*128+a]*.58)))
        if(alpha)r(f%8*128+a,Math.floor(f/8)*96+b,1,1,'ffffff',alpha*18)
    }
}
save('Vapour')
require('./ArachneFrost.cjs')({init,r,save})

require('./ArachneCargo.cjs')({init,r,cut,save})
