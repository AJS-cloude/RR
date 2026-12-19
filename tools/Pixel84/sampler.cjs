// 시작 씬의 원판, 무기, 표정을 같은 좌표에 합성한다. 원판은 GIF에서도 1:1로 표시한다.
'use strict';
const path=require('node:path');
const {mkdirSync}=require('node:fs');
const sharp=require('sharp');
const assert=require('node:assert/strict');
const sub=path.resolve(__dirname,'../../UnityProject/Assets/Subcom');
const docs=path.resolve(__dirname,'../../docs/pixel84');
const qa=path.resolve(__dirname,'../../artifacts/pixel84');
const dir=path.join(sub,'Resources/Pixel84/Showcase');
const {rgb}=require('./ink.cjs');
const guide=new Map(require(path.join(dir,'Guide.json')).clips.map(c=>[c.id,c.frames]));
const motion=require(path.join(sub,'Art/Animations/motion.json')).clips;
const span=384,row=336,height=row*2+268,width=span*3,count=96,fps=24;

async function load(name,size,columns) {
    const {data,info}=await sharp(path.join(dir,name+'.png')).ensureAlpha().raw().toBuffer({resolveWithObject:true});
    assert.equal(info.width,size*columns);
    return function copy(to,frame,left,top,y0=0,y1=size,scale=1) {
        const off=4*size*(frame%columns+Math.floor(frame/columns)*size*columns);
        assert(off>=0&&off+4*((size-1)*info.width+size)<=data.length);
        for(let y=y0;y<y1;y++)for(let x=0;x<size;x++){
            const from=off+4*(info.width*y+x);
            if(!data[from+3])continue;
            for(let dy=0;dy<scale;dy++)for(let dx=0;dx<scale;dx++){
                const t=3*((top+y*scale+dy)*width+left+x*scale+dx);
                to[t]=data[from];to[t+1]=data[from+1];to[t+2]=data[from+2];
            }
        }
    };
}

function actor(name,start){
    const group=motion.filter(c=>c.id.startsWith('Hero/'+name+'/'));
    const ready=group.find(c=>c.loop);
    const skill=group.find(c=>c.events.length===1);
    return t=>{
        const f=Math.floor((t-start)*skill.fps/fps);
        return f>=0&&f<skill.count?guide.get(skill.id)[f]:guide.get(ready.id)[t%ready.count];
    };
}

function background() {
    const buf=Buffer.alloc(3*width*height);
    for(let y=0;y<height;y++)for(let x=0;x<width;x++) {
        const dx=Math.abs(x%span-span/2),dy=Math.abs(y%row-293);
        let color=75;
        if(y<row*2){
            if(dx+dy*3.6<132)color=74;
            if(dx*dx+dy*dy*34<70*70)color=72;
        }else color=y<row*2+2?15:36;
        buf.set(rgb[color],3*(y*width+x));
    }
    return buf;
}

async function run(){
    const poses=await load('Turn',384,8);
    const body=await load('Cels',384,4);
    const gear=await load('Gear',128,32);
    const portrait=await load('Portrait',256,4);
    const actors=[actor('W30',10),actor('Bow2',34),actor('Sword2',62)];
    const base=background();
    for(let i=0;i<4;i++)portrait(base,i,i*288+16,row*2+8);
    const raw=Buffer.alloc(count*base.length);
    const delay=[];
    for(let t=0;t<count;t++){
        const frame=raw.subarray(t*base.length,(t+1)*base.length);
        base.copy(frame);
        for(let i=0;i<3;i++){
            const left=i*span;
            poses(frame,8*i+Math.floor(t/4)%8,left,0,0,row);
            const n=actors[i](t);
            assert(Number.isInteger(n));
            const cel=n%16,weapon=(n>>4)%1024,dy=3*((n>>14)-3);
            body(frame,cel,left,row,189,row);
            body(frame,cel,left,row+dy,0,195);
            gear(frame,weapon,left,row,0,row/3,3);
        }
        delay.push(10*(Math.round((t+1)*100/fps)-Math.round(t*100/fps)));
    }
    const file=path.join(docs,'GyuruSprite.gif');
    mkdirSync(qa,{recursive:true});
    await sharp(raw,{raw:{width,height:height*count,channels:3,pageHeight:height}})
        .gif({loop:0,delay,dither:0,effort:3,colours:64,keepDuplicateFrames:true}).toFile(file);
    const info=await sharp(file,{animated:true}).metadata();
    assert.equal(info.pageHeight,height);
    assert.equal(info.pages,count);
    assert.equal(info.delay.reduce((a,b)=>a+b),4000);
    await sharp(file,{page:66}).png().toFile(path.join(qa,'sampler.png'));
    console.log('SPRITE_REEL_OK',info.width,info.pageHeight,info.pages);
}
run().catch(e=>{console.error(e);process.exitCode=1;});
