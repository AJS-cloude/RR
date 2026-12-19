// 원본 SVG 도면에서 이번 납품용 PNG만 제작한다. 기존 파일의 GUID와 수동 임포트 설정은 보존한다.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const {createHash} = require('node:crypto');
const sharp = require('sharp');
const root = path.join(__dirname, '../..');
const docs = path.join(root, 'docs/turn1219');
const base = path.join(root,'UnityProject/Assets/Subcom/Art');
const ui = path.join(base,'UI/Turn1219');
const boss = path.join(base, 'Enemies/Turn1219/TideCrown.png');
global.window = {};
require(path.join(docs,'frames.js'));
require(path.join(docs,'icons.js'));
const {turnFrames,turnIcons}=global.window;
const guid = name => createHash('sha256').update('RR-ART-1219/'+name).digest('hex').slice(0,32);
const relative = file => path.relative(base,file).replaceAll('\\','/');
function writeNew(file, content) {
    if (!fs.existsSync(file)) fs.writeFileSync(file,content,{flag:'wx'});
}
function register(file, border, ppu, pivot) {
    const meta = file+'.meta';
    const id = guid(relative(file));
    if(fs.existsSync(meta)) {
        if(!fs.readFileSync(meta,'utf8').includes('guid: '+id)) throw Error('기존 파일과 충돌 '+file);
        return;
    }
    if(fs.statSync(file).isDirectory()) {
        writeNew(meta, `fileFormatVersion: 2
guid: ${id}
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:
`);
        return;
    }
    const pt=border*2;
    writeNew(meta, `fileFormatVersion: 2
guid: ${id}
TextureImporter:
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
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: ${pivot===0.5?0:9}
  spritePivot: {x: 0.5, y: ${pivot}}
  spritePixelsToUnits: ${ppu}
  spriteBorder: {x: ${pt}, y: ${pt}, z: ${pt}, w: ${pt}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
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
  spriteSheet:
    serializedVersion: 2
    sprites: []
    spriteID: ${guid(relative(file)+'/sprite')}
    internalID: 0
    nameFileIdTable: {}
  userData:
  assetBundleName:
  assetBundleVariant:
`);
}
const rows=['ID,Art 상대경로,원본 px,표시 크기(600 기준),기준점 x,y(아래부터),레이어,모서리 보존 px(사방),편집 원본'];
const specs=[
    [/^(Fire|Water|Wind|Earth|Lightning)$/,'칸 폭의 94% (70·80·93.33·112)',31],
    [/^DueNow$/,'22×22',22], [/^FeverReady$/,'26×26',41],
    [/^Potion/,'54×54',42], [/Aura$/,'115~240',12], [/^Strike$/,'64~116',24],
    [/^FreezeOverlay$/,'칸 폭의 96%',32],
    [/^(Chosen|Hint|Invalid|Complete)$/,'룬 한 칸',33], [/^(Cell|CellAlt)$/,'룬 한 칸',30],
    [/^Slot/,'92×100',35], [/^Intent/,'222×84',20],
    [/^Panel$/,'가변 창',60], [/^Tray$/,'가변 패널',28],
    [/^(Secondary|Action|Disabled|Burst)$/,'가변 버튼',44],
    [/^(Line4|Line5|Square|ShapeL|ShapeT)$/,'28×28',39],
    [/^(Gauge|.*Fill)$/,'가변 길이',37], [/^Selected$/,'44×17',22],
    [/^(Order|Medal)$/,'32~56',22], [/^(Target)$/,'83~170',23]
];
async function run(){
    const all = {...turnFrames};
    for (const [id,svg] of Object.entries(turnIcons)) {
        if(all[id]) throw Error('키 중복 '+id);
        all[id]={svg,w:96,h:96,border:0};
    }
    if(!fs.existsSync(boss)) throw Error('보스 원본이 없습니다');
    fs.mkdirSync(ui,{recursive:true});
    register(ui);register(path.dirname(boss));register(boss,0,887,0.1);
    for (const [name,{w,h,border,svg}] of Object.entries(all)) {
        if(!/^[A-Za-z][A-Za-z0-9]*$/.test(name))throw Error(name);
        const file=path.join(ui,name+'.png');
        const src=Buffer.from(svg);
        const pixel=await sharp(src,{density:turnIcons[name]?144:72}).ensureAlpha().png({compressionLevel:9}).toBuffer();
        const info=await sharp(pixel).metadata();
        const stats=await sharp(pixel).stats();
        if(info.width!==w*2||info.height!==h*2||!info.hasAlpha||stats.channels[3].max<100||stats.channels[3].min!==0)throw Error('부품 형식 확인 '+name);
        if (fs.existsSync(file)&&!fs.existsSync(file+'.meta')) throw Error('이름 중복 '+file);
        if (fs.existsSync(file)) register(file,border,200,0.5);
        if (!fs.existsSync(file)||!pixel.equals(fs.readFileSync(file))) fs.writeFileSync(file,pixel);
        register(file,border,200,0.5);
        const [,display,z]=specs.find(([re])=>re.test(name))||[null,'22~42',41];
        rows.push([name,relative(file),w*2+'×'+h*2,display,0.5,0.5,z,border*2,turnIcons[name]?'icons.js':'frames.js'].join(','));
    }
    rows.push('TideCrown,'+relative(boss)+',1774×887,단독 170×170 · 소환 시 139×139,0.5,0.1,14,0,좌우 887×887 두 구간');
    fs.writeFileSync(path.join(docs,'parts.csv'),'\uFEFF'+rows.join('\n')+'\n');
    console.log('RR UI',Object.keys(turnIcons).length,'icons +',Object.keys(turnFrames).length,'interface parts + 1 boss sheet');
}
run().catch(error=>{console.error(error);process.exitCode=1;});
