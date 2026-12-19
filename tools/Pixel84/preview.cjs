// file://에서 실제 미리보기 페이지의 조작과 로딩을 검사합니다. 원본은 읽기만 합니다.
'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const {pathToFileURL} = require('node:url');
const path = require('node:path');
const {chromium} = require('playwright');

async function check() {
    const downloadsPath = path.resolve(__dirname,'../../artifacts/pixel84');
    const resources = path.resolve(__dirname,'../../UnityProject/Assets/Subcom/Resources/Pixel84/Fields');
    fs.mkdirSync(downloadsPath,{recursive:true});
    const browser = await chromium.launch({channel:process.env.RR_CHANNEL || 'chrome',headless:true,downloadsPath});
    try {
        const page = await browser.newPage({viewport:{width:1440,height:900},offline:true,reducedMotion:'reduce'});
        page.setDefaultTimeout(4000);
        const problems = [];
        page.on('pageerror',error=>problems.push(error.message));
        page.on('requestfailed',request=>problems.push(request.url()));
        await page.goto(pathToFileURL(path.resolve(__dirname,'../../docs/pixel84/index.html')).href);
        const count = selector=>page.locator(selector).count();
        const click = selector=>page.locator(selector).click();
        const text = selector=>page.locator(selector).textContent();
        async function downloadLayout(theme) {
            const pending = page.waitForEvent('download');
            await click('#export');
            const download = await pending;
            assert.equal(download.suggestedFilename(),theme+'-layout.json');
            const filename = await download.path();
            assert.equal(path.dirname(filename),downloadsPath);
            const content = fs.readFileSync(filename,'utf8');
            await download.delete();
            return content;
        }

        async function importLayout(content,valid=true) {
            const pending = page.waitForEvent('filechooser');
            await click('#import');
            const chooser = await pending;
            await chooser.setFiles({name:'layout.json',mimeType:'application/json',buffer:Buffer.from(content)});
            await page.waitForFunction(()=>!document.querySelector('#import').disabled);
            assert.equal(await page.locator('#feedback').evaluate(el=>el.classList.contains('invalid')),!valid);
            assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
        }
        assert.equal(await count('#weapon option'),36);
        assert.equal(await count('.swatches button'),84);
        assert.equal(await count('#fields button'),5);

        const loaded = await page.evaluate(async ()=>{
            const weapon = document.querySelector('#weapon');
            const lens = document.querySelector('#lens');
            const seen = new Set();
            for (const option of weapon.options) {
                weapon.value=option.value;
                weapon.dispatchEvent(new Event('change'));
                for (const button of document.querySelectorAll('[data-motion]')) {
                    const id = 'Hero/'+option.value+'/'+button.dataset.motion;
                    button.click();
                    const start = performance.now();
                    while (lens.dataset.clip!==id) {
                        if (performance.now()-start>3000) throw Error('시트 로딩 실패 '+id);
                        await new Promise(resolve=>requestAnimationFrame(resolve));
                    }
                    const clip = window.pixel84.clips.find(item=>item.id===id);
                    if (Number(document.querySelector('#seek').max)!==clip.count) throw Error('프레임 수 오류 '+id);
                    seen.add(id);
                }
            }
            return seen.size;
        });
        assert.equal(loaded,144);
        await page.selectOption('#weapon','W30');
        await click('[data-motion="Shot8"]');
        await page.locator('#lens[data-clip="Hero/W30/Shot8"]').waitFor();
        assert.equal(await count('#ticks i'),8);
        await page.fill('#seek','73');
        await click('#next');
        assert.equal(await text('#count'),'01 / 73');
        await click('#prev');
        assert.equal(await text('#count'),'73 / 73');
        await page.selectOption('#speed','2');
        await click('#play');
        await page.waitForFunction(()=>document.querySelector('#seek').value!=='73');
        await click('#play');
        const paused = await text('#count');
        await page.waitForTimeout(120);
        assert.equal(await text('#count'),paused);
        await page.check('#guides');
        assert(await page.isVisible('#markers'));

        await click('#edit');
        assert(await page.isVisible('#mesh'));
        for (const width of [1440,900,740,390,320]) {
            await page.setViewportSize({width,height:855});
            assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'가로 넘침 '+width);
        }
        for (const theme of ['Sky','Water','Fire','Lightning','Earth']) {
            await click('[data-field="'+theme+'"]');
            await page.locator('#pick').click({position:{x:4,y:4}});
            assert.equal(await text('#cell'),'1행 1열');
            const original = await text('#tileId');
            await page.locator('#atlas button').nth(93).click();
            assert.equal(await text('#tileId'),'타일 93');
            assert.match(await text('#edits'),/1칸 변경/);
            await click('#undo');
            assert.equal(await text('#tileId'),original);
            await page.locator('#atlas button').nth(32).click();
            await click('#reset');
            assert.equal(await text('#tileId'),original);
            assert.match(await text('#edits'),/0칸 변경/);

            const source = path.join(resources,theme+'.json');
            const raw = fs.readFileSync(source,'utf8');
            const layout = JSON.parse(raw);
            assert.equal(await downloadLayout(theme),raw);
            await page.locator('#atlas button').nth(51).click();
            const edited = await downloadLayout(theme);
            const updated = layout.tiles.slice();
            updated[0]=51;
            assert.deepEqual(JSON.parse(edited),{...layout,tiles:updated});
            await click('#reset');
            await importLayout(edited);
            assert.equal(await text('#tileId'),'타일 51');
            assert.equal(await downloadLayout(theme),edited);
            if (theme==='Sky') {
                await click('[data-field="Water"]');
                assert.match(await text('#edits'),/0칸 변경/);
                await click('[data-field="Sky"]');
                assert.match(await text('#edits'),/1칸 변경/);
                const corrupt = [
                    {cols:29},{rows:13},{size:16},{footY:64},{edgeY:90},{extra:1},
                    {tiles:updated.slice(1)},{tiles:null},
                    ...[-1,Math.max(...layout.tiles)+1,0.5,'3',null].map(value=>({tiles:[value,...updated.slice(1)]}))
                ];
                for (const change of corrupt) await importLayout(JSON.stringify({...layout,...change}),false);
                await importLayout('{bad json',false);
                assert.equal(await downloadLayout(theme),edited);
            }
            await click('#undo');
            assert.equal(await text('#tileId'),original);
            await click('#undo');
            assert.equal(await text('#tileId'),'타일 51');
            await importLayout(raw);
            assert.equal(await text('#tileId'),original);
            assert.equal(fs.readFileSync(source,'utf8'),raw);
        }
        await click('#animate');
        assert(await page.isVisible('#hero'));
        assert(await page.isHidden('#error'));
        await click('a[href="gyuru.html"]');
        await page.waitForSelector('.poses button:enabled');
        await page.waitForFunction(()=>document.querySelectorAll('.poses button:enabled').length===6);
        assert.equal(await count('.ink i'),84);
        assert(await page.locator('.key img').evaluate(img=>img.naturalWidth>0));
        assert(await page.locator('.faces img').evaluate(img=>img.naturalWidth===1024&&img.naturalHeight===256));
        for(const link of await page.locator('nav a').evaluateAll(items=>items.map(a=>a.href))) {
            assert(fs.existsSync(new URL(link)),link);
        }
        for(const button of await page.locator('.poses button').all())await button.click();
        await page.setViewportSize({width:375,height:810});
        assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth));
        assert.deepEqual(problems,[]);
        console.log('PIXEL84_PREVIEW_OK models=36 clips=144 maps=5 palette=84 poses=6 speed pause step guides replace undo reset export import invalid=14');
    } finally {
        await browser.close();
    }
}

check().catch(error=>{console.error(error);process.exitCode=1;});
