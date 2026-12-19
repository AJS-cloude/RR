// node tools/Pixel84/check.cjs · PNG 원본과 Unity 메타데이터를 읽기만 한다.
'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');

const root = path.resolve(__dirname, '../..');
const subcom = path.join(root, 'UnityProject/Assets/Subcom');
const resources = 'Resources/Pixel84';
const artwork = 'Art/Pixel84';
const showcase = resources + '/Showcase';
const themes = ['Sky', 'Water', 'Fire', 'Lightning', 'Earth'];
const read = file => fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, '');
const json = file => JSON.parse(read(file));
const guids = new Map();

function checkMeta(file, folder) {
    const meta = read(path.join(subcom, file + '.meta'));
    const ids = [...meta.matchAll(/^guid: ([0-9a-f]{32})\r?$/gmi)];
    assert.equal(ids.length, 1, file + ' GUID 누락 또는 중복');
    const guid = ids[0][1].toLowerCase();
    assert(!/^0+$/.test(guid), file + ' 빈 GUID');
    assert(!guids.has(guid), file + ' GUID 중복 · ' + guids.get(guid));
    guids.set(guid, file);
    if (folder) {
        assert.match(meta, /^folderAsset: yes\r?$/m, file);
    } else if (file.endsWith('.json')) {
        assert.match(meta, /^TextScriptImporter:/m, file);
    } else {
        assert.match(meta, /^TextureImporter:/m, file);
        const settings = {filterMode:0, wrapU:1, wrapV:1, enableMipMap:0, textureType:0, textureCompression:0};
        if (file.includes('/Fields/')) {
            settings.isReadable = 1;
        }
        if (file.startsWith(showcase + '/')) {
            const limits = [...meta.matchAll(/^ +maxTextureSize: (\d+)\r?$/gm)];
            const width = {Turn:3072, Portrait:1024, Cels:1536, Gear:4096}[path.basename(file, '.png')];
            assert(limits.length && limits.every(m => Number(m[1]) >= width), file + ' 임포트 시 자동 축소');
        }
        for (const [key, expected] of Object.entries(settings)) {
            const pattern = new RegExp('^ +'+key+': *(-?\\d+)\\r?$', 'gm');
            const values = [...meta.matchAll(pattern)];
            assert(values.length && values.every(m => Number(m[1]) === expected), file + ' · ' + key + ' 설정 확인');
        }
    }
}

function checkInventory(directory, expected) {
    const found = [];
    function visit(parent) {
        checkMeta(parent, true);
        for (const item of fs.readdirSync(path.join(subcom, parent), {withFileTypes:true})) {
            const file = parent + '/' + item.name;
            if (item.isDirectory()) {
                visit(file);
            } else if (item.name.endsWith('.meta')) {
                assert(fs.existsSync(path.join(subcom, file.slice(0,-5))), file + ' 본체 없음');
            } else {
                assert(item.isFile() && /\.(png|json)$/.test(item.name), file + ' 예상하지 않은 자산');
                checkMeta(file, false);
                found.push(file.slice(directory.length+1));
            }
        }
    }
    visit(directory);
    assert.deepEqual(found.sort(), expected.sort(), directory + ' 파일 이름 또는 수량 불일치');
}

function checkGallery(clips, fields, colors) {
    // 브라우저용 파일은 대입문 안쪽 JSON만 읽고 코드는 실행하지 않는다.
    const script = read(path.join(root, 'docs/pixel84/data.js'));
    const match = /^\s*window\.pixel84\s*=\s*(\{[\s\S]*\})\s*;\s*$/.exec(script);
    assert(match, 'data.js 대입문 형식 오류');
    const data = JSON.parse(match[1]);
    assert.deepEqual(data.clips, clips, 'data.js와 Hero 모션 원문 불일치');
    assert.deepEqual(data.fields, fields, 'data.js와 타일 맵 불일치');
    assert.deepEqual(data.guide, json(path.join(subcom,showcase,'Guide.json')).clips, 'HD 동작 대조');
    assert.deepEqual(data.colors, colors, 'data.js와 84색 팔레트 불일치');
}

function colorAt(data, p) {
    return (data[p] << 16) | (data[p+1] << 8) | data[p+2];
}

async function rgba(file, width, height) {
    const input = sharp(path.join(subcom, file), {failOn:'warning'});
    const info = await input.metadata();
    assert.equal(info.format, 'png', file);
    assert.equal(info.width, width, file + ' 가로 크기');
    assert.equal(info.height, height, file + ' 세로 크기');
    const data = await input.toColourspace('srgb').ensureAlpha().raw().toBuffer();
    assert.equal(data.length, width*height*4, file + ' RGBA 길이');
    return data;
}

async function checkField(name, layout, palette) {
    const {cols, rows, size, tiles, footY, edgeY} = layout;
    assert.deepEqual([cols, rows, size, footY, edgeY], [30, 12, 8, 65, 86], name + ' 전장 규격');
    assert(Array.isArray(tiles) && tiles.length === cols*rows, name + ' 배치 길이');
    const count = new Set(tiles).size;
    assert(count < tiles.length, name + ' 반복 타일 없음');
    assert(tiles.every(i => Number.isInteger(i) && i >= 0 && i < count), name + ' 타일 번호 범위 또는 누락');
    const data = await rgba(resources+'/Fields/'+name+'.png', 16*size, Math.ceil(count/16)*size);
    for (let p = 0; p < data.length; p += 4) {
        if (data[p+3] !== 255 || !palette.has(colorAt(data, p))) {
            throw Error(name+' 배경 불투명도 또는 36~83번 색상 범위 이탈 · 픽셀 '+p/4);
        }
    }
    return count;
}

async function checkSheet(file, clip, palette, hero = false) {
    const {w, h, cols, count, rows = Math.ceil(count/cols)} = clip;
    const width = cols*w;
    const checkBorder = hero || file.startsWith(showcase + '/');
    const data = await rgba(file, width, rows*h);
    for (let frame = 0; frame < rows*cols; frame++) {
        const startX = frame % cols*w;
        const startY = Math.floor(frame/cols)*h;
        let bottom = -1;
        let details = 0;
        let leftFoot = -1;
        let rightFoot = -1;
        for (let y = 0; y < h; y++) {
            let p = ((startY+y)*width+startX)*4;
            for (let x = 0; x < w; x++, p += 4) {
                // 1px 경계가 없는 예전 2배 확대 시트의 혼입을 검출한다.
                if (hero && x%2 === 0 && y%2 === 0) {
                    const sample = data.readUInt32LE(p);
                    if (sample !== data.readUInt32LE(p+4) || sample !== data.readUInt32LE(p+width*4)) {
                        details++;
                    }
                }
                const alpha = data[p+3];
                if (!alpha) {
                    continue;
                }
                if (frame >= count) {
                    throw Error(file+' ['+frame+'] 미사용 셀의 픽셀 ('+x+','+y+')');
                }
                if (alpha !== 255 || !palette.has(colorAt(data,p))) {
                    throw Error(file+' ['+frame+'] 불투명도 또는 0~35번 색상 범위 이탈 ('+x+','+y+')');
                }
                if (checkBorder && (!x || !y || x === w-1 || y === h-1)) {
                    throw Error(file+' ['+frame+'] 셀 경계에 닿음 ('+x+','+y+')');
                }
                bottom = y;
                // 웅크리거나 앞발을 내딛을 때도 피벗 양쪽의 밑창을 독립적으로 찾는다.
                if (hero && y >= 96) {
                    if (x < clip.pivotX) {
                        leftFoot = y;
                    } else if (x > clip.pivotX) {
                        rightFoot = y;
                    }
                }
            }
        }
        if (frame < count) {
            assert(bottom >= 0, file+' ['+frame+'] 빈 프레임');
            if (clip.footY !== undefined) {
                assert.equal(bottom, clip.footY, file+' ['+frame+'] 발 기준선 오류 · 최하단 y='+bottom);
            }
            if (hero) {
                assert(details >= 80, file+` [${frame}] 1px 세부 묘사 누락`);
                assert(bottom === 99 && Math.max(leftFoot, rightFoot) === 99 && Math.min(leftFoot, rightFoot) >= 96,
                    file+` [${frame}] 양발 기준 오류 · 최하단 y=${bottom}, 좌=${leftFoot}, 우=${rightFoot}`);
            }
        }
    }
    return data;
}

function checkSwing(clip, actual, layers) {
    const weapon = clip.id.split('/')[1];
    const parts = ['Base', 'Face', 'Hair', 'Head1', 'Upper2', 'Forearm', weapon, 'Cuff3', 'Hand3'];
    const merged = Buffer.alloc(actual.length);
    for (const part of parts) {
        const source = layers.get(part);
        assert(source && source.length === actual.length, clip.id+' 레이어 누락 또는 크기 불일치 · '+part);
        for (let p = 0; p < source.length; p += 4) {
            if (source[p+3]) {
                merged.writeUInt32LE(source.readUInt32LE(p), p);
            }
        }
    }
    if (!actual.equals(merged)) {
        const byte = actual.findIndex((value, i) => value !== merged[i]);
        const x = Math.floor(byte/4) % (clip.w*clip.cols);
        const y = Math.floor(byte/4/(clip.w*clip.cols));
        const frame = Math.floor(y/clip.h)*clip.cols + Math.floor(x/clip.w);
        throw Error(clip.id+' ['+frame+'] 레이어 합성 불일치 ('+(x%clip.w)+','+(y%clip.h)+')');
    }
}

function basicFrames(prefix, count) {
    return Array.from({length:count}, (_,i) => 'Basic/'+prefix+'_'+String(i).padStart(2,'0')+'.png');
}

function frameKey(data, frame, size, cols) {
    const startX = frame % cols * size;
    const startY = Math.floor(frame / cols) * size;
    const rows = [];
    for (let y = 0; y < size; y++) {
        const start = ((startY+y)*cols*size + startX)*4;
        rows.push(data.subarray(start, start + size*4));
    }
    return Buffer.concat(rows).toString('base64');
}

function checkGuide(heroes) {
    const {clips} = json(path.join(subcom, showcase, 'Guide.json'));
    const expected = new Map(heroes.filter(c => /\/(Idle|Shot1|Swing)$/.test(c.id)).map(c => [c.id, c.count]));
    assert.equal(expected.size, 72, '제목 화면 모션 원문 수량');
    assert(Array.isArray(clips) && clips.length === expected.size, 'Guide.json 클립 수량');
    const guide = new Map();
    let gearCount = 0;
    for (const {id, frames} of clips) {
        assert(expected.has(id) && !guide.has(id), 'Guide.json 미등록 또는 중복 클립 · '+id);
        assert(Array.isArray(frames) && frames.length === expected.get(id), id+' Guide.json 프레임 수량');
        const cells = frames.map((n, f) => {
            // 하위 4비트는 전신 16장, 다음 10비트는 무기 1024칸, 상위는 높이 보정이다.
            assert(Number.isSafeInteger(n) && n >= 0, id+' ['+f+'] Guide.json 셀 번호');
            const body = n % 16;
            const gear = Math.floor(n / 16) % 1024;
            const dy = Math.floor(n / 16384) - 3;
            assert(dy >= -3 && dy <= 3, id+' ['+f+'] Guide.json 높이 보정 범위 이탈 · '+dy);
            gearCount = Math.max(gearCount, gear + 1);
            return {body, gear, dy};
        });
        guide.set(id, cells);
    }
    return {guide, gearCount};
}

async function checkShowcase(heroes, inks) {
    const turn = await checkSheet(showcase+'/Turn.png', {w:384, h:384, cols:8, count:24, footY:299}, inks);
    const views = new Set();
    for (let row = 0; row < 3; row++) {
        const poses = new Set();
        for (let col = 0; col < 8; col++) {
            const key = frameKey(turn, row*8 + col, 384, 8);
            if (col === 0) {
                views.add(key);
            }
            poses.add(key);
        }
        assert(poses.size >= 6, '방향별 동작 확인 '+row);
    }
    assert.equal(views.size, 3, '방향 중복');
    const portraits = await checkSheet(showcase+'/Portrait.png', {w:256, h:256, cols:4, count:4}, inks);
    const emotions = new Set();
    for (let i = 0; i < 4; i++) {
        emotions.add(frameKey(portraits, i, 256, 4));
    }
    assert.equal(emotions.size, 4, '표정 중복');
    const cels = await checkSheet(showcase+'/Cels.png', {w:384, h:384, cols:4, count:16, footY:299}, inks);
    const bodies = new Set();
    for (let i = 0; i < 16; i++) {
        bodies.add(frameKey(cels, i, 384, 4));
    }
    assert.equal(bodies.size, 16, '전신 원화 중복');

    const {guide, gearCount} = checkGuide(heroes);
    // 참조한 마지막 무기까지는 빈 셀을 금지하고 남은 행도 전부 투명한지 확인한다.
    const gear = await checkSheet(showcase+'/Gear.png', {w:128, h:128, cols:32, rows:32, count:gearCount}, inks);
    const stats = {views:views.size, portraits:emotions.size, bodies:bodies.size, gear:gearCount, guide:guide.size};
    return {guide, gear, stats};
}

function checkGear(clip, actual, frames, gear) {
    // 전신은 원화에서 크기별로 다시 샘플링한다. 맨 앞에 그린 무기만 픽셀 단위로 대조한다.
    for (let f = 0; f < clip.count; f++) {
        const cell = frames[f].gear;
        const sourceX = cell % 32 * 128;
        const sourceY = Math.floor(cell / 32) * 128;
        const targetX = f % clip.cols * clip.w;
        const targetY = Math.floor(f / clip.cols) * clip.h;
        for (let y = 0; y < clip.h; y++) {
            let src = ((sourceY + y)*4096 + sourceX)*4;
            let dst = ((targetY + y)*clip.cols*clip.w + targetX)*4;
            for (let x = 0; x < clip.w; x++, src += 4, dst += 4) {
                if (gear[src+3] && gear.readUInt32LE(src) !== actual.readUInt32LE(dst)) {
                    throw Error(clip.id+` [${f}] 무기 셀 ${cell} 합성 불일치 (${x},${y})`);
                }
            }
        }
    }
}

async function check() {
    const {colors} = json(path.join(__dirname, 'palette.json'));
    assert(Array.isArray(colors) && colors.length === 84 && colors.every(s => /^#[0-9a-f]{6}$/i.test(s)), '84색 팔레트 형식');
    const values = colors.map(hex => Number.parseInt(hex.slice(1), 16));
    assert.equal(new Set(values).size, 84, '팔레트 색상 중복');
    const inks = new Set(values.slice(0,36));
    const terrain = new Set(values.slice(36));
    const {clips} = json(path.join(subcom, 'Art/Animations/motion.json'));
    const heroes = clips.filter(c => c.id.startsWith('Hero/'));
    const parts = clips.filter(c => c.id.startsWith('Layer/'));
    const swings = heroes.filter(c => c.id.endsWith('/Swing'));
    const frames = heroes.reduce((n,c) => n+c.count, 0);
    assert.deepEqual([heroes.length, frames, parts.length, swings.length], [144, 6504, 20, 12], '모션 원문 수량');
    for (const c of [...heroes,...parts]) {
        assert.match(c.id, /^(Hero|Layer)\/[A-Za-z0-9]+\/[A-Za-z0-9]+$/);
        assert.equal(c.file, 'Sheets/'+c.id+'.png', c.id);
        assert.deepEqual([c.w,c.h,c.cols,c.pivotX,c.pivotY], [128,128,8,64,100], c.id);
        assert(Number.isInteger(c.count) && c.count > 0, c.id+' 프레임 수');
        if (c.id.startsWith('Layer/') || c.id.endsWith('/Swing')) {
            assert(c.id.endsWith('/Swing') && c.count === 24, c.id+' 스윙 사양');
        }
    }

    const basics = [...basicFrames('Breathe',16), ...basicFrames('Pulse0',7)];
    const fieldFiles = themes.flatMap(name => ['Fields/'+name+'.json', 'Fields/'+name+'.png']);
    const preview = ['Turn.png', 'Portrait.png', 'Cels.png', 'Gear.png', 'Guide.json'].map(name => 'Showcase/'+name);
    checkInventory(resources, [...heroes.map(c => c.id+'.png'), ...fieldFiles, ...preview]);
    const {guide, gear, stats} = await checkShowcase(heroes, inks);
    checkInventory(artwork, [...parts.map(c => c.id+'.png'), ...basics]);

    const fields = {};
    const tileCounts = {};
    for (const name of themes) {
        fields[name] = json(path.join(subcom, resources, 'Fields', name+'.json'));
        tileCounts[name] = await checkField(name, fields[name], terrain);
    }
    checkGallery(heroes, fields, colors);
    for (const file of basics) {
        await checkSheet(artwork+'/'+file, {w:96,h:96,cols:1,count:1}, inks);
    }

    // 공통 레이어만 보관하고 완성 시트는 한 장씩 비교해 메모리 사용량을 제한한다.
    const layers = new Map();
    for (const part of parts) {
        layers.set(part.id.split('/')[1], await checkSheet(artwork+'/'+part.id+'.png', part, inks));
    }
    for (const clip of heroes) {
        const data = await checkSheet(resources+'/'+clip.id+'.png', clip, inks, true);
        if (guide.has(clip.id)) {
            checkGear(clip, data, guide.get(clip.id), gear);
        }
        if (clip.id.endsWith('/Swing')) {
            checkSwing(clip, data, layers);
        }
    }
    console.log('PIXEL84_CHECK_OK', JSON.stringify({
        heroes:heroes.length, frames, layers:layers.size, swings:swings.length,
        basic:basics.length, ...stats, fields:tileCounts, colors:colors.length, metas:guids.size
    }));
    console.log('PNG·메타·미리보기 데이터 검사 통과. Unity 무압축 설정은 .meta 기준이며 실제 임포트와 플레이는 별도 확인이 필요합니다.');
}

check().catch(error => {
    console.error('PIXEL84_CHECK_FAILED', error.message);
    process.exitCode = 1;
});
