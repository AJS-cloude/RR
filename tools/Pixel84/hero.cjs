// 새 그림은 별도 경로에 만들고 원본 motion.json의 프레임 순서와 발 좌표를 유지한다.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const {createHash}=require('node:crypto');
const sharp=require('sharp');
const {surface,outline,blend,fill,empty,rgb}=require('./ink.cjs');
const {prepare,art}=require('./atlas.cjs');
const {turnSheet,tiles,previewBank}=require('./showcase.cjs');
const {poseAt}=require('./pose.cjs');
const {shine}=require('./aviator.cjs');
const {body,openGrip}=require('./jacket.cjs');
const weapon=require('./weapons.cjs');
const root=path.resolve(__dirname,'../..');
const sub=path.join(root,'UnityProject/Assets/Subcom');
const resources=path.join(sub,'Resources/Pixel84');
const split=path.join(sub,'Art/Pixel84');
const tmp=path.join(root,'artifacts/pixel84');
const motion=JSON.parse(fs.readFileSync(path.join(sub,'Art/Animations/motion.json'),'utf8').replace(/^\uFEFF/,''));
const clips=motion.clips.filter(c=>c.id.startsWith('Hero/'));
const preview=previewBank();
const names=['Base','Face','Hair','Head1','Upper2','Forearm','Weapon','Cuff3','Hand3'];
function render(clip,f,part=-1,record=false) {
    const pose=poseAt(clip,f);
    if(part>=0&&part!==6)return body(pose,part);
    const equipment=surface(),layer=surface();
    if(pose.swing)weapon.trail(equipment,pose);
    weapon(layer,pose);
    blend(equipment,outline(layer));
    if(pose.idle)shine(equipment,pose.cel,f-27,pose.dy);
    openGrip(equipment,pose);
    if(part===6)return equipment;
    if(record)preview.record(clip.id,pose,equipment);
    const cell=body(pose,part);
    blend(cell,equipment);
    return cell;
}

function meta(file,folder) {
    const ref=path.relative(sub,file).replaceAll('\\','/');
    const guid=createHash('sha256').update('RuneRoute/SD84/'+ref).digest('hex').slice(0,32);
    const out=file+'.meta';
    if(fs.existsSync(out)){
        if(!fs.readFileSync(out,'utf8').includes('guid: '+guid))throw Error('경로 충돌 '+ref);
        return;
    }
    const common='fileFormatVersion: 2\nguid: '+guid+'\n';
    const tex=`TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  streamingMipmaps: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
`;
    const dir='folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n';
    const format=file.endsWith('.json')?'TextScriptImporter:\n  externalObjects: {}\n  serializedVersion: 2\n':
        ref.includes('Showcase/')?tex.replaceAll('maxTextureSize: 2048','maxTextureSize: 4096'):tex;
    fs.writeFileSync(out,common+(folder?dir:format)+'  userData:\n  assetBundleName:\n  assetBundleVariant:\n',{flag:'wx'});
}
function ensure(dir) {
    if(dir!==resources&&dir!==split)ensure(path.dirname(dir));
    fs.mkdirSync(dir,{recursive:true});
    meta(dir,true);
}
async function output(file,buf,width,height) {
    ensure(path.dirname(file));
    if(fs.existsSync(file)&&!fs.existsSync(file+'.meta'))throw Error('원본 충돌 '+file);
    meta(file,false);
    const png=await sharp(buf,{raw:{width,height,channels:4}}).png({compressionLevel:9}).toBuffer();
    if(!fs.existsSync(file)||!fs.readFileSync(file).equals(png))fs.writeFileSync(file,png);
}
function checkFoot(data) {
    if(!data.subarray(99*128,100*128).some(v=>v!==empty))throw Error('발 기준점');
    if(data.subarray(100*128).some(v=>v!==empty))throw Error('바닥 이탈');
    for(let i=0;i<128;i++){
        if(data[i]!==empty||data[i*128]!==empty||data[i*128+127]!==empty)throw Error('가장자리 잘림');
    }
}
async function sheet(spec) {
    let clip=spec,part=-1;
    const isPart=spec.id.startsWith('Layer/');
    if(isPart) {
        const name=spec.id.split('/')[1];
        part=names.indexOf(name);
        if(part===-1)part=6;
        clip=clips.find(c=>c.id==='Hero/'+(part===6?name:'Sword1')+'/Swing');
    }
    const width=spec.cols*128,height=Math.ceil(spec.count/spec.cols)*128;
    const buf=Buffer.alloc(width*height*4);
    for(let f=0;f<spec.count;f++){
        try {
            const cell=render(clip,f,part,!isPart&&/\/(Idle|Swing|Shot1)$/.test(spec.id));
            if(!isPart)checkFoot(cell);
            fill(cell,buf,width,f%spec.cols*128,Math.floor(f/spec.cols)*128);
        } catch(err) {
            throw Error(spec.id+' '+f+' '+err.message,{cause:err});
        }
    }
    await output(path.join(isPart?split:resources,spec.id+'.png'),buf,width,height);
}
async function unarmed() {
    for(const [key,count,action] of [['Breathe',16,'Idle'],['Pulse0',7,'Pulse']]){
        const clip={id:'Hero/Free/'+action,count,events:[]};
        for(let f=0;f<count;f++){
            const pixels=render(clip,f);
            const buf=Buffer.alloc(96*96*4);
            // 비무장 참고 컷에는 규격이 다른 원본의 y82 발 기준을 유지한다.
            for(let y=0;y<=82;y++)for(let x=0;x<96;x++){
                const sx=64+Math.round((x-48)/.8);
                const sy=99+Math.round((y-82)/.8);
                if(sy<0)continue;
                const id=pixels[sy*128+sx];
                if(id!==empty)buf.set([...rgb[id],255],(y*96+x)*4);
            }
            await output(path.join(split,'Basic',key+'_'+String(f).padStart(2,'0')+'.png'),buf,96,96);
        }
    }
}
async function study() {
    const sample=[['W30/Idle',0],['W30/Idle',29],['W31/Shot1',6],['W62/Shot8',3],['Sword1/Swing',5],['Sword2/Swing',10],
        ['Bow2/Shot1',5],['Staff3/Idle',0],['Mace2/Swing',13]];
    const w=384,h=360;
    const buf=Buffer.alloc(w*h*4);
    sample.forEach(([name,f],i)=>{
        const clip=clips.find(c=>c.id==='Hero/'+name);
        fill(render(clip,f),buf,w,i%3*128,Math.floor(i/3)*120);
    });
    fs.mkdirSync(tmp,{recursive:true});
    await sharp(buf,{raw:{width:w,height:h,channels:4}}).flatten({background:'#88b2a5'})
        .resize(w*3,h*3,{kernel:'nearest'}).png().toFile(path.join(tmp,'studio.png'));
}
async function run() {
    await prepare();
    if(process.argv.includes('--study'))return study();
    const queue=motion.clips.filter(c=>/^Hero\/|^Layer\//.test(c.id));
    for(const c of queue)await sheet(c);
    await unarmed();
    const show=path.join(resources,'Showcase');
    await output(path.join(show,'Turn.png'),turnSheet(),3072,1152);
    await output(path.join(show,'Portrait.png'),tiles(art.portraits,256,4),1024,256);
    await output(path.join(show,'Cels.png'),tiles(art.hd,384,4),1536,1536);
    await output(path.join(show,'Gear.png'),preview.gear,4096,4096);
    const guide=path.join(show,'Guide.json');
    meta(guide,false);
    fs.writeFileSync(guide,preview.guide());
    console.log('GYURU_84',clips.length,'clips',clips.reduce((n,c)=>n+c.count,0),'frames',queue.length-clips.length,'layers + 23 basic frames');
}
if(require.main===module)run().catch(e=>{console.error(e);process.exitCode=1;});
module.exports={render,prepare};
