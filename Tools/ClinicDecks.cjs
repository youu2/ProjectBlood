// 仓库根目录执行 node Tools/ClinicDecks.cjs。Node 22.2+，无外部依赖。
// 在原生 32 PPU 网格绘制 1-X 地面。重绘地板、过道和新增产品标识，保留现有导入参数。
const fs = require('node:fs')
const z = require('node:zlib')
const { execFileSync } = require('node:child_process')
if (execFileSync('git', ['branch', '--show-current'], { encoding: 'utf8' }).trim() !== 'Al-autonomous-development')
    throw Error('请在开发分支生成资源')

let width, pixels
const steel = '8e93a1', chalk = 'cfced1', rose = 'ddbbc9', milk = 'eac9d4'
function init(w, h) {
    width = w
    pixels = Buffer.alloc((w * 4 + 1) * h)
}
function rect(x, y, w, h, color) {
    const rgba = parseInt(color + 'ff', 16)
    for (let j = y; j < y+h; j++)
        for (let i = x; i < x+w; i++) pixels.writeUInt32BE(rgba, 1 + i*4 + j*(width*4+1))
}
function u32(value) {
    const data = Buffer.alloc(4)
    data.writeUInt32BE(value)
    return data
}
function chunk(tag, data) {
    const body = Buffer.concat([Buffer.from(tag), data])
    return Buffer.concat([u32(data.length), body, u32(z.crc32(body))])
}
function save(key,folder='Clinic01') {
    const height = pixels.length / (width*4+1)
    const file = 'Assets/Resources/' + folder + '/' + key + '.png'
    const header = Buffer.concat([u32(width), u32(height), Buffer.from([8,6,0,0,0])])
    const png = Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'), chunk('IHDR', header),
        chunk('IDAT', z.deflateSync(pixels, { level: 9 })), chunk('IEND', Buffer.alloc(0))])
    if (!fs.existsSync(file) || !fs.readFileSync(file).equals(png)) fs.writeFileSync(file, png)
    if (!fs.existsSync(file+'.meta')) {
        const meta = fs.readFileSync('Assets/Resources/Clinic01/SterileDeck.png.meta','utf8')
        fs.writeFileSync(file+'.meta', meta.replace(/guid: \w+/, 'guid: '+require('node:crypto').randomUUID().replaceAll('-','')))
    }
}

// 复用冷柜像素字形与斜笔 NU。每行四位，最高位在左。
const font = {
    A:'699f999', B:'e99e99e', C:'7888887', D:'e99999e', E:'f88e88f', F:'f88e888', G:'788b997',
    H:'999f999', I:'e44444e', J:'7222296', K:'99aca99', L:'888888f', M:'9ff9999', N:'9ddbb99',
    O:'6999996', P:'e99e888', Q:'69999b7', R:'e99ea99', S:'788611e', T:'f222222', U:'9999996',
    V:'9999966', W:'9999ff9', X:'9966699', Y:'9996222', Z:'f11248f', ' ':'0000000', '-':'000f000',
    0:'6999996', 1:'2622227', 2:'691248f', 3:'e11611e', 4:'1359f11', 5:'f88e11e', 6:'688e996',
    7:'f112244', 8:'6996996', 9:'6997116'
}
function text(x, y, word, color, size=2, italic=false, height=7*size, backing=true) {
    // 小号喷字下压平拼缝，防止横笔和砖缝连成一条。
    if (backing && size<=3) rect(x-1,y-2,word.length*5*size-size+2,height+4,'b6b7bc')
    for (const letter of word) {
        for (let j=0; j<height; j++) {
            const row = parseInt(font[letter][Math.floor((j+0.5)*7/height)], 16)
            const bias = italic ? Math.floor((size*7-j*size*7/height)/5) : 0
            for (let k=0; k<4; k++) if (row & (8>>k)) rect(x+k*size+bias, y+j, size, 1, color)
        }
        x += size*5
    }
}
function nu(cx, cy, size, color, height=7*size) {
    const rows = ['11000110110011','11100110110011','11110110110011','11011110110011',
        '11001110110011','11000110111111','11000110011110']
    for(let j=0;j<7;j++) {
        const top=Math.round(j*height/7), bottom=Math.round((j+1)*height/7)
        for(let i=0;i<14;i++) if(rows[j][i]==='1')
            rect(cx+(i-7)*size,cy-Math.ceil(height/2)+top,size,bottom-top,color)
    }
}
function cross(x,y,s,c) {
    rect(x-s*3,y-s,6*s,2*s,c)
    rect(x-s,y-s*3,2*s,6*s,c)
}
function hatch(x,y,count,h,c) {
    for (let k=0;k<count;k++) for(let j=0;j<h;j++) rect(x+k*14+Math.floor((h-j)/2),y+j,8,1,c)
}
function code(x,y,count,c) {
    for(let k=0;k<count;k++) rect(x+k*5,y,1+(k*k+3*k+1)%4,13,c)
}

// 六种原生小砖。单像素凹缝接一段受光边，少量板材带检修口或封条。
const panels = ['b6b7bc','afb1b8','bcbbc0','b2b4ba','b9b9bf','afb0b7']
function tile(x,y,type) {
    rect(x,y,32,32,'969aa4')
    rect(x+1,y+1,31,31,panels[type])
    rect(x+2,y+1,29,1,'cacacf')
    rect(x+1,y+2,1,21,'c2c3c9')
    rect(x+1,y+1,2,2,'999da8')
    rect(x+31,y+31,1,1,'989ca6')
    if (type===0) return
    if (type===1 || type===2) {
        for(const i of [4,26]) {
            rect(x+i,y+i,2,2,'969aa6')
            rect(x+i,y+i+2,2,1,chalk)
        }
        if(type===2) rect(x+21,y+4,7,2,'cfaebc')
    } else if(type===3) {
        rect(x+6,y+24,20,3,'9da1ac')
        rect(x+7,y+25,12,2,'c7c6cb')
    } else if(type===4) {
        rect(x+5,y+5,1,9,steel)
        rect(x+6,y+5,9,1,steel)
        rect(x+23,y+26,4,1,'9fa3ac')
    } else {
        rect(x+5,y+6,22,8,'c3c3ca')
        rect(x+5,y+5,22,8,'a7aab4')
        for(let i=0;i<5;i++) rect(x+7+4*i,y+6,2,5,'9095a1')
    }
}
for(let i=0;i<6;i++) {
    init(32,32)
    tile(0,0,i)
    save('ClinicFloor'+i,'Dungeons')
}

// 用房号固定板材分布，检修口错开分布。整张图重复生成及读档都一致。
function bay(seed,size=608) {
    init(size,size)
    const mix = [0,1,0,2,0,3,4,1,0,3,2,4]
    const vents=new Set()
    let state=seed
    for(let y=0;y<size/32;y++) for(let x=0;x<size/32;x++) {
        state=(Math.imul(state,1664525)+1013904223)>>>0
        const id=y*32+x
        const vent=(state>>>24)<24 && ![1,31,32,33].some(d=>vents.has(id-d))
        if(vent) vents.add(id)
        tile(32*x,32*y,vent ? 5 : mix[(state>>>16)%mix.length])
    }
}

// 从所选角向内画分区线和检修槽。水平、竖直两臂独立，给三格宽的门留出断口。
function trim(corners,across,down,grilles,color=rose) {
    const end=width/2-52, inset=58 // 与第三排嵌砖之间留两像素
    for(const corner of corners) {
        const right=corner==='B'||corner==='C', bottom=corner==='C'||corner==='D'
        function mark(x,y,w,h,c) {
            rect(right?width-x-w:x,bottom?width-y-h:y,w,h,c)
        }
        if(across) {
            mark(inset,inset,across===1?end-inset:84,4,color)
            if(across===1) mark(end-4,inset+4,4,18,color)
        }
        if(down) {
            mark(inset,inset,4,down===1?end-inset:84,color)
            if(down===1) mark(inset+4,end-4,18,4,color)
        }
        for(let i=48;i<end;i+=6) {
            if(grilles.includes('V')) {
                mark(39,i,9,5,'9a9da8')
                mark(39,i,9,2,'858997')
            }
            if(grilles.includes('H')) {
                mark(i,39,5,9,'9a9da8')
                mark(i,39,2,9,'858997')
            }
        }
    }
}

// 嵌砖按左上角的格坐标替换两块或四块地砖，右、下边沿用相邻砖的拼缝。
const cell=32
function inlay(column,row,rows) {
    const left=column*cell, top=row*cell, w=2*cell, h=rows*cell
    rect(left,top,w,h,'969aa4')
    rect(left+1,top+1,w-1,h-1,'a7aab4')
    for(let j=1;j<h;j++) {
        const cut=Math.max(0,5-Math.min(j,h-j))
        rect(left+1+cut,top+j,w-1-2*cut,1,'bebec3')
    }
    rect(left+5,top+1,w-9,1,chalk)
}
function medicalTile(column,row,color=milk) {
    inlay(column,row,2)
    cross((column+1)*cell,(row+1)*cell,8,color)
}

// 横牌可整砖嵌入，也可在 2×2 格中心跨缝放置，上下各留半格。
function plate(corners,symbol,layout='tile') {
    const cells=width/cell
    for(const corner of corners) {
        const column=corner==='B'||corner==='C'?cells-6:4
        const bottom=corner==='C'||corner==='D'
        const row=bottom?cells-3:2
        const x=(column+1)*cell
        const centered=layout==='center'
        const y=centered?(bottom?cells-3:3)*cell:(row+0.5)*cell
        if(centered) {
            for(let j=0;j<cell;j++) {
                const edge=Math.min(j,cell-1-j)
                const cut=Math.max(0,5-edge)
                rect(x-cell+cut,y-cell/2+j,2*(cell-cut),1,steel)
                if(edge>0) rect(x-cell+cut+1,y-cell/2+j,2*(cell-cut-1),1,'bebec3')
            }
        } else inlay(column,row,1)
        if(symbol==='NU') nu(x,y,3,milk,22)
        else if(symbol==='+') cross(x,y,4,milk)
        else if(symbol==='//') hatch(x-22,y-8,3,16,milk)
        else text(x-18,y-12,symbol,milk,4,false,24)
    }
}

// 登记、清洗与封锁区。出生点下方留白。
bay(11)
trim('ABCD',1,2,'H')
plate('CD','+')
nu(161,223,10,rose)
text(95,272,'ADMISSION',steel,3)
hatch(419,361,5,30,chalk)
rect(417,398,87,5,rose)
save('Intake')

bay(21)
trim('ABCD',2,1,'V')
trim('BD',0,0,'H')
plate('AC','NU','center')
medicalTile(12,9)
text(460,306,'WASH',steel,4,true)
hatch(98,227,6,24,chalk)
rect(98,259,105,5,rose)
text(98,275,'RINSE',steel,4)
save('Wash')

bay(31)
trim('AC',1,1,'HV')
trim('BD',1,2,'V',chalk)
plate('BD','03')
hatch(90,342,6,32,rose)
rect(185,342,91,5,rose)
text(185,354,'LOCK 03',steel,3)
nu(446,210,6,steel)
save('Lock')

// 普通房关键字标限制在八种模板共有的两处空地。竖向拉长编号，保留整字。
function serial(x,y,number,color) {
    text(x,y,number,color,6,true,70)
}
bay(1)
trim('ABCD',1,1,'V')
plate('ABCD','NU','center')
text(143,237,'MEDICAL',steel,1,false,14)
serial(128,260,'01',milk)
code(131,338,12,steel)
nu(448,291,4,steel)
text(429,312,'COLD',steel)
text(424,331,'STORE',steel)
save('SterileDeck')

bay(2)
trim('ABCD',2,1,'HV')
plate('BD','+')
medicalTile(4,8)
text(141,329,'DOSE',steel)
rect(417,248,6,106,rose)
text(432,251,'02',chalk,5)
code(432,297,9,steel)
save('Dose')

bay(3)
trim('AC',1,1,'HV')
trim('BD',1,2,'H')
plate('AB','//','center')
hatch(122,514,6,24,rose)
hatch(416,260,4,27,rose)
text(418,302,'MOVE',steel,3)
rect(130,256,58,5,steel)
serial(128,273,'03',rose)
save('Transfer')

bay(4)
trim('ABCD',1,2,'H')
trim('BD',0,0,'V')
plate('ABCD','04')
nu(448,325,4,milk)
rect(420,346,53,4,steel)
serial(128,243,'04',chalk)
hatch(129,324,4,19,rose)
save('Spin')

bay(5)
trim('ABCD',0,1,'HV')
plate('ABCD','//')
rect(130,234,6,115,rose)
rect(142,234,3,48,steel)
text(144,314,'05',milk,5)
text(417,267,'FILTER',steel)
for(let j=0;j<4;j++) rect(418,291+j*10,56-j*8,5,rose)
save('Filter')

bay(6)
trim('AB',1,1,'H')
trim('CD',2,1,'HV')
plate('CD','NU','center')
code(129,83,18,steel)
code(389,83,18,steel)
code(418,319,12,steel)
text(417,271,'B06',rose,4)
nu(160,265,4,steel)
rect(133,292,53,6,rose)
hatch(130,304,4,20,chalk)
save('Batch')

bay(7)
trim('AC',1,2,'HV')
trim('BD',2,1,'V')
plate('BD','+','center')
hatch(129,80,5,24,chalk)
hatch(404,508,5,24,chalk)
text(130,300,'MED',chalk,4,true)
medicalTile(4,7)
serial(416,265,'07',rose)
rect(417,252,58,4,steel)
save('Triage')

bay(8)
trim('ABCD',1,1,'H')
trim('AD',0,0,'V')
plate('BC','08')
rect(416,244,59,5,steel)
serial(416,258,'08',milk)
code(417,336,12,steel)
medicalTile(4,8)
text(138,328,'DIALYSIS',steel,1,false,14)
save('Dialysis')

bay(9)
trim('AD',1,1,'HV')
trim('BC',2,1,'V',chalk)
plate('AD','//','center')
plate('C','09')
rect(134,251,6,88,rose)
rect(140,333,50,6,rose)
hatch(145,295,3,23,steel)
text(419,249,'RETURN',steel)
serial(416,273,'09',milk)
save('Return')

// 宝箱、柜台与出口各自留白，避免地面出现第二个交互焦点。
bay(12)
trim('ABCD',1,2,'H')
trim('AD',0,0,'V')
plate('CD','//')
text(102,318,'SUPPLY',steel,4,true)
rect(107,357,111,6,rose)
nu(453,211,7,rose)
code(407,247,19,steel)
save('Supply1')

bay(22)
trim('AC',2,1,'HV')
trim('BD',1,0,'H')
plate('AC','02','center')
trim('BD',0,2,'V')
code(397,201,22,steel)
text(396,228,'LOT 02',rose,4)
hatch(110,367,6,38,rose)
save('Supply2')

bay(32)
trim('ABCD',2,1,'V')
plate('AB','NU')
trim('CD',1,0,'H')
rect(137,385,105,6,rose)
rect(137,391,6,56,rose)
nu(193,420,5,steel)
text(383,174,'SUPPLY',rose,4)
code(383,211,23,steel)
save('Supply3')

bay(23)
trim('ABCD',1,2,'H')
plate('AD','+','center')
trim('AB',0,1,'V')
nu(149,391,7,rose)
text(211,382,'STORE',steel,3)
medicalTile(13,11,chalk)
code(411,424,15,rose)
save('Market2')

bay(33)
trim('ABCD',1,1,'V')
plate('BC','NU')
trim('CD',0,0,'H')
text(340,221,'DISPENSE',steel,3,true)
hatch(468,222,3,18,rose)
medicalTile(4,6)
rect(128,264,64,6,steel)
save('Market3')

bay(13,736)
trim('ABCD',1,1,'HV')
plate('AC','//')
text(137,302,'LIFT',steel,6,true)
rect(142,356,109,6,rose)
hatch(143,376,7,35,rose)
nu(547,370,9,rose)
text(485,414,'TRANSIT',steel,3)
save('Lift')

bay(24,736)
trim('AC',2,1,'HV')
trim('BD',1,1,'HV',chalk)
plate('AC','NU','center')
rect(475,430,146,6,rose)
text(479,388,'TRANSIT',steel,4)
hatch(484,448,9,26,rose)
text(137,230,'02',milk,12,true)
code(136,326,23,steel)
save('Transit')

bay(34,736)
trim('ABCD',1,2,'HV')
plate('ABCD','03','center')
hatch(135,273,7,35,rose)
text(138,326,'UNIT 03',steel,3)
medicalTile(16,11)
text(478,432,'ISOLATION',steel,3)
save('Isolation')

// 走廊只放一枚小型侧标，保留地砖与门槛。
init(96,96)
rect(11,70,66,4,rose)
nu(37,55,2,'979ca7')
save('LinkH')
init(96,96)
rect(17,12,4,58,rose)
hatch(27,49,2,14,'979ca7')
save('LinkV')


const sprayInk='797e8e'
// 自由喷印保留透明底，不铺衬色，不截断原砖缝。低对比双墨色，底板实际大小 144×48。
function sprayText(x,y,word,ink,size=4,height=7*size,italic=false) {
    text(x,y,word,ink,size,italic,height,false)
}
function bars(x,y,count,ink) {
    for(let k=0;k<count;k++) rect(x+k*5,y,1+(k%3),8,ink)
}
function stencil(id,draw) {
    init(144,48)
    draw()
    save('Spray'+id)
}
stencil(0,()=>{
    sprayText(5,5,'STERILE',milk)
    bars(7,36,18,sprayInk)
})
stencil(1,()=>{
    hatch(4,9,2,26,sprayInk)
    sprayText(48,8,'SEAL',rose,4,30,true)
})
stencil(2,()=>{
    sprayText(8,5,'BATCH',rose)
    sprayText(112,6,'B1',sprayInk,3)
    rect(9,37,118,3,sprayInk)
})
stencil(3,()=>{
    sprayText(10,5,'CHILL',chalk,4,28,true)
    for(let k=0;k<3;k++) rect(12+k*38,37,28,5,rose)
})
stencil(4,()=>{
    cross(21,23,5,rose)
    sprayText(49,9,'CARE',sprayInk)
})
stencil(5,()=>{
    sprayText(12,4,'REPACK',milk,4,28,true)
    code(17,34,13,sprayInk)
})
stencil(6,()=>{
    sprayText(4,11,'RECYCLE',rose,4,28)
    rect(5,4,43,3,sprayInk)
})
stencil(7,()=>{
    nu(34,23,4,milk)
    rect(75,8,3,30,sprayInk)
    hatch(89,12,3,22,rose)
})
stencil(8,()=>{
    sprayText(7,8,'SORT',sprayInk,4,29,true)
    for(let j=0;j<3;j++) rect(99,10+j*10,36-j*8,5,rose)
})

// 参考图鉴的矮宽包装，两只红盖向外张开。自绘折肩罐、封带与两孔奶酪标记。
function cheeseCan(x,y,body,cap,print) {
    const bar=(a,b,w,h,c)=>rect(x+a,y+b,w,h,c)
    for(let side=0;side<2;side++) {
        const nozzle=(a,b,w,h,c)=>bar(side?24-a-w:a,b,w,h,c)
        // 管根外沿对齐罐壁（左 1、右 22），管颈与盖沿向外伸出。
        nozzle(-2,0,4,3,cap)
        nozzle(-1,2,4,2,cap)
        nozzle(-3,4,8,2,cap)
        nozzle(0,6,5,2,body)
        nozzle(1,8,5,2,body)
    }
    bar(4,9,16,13,body)
    bar(2,10,20,11,body)
    bar(1,10,22,9,body)
    bar(2,12,20,7,cap)
    bar(5,14,8,4,print)
    bar(9,13,4,1,print)
    bar(7,15,1,1,cap)
    bar(10,16,2,1,cap)
    bar(15,14,5,1,print)
    bar(15,16,4,1,print)
}
init(144,48)
sprayText(9,3,'DRINK',sprayInk,3,17,true)
hatch(84,6,2,12,sprayInk)
cheeseCan(116,0,sprayInk,rose,chalk)
sprayText(7,24,'CHEESE BURGER',milk,2,21)
save('Product1')

// Wiki 的产品名和业务线见 https://www.marathonwiki.com/Lore:NuCaloric_Agricultural
// 原创 12×11 商品像素图。大屏和地面共用剪影，次色表示包装、开口和液位。
const catalogue = [
    {title:'SUPER BOWL', tag:['SUPER','BOWL'], art:[
        '...X..X...X.',
        '..X..X...X..',
        '...X..X.X...',
        '........X...',
        '.XXXXXXXXXX.',
        'X++++++++++X',
        'XXXXXXXXXXXX',
        '.XX++++++XX.',
        '..XXXXXXXX..',
        '...XXXXXX...',
        '..++++++++..']},
    {title:'DRINKABLE CHEESE BURGER'},
    {title:'BIOSTOCK', tag:['BIO','STOCK'], art:[
        '.XXXX..XXXX.',
        '..++....++..',
        '..XX....XX..',
        '.XXXX..XXXX.',
        '.X++X..X++X.',
        '.X++X..X++X.',
        '.XXXX..X++X.',
        '.XXXX..XXXX.',
        '.XXXX..XXXX.',
        '.X++X..X++X.',
        '.XXXX..XXXX.']},
    {title:'AGRICULTURE', tag:['AGRI','NU'], art:[
        '.......XXXX.',
        '......XXXXX.',
        '..++..XXXX..',
        '.++++.XXX...',
        '.++++.X.....',
        '..+++.X.XXX.',
        '....+.XXXXX.',
        '......XXXX..',
        '......XX....',
        '......X.....',
        '..XXXXXXXX..']},
    {title:'PHARMA', tag:['PHARMA','NU'], art:[
        '.......XXX..',
        '......X+++X.',
        '.....X+++++X',
        '....X++++++X',
        '...X.X++++X.',
        '..XXX.X++X..',
        '.XXXXX.XX...',
        'XXXXXXX.....',
        'XXXXXX......',
        '.XXXX.......',
        '..XX........']},
    {title:'PETS', tag:['BIO','PETS'], art:[
        '.XX......XX.',
        '.XXX....XXX.',
        '.XXXXXXXXXX.',
        'XXXXXXXXXXXX',
        'XX++++++++XX',
        'XX+XX++XX+XX',
        'XX++++++++XX',
        '.XXXX++XXXX.',
        '..XXXXXXXX..',
        '....++++....',
        '.....XX.....']}
]
function productIcon(x,y,product,ink,spot) {
    product.art.forEach((line,j)=>[...line].forEach((v,i)=>{
        if(v!=='.') rect(x+2*i,y+2*j,2,2,v==='X'?ink:spot)
    }))
}
for(const [i,p] of catalogue.entries()) {
    if(i===1) continue // Product1 已改为跨砖喷漆。
    init(64,32)
    inlay(0,0,1)
    productIcon(4,5,p,steel,milk)
    rect(30,6,1,20,chalk)
    for(let line=0;line<2;line++) {
        const name=p.tag[line]
        text(47-Math.floor((name.length*5-1)/2),7+line*11,name,line?'818695':'817686',1,false,7,false)
    }
    save('Product'+i)
}

// 每行 224×48，一整块广告下方保留七格墙面。深色镶边只包外框。
const cream='fff1e3', pink='f32a79', ruby='ad245c', blush='ffaccb', black='292536'
init(224,48*catalogue.length)
for(const [i,p] of catalogue.entries()) {
    const y=i*48, bg=i%2?cream:pink, ink=i%2?pink:cream, accent=i%2?ruby:'ffc1d7'
    rect(0,y,224,48,black)
    rect(2,y+1,220,30,'cebac0')
    rect(1,y+2,222,28,'cebac0')
    rect(2,y+2,220,27,black)
    rect(3,y+3,218,25,bg)
    for(let j=0;j<25;j++) {
        const end=47-Math.floor(j/3)
        rect(3,y+3+j,end-3,1,ink)
        rect(182-Math.floor(j/3),y+3+j,3,1,ink)
    }
    nu(25,y+15,2,bg)
    if(i===1) cheeseCan(188,y+4,ruby,pink,cream)
    else productIcon(189,y+5,p,ink,accent)
    const label=(x,top,s,size,height,italic=true)=>text(x,y+top,s,ink,size,italic,height,false)
    if(i===1) {
        const [drink,cheese,burger]=p.title.split(' ')
        label(50,4,drink,2,10,false)
        hatch(144,y+5,2,8,ink)
        label(48,16,cheese,2,11,false)
        label(112,16,burger,2,11,false)
    } else if(i===5) {
        label(49,7,'BIOSYNTHETIC',1,8,false)
        hatch(49,y+18,3,6,ink)
        label(115,5,p.title,3,21)
    } else {
        const size=i===2?3:2
        label(i===0?58:49,5,p.title,size,21)
        if(i===4) {
            rect(124,y+7,2,17,ink)
            label(132,7,'NUCAL',1,7,false)
            label(132,17,'RX',1,7,false)
        }
    }
    for(let x=0;x<224;x+=32) {
        rect(x+1,y+33,30,12,'524b60')
        rect(x+1,y+33,30,2,'998896')
        rect(x+3,y+36,26,8,black)
        if(x===96) {
            rect(x+5,y+38,22,3,ruby)
            rect(x+6,y+38,20,2,blush)
        } else for(let j=5;j<28;j+=4) rect(x+j,y+37,2,6,'524b60')
        rect(x+1,y+45,30,1,'413948')
    }
}
save('ClinicProducts')
