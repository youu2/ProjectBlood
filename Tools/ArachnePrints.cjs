// 第三章图 05–11。按输出尺寸重栅格化轮廓，印在长屏、铭牌、喷漆及整房地板。
// 所有坐标以原生像素计。绘制过程不读取参考图，图册只供人工对照。
module.exports = function({r,cut,type,face,halo,knife,ink,red,rose,mid}){
    const black='100d1b',paper='efe2db',scarlet='e82c40',rust='8f1933'
    // 用 100 × 100 的坐标描述版画，在目标尺寸的像素中心扫描。
    function plate(x,y,w,h){
        function poly(c,...pts){
            for(let j=0;j<h;j++){
                const v=(j+.5)*100/h, hits=[]
                for(let i=0,k=pts.length-2;i<pts.length;k=i,i+=2){
                    const a=pts[k+1],b=pts[i+1]
                    if((a>v)!==(b>v))hits.push(Math.round(w*(pts[k]+(pts[i]-pts[k])*(v-a)/(b-a))/100))
                }
                hits.sort((a,b)=>a-b)
                for(let i=0;i<hits.length;i+=2)if(hits[i+1]>hits[i])r(x+hits[i],y+j,hits[i+1]-hits[i],1,c)
            }
        }
        function pair(c,...pts){
            poly(c,...pts)
            poly(c,...pts.map((a,i)=>i%2?a:100-a))
        }
        function box(c,u,v,a,b){
            r(x+Math.round(w*u/100),y+Math.round(h*v/100),Math.max(1,Math.round(w*a/100)),Math.max(1,Math.round(h*b/100)),c)
        }
        return {poly,pair,box}
    }
    function cross(x,y,s,c){
        r(x-s,y,s*2+1,1,c);r(x,y-s,1,s*2+1,c)
    }
    // 07 的八条肢体有两层向上回折的尖端，腹部保留 R、H 和细十字。
    function spider(x,y,w,h,c,bg){
        const {pair,poly,box}=plate(x,y,w,h)
        pair(c,47,35,31,29,13,17,13,2,9,5,9,20,23,30,6,24,3,17,0,19,1,30,25,40,45,39)
        pair(c,47,37,17,44,22,67,27,72,25,54,36,50,35,62,36,68,31,85,34,100,38,94,40,79,43,68,43,59,48,48)
        poly(c,38,23,38,11,46,4,47,9,53,9,54,4,62,11,62,23,57,32,61,45,54,51,51,48,49,48,46,51,39,45,43,32)
        pair(bg,38,15,42,18,42,26)
        if(h>=46){
            const cx=x+Math.floor(w/2)
            type(cx-2,y+Math.floor(h*.12),'R',bg)
            cross(cx,y+Math.floor(h*.29),Math.round(h*.07),bg)
            type(cx-2,y+Math.floor(h*.39),'H',bg)
        }else{box(bg,49,17,2,23);box(bg,44,26,12,4)}
    }
    // 11 的平顶头骨、十字眼、留空的下颌。
    function skull(x,y,w,h,c,bg,bone){
        const {pair,poly,box}=plate(x,y,w,h)
        box(c,2,1,96,8);box(c,8,8,84,46);box(c,4,30,92,5);box(c,3,53,94,4)
        pair(bg,26,49,24,43,27,37,38,37,44,42,39,49)
        pair(c,31,41,34,39,36,43,33,46)
        for(const a of [25,75]){
            box(bg,a-1,16,2,20);box(bg,a-16,23,32,2)
        }
        poly(bone,26,57,74,57,66,72,34,72)
        poly(bg,42,62,58,62,55,69,45,69)
        box(bone,25,74,50,9);box(bone,36,83,28,16);box(bg,41,85,18,7)
        if(h>=65){
            type(x+Math.floor(w*.25)-2,y+Math.floor(h*.09),'M',bg)
            type(x+Math.floor(w*.75)-2,y+Math.floor(h*.09),'X',bg)
        }
    }
    function cleft(x,y,w,h,c){
        const {pair}=plate(x,y,w,h)
        pair(c,48,4,45,0,6,0,1,5,0,16,5,19,30,15,15,22,17,27,33,40,36,49,34,57,18,72,30,79,9,77,0,85,0,96,4,100,45,100,48,96)
    }
    // 10 中央眼纹与两组镜像刺青。O-R、T-N 只排原图可见的字母。
    function eye(x,y,w,h,c,bg){
        for(let j=0;j<h;j++)for(let i=0;i<w;i++){
            const a=Math.abs((i+.5)*2/w-1),b=Math.abs((j+.5)*2/h-1)
            const ring=a*a+b*b
            if(ring<1 && (ring>.84 || (ring<.71&&ring>.57) || (ring<.48&&
                ((Math.floor(i*8/w)+Math.floor(j*6/h))%2===0))))r(x+i,y+j,1,1,c)
        }
        cut(x+Math.floor(.43*w),y+Math.floor(.38*h),Math.ceil(.14*w),Math.ceil(.24*h),1,bg)
    }
    function ribs(x,y,w,h,c){
        const {pair,box}=plate(x,y,w,h)
        for(let dv of [0,54]){
            pair(c,3,dv,10,9+dv,38,6+dv,42,12+dv,41,28+dv,35,24+dv,33,18+dv,11,20+dv,5,16+dv)
            pair(c,0,44+dv,7,32+dv,28,32+dv,31,38+dv,9,40+dv)
        }
        box(c,49,0,2,100);box(c,38,48,24,3)
    }
    // 06 背影。先画手臂和两指手势，再用网点和缝合线压出肩胛。
    function bearer(x,y,w,h,c,bg,shade){
        const {poly,pair,box}=plate(x,y,w,h)
        pair(c,31,65,19,73,24,35,15,28,4,60,1,76,5,86,18,87,32,80)
        pair(c,15,32,11,22,0,5,2,3,11,13,9,1,12,0,15,12,22,8,28,24,24,38)
        pair(bg,16,16,20,13,24,25,19,23)
        poly(c,35,32,39,22,48,17,57,19,64,25,66,42,64,50,71,56,84,61,90,73,81,100,25,100,17,78,19,65,38,52)
        pair(shade,27,95,24,74,36,91,47,90,50,100,25,100)
        for(let j=0;j<6;j++){
            box(bg,44,21+j*5,12,1)
            if(h>36)for(let a of [38,58])box(shade,a,26+j*4,3,2)
        }
        box(bg,49,19,2,33)
        ribs(x+Math.floor(w*.31),y+Math.floor(h*.64),Math.floor(w*.4),Math.floor(h*.26),bg)
        if(h>58){
            for(let j=0;j<9;j++)for(let i=0;i<6;i++){
                box(shade,26+(i*4+j%2*2),58+j*4,1,1)
                box(shade,73-(i*4+j%2*2),58+j*4,1,1)
            }
            for(let j=0;j<6;j++)for(let i=0;i<4;i++){
                box(shade,10+i+j%2*2,48+j*4,1,1)
                box(shade,82-i-j%2*2,48+j*4,1,1)
            }
            type(x+Math.floor(w/2)-14,y+Math.floor(h*.53),'RCN 81',bg)
        }
    }
    function emblem(i,x,y,w,h,c,bg,accent){
        if(i===0)spider(x,y,w,h,c,bg)
        if(i===1)skull(x,y,w,h,c,bg,accent)
        if(i===2)bearer(x,y,w,h,c,bg,accent)
        if(i===3)cleft(x,y,w,h,c)
        if(i===4)eye(x,y,w,h,c,bg)
        if(i===5)ribs(x,y,w,h,c)
    }
    function dots(x,y,w,h,c){
        for(let j=0;j<h;j+=4)for(let i=0;i<w;i+=5)
            if((j/4+i/5)%2===0)r(x+i,y+j,2,1,c)
    }
    // 长屏每幅只占七格，正面仍用同一套冷凝器。
    function screen(y,i){
        const base=i===3?rust:black
        r(0,y,224,32,ink);cut(1,y+1,222,29,3,mid);cut(2,y+2,220,26,2,base)
        for(let j=0;j<7;j++)face(j*32,y+32,i+9+j)
        const z=y+3
        switch(i){
            case 0:
                spider(5,z,41,24,scarlet,black)
                type(51,z+1,'MORS VINCIT OMNIA',paper,2)
                type(59,z+17,'SUM QUOD ERIS',rose)
                dots(136,z+18,72,5,rust)
                break
            case 1:
                r(5,z,158,24,scarlet)
                type(16,z+1,'INFINITUM',black,3)
                skull(173,z,32,24,scarlet,black,paper)
                break
            case 2:
                bearer(89,z,45,24,scarlet,black,rust)
                for(let j=0;j<3;j++)knife(9,z+j*8,scarlet,j===1)
                dots(56,z+2,25,22,rust)
                type(144,z+1,'RCN 81',paper,2);type(145,z+17,'ARACHNE',red)
                break
            case 3:
                cleft(10,z,26,24,paper);cleft(188,z,26,24,paper)
                type(55,z+2,'SILENCE',paper,2)
                for(let a of [45,178])cross(a,z+12,5,paper)
                eye(137,z+5,30,14,paper,rust)
                for(let a=58;a<125;a+=7)r(a,z+20,3,2,rose)
                break
            case 4:
                for(let a of [8,144]){
                    r(a,z,72,24,rust);dots(a+1,z+1,68,22,black)
                    ribs(a+11,z+3,50,18,paper)
                }
                letters(87,z,46,16,paper)
                eye(95,z+2,34,20,rose,black)
                break
            case 5:
                ribs(7,z+2,38,20,scarlet)
                type(53,z+1,'SUM QUOD ERIS',paper,2)
                type(53,z+17,'MORS VINCIT OMNIA',red)
                halo(201,z+12,12,scarlet)
                break
        }
    }
    function badge(i){
        cut(0,0,64,32,2,ink);cut(1,1,62,30,2,mid);cut(2,2,60,28,2,black)
        const w=[36,24,30,22,34,34][i]
        emblem(i,32-w/2,5,w,22,i===3?paper:scarlet,black,i===1?paper:rust)
        for(const a of [5,53])for(let j=0;j<3;j++)r(a+2*j,14,1,4,mid)
    }
    function spray(i){
        const c='7784a5',b='af4057',d='28355a'
        if(i===0){
            spider(0,3,53,42,b,d)
            type(60,12,'MORS VINCIT OMNIA',c);type(60,26,'SUM QUOD ERIS',c)
        }else if(i===1){
            skull(1,3,41,42,b,d,c)
            type(49,14,'INFINITUM',c,2);cross(62,36,4,b);cross(126,36,4,b)
        }else if(i===2){
            bearer(3,1,52,46,b,d,'57314e')
            for(let j=0;j<3;j++)knife(68,6+j*9,c,j===1)
            type(68,35,'RCN 81',c)
        }else if(i===3){
            cleft(3,2,34,44,c);cross(49,23,6,b);eye(65,9,59,30,c,d);cross(136,23,6,b)
        }else if(i===4){
            for(const a of [1,106])ribs(a,13,37,22,b)
            eye(53,12,38,24,c,d)
            letters(45,4,50,32,c)
        }else{
            ribs(2,9,47,30,b);type(54,11,'SUM QUOD ERIS',c);type(54,26,'MORS VINCIT OMNIA',c)
        }
    }
    function letters(x,y,w,h,c){
        for(let j=0;j<3;j++){
            type(x,y+j*h/2,'OIT'[j],c)
            type(x+w,y+j*h/2,'RIN'[j],c)
        }
    }
    // 六块大版画直接烤入地板，保留原有接缝、铆钉与板面色差。
    function mural(i,cx,cy){
        const a='b33350',p='98a5c4',b='191c37',d='563050'
        const x=cx-119,y=cy-54
        switch(i){
            case 0:
                spider(x+1,y+3,117,101,a,b)
                type(x+126,y+32,'MORS VINCIT OMNIA',p)
                type(x+126,y+49,'SUM QUOD ERIS',p)
                dots(x+126,y+69,86,12,a)
                r(x+126,y+60,87,2,a)
                break
            case 1:
                bearer(x+57,y+2,124,105,a,b,d)
                for(const u of [x+3,x+192])for(let j=0;j<3;j++)knife(u,y+46+j*12,p,j===1)
                break
            case 2:
                skull(x+9,y+9,93,96,a,b,p)
                type(x+108,y+38,'INFINITUM',p,2)
                r(x+108,y+59,99,2,a);type(x+109,y+69,'M',a);type(x+201,y+69,'X',a)
                cross(x+157,y+73,8,a)
                break
            case 3:
                cleft(x+84,y+4,70,100,p)
                for(const u of [x+32,x+206]){
                    cross(u,y+31,8,a);eye(u-23,y+48,46,26,a,b)
                }
                break
            case 4:
                for(const u of [x+3,x+170])ribs(u,y+34,65,40,a)
                eye(x+83,y+34,72,40,p,b);letters(x+73,y+19,88,64,p)
                break
            case 5:
                halo(x+57,y+54,48,a)
                type(x+120,y+25,'MORS',p,3)
                type(x+120,y+56,'VINCIT OMNIA',p)
                type(x+120,y+71,'SUM QUOD ERIS',a)
                break
        }
    }
    return {screen,badge,spray,mural}
}
