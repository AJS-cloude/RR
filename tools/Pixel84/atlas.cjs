// SD 전신 원화의 셀과 손 좌표. 눈·머리·몸통·다리는 항상 같은 비율을 쓴다.
'use strict';
const path=require('node:path');
const sharp=require('sharp');
const {empty,rgb}=require('./ink.cjs');
const colors=rgb.slice(0,36);
const art={};
const cells=[
    // 원화, 셀, 중심 x, 부츠 하단, 무기 쥔 손 x/y
    [0,0,428,535,542,354],[0,1,1038,533,1128,382],
    [0,2,428,1079,525,672],[0,3,1030,1077,1157,755],
    [1,0,282,479,386,293],[1,1,784,479,911,216],[1,2,1296,479,1348,200],
    [1,3,266,988,149,651],[1,4,822,988,948,778],[1,5,1288,988,1402,896],
    [2,0,303,479,312,277],[2,1,773,479,915,205],[2,2,1306,479,1304,230],
    [2,3,242,990,226,831],[2,4,770,989,678,560],[2,5,1274,989,1370,901]
];
const scales=[.175,.195,.195];
const cuts=cells.map(([source,slot,cx,foot,hx,hy])=>{
    const scale=scales[source];
    return {source,slot,cx,foot,scale,
        gripX:Math.round(64+(hx-cx)*scale),gripY:Math.round(100+(hy-foot)*scale)};
});

function ink(r,g,b) {
    let result=0,best=Infinity;
    for(let i=0;i<colors.length;i++){
        const [u,v,w]=colors[i];
        const error=2*(r-u)**2+3*(g-v)**2+2*(b-w)**2;
        if(error<best){
            result=i;
            best=error;
        }
    }
    return result;
}
async function readSheet(name,cols,limit) {
    const file=path.resolve(__dirname,'../../docs/pixel84/'+name+'.png');
    const {data,info:{width,height}}=await sharp(file).ensureAlpha().raw().toBuffer({resolveWithObject:true});
    const cellWidth=width/cols,cellHeight=height/2;
    return (slot,cx,foot,ratio,w,h,baseline)=>{
        const left=slot%cols*cellWidth,top=Math.floor(slot/cols)*cellHeight;
        const pixels=new Uint8Array(w*h).fill(empty);
        // 모든 입력에 공통인 정사각 표본 영역. 출력셀 바깥의 다른 자세는 읽지 않는다.
        const side=ratio>.45?3:6;
        for(let y=0;y<baseline;y++)for(let x=0;x<w;x++){
            let r=0,g=0,b=0,n=0,bright=0,total=0;
            for(let j=0;j<side;j++){
                const sy=Math.floor(foot+(y-baseline+(j+.5)/side)/ratio);
                if(sy<top||sy>=top+cellHeight)continue;
                for(let i=0;i<side;i++){
                    const sx=Math.floor(cx+(x-w/2+(i+.5)/side)/ratio);
                    if(sx<left||sx>=left+cellWidth)continue;
                    const k=4*(sy*width+sx);
                    if(data[k+3]<limit)continue;
                    const weight=side===6&&(i===2||i===3)&&(j===2||j===3)?8:1;
                    r+=weight*data[k];g+=weight*data[k+1];b+=weight*data[k+2];total+=weight;
                    if(data[k]>232&&data[k+1]>225&&data[k+2]>195)bright++;
                    n++;
                }
            }
            if(n<side*side*.38)continue;
            pixels[y*w+x]=bright>=n*.32?29:ink(r/total,g/total,b/total);
        }
        return pixels;
    };
}
async function prepare(){
    const [sd,action,motion,faces]=await Promise.all([
        readSheet('GyuruSD',2,165),readSheet('GyuruAction',3,165),
        readSheet('GyuruMotion',3,205),readSheet('GyuruFaces',2,165)
    ]);
    const sources=[sd,action,motion];
    function group(k){
        return cuts.map(c=>sources[c.source](c.slot,c.cx,c.foot,c.scale*k,128*k,128*k,100*k));
    }
    art.combat=group(1);
    art.hd=group(3);
    art.portraits=[[312,604],[919,604],[312,1238],[919,1238]].map(([cx,bottom],i)=>
        faces(i,cx,bottom,.40,256,256,249));
}
module.exports={art,cuts,prepare};
