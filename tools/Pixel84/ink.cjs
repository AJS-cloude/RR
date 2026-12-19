// 픽셀 중심을 정수 좌표로 삼는 팔레트 전용 작도 도구. 보간색과 반투명색을 만들지 않는다.
'use strict';
const {colors}=require('./palette.json');
const assert=require('node:assert/strict');
assert.equal(colors.length,84);
assert.equal(new Set(colors).size,84);
const rgb=colors.map(c=>[1,3,5].map(i=>parseInt(c.slice(i,i+2),16)));
const size=128, empty=255, round=Math.round;
const surface=()=>new Uint8Array(size*size).fill(empty);

function pen(pixels,ox=0,oy=0,angle=0) {
    const a=Math.cos(angle),b=Math.sin(angle);
    function put(x,y,index){
        if(x<0||x>=size||y<0||y>=size)throw Error('셀 경계 초과 '+x+' '+y);
        pixels[x+y*size]=index;
    }
    function grid(x,y,rows,keys) {
        for(let j=0;j<rows.length;j++){
            for(let i=0;i<rows[j].length;i++){
                const mark=rows[j][i];
                if(mark==='.')continue;
                if(keys[mark]===undefined)throw Error('미등록 도트 색 '+mark);
                put(...at(x+i,y+j),keys[mark]);
            }
        }
    }
    function at(x,y){
        return [round(ox+x*a-y*b),round(oy+x*b+y*a)];
    }
    function line(x,y,ex,ey,c,r=0){
        const n=Math.max(1,Math.abs(ex-x),Math.abs(ey-y));
        for(let i=0;i<=n;i++){
            const u=round(x+(ex-x)*i/n),v=round(y+(ey-y)*i/n);
            for(let dy=-r;dy<=r;dy++)for(let dx=-r;dx<=r;dx++){
                if(dx*dx+dy*dy<=r*r+r*.6)put(u+dx,v+dy,c);
            }
        }
    }
    function edges(c,xy,r,closed) {
        const pts=[];
        for(let i=0;i<xy.length;i+=2)pts.push(at(xy[i],xy[i+1]));
        let prev=closed?pts.at(-1):pts[0];
        for(const pt of pts){
            line(prev[0],prev[1],pt[0],pt[1],c,r);
            prev=pt;
        }
        return pts;
    }
    function poly(c,...xy){
        const points=edges(c,xy,0,true);
        const yList=points.map(p=>p[1]);
        const end=Math.max(...yList);
        for(let y=Math.min(...yList);y<end;y++){
            const crossings=[];
            let [x0,y0]=points.at(-1);
            for(const [x1,y1] of points) {
                if((y0>y)!==(y1>y))crossings.push(x0+(x1-x0)*(y-y0)/(y1-y0));
                x0=x1;y0=y1;
            }
            crossings.sort((u,v)=>u-v);
            for(let j=1;j<crossings.length;j+=2){
                for(let x=Math.ceil(crossings[j-1]);x<=crossings[j];x++)put(x,y,c);
            }
        }
    }
    function oval(c,x,y,rx,ry=rx){
        const [xc,yc]=at(x,y);
        for(let dy=-ry;dy<=ry;dy++){
            const d=Math.floor((rx+.32)*Math.sqrt(1-dy*dy/((ry+.32)**2)));
            for(let dx=-d;dx<=d;dx++)put(xc+dx,yc+dy,c);
        }
    }
    return {
        poly,oval,at,grid,
        path:(c,...xy)=>edges(c,xy,0,false),
        line:(c,r,...xy)=>edges(c,xy,r,false),
        dot:(c,x,y)=>put(...at(x,y),c),
        box:(c,x,y,w,h)=>poly(c,x,y,x+w-1,y,x+w-1,y+h-1,x,y+h-1)
    };
}

function outline(data){
    const result=data.slice();
    for(let i=0;i<data.length;i++) {
        if(data[i]!==empty)continue;
        if(data[i-1]<empty||data[i+1]<empty||data[i-128]<empty||data[i+128]<empty)result[i]=0;
    }
    return result;
}

function blend(target,layer) {
    for(let i=0;i<layer.length;i++)if(layer[i]!==empty)target[i]=layer[i];
}

function fill(data,buf,width,left,top){
    for(let y=0;y<128;y++)for(let x=0;x<128;x++){
        const id=data[128*y+x];
        if(id===empty)continue;
        const offset=4*((y+top)*width+(x+left));
        const c=rgb[id];
        buf[offset]=c[0];
        buf[offset+1]=c[1];
        buf[offset+2]=c[2];
        buf[offset+3]=255;
    }
}
// 64×64 안에서 완성한 스프라이트를 Unity의 기존 128×128 시트 규격에 맞춘다.
function expand(source) {
    const result=surface();
    for(let y=0;y<64;y++)for(let x=0;x<64;x++){
        const v=source[y*size+x];
        if(v===empty)continue;
        const i=2*(y*size+x);
        result[i]=result[i+1]=result[i+size]=result[i+size+1]=v;
    }
    return result;
}
module.exports={surface,pen,outline,blend,fill,empty,rgb,expand};
