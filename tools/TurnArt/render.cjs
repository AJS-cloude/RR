// 오프라인 합성. HTML에서 실제로 읽힌 룬 자산만 추적한다.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const {pathToFileURL,fileURLToPath}=require('node:url');
const {chromium}=require('playwright');
const assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..');
const docs=path.join(root,'docs/turn1219');
const tmp=path.join(root,'artifacts/turn1219');
const mono=process.argv.includes('--mono');
const check=mono||process.argv.includes('--check');
const filter=process.argv.slice(2).filter(id=>!id.startsWith('--'));
const directory=check?path.join(tmp,mono?'mono':'small'):path.join(docs,'screens');
const width=check?540:1080;
const refs=new Set(),errors=[];
async function render(){
    const browser=await chromium.launch({channel:process.env.RR_CHANNEL||'chrome',headless:true,args:['--disable-background-networking','--disable-extensions']});
    try{
        const page=await browser.newPage({viewport:{width,height:width*20/9},deviceScaleFactor:1,offline:true, reducedMotion:'reduce'});
        page.on('pageerror',e=>errors.push(String(e)));
        page.on('requestfailed',r=>errors.push('Missing '+r.url()));
        page.on('response',r=>{
            if(r.url().startsWith('file:')&&r.url().endsWith('.png')) refs.add(path.relative(root,fileURLToPath(r.url())).replaceAll('\\','/'));
        });
        await page.goto(pathToFileURL(path.join(docs,'index.html')).href+'?export=1#F01');
        if(mono)await page.evaluate(()=>document.querySelector('#mono').click());
        await page.evaluate(w=>{
            document.querySelector('#screen').style.transform='scale('+(w/600)+')';
        },width);
        const scenes=await page.evaluate(()=>window.turnScenes.map(s=>[s.id,s.title]));
        assert.equal(new Set(scenes.map(s=>s[0])).size,scenes.length);
        for(const id of filter)assert.ok(scenes.some(s=>s[0]===id),'없는 장면 '+id);
        fs.mkdirSync(directory,{recursive:true});
        const report={width,scenes:[]};
        for(const [id,title] of scenes){
            if(filter.length&&!filter.includes(id))continue;
            const stats=await page.evaluate(async ({id,width})=>{
                if(location.hash!=='#'+id) await new Promise(ok=>{window.addEventListener('hashchange',ok,{once:true});window.go(id);});
                const el=document.querySelector('#screen');
                el.style.transform='scale('+(width/600)+')';
                await Promise.all([...el.querySelectorAll('img')].map(i=>i.decode().catch(()=>{throw Error(i.src);})));
                await document.fonts.ready;
                if(el.querySelector('canvas.plane:not([data-ready])'))throw Error('전장 조립 실패 '+id);
                await new Promise(ok=>requestAnimationFrame(()=>requestAnimationFrame(ok)));
                const targets=[...el.querySelectorAll('[data-go]')].map(b=>b.dataset.go);
                const links=targets.filter(n=>!window.turnScenes.some(s=>s.id===n));
                const bounds=[...el.querySelectorAll('.intent,.potion,.tile,.slot,.key,.notice,.taken,.armor,.watch button,.dialog')];
                const errors=bounds.filter(b=>{
                    const r=b.getBoundingClientRect();
                    return r.x<-.1||r.y<-.1||r.right>width+.1||r.bottom>width*20/9+.1;
                }).map(b=>b.className);
                for(const row of el.querySelectorAll('.intent .forecast,.fever,.forecast span')) {
                    if(row.scrollWidth>row.clientWidth+2)errors.push('overflow '+row.className+' '+row.textContent);
                }
                const tiles=[...el.querySelectorAll('.tile[data-cell]')];
                if(tiles.length) {
                    const first=tiles[0].getBoundingClientRect(),last=tiles.at(-1).getBoundingClientRect();
                    if(![25,36,49,64].includes(tiles.length)||Math.abs(first.x-width/30)>.1||Math.abs(last.right-width*29/30)>.1||
                      Math.abs(last.bottom-first.y-width*14/15)>.1||last.bottom>=el.querySelector('.potion').getBoundingClientRect().top)errors.push('board');
                    if(el.querySelectorAll('.equipment .slot').length!==6)errors.push('slot');
                }
                return {id:el.dataset.scene,links,errors,tiles:tiles.length};
            },{id,width});
            assert.equal(stats.id,id);assert.deepEqual(stats.links,[],id+' link '+stats.links);assert.deepEqual(stats.errors,[],id+' layout '+stats.errors);
            const png=await page.screenshot({animations:'disabled'});
            assert.equal(png.readUInt32BE(16),width);assert.equal(png.readUInt32BE(20),width*20/9);
            fs.writeFileSync(path.join(directory,id+'.png'),png);
            report.scenes.push(stats);
        }
        assert.deepEqual(errors,[]);
        if(!filter.length&&!mono) {
            fs.mkdirSync(tmp,{recursive:true});
            fs.writeFileSync(path.join(tmp,'check-'+width+'.json'),JSON.stringify(report,null,2));
            if(!check) {
                fs.writeFileSync(path.join(docs,'scenes.csv'),'\uFEFFID,화면,합성 PNG\n'+scenes.map(([id,title])=>[id,title,'screens/'+id+'.png'].join(',')).join('\n')+'\n');
                fs.writeFileSync(path.join(docs,'sources.txt'),[...refs].sort().join('\n')+'\n');
            }
        }
        console.log('TURN_RENDER_OK',width,report.scenes.length,'screens;',refs.size,'PNG refs');
    } finally {await browser.close();}
}
render().catch(e=>{console.error(e);process.exitCode=1;});
