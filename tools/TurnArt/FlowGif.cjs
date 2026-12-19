const {fs,path,assert,docs,out,qa,pad,chapterNames,frames,portrait,browser} = require('./Handoff.cjs');
const sharp = require('sharp');
const w=410, h=1000, full=w+450;
const face=fs.readFileSync(portrait).toString('base64');
const html=`<!doctype html><meta charset="utf-8">
<style>
*{box-sizing:border-box}body{margin:0;background:#f9f4e6;color:#122540;font:600 22px/1.45 'Malgun Gothic',sans-serif;word-break:keep-all}
header{height:380px;background:#122540;color:#f9f4e6;padding:41px 36px;position:relative;overflow:hidden;border-bottom:6px solid #ebae41}
header:before{content:'';position:absolute;width:310px;height:310px;left:-2px;bottom:-96px;border:1px solid #607486;border-radius:100%;box-shadow:0 0 0 16px #122540,0 0 0 17px #35516b}
#portrait{position:absolute;width:256px;height:256px;left:30px;bottom:-3px;background-image:url(data:image/png;base64,${face})}
header b{font:bold 41px/1.15 'Malgun Gothic';letter-spacing:-2px}header small{display:block;color:#7be6d5;font:700 15px Arial;letter-spacing:5px;margin-top:10px}
#chapter{position:absolute;right:28px;bottom:23px;color:#ffc960;font:bold 49px Arial;text-align:center}
#chapter:before{content:'CHAPTER';display:block;font-size:11px;letter-spacing:2px;color:#f9f4e6}
main{padding:35px 32px 0}#mode{font-size:18px;display:inline-block;color:white;padding:5px 12px;background:#14645f;border-radius:5px}
#name{font:600 18px 'Malgun Gothic';margin-left:11px;color:#44596a}
h1{margin:24px 0 0;font-size:32px;line-height:1.31;letter-spacing:-1.2px;min-height:131px}
#explain{border-top:2px solid #d5c9ae;padding-top:23px;color:#31455d;font-weight:500;font-size:23px}
footer{position:absolute;bottom:35px;left:32px;right:32px}#id{font:700 19px Consolas;color:#243d5a}
#tag{float:right;font-size:16px;color:#485972}#bar{background:#dbd6c7;margin:16px 0 15px;height:6px}#bar div{background:#15776f;height:6px}
#caption{font-size:16px;color:#566572;letter-spacing:-.4px}
</style><header><b>룬의 항로</b><small>RUNE VOYAGE</small><div id="portrait"></div><div id="chapter"></div></header>
<main><span id="mode"></span><span id="name"></span><h1></h1><div id="explain"></div></main>
<footer><span id="tag"></span><span id="id"></span><div id="bar"><div></div></div><div id="caption"></div></footer>`;
async function run() {
    const chrome=await browser();
    const image=Buffer.allocUnsafe(full*h*frames.length*3);
    try {
        const page=await chrome.newPage({viewport:{width:w,height:h}});
        await page.setContent(html);
        let label;
        for(const [i,f] of frames.entries()){
            if (!f.seq || f.seq[2]==='1'){
                const ok=await page.evaluate(({f,c,title,index,percent})=>{
                    const el=sel=>document.querySelector(sel);
                    const branch=f.group==='Branch';
                    el('#chapter').textContent=c;
                    el('#portrait').style.backgroundPositionX=(-256*index)+'px';
                    el('#mode').textContent=f.mode;
                    el('#mode').style.background=branch?'#7b4056':'#14645f';
                    el('#name').textContent=title;
                    el('h1').textContent=f.title;
                    el('#explain').textContent=f.result;
                    el('#tag').textContent=branch?'조건을 설정한 장면':'첫 항해 진행 기록';
                    el('#id').textContent=f.seq?'D05 · '+f.seq[1]:f.id;
                    el('#bar div').style.width=percent+'%';
                    el('#caption').textContent='Unity  /  Windows  ·  12.19 턴제 전환';
                    return el('main').getBoundingClientRect().bottom<el('footer').getBoundingClientRect().top-3;
                },{f,c:pad(f.chapter+1),title:chapterNames[f.chapter],index:[0,1,2,1,3,0,0,3,2][f.chapter],percent:100*f.n/frames.length});
                assert(ok,'caption overflow '+f.id);
                label=await sharp(await page.screenshot()).removeAlpha().raw().toBuffer();
            }
            const shot=await sharp(path.join(out,f.file)).removeAlpha().raw().toBuffer({resolveWithObject:true});
            assert(shot.info.width===450 && shot.info.height===h && label.length===w*h*3);
            for(let row=0;row<h;row++){
                const offset=(i*h+row)*full*3;
                label.copy(image,offset,row*w*3,(row+1)*w*3);
                shot.data.copy(image,offset+w*3,row*450*3,(row+1)*450*3);
            }
        }
    } finally {await chrome.close();}
    const file=path.join(out,'VoyageFlow.gif');
    const delay=frames.map(f=>f.delay);
    const result=await sharp(image,{raw:{width:full,height:h*frames.length,pageHeight:h,channels:3},limitInputPixels:false})
        .gif({delay,loop:0,effort:3,colours:256,dither:0,keepDuplicateFrames:true}).toFile(file);
    const meta=await sharp(file,{animated:true}).metadata();
    assert.equal(meta.pages,frames.length);
    assert.deepEqual(meta.delay,delay);
    assert.equal(meta.pageHeight,h);
    assert.equal(meta.loop,0);
    for(const n of [0,76,139]) await sharp(file,{page:n}).png().toFile(path.join(qa,'gif-'+n+'.png'));
    console.log('GIF_OK',result.size,meta.pages,delay.reduce((a,b)=>a+b,0)/1000);
    if(result.size < 40000000) fs.copyFileSync(file,path.join(docs,'VoyageFlow.gif'));
}
run().catch(e=>{console.error(e);process.exitCode=1});
