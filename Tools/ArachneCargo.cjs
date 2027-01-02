// 由 ArachneDecks.cjs 导出。沿用 CargoCase 的 80×88 切片与 (40,60) 轴点。
// 只重绘贴图，灯色、时序、奖励高度和导入设置留给 Inspector。
module.exports = function({init,r,cut,save}){
    const dark='0c132d', base='253568', edge='5b76a8', white='d4e6ed',
        ice='8cd9ea', red='c7324b', wine='7a203c', silver='94b2d4', light='deffff'
    // 黑色一体底座，整片红色上盖绕后轴翻起。正面不设外突扣件。
    const black='080810',carbon='171521',graphite='2c2a39',steel='555367',
        maroon='571028',crimson='9b132b',lacquer='ec2034',ruby='ff4849',glint='ffada1'
    init(320,352)
    for(let i=0;i<16;i++){
        const x=i%4*80,y=Math.floor(i/4)*88
        const R=(a,c,w,h,col,alpha)=>r(x+a,y+c,w,h,col,alpha)
        const C=(a,c,w,h,n,col)=>cut(x+a,y+c,w,h,n,col)
        const flash=i>=5&&i<=11,peak=i>=7&&i<=9
        R(13,75,54,4,black,105);R(9,73,62,3,black,95)
        // 前面板的腰线随切角回折。暗槽里只有一根短灯，解锁后两片锁舌向内收。
        C(8,39,64,38,9,black);C(10,41,60,33,8,graphite)
        C(12,48,56,25,7,carbon)
        for(let j=0;j<8;j++){
            R(10+j,57+j,2,7,crimson);R(68-j,57+j,2,7,crimson)
            R(10+j,56+j,2,2,lacquer);R(68-j,56+j,2,2,lacquer)
        }
        R(18,64,44,1,steel);R(18,65,44,2,black)
        R(19,71,42,1,graphite)
        for(const a of [19,51]){
            R(a,68,10,3,black);R(a,68,7,1,crimson);R(a,73,10,2,black)
        }
        C(30,60,20,13,3,black)
        const release=i===15?7:[0,2,5,7,8][Math.min(i,4)]
        for(const a of [31-release,41+release]){
            C(a,62,8,9,2,graphite);R(a+1,62,6,1,steel);R(a+1,65,6,4,carbon)
        }
        R(35,66,10,2,i<3?ruby:maroon)
        if(i<3)R(37,66,6,1,glint)
        // 红色内衬与收光后仍能读出深度的空槽。
        C(8,33,64,30,9,black);C(10,35,60,26,8,steel)
        C(11,36,58,24,7,carbon);C(14,38,52,20,6,crimson)
        C(16,39,48,18,5,black);C(19,44,42,11,4,maroon)
        C(21,46,38,9,3,peak?glint:flash?lacquer:carbon)
        for(const a of [20,55])R(a,41,5,2,flash?ruby:graphite)
        for(let j=0;j<4;j++)R(27+j*7,48,5,6,flash?ruby:black)
        R(22,58,36,1,flash?ruby:maroon)
        // 当上盖转过竖直位置，镜头看见背面加强筋，前沿略回弹。
        const h=[27,27,26,23,16,7,0,-10,-18,-24,-26,-24,-22,-21,-22,-22][i]
        const top=34+Math.min(0,h),height=Math.abs(h)
        const corner=Math.min(9,Math.floor(height*.4))
        C(8,top,64,height+5,corner,black)
        if(h>0){
            C(9,top+1,62,height+2,corner,maroon)
            C(10,top,60,height,corner,lacquer)
            R(10+corner,top,60-2*corner,1,ruby)
            for(let j=0;j<height;j++){
                const rim=Math.max(0,corner-Math.min(j,height-j-1))
                const inset=Math.floor(Math.abs(2*j/height-1)*4)
                for(const side of [0,1]){
                    const len=10+inset-rim
                    if(len>0)R(side?60-inset:10+rim,top+j,len,1,side?crimson:'bc1329')
                }
            }
            // 让三钩印记随上盖压缩，避免始终正对镜头。
            if(height>=5){
                const hh=Math.max(1,Math.round(height*16/27))
                for(let j=0;j<hh;j++){
                    const v=Math.floor(j*16/hh),b=top+Math.floor((height-hh)/2)+j
                    if(v<2)R(30,b,18,1,black)
                    for(const a of [30,38,46]){
                        const shape=[[0,4],[0,5],[2,3],[0,5],[0,4],[0,2],[0,1]]
                        const [start,w]=v<9?[0,2]:shape[v-9]
                        R(a+start,b,w,1,black)
                    }
                }
            }
            if(h>12)for(let j=0;j<3;j++){
                R(13+j*2,top+Math.floor(h/2)-1,1,3,black)
                R(62+j*2,top+Math.floor(h/2)-1,1,3,black)
            }
            R(20,top+h,40,2,crimson);R(23,top+h,34,1,ruby)
        }else if(h<0){
            C(10,top+1,60,height+1,corner-1,crimson)
            C(12,top+3,56,height-2,corner-2,graphite)
            C(14,top+4,52,height-4,corner-3,carbon)
            if(height>12){
                C(20,top+6,40,height-9,3,black)
                for(let j=0;j<7;j++){
                    R(23+j*5,top+7,4,height-12,graphite)
                    R(23+j*5,top+7,4,2,maroon)
                }
            }
            R(20,top+1,40,1,ruby)
        }else R(12,34,56,2,ruby)
        if(h<=0)for(const a of [17,53]){R(a,33,10,5,black);R(a+1,34,8,2,steel)}
        if(flash){
            R(20,48,40,peak?3:1,peak?'ffefd8':glint)
            for(const a of [24,54])R(a,44,2,9,ruby)
        }
        if(i>=5&&i<=13){
            const t=i-5
            for(const [a,v,d] of [[24,-1,3],[29,-2,4],[48,1,5],[56,2,3]]){
                const b=47-t*d-(a%4)
                R(a+t*v,b,2,t<4?4:2,t<5?glint:ruby)
            }
        }
    }
    save('CaseMotion')
    init(96,64)
    for(let y=0;y<64;y++)for(let x=0;x<96;x++){
        const a=Math.max(0,1-((x-47.5)/48)**2-((y-31.5)/32)**2)**3
        r(x,y,1,1,'ff433b',Math.round(a*165))
    }
    save('CaseFlare')
    for(const ready of [false,true]){
        init(64,48);r(7,38,50,6,dark,100)
        cut(8,15,48,28,5,dark);cut(9,16,46,25,4,base)
        cut(5,10,54,23,6,dark);cut(6,11,52,19,5,edge);cut(8,12,48,15,4,ready?white:silver)
        cut(11,13,42,13,3,base);cut(13,14,38,11,3,ready?ice:dark)
        r(16,15,32,2,ready?light:edge)
        for(const a of [7,50]){
            cut(a,15,7,21,2,dark);r(a+1,16,5,16,wine);r(a+1,17,5,8,red)
            r(a+1,25,5,5,dark);r(a+2,26,3,1,ready?ice:edge)
        }
        r(15,30,34,1,silver);cut(15,32,34,9,2,dark)
        for(let j=0;j<5;j++)r(25+j*3,34,2,5,base)
        for(const a of [17,42])r(a,34,5,2,ready?ice:base)
        if(!ready)for(let j=0;j<6;j++)r(18+j*5,20,3,2,base)
        save(ready?'StandReady':'StandEmpty')
    }
}
