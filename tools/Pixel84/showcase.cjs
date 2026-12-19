// 시작 화면에서는 전신 원판과 무기만 합성한다. 144개 시트 전체를 세 배로 복제하지 않는다.
'use strict';
const {createHash}=require('node:crypto');
const {art}=require('./atlas.cjs');
const {empty,fill,rgb}=require('./ink.cjs');
const {shine}=require('./aviator.cjs');

function stamp(buffer,cell,side,cols,n,start=0,end=side,dy=0){
    const left=side*(n%cols),top=side*Math.floor(n/cols);
    for(let y=start;y<end;y++)for(let x=0;x<side;x++){
        const v=cell[y*side+x];
        if(v===empty)continue;
        const j=4*((top+y+dy)*side*cols+left+x);
        const c=rgb[v];
        buffer[j]=c[0];buffer[j+1]=c[1];buffer[j+2]=c[2];buffer[j+3]=255;
    }
}
function tiles(images,side,cols) {
    const buf=Buffer.alloc(side*side*images.length*4);
    images.forEach((cell,n)=>stamp(buf,cell,side,cols,n));
    return buf;
}
function turnSheet(){
    const buf=Buffer.alloc(3072*1152*4);
    for(let row=0;row<3;row++)for(let f=0;f<8;f++) {
        const cel=row<2?row:[2,2,2,3,3,3,2,0][f];
        const dy=[0,1,2,3,1,-1,-2,-1][f];
        const index=row*8+f;
        const source=art.hd[cel];
        stamp(buf,source,384,8,index,189);
        stamp(buf,source,384,8,index,0,195,dy);
        if(!row&&f>1&&f<6){
            const sparkle=new Uint8Array(128*128).fill(empty);
            shine(sparkle,cel,f-2,0);
            const ox=index*384;
            for(let i=0;i<sparkle.length;i++)if(sparkle[i]!==empty){
                const c=rgb[sparkle[i]];
                const x=ox+(i%128)*3,y=Math.floor(i/128)*3+dy;
                for(let j=0;j<2;j++)for(let k=0;k<2;k++){
                    buf.set([...c,255],4*((y+j)*3072+x+k));
                }
            }
        }
    }
    return buf;
}

function previewBank() {
    const gear=Buffer.alloc(4096*4096*4);
    const slots=new Map(),clips=new Map();
    function record(id,p,layer) {
        const hash=createHash('sha256').update(layer).digest('hex');
        if(!slots.has(hash)){
            const index=slots.size;
            if(index>=1024)throw Error('장비 셀 수 초과');
            slots.set(hash,index);
            fill(layer,gear,4096,(index%32)*128,Math.floor(index/32)*128);
        }
        if(!clips.has(id))clips.set(id,{id,frames:[]});
        clips.get(id).frames.push(p.cel+16*slots.get(hash)+16384*(p.dy+3));
    }
    function guide(){
        console.log('SHOWCASE_HD',clips.size,'clips',slots.size,'gear');
        return JSON.stringify({clips:[...clips.values()]})+'\n';
    }
    return {record,guide,gear};
}
module.exports={turnSheet,tiles,previewBank};
