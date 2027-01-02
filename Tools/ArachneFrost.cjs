// 寒气用周期噪声驱动，结霜用固定在镜片边缘的冰羽。RGB 均为线性遮罩。
module.exports = function ({init, r, save}) {
    let seed = 77103
    function random() {
        seed = (Math.imul(1664525,seed)+1013904223)>>>0
        return seed / 4294967296
    }
    const table = Float32Array.from({length:65536},random)
    const mix = (a,b,t) => a+(b-a)*t
    function noise(x,y,n) {
        const i = Math.floor(x*n), j = Math.floor(y*n)
        const at = (a,b) => table[((j+b)&(n-1))*256+((i+a)&(n-1))]
        const u=x*n-i, v=y*n-j
        return mix(mix(at(0,0),at(1,0),u*u*(3-2*u)),mix(at(0,1),at(1,1),u*u*(3-2*u)),v*v*(3-2*v))
    }
    function grain(x,y) {
        return .43*noise(x,y,4)+.25*noise(x,y,8)+.16*noise(x,y,16)+
               .09*noise(x,y,32)+.05*noise(x,y,64)+.02*noise(x,y,128)
    }
    function rgb(x,y,a,b,c) {
        const byte = t => Math.min(255,Math.max(0,Math.round(t*255)))
        r(x,y,1,1,((byte(a)<<16)+(byte(b)<<8)+byte(c)).toString(16).padStart(6,'0'))
    }
    // 两组不同的连续雾团与一条卷曲位移通道。纹理两侧首尾相接。
    init(256,256)
    for(let y=0;y<256;y++)for(let x=0;x<256;x++){
        let u=x/256,v=y/256
        const a=grain(u+.27,v+.86)-.5,b=grain(u+.59,v+.18)-.5
        rgb(x,y,grain(u+b*.31,v-a*.43),grain(u-a*.34+.13,v+b*.27+.7),a+.5)
    }
    save('DriftField')

    // 红色通道为凝结层，绿色为分叉的冰晶，蓝色为冰晶的反光。
    const W=640,H=360, arms=new Float32Array(W*H), shine=new Float32Array(W*H)
    function twig(x,y,angle,length,level,value) {
        const dx=Math.cos(angle),dy=Math.sin(angle)
        const step=level===2?4:3
        for(let i=0;i<length;i++){
            const u=Math.round(x+i*dx),v=Math.round(y+i*dy),idx=v*W+u
            if(u>=0&&v>=0&&u<W&&v<H){
                arms[idx]=Math.max(arms[idx],value*(1-.42*i/length))
                shine[idx]=Math.max(shine[idx],value*(.4+.6*random()))
                if(level===2 && i<length*.57 && u+1<W)arms[idx+1]=Math.max(arms[idx+1],value*.48)
            }
            if(level && i>1 && i%step===0)for(const side of [-1,1]){
                twig(u,v,angle+side*Math.PI/3,(length-i)*(.28+.36*random()),level-1,value*.78)
            }
        }
    }
    for(let edge=0;edge<4;edge++){
        const vertical=edge%2===1, extent=vertical?H:W
        for(let k=0;k<extent;k+=4+Math.floor(random()*12)){
            const corner=Math.exp(-Math.min(k,extent-k)/65)
            const reach=(.25+random()**2)*(12+58*corner+14*noise(k/180,.3,4))
            const dir=(edge+1)*Math.PI/2 + (random()-.5)*1.65
            twig([k,W-1,k,0][edge],[0,k,H-1,k][edge],dir,reach,2,.55+.45*random())
        }
    }
    // 左下没有固定面板，多留几簇伸向画面内部的长冰羽。
    for(const [x,y,deg,len] of [[0,336,-37,78],[68,359,-73,50],[0,190,-17,31],[639,234,204,45],[333,359,235,27],[504,0,124,33]]){
        twig(x,y,deg*Math.PI/180,len,2,.93)
    }
    init(W,H)
    for(let y=0;y<H;y++)for(let x=0;x<W;x++){
        const i=y*W+x,u=Math.min(x,W-1-x),v=Math.min(y,H-1-y)
        const d=Math.min(u,v),c=Math.exp(-(u+v)/89)
        const n=grain(x/174,y/174),p=noise(x/157,y/157,64)
        const depth=(12+76*c)*(.32+1.7*n)
        const layer=Math.max(0,1-d/depth)
        const brittle=Math.max(0,layer+1.85*(n-.5)+.29*(p-.5))
        const haze=layer*(.14+.65*brittle+.10*random())
        const speckle=layer>.04 && random()<.034*layer ? random()*.72 : 0
        rgb(x,y,haze,arms[i],Math.max(shine[i],speckle))
    }
    save('FrostRim')
}
