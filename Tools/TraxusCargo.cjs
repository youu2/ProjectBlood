// 由 TraxusDecks.cjs 导出。箱体 80×88，每格原点在左上，轴心 (40,60)。
module.exports=function({init,r,cut,save,traxus,black,deep,rim,edge,alu,ivory,orange,copper,hot,ice}){
    const shadow='0c101a', basalt='131a25', steel='8696a4', white='fff5d5', ochre='7a301c'
    init(320,352)
    for(let i=0;i<16;i++){
        const x=i%4*80, y=Math.floor(i/4)*88
        const rect=(a,b,w,h,c,t)=>r(x+a,y+b,w,h,c,t)
        const bevel=(a,b,w,h,n,c)=>cut(x+a,y+b,w,h,n,c)
        const flash=i>=5 && i<=11, peak=i>=7 && i<=9
        const lip=peak?white:flash?hot:steel
        // 箱底的接触影、两道减振脚和内凹的钣金正面。
        rect(18,75,44,6,shadow,98);rect(15,74,50,4,shadow,110)
        bevel(16,43,48,35,5,shadow)
        bevel(17,46,46,29,4,rim);rect(21,60,38,13,deep)
        for(const a of [18,51]){
            bevel(a,68,11,12,2,black);rect(a+1,73,9,3,rim)
        }
        rect(18,57,44,4,black);rect(19,61,42,2,edge)
        for(const a of [27,46]){
            for(let j=0;j<3;j++){rect(a,65+j*3,7,2,black);rect(a,65+j*3,6,1,rim)}
        }
        bevel(34,60,12,14,2,black);rect(36,64,8,5,edge)
        rect(37,65,6,2,i<3?hot:i<11?white:deep)
        rect(35,71,10,1,rim)
        // 底盘内圈、内胆、箱口受光。空箱保留深色衬垫与两边导轨。
        bevel(16,41,48,19,4,black);bevel(18,42,44,16,3,steel)
        bevel(20,43,40,14,3,black);bevel(22,44,36,11,2,peak?hot:flash?copper:basalt)
        rect(25,46,30,7,peak?ivory:flash?orange:deep)
        for(const a of [23,54])rect(a,46,3,7,lip)
        rect(27,52,26,2,flash?white:black);rect(25,57,30,1,lip)
        // 顶盖前缘离开锁座后越过铰链，最后回弹两像素。
        if(i<=5){
            const h=[20,20,20,19,13,6][i],top=38-(i===3?1:0)
            bevel(16,top,48,h+4,3,black);bevel(17,top+1,46,h,3,edge)
            bevel(19,top+1,42,h-2,2,alu);rect(22,top+1,36,2,ice)
            if(i<=4){
                traxus(x+31,y+top+(i===4?3:5),1,basalt)
                for(const a of [21,53]){
                    rect(a-1,top+1,8,h-1,black);rect(a,top+1,6,h-2,orange)
                    rect(a,top+1,6,2,hot);rect(a+1,top+h-5,4,3,copper)
                }
            }
            rect(19,top+h,42,3,deep)
            rect(31,top+h,18,2,i<2?orange:white)
        }else{
            const h=[11,19,24,25,23,22,22,22,22,22][i-6],top=44-h
            bevel(16,top,48,h+2,4,shadow);bevel(17,top+1,46,h,3,copper)
            bevel(18,top+1,44,h-2,3,orange);bevel(22,top+3,36,h-4,2,deep)
            rect(22,top+1,36,2,hot)
            if(h>=18){
                bevel(25,top+5,30,h-8,2,rim)
                for(let j=0;j<5;j++){
                    rect(28+j*5,top+7,3,h-12,deep)
                    rect(28+j*5,top+7,3,2,edge)
                }
                for(const a of [19,58])rect(a,top+6,3,h-11,ochre)
            }
            for(const a of [23,48]){
                rect(a,41,9,4,black);rect(a+1,41,7,2,steel)
            }
        }
        // 松开两侧扣件。开启后锁舌保持分离，状态灯熄灭。
        const slide=[0,0,1,3,4,5,5,5,5,4,4,4,4,4,4,4][i]
        for(const a of [19-slide,52+slide]){
            bevel(a,53,9,20,2,shadow);bevel(a+1,54,7,17,2,copper)
            bevel(a+1,54,7,13,1,orange);rect(a+2,54,5,2,hot)
            rect(a+2,58,5,5,deep);rect(a+3,59,3,2,steel)
            rect(a+2,68,5,2,ochre)
        }
        if(i<=3){
            bevel(33,54-slide,14,13,2,black);bevel(34,55-slide,12,9,2,rim)
            rect(36,57-slide,8,2,steel);rect(36,60-slide,8,2,i<1?ivory:white)
        }
        // 亮线和粒子只在开盖瞬间出现。固定轨迹避免扰动游戏的随机序列。
        if(i>=5&&i<=13){
            const t=i-5
            if(t<=5)rect(25-t*2,50,30+t*4,peak?3:1,white)
            for(const [a,v,d] of [[28,-1,3],[37,-1,5],[43,1,4],[50,1,3],[33,0,4],[53,2,4]]){
                const b=48-t*d-(a%6)
                rect(a+v*t,b,2,t<5?5:2,t<6?white:hot)
            }
        }
    }
    save('CaseMotion')
    // 箱口柔光贴片，用不透明的像素亮线衔接实际 2D 点光源。
    init(96,64)
    for(let y=0;y<64;y++)for(let x=0;x<96;x++){
        const dx=(x-47.5)/48,dy=(y-31.5)/32
        const a=Math.max(0,1-dx*dx-dy*dy)**3
        r(x,y,1,1,'ffad4b',Math.round(200*a))
    }
    save('CaseFlare')

    // 场景 Base 已有二倍缩放和横向偏移，64 PPU 下中心线在 x=34。
    for(const ready of [false,true]){
        init(64,48)
        r(11,37,46,8,shadow,112)
        cut(10,15,48,29,4,black);cut(11,16,46,25,3,rim)
        cut(7,9,54,25,5,shadow);cut(8,10,52,21,4,edge)
        cut(9,10,50,18,4,steel);cut(12,11,44,16,4,deep)
        cut(14,12,40,13,3,ready?alu:rim);cut(16,13,36,11,3,ready?ice:deep)
        for(const a of [9,51]){
            cut(a,13,8,20,2,black);cut(a+1,14,6,17,1,copper)
            r(a+1,14,6,10,orange);r(a+1,14,6,2,hot)
            r(a+2,25,4,4,deep);r(a+3,26,2,2,edge)
        }
        r(18,28,32,2,ready?white:edge)
        cut(14,31,40,13,2,basalt)
        for(const a of [12,54]){
            r(a,33,2,6,ready?hot:rim);r(a,40,2,2,steel)
        }
        if(!ready){
            for(let j=0;j<4;j++)for(let k=0;k<5;k++)r(24+j*5-Math.floor(k/2),16+k,3,1,edge)
            r(26,36,16,2,rim)
        }
        save(ready?'StandReady':'StandEmpty')
    }
}
