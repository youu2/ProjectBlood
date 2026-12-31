const fs = require('node:fs'), z = require('node:zlib')
const run = require('node:child_process').execFileSync
if (run('git',['branch','--show-current']).toString().trim() !== 'Al-autonomous-development') throw Error('branch')
const pal = {
  '#':'090d19', k:'141829', d:'24293e', s:'383f57', m:'555e76', a:'79869f',
  b:'a9bdd2', h:'ddf5ff', w:'ffffff', r:'8d213d', R:'ff3345', P:'ff9a85',
  o:'ee5425', O:'ffad49', c:'35dbe6', C:'a8ffff'
}
// 48×48，原点在左上，右侧为迎面。头、胸甲、脚独立围绕原支点移动。
const parts = [
  ['helmet', 12, 3, [
    '........########........',
    '......##abhhhhba##......',
    '....##mmaabbhwwhhb##....',
    '...#ssmmmmaaaabbhhhb#...',
    '..#dssssmmmmmmmaabhhb#..',
    '.#ddsssssssmmmmmmaabbh#.',
    '.#sdddssssssssmmmmmaab#.',
    '##############ddd#######',
    '#ammmsdd#####ddddd#smaa#',
    '#bamddkk#####drRrd#dsma#',
    '#amskkdsdk###drRrd##kdm#',
    '#msdkkddkk###drRrd###ks#',
    '#dskkdk#dddddsrRrsddd#d#',
    '#ddkkdk#rRRRRRRPRRRRr#d#',
    '#kkkkkk#rrrrrrrRrrrrr#k#',
    '#sdkkdk#ddddkkrRrkddd#s#',
    '#adkkdk##kk##drRrd#k#da#',
    '#masdkdkk####drRrd##sam#',
    '#dmabbbabbs##drRrd#bbmd#',
    '#ksmmmmssss##ddddd#smkk#',
    '.######################.'
  ]],
  ['body',13,23,[
    '.####################.',
    '######################',
    '#bbaaammmsssoOOOOosab#',
    '#ammmssssmmo######oma#',
    '#amsdddkdsmo#d#d#dosm#',
    '#mscccdkdsmo#d#d#dosd#',
    '#dsccdkddso##d#d#d#ok#',
    '#ddkkddkso##kd#d#dk#o#',
    '#kkddkkso##smmaomasd##',
    '#dkkdkso##sbaaaommsdd#',
    '#kkdkdo#kdsammmoassdk#',
    '.####################.'
  ]],
  ['boot',21,33,['####.','####.','#sd#.','#doO#','#####']]
]
const w=144, h=48, pitch=4*w+1, data=Buffer.alloc(pitch*h)
parts.forEach(([name,x,y,rows],i)=>{
  rows.forEach((line,j)=>{
    if (line.length!==rows[0].length) throw Error([name,line,line.length])
    Array.from(line).forEach((c,k)=>{
      if(c==='.') return
      if (!pal[c]) throw Error(c)
      data.writeUInt32BE(parseInt(pal[c]+'ff',16),(y+j)*pitch+1+4*(i*48+x+k))
    })
  })
})
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(type,b){const raw=Buffer.concat([Buffer.from(type),b]);return Buffer.concat([u32(b.length),raw,u32(z.crc32(raw))])}
const out='Assets/Art/Animation/Player/Rook/RookSide.png'
fs.writeFileSync(out,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))]))
