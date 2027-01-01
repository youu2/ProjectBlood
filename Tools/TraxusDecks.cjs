// 根目录执行 node Tools/TraxusDecks.cjs，Node 22.2+。单位均为原生像素，坐标从左上计。
// --sample 只输出 Logs 内的首件，正式导出不覆盖已有导入设置。
const fs = require('node:fs'), z = require('node:zlib')
const {execFileSync} = require('node:child_process')
if (execFileSync('git', ['branch','--show-current'], {encoding:'utf8'}).trim() !== 'Al-autonomous-development')
    throw Error('请在开发分支生成资源')
const sample = process.argv.includes('--sample')
const root = 'Assets/Resources/', dir = root+'Traxus02/'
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
    if(sample && !['Bulkheads','Line11','Dock1','Products','FoundryGateH','FoundryGateV','LowerDeck','CaseMotion','CaseFlare','StandReady','StandEmpty'].includes(key)) return
    const file=(sample?'Logs/Traxus-':dungeon?root+'Dungeons/':dir)+key+'.png'
    const png=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([u32(W),u32(H),Buffer.from([8,6,0,0,0])])),
        chunk('IDAT',z.deflateSync(buf,{level:9})),chunk('IEND',Buffer.alloc(0))])
    if(!fs.existsSync(file)||!fs.readFileSync(file).equals(png)) fs.writeFileSync(file,png)
    if(!sample&&!fs.existsSync(file+'.meta')) {
        const meta=fs.readFileSync(root+'Clinic01/SterileDeck.png.meta','utf8')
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
const black='101420',deep='202838',rim='384356',edge='647287',alu='adbac2',ivory='ffe4b6',
      orange='f56a1c',copper='ae421c',hot='ffac55',ice='c1d9d7'
// 用户原图的橙色区域为 (172,464) 起的 442×172。按像素中心分别采样两档，
// 记录横梁以下每行左斜臂的 [起点, 终点)，另一侧镜像。大标单独采样以保留斜线阶梯。
const traxusArm={
    1:[[7,8],[5,8],[4,8],[0,6],[0,4]],
    3:[[23,24],[22,24],[20,24],[18,24],[16,24],[15,24],[13,24],[11,23],
        [10,21],[0,20],[0,18],[0,16],[0,15],[0,13],[0,11]]
}
function traxus(x,y,k,c) {
    r(x,y,18*k,2*k,c)
    r(x+8*k,y+2*k,2*k,5*k,c)
    traxusArm[k].forEach(([start,end],j)=>{
        r(x+start,y+2*k+j,end-start,1,c)
        r(x+18*k-end,y+2*k+j,end-start,1,c)
    })
}
// 参考图 5 的四爪锁轮。四个斜向槽露出内盘，大机件保留压边和校准刻线。
function lockWheel(cx,cy,R,far=false){
    const [shadow,steel,light,base,shade,body,glint]=far
        ? ['080e19','293546','455063','172030','45251f','703c26','90502b']
        : [black,rim,alu,deep,'853218',orange,hot]
    for(let y=-R;y<R;y++)for(let x=-R;x<R;x++){
        const u=x+.5,v=y+.5,d=Math.hypot(u,v)/R
        if(d>1)continue
        const a=Math.max(Math.abs(u),Math.abs(v))/R,b=Math.min(Math.abs(u),Math.abs(v))/R
        let c=shadow
        if(d>.94)c=v<0?light:steel
        else if(d>.89)c=steel
        else if(d<.38)c=d<.17?shadow:base
        // 斜槽的两侧为直线，端头止于外圈以内。
        if(d<.82 && (a-b>.31 || d>.707)) {
            c=v>.56*R?shade:body
            if((d>.77 && v<0) || (a-b>.31 && a-b<.36 && v>0))c=glint
            if(far && b<.018 && a>.57 && a<.73)c=shade
        }
        r(cx+x,cy+y,1,1,c)
    }
}
function crossStamp(x,y,step,c){
    for(let n=0;n<3;n++)for(let j=0;j<7;j++){
        r(x+n*step+j,y+n*step+j,2,1,c)
        r(x+n*step+6-j,y+n*step+j,2,1,c)
    }
}
function polarity(x,y,c){
    for(let j=0;j<5;j++){
        r(x+j*9,y+3,7,2,c)
        if(j>=2)r(x+j*9+3,y,2,8,c)
    }
}
function grille(x,y,n,c,d){
    r(x,y,4*n+1,8,black)
    for(let i=0;i<n;i++){
        r(x+1+i*4,y+1,2,6,c)
        r(x+1+i*4,y+1,2,2,d)
    }
}
function face(x,y,i) {
    r(x,y,32,16,black)
    r(x,y+1,32,11,deep)
    r(x,y+1,32,1,rim)
    r(x,y+13,32,1,rim)
    if(i%3===1){
        r(x+2,y+3,28,7,black)
        for(let j=0;j<2;j++)r(x+5,y+4+3*j,22,2,j?copper:hot)
        for(let j=0;j<3;j++)r(x+9+j*6,y+4,1,5,deep)
    }else if(i%3===2){
        r(x+3,y+3,26,7,rim);r(x+5,y+4,15,1,edge);r(x+23,y+5,3,3,black)
    }else grille(x+3,y+3,6,rim,edge)
    r(x,y+1,1,11,black)
}
// 纵墙的两根外管和双芯总线贯穿每格，抱箍、接头和散热罩只占中段。
function riser(x,y,i) {
    for(const p of [2,23]) {
        r(x+p,y,7,32,rim);r(x+p+1,y,2,32,edge)
    }
    for(const p of [11,17]){
        r(x+p,y,4,32,deep);r(x+p+1,y,2,32,edge)
    }
    if(i===7||i===9){
        cut(x+1,y+7,30,18,4,black)
        cut(x+2,y+8,28,15,3,i===7?orange:alu)
        cut(x+9,y+12,14,7,2,deep)
        r(x+5,y+14,2,2,deep);r(x+25,y+14,2,2,deep)
    }else if(i===10){
        for(const p of [11,17]){
            r(x+p,y+6,4,20,rim);r(x+p+1,y+6,1,20,alu)
            for(const q of [5,24])r(x+p-1,y+q,6,3,deep)
        }
    }else if(i===11){
        cut(x+1,y+6,30,21,3,black);cut(x+2,y+7,28,18,2,copper)
        cut(x+2,y+7,28,16,2,orange);r(x+5,y+7,22,1,hot)
        traxus(x+7,y+12,1,black)
    }else if(i===12){
        // 独立套筒包住两侧回流管，中间的线束仍然可见。
        for(const p of [0,21]){
            cut(x+p,y+3,11,26,2,black)
            r(x+p+2,y+5,7,21,edge);r(x+p+3,y+5,2,21,alu)
            r(x+p+2,y+12,7,8,copper);r(x+p+3,y+12,2,8,orange)
            for(const q of [7,21]){
                r(x+p+1,y+q,9,4,deep);r(x+p+1,y+q,9,1,alu)
            }
        }
    }else if(i===13){
        cut(x+1,y+2,30,28,5,black);cut(x+2,y+3,28,25,4,edge)
        cut(x+3,y+5,26,23,3,rim);r(x+7,y+7,18,18,black)
        for(let j=0;j<4;j++){
            r(x+8,y+8+4*j,16,3,deep);r(x+8,y+8+4*j,16,1,edge)
        }
        for(const p of [3,26])r(x+p,y+11,3,10,alu)
    }
}
// 横墙的上、下两道母管在各结构的边缘等高对接。i=14/15 用压力机右侧的两格。
function housing(x,y,i) {
    r(x,y,32,32,black)
    if(i>=7&&i<=13){
        riser(x,y,i)
    }else{
        r(x,y+1,32,28,deep);r(x,y+2,32,1,edge)
        r(x,y+9,32,12,black)
        for(let j=0;j<2;j++){r(x,y+10+j*6,32,4,rim);r(x,y+10+j*6,32,1,edge)}
        if(i===3){
            cut(x+1,y+1,30,29,4,copper);cut(x+1,y+1,30,26,4,orange)
            r(x+6,y+2,20,2,hot);traxus(x+7,y+10,1,black)
        }else if(i===1){
            cut(x+2,y+1,28,29,4,black);cut(x+3,y+2,26,25,3,rim)
            grille(x+5,y+6,5,deep,edge)
            r(x+6,y+18,20,5,black);r(x+8,y+19,16,2,orange)
        }else if(i===2){
            // 大块留白的检修门，左侧双铰链，右侧为凹入式拉手。
            cut(x+2,y+1,28,30,3,black);cut(x+3,y+2,26,26,2,alu)
            cut(x+3,y+4,26,24,2,edge);cut(x+6,y+6,20,19,2,rim)
            cut(x+7,y+7,18,18,2,edge);r(x+19,y+11,7,10,deep)
            r(x+21,y+13,2,6,alu)
            for(const j of [6,19]){
                r(x+1,y+j,6,7,deep);r(x+2,y+j,3,5,alu)
            }
            r(x+10,y+21,5,1,alu)
        }else if(i===4){
            // 横置双缸，缸头以深色卡环固定。
            for(const j of [4,17]){
                cut(x+2,y+j-1,28,13,3,black)
                r(x+5,y+j+1,22,9,rim);r(x+5,y+j+1,22,6,edge)
                r(x+5,y+j+2,22,2,alu)
                for(const p of [5,21]){
                    r(x+p,y+j,6,11,deep);r(x+p+1,y+j+1,3,7,rim)
                    r(x+p+1,y+j+1,3,2,j===4?orange:edge)
                }
            }
        }else if(i===5){
            cut(x+1,y+2,30,28,3,black)
            for(let j=0;j<5;j++){
                r(x+4+j*5,y+6,4,20,rim);r(x+4+j*5,y+6,1,17,edge)
                r(x+4+j*5,y+6,3,3,alu)
            }
            for(const j of [3,25]){
                r(x+4,y+j,24,3,edge);r(x+4,y+j,24,1,alu)
            }
        }else if(i===14){
            // 斜撑在两端承座内收口。
            for(let j=0;j<20;j++){
                r(x+20-j,y+6+j,12,1,black);r(x+21-j,y+5+j,9,1,rim)
                r(x+21-j,y+5+j,6,1,edge);r(x+21-j,y+5+j,2,1,alu)
            }
            for(const [a,b] of [[18,2],[1,20]]){
                cut(x+a,y+b,13,10,2,black);cut(x+a+1,y+b+1,11,7,1,edge)
                r(x+a+3,y+b+2,7,2,orange);r(x+a+5,y+b+5,3,2,deep)
            }
        }else if(i===15){
            // 墙上使用小号锁轮，保留四角螺栓。
            cut(x+2,y+1,28,30,2,black);cut(x+3,y+2,26,26,1,rim)
            for(const a of [5,25])for(const b of [4,24])r(x+a,y+b,2,2,alu)
            lockWheel(x+16,y+15,12)
        }else{
            cut(x+3,y+1,26,29,5,black);cut(x+4,y+1,24,27,4,alu)
            cut(x+5,y+4,22,23,3,rim)
            cut(x+8,y+7,16,16,3,deep);r(x+10,y+9,12,12,black)
            for(let j=0;j<3;j++)r(x+11,y+10+j*4,10,2,i===0?orange:edge)
            r(x+13,y+24,6,2,black)
        }
    }
    face(x,y+32,i===4?2:i)
}
// 可换零件，36×18。海报、双格牌和无底色印刷调用同一结构。
const parts=['PRESS CORE','MAG CLAMP','ORE DRILL','FLOW CELL','ARC COIL','LIFT JACK','BIO PUMP','DEIMOSITE RODS','HEAT SINK']
function part(x,y,i,paint=false) {
    const ink=paint?'394452':black, shell=paint?'85909c':ice, shade=paint?'73808e':edge, accent=paint?'aa826a':orange
    const box=(a,b,w,h,c,n=0)=>cut(x+a,y+b,w,h,n,c)
    if(i===7){
        // 货运托架内的粗矿棒分三层，深色棒身配浅色束带。
        for(let j=0;j<3;j++){
            const a=j===1?0:3,b=6*j
            box(a,b,32,6,ink,1);box(a+2,b+1,28,2,shade)
            box(a+1,b+1,3,4,accent);box(a+30,b+1,2,4,shade)
        }
        box(13,0,10,18,shell,1);box(15,3,6,12,shade);box(16,6,4,5,ink)
    }else if(i===0||i===3){
        box(0,6,36,6,ink,1)
        for(const a of [2,28]){box(a,3,6,12,ink,2);box(a+1,4,4,10,shell,1)}
        box(7,1,22,16,ink,2)
        if(i===0){
            box(10,3,16,12,shade);box(10,3,16,7,shell)
            box(10,5,16,2,paint?shell:ivory);box(8,2,3,14,accent);box(25,2,3,14,accent)
        }else{
            for(let a=9;a<28;a+=5){box(a,3,3,12,shell);box(a,7,3,7,accent)}
        }
    }else if(i===1||i===6){
        for(const a of [0,23]){
            box(a,0,13,18,ink,3);box(a+1,1,11,16,accent,2)
            box(a+4,5,5,8,ink,2)
            if(i===1) box(a===0?10:22,5,4,8,ink)
        }
        box(11,6,14,6,ink);box(12,7,12,3,shell)
        if(i===6){box(10,1,16,16,ink,4);box(12,3,12,12,shell,3);box(15,6,6,6,ink,2)}
    }else if(i===2){
        box(0,3,12,12,ink,2);box(2,5,8,8,accent)
        for(let a=0;a<5;a++){
            box(10+a*5,a+1,6,16-2*a,ink,1)
            box(11+a*5,a+2,3,12-2*a,shell)
        }
    }else if(i===5){
        box(1,13,34,5,ink,1);box(3,14,30,2,shell)
        box(9,3,18,12,ink);box(11,4,14,6,accent)
        box(5,0,26,5,ink,1);box(7,1,22,2,shell);box(14,5,8,6,ink)
    }else{
        box(0,5,36,8,ink,2);box(1,7,34,3,shell)
        for(let a=4;a<=29;a+=5){
            box(a,0,5,18,ink,1);box(a+1,1,3,16,i===4?accent:shell,1)
            box(a+1,12,3,4,shade)
        }
        if(i===4){box(11,5,16,8,ink,2);box(14,7,10,4,shell)}
    }
}
function screen(y,i){
    const bg=[ivory,orange,deep,ice,deep,orange,ivory,deep,ice][i]
    const fg=bg===deep?ivory:black, flip=i%3===2
    r(0,y,224,32,black);cut(1,y+1,222,29,3,rim);cut(3,y+3,218,25,2,bg)
    const a=flip?172:4, b=flip?4:172
    for(let j=0;j<25;j++)r(a+(flip?Math.floor((24-j)/4):0),y+3+j,41+Math.floor(j/4),1,bg===orange?black:orange)
    type(a+(flip?8:5),y+6,'TRAXUS',bg===orange?ivory:black)
    traxus(a+(flip?14:11),y+17,1,bg===orange?'ff4b00':black)
    const k=parts[i].length>8?2:3
    if(i===7) {
        type(51,y+8,'DEIMOSITE',fg,2,true)
        type(145,y+11,'RODS',fg)
    }else if(i===0||i===3||i===6) {
        type(106-parts[i].length*5,y+4,parts[i],fg,2,true)
        const line=['OPERATE BEYOND SCALE','BUILDING OUR FUTURE','THE POWER TO CREATE'][i/3]
        r(53,y+19,106,9,i===6?deep:'b14c18')
        type(106-Math.floor(line.length*5/2),y+20,line,ivory)
    }else type((flip?109:112)-Math.floor((5*parts[i].length-1)*k/2)-2,y+(k===3?5:8),parts[i],fg,k,true)
    cut(b+2,y+4,44,23,4,bg===deep?rim:bg===orange?ivory:alu)
    part(b+6,y+6,i)
    for(let j=0;j<7;j++)face(j*32,y+32,j)
}
// 独立五格压力机。橙色双夹爪咬住带银色双锁环的压力芯，接管止于外侧。
function press(y){
    r(0,y,160,32,black)
    for(let j=0;j<4;j++){
        r(0,y+3+7*j,160,5,rim);r(0,y+3+7*j,160,1,edge)
    }
    for(const x of [4,125]){
        cut(x,y,31,32,4,black);cut(x+2,y+2,27,27,3,alu)
        r(x+4,y+6,23,18,deep)
        if(x===125)traxus(x+7,y+11,1,'ff4b00')
        else for(let j=0;j<5;j++){
            r(x+6+j*4,y+9,3,12,black)
            r(x+6+j*4,y+19-j*2,3,2+j*2,j===4?orange:alu)
        }
    }
    cut(46,y,68,32,6,black);cut(53,y+3,54,26,5,edge)
    cut(56,y+4,48,22,4,deep);part(62,y+6,0)
    for(const x of [38,100]){
        cut(x,y,22,32,6,black);cut(x+1,y+1,20,29,5,orange)
        r(x+6,y+2,10,2,hot);cut(x+6,y+8,10,15,3,black)
        r(x+8,y+11,6,9,copper)
    }
    for(let j=0;j<5;j++)face(32*j,y+32,j+2)
}
init(224,288)
screen(0,0);screen(48,1);screen(240,2)
for(let i=0;i<14;i++)housing(i%7*32,96+48*Math.floor(i/7),i)
press(192)
housing(160,192,14);housing(192,192,15)
save('Bulkheads')
init(224,288)
for(let i=3;i<9;i++)screen((i-3)*48,i)
save('Products')
for(let i=0;i<6;i++){
    init(32,48);housing(0,0,[0,1,2,4,14,15][i]);save('FoundryWall'+i,true)
}

// 地面留在相邻明度，分区印刷只比板材亮一级。每块左、上边有一道暗缝。
const seam='394452',lip='606e7f',steel='74808b',paint='9f785e',matt='485668'
function tile(x,y,i) {
    r(x,y,32,32,seam)
    r(x+1,y+1,31,31,['505e70','525f70','4e5b6b','505d6f','526071','4e5a6a'][i])
    r(x+1,y+1,29,1,lip);r(x+1,y+2,1,28,'586879')
    for(const d of [4,28]){
        r(x+d-1,y+d,2,2,matt);r(x+d-1,y+d,2,1,seam)
    }
    if(i===1){r(x+20,y+4,8,2,lip);r(x+27,y+4,2,5,lip)}
    if(i===2){r(x+8,y+27,16,2,matt);r(x+9,y+27,8,1,lip)}
    if(i===3)for(let j=0;j<3;j++)r(x+21+3*j,y+4,2,4,matt)
    if(i===4){r(x+1,y+25,6,2,lip);r(x+6,y+26,1,6,matt)}
    if(i===5){
        cut(x+4,y+8,25,16,3,matt)
        for(let j=0;j<5;j++){r(x+7+4*j,y+10,2,11,seam);r(x+7+4*j,y+21,2,1,lip)}
    }
}
for(let i=0;i<6;i++){init(32,32);tile(0,0,i);save('FoundryFloor'+i,true)}
function plaque(x,y,h=32) {
    r(x,y,64,h,seam);cut(x+1,y+1,62,h-2,5,steel)
    cut(x+2,y+2,60,h-4,4,matt);r(x+8,y+2,48,1,lip)
}
for(const [i,name] of parts.entries()){
    init(64,32);plaque(0,0);part(4,7,i,true);traxus(41,7,1,'abb3b8')
    type(45,17,'0'+(i+1),'9ca6b1');save('Product'+i)
    init(144,48)
    const [a,b]=name.split(' ')
    part(3,14,i,true);type(45,6,a,'8995a0',2,true);type(44,24,b,'ad866b',2,true)
    if(i===0||i===5){
        crossStamp(106,8,11,steel)
    }else if(i===3||i===4){
        type(105,10,'B6',steel,2)
        r(117,25,18,1,paint);type(121,28,'B6',paint)
    }else if(i===6||i===8){
        polarity(98,20,steel)
    }else{
        for(let j=0;j<3;j++)for(let k=0;k<(i===7?12:26);k++)r(112+j*9-Math.floor(k/3),(i===7?25:10)+k,5,1,steel)
    }
    save('Spray'+i)
}
// 泄水孔开在每块板上，32 px 一节。窄暗口和一条受光边，板缝处断开。
function drain(x,y,vertical) {
    for(let j=3;j<30;j+=6){
        if(vertical){
            r(x+12,y+j,9,3,'364354')
            r(x+12,y+j+3,9,1,lip)
        }else{
            r(x+j,y+12,3,9,'364354')
            r(x+j+3,y+12,1,9,lip)
        }
    }
}

// 油漆只落在板面。保持砖缝、压边和铆钉，不另画厚度、投影或封头。
function corner(id,style) {
    const end=W/2-58
    const right=id===1||id===2,bottom=id>=2
    function mark(x,y,w,h,c) {
        const left=right?W-x-w:x,top=bottom?H-y-h:y
        for(let j=top;j<top+h;j++)for(let i=left;i<left+w;i++){
            const u=i%32,v=j%32
            if(u<2||v<2||((v===4||v===5)&&(u===3||u===4))||
                ((v===28||v===29)&&(u===27||u===28)))continue
            r(i,j,1,1,c)
        }
    }
    // 斜段投影宽度按 √2 折算，首尾与两条直段共边。
    function stripe(inset,n,length,t,c){
        const start=inset+n, diag=Math.round(t*Math.SQRT2)
        for(let j=0;j<n+t;j++){
            const x=Math.max(inset,start-j)
            const stop=j<t?length:Math.max(inset+t,start-j+diag)
            mark(x,inset+j,stop-x,1,c)
        }
        mark(inset,start+t,t,length-start-t,c)
    }
    if(style==='-')return
    if(style==='B'||style==='C'){
        const long=style==='B', l=long?end:174
        stripe(55,long?56:30,l,4,long?'8995a0':'b58766')
        mark(l-4,43,4,12,long?'8995a0':'b58766')
    }
    if(style==='P'||style==='Q'){
        const vertical=style==='Q'
        for(let d=32;d+32<=W/2-48;d+=32){
            const x=vertical?32:d,y=vertical?d:32
            drain(right?W-x-32:x,bottom?H-y-32:y,vertical)
        }
        mark(55,55,4,vertical?end-55:64,paint)
        mark(59,55,vertical?60:end-59,4,paint)
    }
    if(style==='T'){
        stripe(45,23,end,3,steel)
        stripe(54,18,end-42,3,steel)
    }
    if(style==='R'){
        for(let j=0;j<8;j++)for(let k=0;k<14;k++)mark(60+21*j-k,46+k,10,1,j<3?paint:steel)
        mark(55,77,4,end-77,steel)
    }
}
// 入口、装运、贸易、升降井和各条生产线。最后两列指定主印刷的位置和地面铭牌形式。
const rooms=[
    ['Line11','B-QC','PRESS',0,'mark'],['Line12','QQPP','FEED',1,'bar'],['Line13','TBT-','TORQUE',2,'mark'],
    ['Line14','RR-B','LOAD',3,'box'],['Line15','-PCP','DRILL',1,'mark'],
    ['Line21','TQBT','PUMP',2,'bar'],['Line22','-BRR','CLAMP',0,'box'],['Line23','CQ-C','VENT',3,'mark'],
    ['Line24','PRTP','DRIVE',1,'bar'],['Line31','BTRB','FORGE',3,'box'],['Line32','Q-QB','COIL',0,'bar'],
    ['Line33','TCTC','CAST',1,'mark'],['Line34','RPP-','SLAG',2,'box'],
    ['Dock1','BCTQ','DOCK',1,'bar'],['Dock2','PTRB','HOIST',0,'mark'],['Dock3','RQBP','ENGINE',2,'box'],
    ['Cargo1','PQ-Q','CARGO',0,'box'],['Cargo2','B-BT','CRATE',2,'bar'],['Cargo3','TCPR','STORE',1,'mark'],
    ['Trade1','RRQP','TRADE',3,'mark'],['Trade2','QBCT','PARTS',0,'box'],['Trade3','PTPB','TOOLS',2,'bar'],
    ['Shaft1','BTBT','LIFT',0,'bar'],['Shaft2','QRQR','SHAFT',2,'mark'],['Shaft3','BRRB','TURBINE',1,'box']
]
for(const [i,[key,layout,label,slot,badge]] of rooms.entries()){
    const shaft=key.startsWith('Shaft'), size=shaft?736:608
    init(size,size)
    let seed=501+i
    for(let y=0;y<H;y+=32)for(let x=0;x<W;x+=32){
        seed=(Math.imul(seed,1664525)+1013904223)>>>0
        // 边缘两圈留作分区漆和排水孔，避免随机检修口与槽孔套叠。
        const inset=Math.min(x,y,W-x-32,H-y-32)
        const variant=[0,1,0,2,0,4,2,3,0,1,0,5,3,0,4,0][seed>>>28]
        tile(x,y,inset===32||inset===64?0:variant)
    }
    ;[...layout].forEach((shape,j)=>corner(j,shape))
    const right=slot===1||slot===2, bottom=slot>=2
    const x=right?W-220:108,y=H/2+(bottom?46:-78)
    type(x,y,label,steel,3,true)
    for(let j=0;j<3;j++)r(x+j*17,y+26,14,4,j===0?paint:lip)
    r(x+51,y+26,51,4,matt)
    // 两个底角的留空区。横牌跨在两行正中，方牌完整替换四格。
    const px=right?128:W-192,py=H-96
    if(badge==='mark'){
        plaque(px,py);traxus(px+5,py+5,3,'95a0a7')
    }else if(badge==='box'){
        plaque(px,py-32,64);traxus(px+5,py-22,3,'95a0a7')
        type(px+10,py+11,'TRAXUS','a4aab1',1);r(px+45,py+11,9,7,paint)
    }else{
        plaque(px,py-16)
        for(let j=0;j<4;j++)for(let k=0;k<18;k++)r(px+13+j*12-Math.floor(k/2),py-9+k,8,1,j===0?paint:steel)
    }
    // 作业区边线留出三格门洞。商店货架在中轴，井口两侧另开泄水孔。
    if(!key.startsWith('Line')){
        for(const d of [-1,1]){
            const a=W/2+d*(shaft?139:82), b=H/2+d*(shaft?94:41)
            r(a-24,b,48,4,paint);r(a+(d<0?-24:20),b-(d>0?18:0),4,18,paint)
        }
        if(shaft)for(const a of [64,W-96])for(let j=-2;j<=2;j++)drain(a,H/2-16+j*32,true)
    }
    save(key)
}
for(const vertical of [false,true]){
    init(96,96)
    function guide(x,y,w,h,c){vertical?r(y,x,h,w,c):r(x,y,w,h,c)}
    for(const y of [8,84]){
        guide(0,y,96,3,steel)
        for(let j=0;j<6;j++)guide(5+j*16,y-3,6,9,matt)
    }
    for(let j=0;j<26;j++)for(const d of [-1,1])guide(44+d*(12+Math.floor(Math.abs(j-13)*.75)),35+j,8,1,paint)
    save(vertical?'LinkV':'LinkH')
}

// 两扇门按 SlidingGate.Art 的真实切片坐标绘制。H 有正面，V 只露顶面。
function diamond(x,y) {
    for(let j=-7;j<=7;j++){
        const d=7-Math.abs(j)
        r(x-d-1,y+j,3,1,ivory);r(x+d-1,y+j,3,1,ivory)
    }
}
init(112,144)
for(let i=0;i<2;i++){
    const x=8+i*48
    r(x,0,48,32,black);cut(x+1,1,46,29,3,copper);cut(x+2,2,44,25,2,orange)
    r(x+6,3,36,2,hot);r(x+4,24,40,2,copper)
    for(let j=0;j<14;j++)for(let k=0;k<2;k++){
        const shift=Math.floor(Math.abs(j-7)*.8)+12*k
        r(i?x+8+shift:x+32-shift,8+j,8,1,deep)
    }
    r(i?x+2:x+43,6,3,18,ivory)
    r(x,32,48,16,black);r(x+1,33,46,12,deep)
    grille(x+5,35,6,rim,edge);r(x+34,36,8,4,orange)
    const side=i?102:0
    cut(side,96,10,48,2,black);cut(side+1,98,8,28,2,alu)
    r(side+2,101,6,18,deep);r(side+3,105,4,10,hot)
    r(side+1,130,8,8,copper);r(side+1,130,8,3,orange)
}
r(8,56,96,32,deep)
for(let j=0;j<12;j++)r(9+j*8,59,4,26,rim)
for(const y of [56,85])r(8,y,96,3,orange)
diamond(37,72);diamond(74,72)
save('FoundryGateH',true)
init(96,112)
for(let i=0;i<2;i++){
    const y=8+i*48
    cut(0,y,32,48,2,black);cut(1,y+1,30,46,2,copper);cut(3,y+2,26,44,2,orange)
    r(4,y+6,2,36,hot);r(26,y+4,2,40,copper)
    for(let j=0;j<14;j++)for(let k=0;k<2;k++){
        const d=Math.floor(Math.abs(j-7)*.8)+12*k
        r(9+j,i?y+8+d:y+32-d,1,8,deep)
    }
    r(7,i?y+2:y+43,18,3,ivory)
    const side=i?102:0
    cut(64,side,32,10,2,black);cut(65,side+1,30,8,2,alu)
    r(69,side+2,22,6,deep);r(73,side+3,14,4,hot)
}
r(32,8,32,96,deep)
for(let j=0;j<12;j++)r(35,9+j*8,26,4,rim)
for(const x of [32,61])r(x,8,3,96,orange)
diamond(48,37);diamond(48,74)
save('FoundryGateV',true)

// 整层共用墙底阴影、灯箱散光和循环下层机组。
init(32,16)
for(let y=0;y<16;y++)r(0,y,32,1,'0c1420',Math.round(104*(1-y/16)**2))
save('Contact')
init(144,52)
for(let y=0;y<H;y++)for(let x=0;x<W;x++)
    r(x,y,1,1,'ffb87e',Math.round(88*Math.max(0,1-((x-72)/72)**2-(y/52)**2)**2))
save('LightPool')
// 墙外一层 24×24 格。边缘只有贯通母管和底板，机组、弯头和编号全部收在单元内部。
init(768,768)
const pit='080d16',iron='182130',alloy='283443',brushed='394654',silver='52606b',
      oxide='492922',rust='713922',amber='95512b'
r(0,0,W,H,pit)
for(let i=0;i<6;i++)for(let j=0;j<6;j++){
    const x=128*i,y=128*j
    cut(x+4,y+4,120,120,14,'141e2d');cut(x+7,y+8,114,113,12,'101827')
    for(let k=0;k<4;k++){
        r(x+19+24*k,y+15,17,98,'182132')
        r(x+20+24*k,y+15,5,98,'1e2938')
        r(x+20+24*k,y+22,13,4,'111721')
    }
}
for(const y of [90,338,612]){
    r(0,y,W,59,'090f18')
    for(let j=0;j<3;j++){
        r(0,y+3+18*j,W,15,'1d2837')
        r(0,y+4+18*j,W,3,'283446')
    }
    for(let x=16;x<W;x+=64)r(x,y,13,59,'121927')
}
for(const x of [104,354,607]){
    r(x,0,53,H,'0d131e')
    for(const a of [4,28]){
        r(x+a,0,20,H,'1e2736');r(x+a+3,0,6,H,'263343')
        for(let j=0;j<12;j++)r(x+a,12+64*j,20,9,'101824')
    }
}
// 对同一条折线路径分层画出投影、管身和左上方反光，转折处不截断高光。
function conduit(path,rad,warm=true){
    for(const [size,dx,dy,c] of [[rad+2,1,4,pit],[rad,0,0,warm?'362023':iron],
        [rad-1,-1,-1,warm?'562e24':alloy],[Math.max(1,rad>>2),2-rad,2-rad,warm?'774129':brushed]]){
        for(let i=1;i<path.length;i++){
            const [x,y]=path[i-1],[u,v]=path[i],n=Math.max(Math.abs(x-u),Math.abs(y-v))
            for(let j=0;j<=n;j++){
                const a=x+Math.round((u-x)*j/n),b=y+Math.round((v-y)*j/n)
                r(a+dx-size,b+dy-size,2*size,2*size,c)
            }
        }
    }
}
function warningBand(x,y,w){
    r(x,y,w,10,rust)
    for(let i=0;i<w;i++)for(let j=0;j<10;j++)if((i+(j>>1))%9<4)r(x+i,y+j,1,1,iron)
}
// 落在主梁下方的吊线，端点收在机组后。弧度随跨度变化。
function cable(x,y,u,v,sag){
    for(let a=x;a<=u;a++){
        const t=(a-x)/(u-x), b=Math.round(y+(v-y)*t+4*sag*t*(1-t))
        r(a,b,2,6,pit);r(a,b,2,1,alloy)
    }
}
function flange(x,y){
    cut(x-86,y-79,172,171,31,pit);cut(x-82,y-77,164,158,29,alloy)
    cut(x-72,y-70,144,144,27,iron)
    for(const a of [-1,1])for(const b of [-1,1]){
        cut(x+a*58-5,y+b*55-5,10,10,3,pit)
        r(x+a*58-3,y+b*55-4,6,4,brushed)
    }
    lockWheel(x,y,68,true)
    for(const d of [-72,67]){
        cut(x+d-2,y-17,10,34,3,pit);r(x+d,y-13,6,26,brushed)
        r(x+d,y-8,6,3,iron);r(x+d,y+6,6,3,iron)
    }
    for(const a of [-1,1])for(const b of [-1,1]){
        for(let j=-2;j<=2;j++){
            r(x+a*13+j,y+b*13+j,2,1,silver)
            r(x+a*13-j,y+b*13+j,2,1,silver)
        }
    }
}
// LowerDeck 是不透明底层。仅灯芯用 A 通道记录相位，255 表示常规像素。
// 与 DeckMotion.shader 共用 8 个时隙，灯槽保持固定，避免像移动的弹点。
function pilot(x,y,slot){
    r(x,y,10,5,pit)
    r(x+2,y+1,6,2,'4d382b',255-16*(slot+1))
    r(x+1,y+4,8,1,brushed)
}
// B6 储能机组。压壳的暗边与反光分开，管道从底座露出。
function pack(x,y,slot){
    cut(x-4,y+5,138,77,14,pit);cut(x,y+12,130,57,12,oxide)
    r(x+2,y+53,126,6,rust);r(x+12,y+60,106,12,iron)
    cut(x+6,y,118,64,12,iron);cut(x+6,y,118,57,12,brushed)
    cut(x+7,y+4,116,54,10,alloy);r(x+22,y+3,56,2,silver)
    r(x+12,y+15,3,30,brushed);r(x+113,y+12,4,35,iron)
    for(const a of [0,17]){
        r(x+26+a,y+15+a,16,15,iron);type(x+30+a,y+19+a,'B6',silver)
    }
    crossStamp(x+71,y+13,11,iron)
    pilot(x+87,y+45,slot)
    for(const d of [16,96]){
        r(x+d,y+59,14,15,oxide);r(x+d+1,y+59,10,10,rust)
    }
}
// 分段护甲塔，橙色百叶、白灰壳板和外接歧管分层。
function tower(x,y,id,slot){
    cut(x-7,y+3,147,190,12,pit);cut(x,y,132,174,9,iron)
    r(x+6,y+6,121,31,alloy);warningBand(x+7,y+7,119)
    for(let i=0;i<3;i++){
        const a=x+6+i*41
        cut(a,y+23,38,82,3,i===2?pit:brushed)
        r(a+3,y+24,32,2,silver)
        cut(a,y+108,38,54,3,i===0?iron:alloy)
        for(const b of [30,97,114,154])for(const d of [4,31])r(a+d,y+b,3,3,iron)
    }
    type(x+96,y+58,id,silver,5)
    pilot(x+102,y+35,slot)
    r(x+16,y+57,28,75,rust);r(x+16,y+57,28,3,amber)
    for(let j=0;j<7;j++)r(x+20,y+63+4*j,20,2,iron)
    for(const a of [23,34])r(x+a,y+102,3,23,oxide)
    conduit([[x+31,y+152],[x+69,y+152],[x+76,y+145],[x+76,y+91]],5,false)
    r(x+67,y+84,18,12,iron);r(x+69,y+84,14,3,alloy)
    r(x+3,y+168,126,10,alloy);r(x+6,y+168,120,2,brushed)
}
cable(124,147,296,99,97);cable(146,145,316,98,109)
cable(401,404,594,428,93);cable(414,397,605,440,104)
cable(119,395,324,362,106);cable(158,398,334,361,80)
cable(373,668,590,633,72)
conduit([[129,121],[229,121],[269,81],[370,81]],9)
conduit([[378,105],[489,105],[534,150],[620,150]],6,false)
conduit([[130,126],[130,224],[164,258],[164,360]],8,false)
conduit([[641,123],[641,238],[597,282],[484,282],[447,319],[402,319]],8)
conduit([[619,216],[619,230],[582,267],[472,267],[436,303],[407,303]],4,false)
conduit([[392,361],[492,361],[534,403],[639,403]],9,false)
conduit([[101,381],[101,495],[149,543],[221,543],[271,593],[271,656],[352,656]],8)
conduit([[395,371],[395,498],[362,531],[362,657]],9)
conduit([[644,430],[644,530],[569,605],[380,605]],6)
conduit([[630,649],[707,649],[725,631],[725,507],[662,444]],7,false)
flange(130,119);flange(632,402)
tower(568,36,'4',4);tower(308,267,'B',1);tower(73,543,'4',6)
for(const [x,y,slot] of [[274,46,0],[39,285,5],[105,369,2],[255,544,3],[308,628,7]])pack(x,y,slot)
// 图 4 的连接总管和极性印刷。搭接在两箱之间，保留角落的暗部。
for(const [x,y] of [[531,582],[257,185]]){
    cut(x,y,174,80,13,pit);cut(x+4,y+3,166,51,10,oxide)
    cut(x+5,y+3,164,42,10,rust);r(x+18,y+4,112,2,amber)
    cut(x+5,y+42,163,26,7,alloy);polarity(x+21,y+51,silver)
    type(x+116,y+50,'B6',iron,2)
    conduit([[x+13,y+20],[x+71,y+20],[x+87,y+36],[x+145,y+36],[x+156,y+25]],5,false)
    for(const a of [9,150])r(x+a,y+13,14,17,iron)
}
save('LowerDeck')

// 物资箱与展台用相同的原生像素和压扣色板。
require('./TraxusCargo.cjs')({init,r,cut,save,traxus,black,deep,rim,edge,alu,ivory,orange,copper,hot,ice})
