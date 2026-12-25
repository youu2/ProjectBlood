// 仓库根目录执行 node Tools/ClinicDecks.cjs。Node 22.2+，无外部依赖。
// 在原生 32 PPU 网格绘制 1-X 地面。只重绘地板与过道，保留现有导入参数。
const fs = require('node:fs')
const z = require('node:zlib')
const { execFileSync } = require('node:child_process')
if (execFileSync('git', ['branch', '--show-current'], { encoding: 'utf8' }).trim() !== 'Al-autonomous-development')
    throw Error('请在开发分支生成资源')

let width, pixels
const steel = '979ca7', chalk = 'cfced1', rose = 'ddbbc9', milk = 'eac9d4'
const base = 'b5b5ba', seam = 'b0b1b7'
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
function save(key) {
    const height = pixels.length / (width*4+1)
    const file = 'Assets/Resources/Clinic01/' + key + '.png'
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
function text(x, y, word, color, size=2, italic=false) {
    for (const letter of word) {
        for (let j=0; j<size*7; j++) {
            const row = parseInt(font[letter][Math.floor(j/size)], 16)
            const bias = italic ? Math.floor((size*7-j)/5) : 0
            for (let k=0; k<4; k++) if (row & (8>>k)) rect(x+k*size+bias, y+j, size, 1, color)
        }
        x += size*5
    }
}
function nu(cx, cy, size, color) {
    const rows = ['11000110110011','11100110110011','11110110110011','11011110110011',
        '11001110110011','11000110111111','11000110011110']
    rows.forEach((row,y) => [...row].forEach((v,x) => {
        if (v==='1') rect(cx+(x-7)*size, cy+Math.floor((y-3.5)*size), size, size, color)
    }))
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

// 淡化拼缝，保留少量铆钉。每块地板只在一处局部印刷，房心留给战斗和交互物。
function bay(size=608) {
    init(size,size)
    for(let x=0;x<size;x+=32) for(let y=0;y<size;y+=32) {
        rect(x,y,32,32,seam)
        rect(x+1,y+1,31,31,base)
        if ((x/32*7+y/32*3)%11===1) {
            rect(x+3,y+3,2,2,'bdbdc2')
            rect(x+27,y+27,2,2,'aaabb3')
        }
    }
}

// 出生点下方不铺图。登记字标、清洗区地贴和封锁线沿不同的边排布。
bay()
nu(162,221,8,rose)
text(108,260,'ADMISSION',steel)
save('Intake')
bay()
cross(418,328,8,rose)
text(454,332,'WASH',steel,3,true)
save('Wash')
bay()
hatch(90,352,4,23,rose)
rect(151,352,82,4,rose)
text(156,363,'LOCK 03',steel)
save('Lock')

// 普通房掩体密集时，x=128–191 与 416–479 是八种模板共有的两处可印刷空地。
bay()
text(129,245,'MEDICAL',steel,1)
text(128,261,'01',milk,6,true)
rect(131,313,44,3,rose)
save('SterileDeck')
bay()
cross(156,335,7,rose)
rect(181,315,4,40,steel)
save('Dose')
bay()
hatch(416,260,4,18,rose)
text(418,287,'MOVE',steel)
save('Transfer')
bay()
nu(448,325,4,rose)
rect(420,346,33,3,steel)
save('Spin')
bay()
rect(133,234,6,93,rose)
rect(145,234,3,48,steel)
text(145,306,'05',chalk,3)
save('Filter')
bay()
code(418,309,12,steel)
text(420,276,'B06',rose,4)
save('Batch')
bay()
text(130,300,'MED',chalk,4,true)
cross(179,286,3,rose)
save('Triage')
bay()
rect(416,244,52,5,steel)
text(416,258,'08',rose,6,true)
save('Dialysis')
bay()
rect(134,273,6,66,rose)
rect(140,333,50,6,rose)
hatch(149,309,2,17,steel)
save('Return')

// 宝箱、柜台与出口各自留白，避免地面出现第二个交互焦点。
bay()
text(119,321,'SUPPLY',steel,3,true)
rect(122,351,54,5,rose)
save('Supply1')
bay()
code(414,206,17,steel)
text(416,228,'LOT 02',rose,3)
save('Supply2')
bay()
rect(167,400,77,5,rose)
rect(167,405,5,36,rose)
nu(206,422,3,steel)
save('Supply3')
bay()
nu(153,391,5,rose)
text(202,389,'STORE',steel)
save('Market2')
bay()
text(340,221,'DISPENSE',steel,3,true)
hatch(468,222,3,18,rose)
save('Market3')
bay(736)
text(174,307,'LIFT',steel,5,true)
rect(178,351,32,5,rose)
save('Lift')
bay(736)
rect(497,430,124,5,rose)
text(501,398,'TRANSIT',steel,3)
save('Transit')
bay(736)
hatch(159,295,3,24,rose)
text(164,330,'UNIT 03',steel,2)
save('Isolation')

// 走廊只放一枚小型侧标，保留地砖与门槛。
init(96,96)
rect(11,70,66,4,rose)
nu(37,55,2,steel)
save('LinkH')
init(96,96)
rect(17,12,4,58,rose)
hatch(27,49,2,14,steel)
save('LinkV')
