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
  // 待机鞋口藏在胸甲下，露出的三行依次为 6、4、2 像素。
  ['boot',21,33,['.####.','######','##kk##','.####.','..##..']]
]

// 每列是一拍，两行分别是 LegLeft 和 LegRight。像素稿按朝右的画面绘制。
// 支点 (24,35) 对齐胸甲下沿，负 Y 画翘起的鞋尖。右脚节点在场景中已有 flipX。
const rear = [
  [-3, 0, ['##kk##', '.####.', '..##..']],
  [-3, 0, ['##kk##', '####..', '.##...']],
  [-3, 0, ['#kk##', '###..']],
  [-3, 0, ['#kk#', '###.']],
  [-3,-1, ['.####', '##kk#', '##...']],
  [-3,-1, ['.####.', '#kk###', '###...', '.##...']],
  [-4,-3, ['.##....', '####...', '#kk###.', '#######', '....###']],
  [-4,-4, ['.##....', '####...', '#kk##..', '.#####.', '...####']],
  [-3,-3, ['##....', '###...', '#kk##.', '.#####', '...###']],
  [-3,-2, ['##....', '####..', '#kk###', '.####.']],
  [-3, 0, ['#kk##', '.###.']],
  [-3, 0, ['##kk#', '.####', '..###']]
]
const front = [
  [-2, 0, ['#kk##', '####.']],
  [-2, 0, ['#kk##', '.###.']],
  [-2, 0, ['#kk#', '.##.']],
  [-1, 0, ['###', '.##']],
  [-2, 0, ['####', '..##']],
  [-5,-1, ['....##', '###kk#', '.#####', '....##']],
  [-5, 0, ['###kk#', '..####', '...###', '...##.']],
  [-4, 0, ['##kk##', '.#####', '..###.', '..##..']],
  [-2, 0, ['##kk##', '.####.', '..###.']],
  [-3, 0, ['###kk#', '..####', '...##.']],
  [-3, 0, ['##kk##', '.#####', '...###']],
  [-2, 0, ['#kk###', '#####.', '###...']]
]

function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(type,b){const raw=Buffer.concat([Buffer.from(type),b]);return Buffer.concat([u32(b.length),raw,u32(z.crc32(raw))])}
function atlas(name,columns,cells){
  const w=columns*48,h=48*Math.ceil(cells.length/columns),pitch=w*4+1,data=Buffer.alloc(pitch*h)
  cells.forEach(([part,x,y,rows],i)=>{
    rows.forEach((line,j)=>{
      if(line.length!==rows[0].length || x<0 || x+line.length>48 || y<0 || y+j>=48)
        throw Error([part,line])
      Array.from(line).forEach((c,k)=>{
        if(c==='.') return
        if(!pal[c]) throw Error(c)
        const px=(i%columns)*48+x+k,py=Math.floor(i/columns)*48+y+j
        data.writeUInt32BE(parseInt(pal[c]+'ff',16),py*pitch+1+4*px)
      })
    })
  })
  fs.writeFileSync('Assets/Art/Animation/Player/Rook/'+name+'.png',Buffer.concat([
    Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))]))
}
atlas('RookSide',3,parts)
atlas('RookFeet',12,[rear,front].flatMap((row,flip)=>row.map(([x,y,lines],i)=>[
  'foot'+i,24+(flip ? -x-lines[0].length : x),35+y,flip ? lines.map(s=>[...s].reverse().join('')) : lines
])))
