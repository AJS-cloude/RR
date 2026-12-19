// 타일과 규루 시트를 정수 배율로 재생한다. 문서용으로 서로 다른 무기 세 가지를 한 전장에 배치한다.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const sharp=require('sharp');
const assert=require('node:assert/strict');
const repo=path.resolve(__dirname,'../..');
const sub=path.join(repo,'UnityProject/Assets/Subcom');
const base=path.join(sub,'Resources/Pixel84');
const clips=require(path.join(sub,'Art/Animations/motion.json')).clips;
const width=720,height=288,stride=3*width*height;
const cast=[
    ['Water','W30','Bow2','Sword3'],
    ['Fire','W01','Spear1','W12'],
    ['Earth','Mace2','W21','Staff1'],
    ['Lightning','W51','Sword1','W60'],
    ['Sky','Staff3','W32','Bow1']
];
const fps=24,frames=54;
async function scene(key) {
    const layout=require(path.join(base,'Fields',key+'.json'));
    const atlas=await sharp(path.join(base,'Fields',key+'.png')).removeAlpha().raw().toBuffer();
    const pixels=Buffer.alloc(stride);
    for(let y=0;y<height;y++)for(let x=0;x<width;x++){
        const u=Math.floor(x/3),v=Math.floor(y/3);
        const tile=layout.tiles[(v>>3)*layout.cols+(u>>3)];
        const i=((tile>>4)*8+v%8)*128+(tile%16)*8+u%8;
        pixels.writeUIntBE(atlas.readUIntBE(3*i,3),3*(y*width+x),3);
    }
    for(const x of [128,360,592]){
        for(let y=-6;y<=6;y++){
            const r=Math.round(52*Math.sqrt(1-y*y/37));
            for(let i=x-r;i<=x+r;i++)pixels.writeUIntBE(0x354766,((201+y)*width+i)*3,3);
        }
    }
    return pixels;
}
async function actor(model) {
    const states=[];
    for(const clip of clips.filter(c=>c.id.startsWith('Hero/'+model+'/')&&
        (c.loop||c.events.length===1))){
        const pixels=await sharp(path.join(base,clip.id+'.png')).ensureAlpha().raw().toBuffer();
        states[clip.loop?'rest':'act']={...clip,pixels};
    }
    return states;
}
function blit(output,model,k,t) {
    const delay=[36,4,22][k];
    const n=Math.floor((t-delay)*model.act.fps/fps);
    const active=n>=0&&n<model.act.count;
    const state=active?model.act:model.rest;
    const index=active?n:t<delay?t%state.count:Math.floor((n-model.act.count)*fps/model.act.fps)%state.count;
    const start=((index%8)*128+Math.floor(index/8)*128*1024)*4;
    for(let y=0;y<120;y++)for(let x=0;x<128;x++){
        const i=start+(y*1024+x)*4;
        if(!state.pixels[i+3])continue;
        const dx=128+k*232+(x-64)*2;
        const dy=201+(y-100)*2;
        assert(dx>=0&&dx+1<width&&dy>=0);
        const color=state.pixels.readUIntBE(i,3);
        const out=3*(dy*width+dx);
        output.writeUIntBE(color,out,3);
        output.writeUIntBE(color,out+3,3);
        output.writeUIntBE(color,out+width*3,3);
        output.writeUIntBE(color,out+width*3+3,3);
    }
}
async function run() {
    const count=cast.length*frames;
    const raw=Buffer.alloc(count*stride);
    const delay=[];
    for(const [key,...ids] of cast){
        const world=await scene(key);
        const actors=await Promise.all(ids.map(actor));
        for(let f=0;f<frames;f++) {
            const pos=delay.length;
            const page=raw.subarray(pos*stride,(pos+1)*stride);
            world.copy(page);
            actors.forEach((model,k)=>blit(page,model,k,f));
            delay.push((Math.round(100*(pos+1)/fps)-Math.round(100*pos/fps))*10);
        }
    }
    const file=path.join(repo,'docs/pixel84/Gyuru.gif');
    await sharp(raw,{raw:{width,height:height*count,channels:3,pageHeight:height}})
        .gif({loop:0,delay,dither:0,effort:4,colours:128,keepDuplicateFrames:true}).toFile(file);
    const info=await sharp(file,{animated:true}).metadata();
    assert.equal(info.pages,count);
    assert.equal(info.pageHeight,height);
    console.log('PIXEL84_REEL_OK',info.pages,fs.statSync(file).size);
}
run().catch(e=>{console.error(e);process.exitCode=1;});
