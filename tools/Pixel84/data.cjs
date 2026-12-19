// 로컬 파일 열기에서도 맵과 현재 원본 프레임 사양을 읽을 수 있도록 묶는다.
const fs=require('node:fs');
const path=require('node:path');
const sub=path.resolve(__dirname,'../../UnityProject/Assets/Subcom');
const cfg=name=>JSON.parse(fs.readFileSync(path.join(sub,name),'utf8').replace(/^\uFEFF/,''));
const clips=cfg('Art/Animations/motion.json').clips.filter(c=>c.id.startsWith('Hero/'));
const fields=Object.fromEntries(['Sky','Water','Fire','Lightning','Earth'].map(k=>[k,cfg('Resources/Pixel84/Fields/'+k+'.json')]));
const {colors}=require('./palette.json');
const guide=cfg('Resources/Pixel84/Showcase/Guide.json').clips;
const dest=path.resolve(__dirname,'../../docs/pixel84');
fs.mkdirSync(dest,{recursive:true});
fs.writeFileSync(path.join(dest,'data.js'),'window.pixel84='+JSON.stringify({clips,fields,colors,guide})+';\n');
console.log('PIXEL84_DATA',clips.length,Object.keys(fields).length,colors.length);
