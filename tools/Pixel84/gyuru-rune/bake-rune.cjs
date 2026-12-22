// 원화와 로컬 도트 LoRA의 얼굴을 원래 셀에 정합한다. 장비·발·알파와 레이어 소유권은 고정한다.
'use strict';

const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const sharp = require('sharp');
// RR에서 node tools/Pixel84/gyuru-rune/bake-rune.cjs 실행 (sharp 필요).
// 공식 시트와 원본은 읽기 전용이며 재조립한 자료는 artifacts/gyuru-rune/rebuilt에 쓴다.
const {rgb} = require('../ink.cjs');
const root = path.resolve(__dirname, '../../..');
const work = path.join(root, 'docs/pixel84/gyuru-rune');
const src = path.join(__dirname, 'Original');
const dest = path.join(root, 'artifacts/gyuru-rune/rebuilt');
const input = path.join(__dirname, 'Input');
const passes = path.join(work, 'Passes');
const centers = [[180,136],[173,130],[175,158],[174,137],[174,138],[172,149],[159,130],[180,166],[171,139],[155,126],[168,142],[168,122],[180,138],[186,144],[183,134],[191,168],[186,144],[179,161],[171,114],[189,168],[179,144],[169,134],[180,149],[185,148]];
// SD 원화의 손 위치를 각 셀의 두 손잡이와 대조한 세로 이동량.
const shifts = [3,3,3,-1,6,6,6,6,4,4,4,-2,6,6,6,6,6,6,-3,6,3,3,3,3];
const codes = rgb.slice(0, 36).map(color => Buffer.from(color).readUIntBE(0,3));
const json = file => JSON.parse(fs.readFileSync(file, 'utf8'));
const save = (file, data) => fs.writeFileSync(file, JSON.stringify(data, null, 2) + '\n');
const get = file => sharp(file).ensureAlpha().raw().toBuffer({resolveWithObject:true});
const pixel = (obj, x, y) => 4 * (y * obj.info.width + x);
const sha = file => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');

function read(obj, x, y) {
    const p = pixel(obj, x, y);
    return obj.data[p + 3] ? codes.indexOf(obj.data.readUIntBE(p, 3)) : -1;
}

function put(obj, x, y, value) {
    const p = pixel(obj, x, y);
    assert.ok(obj.data[p + 3] && codes[value] !== undefined, '알파 또는 팔레트 오류');
    obj.data.writeUIntBE(codes[value], p, 3);
}

async function write(obj, file) {
    const {width, height} = obj.info;
    return sharp(obj.data, {raw: {width, height, channels:4}}).png().toFile(file);
}

async function compose(images, width, height, file) {
    return sharp({create:{width, height, channels:4, background:'#00000000'}})
        .composite(images).png().toFile(file);
}

function verify() {
    const record = json(path.join(work,'recipe.json'));
    for (const [file, digest] of Object.entries(record.files)) {
        assert.equal(sha(path.join(input, file)), digest, file);
    }
    const names = json(path.join(src, 'Equip/manifest.json')).poses.map(p => p.id);
    for (const key of [...names, 'Front', 'Left', 'Right', 'Control']) {
        const report = json(path.join(__dirname, 'Comfy', key + '.result.json'));
        assert.equal(sha(path.join(passes, key + '.png')), report.sha256, key);
    }
}

function sample(image, u, v, scale) {
    const value = [0, 0, 0];
    for (const dy of [-.32, 0, .32]) {
        for (const dx of [-.32, 0, .32]) {
            const p = 4 * (Math.floor(v + dy * scale) * image.info.width + Math.floor(u + dx * scale));
            for (let k = 0; k < 3; k++) {
                value[k] += image.data[p + k] / 9;
            }
        }
    }
    return value;
}

function registerColor(ref, generated) {
    const spread = Math.max(...ref.map((v, k) => Math.abs(v - generated[k])));
    const w = Math.min(.55, 18 / Math.max(1, spread));
    return ref.map((v,k) => Math.round(v * (1 - w) + generated[k] * w));
}

function samplePose(ref, generated, i, x, y) {
    const u = x - 64 + .5;
    const v = y - 64 - shifts[i] + .5;
    const step = 362 / 192;
    const left = i % 4 * 362;
    const top = Math.floor((i % 12) / 4) * 362;
    return registerColor(sample(ref, left + u * step, top + v * step, step),
        sample(generated, u * 4, v * 4, 4));
}


// 흰자·금빛 홍채와 살빛을 구분한다. 어두운 머리 윤곽에는 최초 도트의 인덱스를 남긴다.
function shade([r,g,b], old, tan) {
    if (r < 104 && b > g + 8 && b > r * .88 && old > 5 && r > 42) {
        return 1;
    }
    if (r < 97 && g < 68 && b > g + 7 && b >= r * .85 && old <= 5) {
        return old;
    }
    if (r < 68 && g < 48) {
        return 0;
    }
    if (r < 133 && g < 68) {
        return 30;
    }
    if (g > 213 && b > 177) {
        return 29;
    }
    if (g >= 154 && b > 142 && r - g < 61) {
        return 28;
    }
    if (b > g && r < 184 && g > 80) {
        return 5;
    }
    if (r < 169 || g < 86) {
        return 6;
    }
    if (r < 212 || g < 120) {
        return 7;
    }
    if (g < 153 || r < 230 || tan) {
        return 8;
    }
    return g < 198 ? 9 : 10;
}

function face(body, ref, generated, i) {
    const [cx,cy] = centers[i];
    for (let dy = -14; dy <= 15; dy++) {
        for (let dx = -18; dx <= 16; dx++) {
            const x = cx + dx;
            const y = cy + dy;
            const old = read(body,x,y);
            if (old < 0) {
                continue;
            }
            const color = samplePose(ref, generated, i, x, y);
            if (old <= 5 && (dy > 7 || Math.abs(dx) >= 15 || dy < -9 || (dy < -4 && dx >= 3 && old >= 2))) {
                continue;
            }
            // 1픽셀의 입선과 안광은 아래의 셀별 원화 윤곽에서 확정한다.
            let value = shade(color,old,false);
            if (i % 12 !== 9 && dx >= -13 && dx <= -8 && dy >= -6 && dy < 0
                && color[2] > 110 && color[0] < 200) {
                value = 28;
            }
            if (dy > 2 && Math.abs(dx) < 12 && [5,28].includes(value)) {
                value = 9;
            }
            if (i % 12 !== 9 && dy >= 5 && dy <= 9 && Math.abs(dx) < 12 && value === 8) {
                value = 9;
            }
            put(body,x,y,value);
        }
    }
}


// 각 셀의 원화와 도트 패스를 겹쳐 조회한 뒤 1px보다 가는 안광·동공·입선을 별도로 찍는다.
// 원점은 셀별 눈 사이. 점은 샘플링된 색을 그대로 둔다. 같은 표정을 모든 자세에 덮지 않는다.
// G05·G06은 3px 위, G09는 1px 왼쪽으로 옮겨 총열과 입선이 한 줄로 붙지 않게 한다.
const accents = {
    G01: [
        [-8,-3,'u00000/utt000/ctcu0c/ccdu0d/tdecue/tefdef/tefggf/tdeffd/98ddd8'],
        [9,-2,'u0000/9tc00/tc00s/td0et/tefet/9fgf9/98d99'],
        [0,11,'966669/799997']
    ],
    G02: [
        [-8,-2,'0000000/uttc00c/utcu00c/tdeu0ud/tdefcue/tdfgege/ttdfggf/tt8efee'],
        [8,-3,'u0000/7tc00/9cu0d/9dc0f/9eeef/9efg8/98e99'],
        [-1,8,'9997666668/997utttttu/96uuuu000u/76u00000u7/67777600u9/6888876u79/7888887699/7688876999/9777769999']
    ],
    G03: [
        [-8,-3,'s00000/tutt00/tctc0c/tcdu0d/tdecue/tefdef/tefggf/98eff8'],
        [7,-1,'u0000/9utc0/9tc0d/9teee/99fg9/99d99/99999/99999'],
        [-2,11,'976669/799997']
    ],
    G04: [
        [-8,-4,'s00000/tuc000/tutt0c/tct00c/tcd00d/tde0ce/tegdef/teggfd/ttded9/999999'],
        [8,-2,'u000/utc0/tc0u/td0e/tefd/9gf9/9d99/9999'],
        [-2,11,'966669/799997'],[-9,4,'tttde'],[7,2,'8tfd'],[8,5,'999']
    ],
    G05: [
        [-7,-3,'s00000/utt000/utc00c/cdd00d/dde0ce/tefdeg/tefggf/tteffd/99ddd9'],
        [9,-2,'u0000/utc00/tcc0s/tde0t/tefgt/9fget/98d99'],
        [0,8,'9666699/7999979/9999999/9999999/9999999']
    ],
    G06: [
        [-8,-3,'s00000/utt000/utc00c/ucc00d/tddu0e/tefdef/tegggf/9tefe9/998889'],
        [8,-2,'u0000/utc0s/tc00t/td0et/tfegt/9fgf9/98e99/99999/99999'],
        [0,8,'966669/799997/999999/999999/999999']
    ],
    G07: [
        [-9,-3,'stt000/stc00d/tucc0e/tde0df/teffgg/8efggf/9teee9'],
        [7,-7,'u0000/stc00/tcc0d/td0es/9efgt/99ee9'],
        [2,3,'999766669/997ttttt6/96u00000u/9u000000u/6uu66600u/66788760u/6788887u6/678888879/978887799/997779999']
    ],
    G08: [
        [-6,-6,'su0000/tutt00/tct00c/tde00e/tfecef/8efggf/9tefe9/998899'],
        [9,-3,'u000/6tc0/9c0d/tdee/tef8/9e99'],
        [0,7,'976669/799997']
    ],
    G09: [
        [-7,-3,'s00000/uttc00/utc00c/udcu0d/tdecue/tfgdef/tegggf/98efe8'],
        [9,-2,'u00000/8utc0c/tcc0ct/tde0et/teffgt/9efge9/998899/999999'],
        [-1,10,'99666999/77999779/99999999']
    ],
    G10: [
        [-1,4,'..........76669/.......766tttt6/....766tttttttu/..76ttttttttttu/.6tttttttttttt6/6tttssstttts679/6tssstttt67999./6tttttt6799999./6tttt679999999./76t67999999999./97799999999999.'],
        [8,-1,'9988']
    ],
    G11: [
        [-8,-4,'s00000/tutt00/tutc0c/tcd00d/tde0ce/tfgdef/tefggf/99ddd9'],
        [8,-2,'u0000/utc00/tc0dt/td0et/9fgf9/98d99/99999'],
        [-1,9,'96669/79997']
    ],
    G12: [
        [-7,-3,'s00000/utt000/utc00c/ucc00d/tdecde/tfgggf/tefff9/98ee89'],
        [8,0,'u0000/utc0s/8cuet/9d0et/9efg9/9fe99/9e899/99999'],
        [-5,8,'9997666999/976tttt679/76uu00u0u7/66766u00u6/78888760u7/7888887u69/7888888699/9788876999/9977769999']
    ],
    M01: [
        [-8,-3,'su00000/tutt00c/tucc00d/tudc0de/tdeeeff/tfggggf/9teffe9/99eee99'],
        [9,-3,'u00000/8tt00s/9tc0ct/tcd0et/teedft/teggft/9effe9/998899/999999'],
        [-1,10,'9976666/7799997']
    ],
    M02: [
        [-7,-4,'uttc00/utc00c/ucc00e/tded0f/tefdef/tegggf/9tefe9'],
        [8,-3,'u000/utc0/8c0e/tdee/tef9/9e99'],
        [-1,9,'996669/769997']
    ],
    M03: [
        [-8,-3,'s00000/tutt00/tutc0c/tcd00d/tdecue/tefdef/tfggf8/9eff89'],
        [7,0,'u000/7tc0/8c0d/9d0e/9efe/9fe9/9e99'],
        [-2,12,'76669/99997'],[8,7,'9'],[7,-9,'333/333/333']
    ],
    M04: [
        [-9,-2,'su0000/tutt00/tct00c/ted0cd/tefdef/teggf9/98ee89'],
        [8,1,'0000/ut0u/8c0d/9ef9/9e89'],
        [-4,11,'976669/799997']
    ],
    M05: [
        [-8,-3,'su0000/tutt00/tucc00/tcd00d/tdecue/tefdef/tfggf8/9efe89'],
        [8,-1,'u0000/utc0s/9c0et/9e0et/9efg9/9ee89/99999'],
        [8,6,'99'],[-5,9,'9997666699/996ttttt69/9600uuu0u7/67766u00u6/7888876u69/7888887699/9788876999/9977799999']
    ],
    M06: [
        [-6,-3,'su0000/tutt0c/tuc00d/tde0ce/tfgdef/tegggf/9tefe9/998899'],
        [10,-2,'u0000/utc0s/tc0dt/te0et/tefft/9ef99/99899/99999'],
        [1,11,'976669/799997']
    ],
    M07: [
        [-8,-3,'su00000/ttttc00/tutc00c/tcdc00d/tdeecef/tffgggf/9teffe9/9988899'],
        [9,-3,'u0000/utc0s/8cuet/tfeft/9fgf9/9ee99'],
        [0,5,'99766666669/96tttttttt6/7u00000000u/6u00000000u/66666u0000u/778887760u7/78888887669/78888888799/76888887999/97688779999/99777999999']
    ],
    M08: [
        [-7,-4,'su0000/tutt00/tuc00c/tdd00d/tde0ce/tfgdef/tegggf/9tefe9/998899'],
        [9,-4,'u000/utc0/9c0d/9d0e/9ef9/9fe9/9e99'],
        [0,9,'997669/976997/799999']
    ],
    M09: [
        [-7,-3,'su0000/utt000/utc00c/ucc00d/tde0ce/tfgggf/teffe9/98ee89'],
        [8,-3,'u00000/8tt00s/9tc0ct/tcd0et/teffft/9effe9/998899'],
        [0,11,'976669/799997']
    ],
    M10: [
        [-8,5,'999766666999999/976tttttt679999/76ttttttttt7669/6ttttttttttttt6/6ttstttttttttt6/6tttssssttttss6/6ttttttttttttt6/76ttttttttttt69/997666666666699']
    ],
    M11: [
        [-7,-4,'uttc00/utc00c/ucc00e/tde0df/tfgdef/tegggf/9tefe9/998899'],
        [8,-4,'u000/utc0/8c0c/9d0e/9ef8/9fe9/9e99'],
        [-1,9,'996669/769997'],[7,2,'99e99'],[7,3,'9999']
    ],
    M12: [
        [-7,-3,'uttc00/utc00c/ucc00d/tde0ce/tfedef/tegggf/9tefe9/998899'],
        [8,-1,'u0000/utc0s/8c0et/9d0et/9efe9/9ee89/99999'],
        [-5,8,'999766669/976ttttt6/76uuu00u6/67776u0u7/788886u69/978887699/997779999']
    ]
};

function detail(obj, cx, cy, marks) {
    for (const [dx, dy, dots] of marks) {
        for (const [j, row] of dots.split('/').entries()) {
            for (const [k, char] of Array.from(row).entries()) {
                const x = cx + dx + k;
                const y = cy + dy + j;
                if (char !== '.' && read(obj,x,y) >= 0) {
                    put(obj,x,y,parseInt(char,36));
                }
            }
        }
    }
}

const facing = {Front:[345,597,0,1],Left:[302,597,3,-1],Right:[357,600,2,1]};

function turn(head, ref, generated, manifest, entry) {
    const small = manifest.size === 128;
    const scale = 583 / (small ? 91 : 169);
    const [px,py] = manifest.pivot;
    const [x0,y0,quad,flip] = facing[entry.id];
    const loc = small ? {Front:[64,37],Left:[59,36],Right:[68,36]} : {Front:[96,68],Left:[84,66],Right:[104,65]};
    const [cx,cy] = loc[entry.id];
    const w = (entry.id === 'Front' ? 15 : 8) * (small ? .53 : 1);
    const h = small ? 6 : 11;
    for (let y = cy-h; y <= cy+h; y++) {
        for (let x = cx - Math.floor(w); x <= cx + w; x++) {
            const old = read(head,x,y);
            if (old === -1) {
                continue;
            }
            const u = x0 + (x + .5 - px) * scale * flip;
            const v = y0 + (y + .5 - py) * scale;
            const color = registerColor(
                sample(ref, quad % 2 * 627 + u, Math.floor(quad / 2) * 627 + v, scale),
                sample(generated, u * 768 / 627, v * 768 / 627, scale * 768 / 627));
            put(head,x,y,shade(color,old,true));
        }
    }
    const marks = small ? mini[entry.id] : full[entry.id];
    detail(head,0,0,marks);
}

// 방향 시트는 표정이 다르므로 전투 포즈의 엄한 입매를 적용하지 않는다.
const mini = {
    Front: [
        [57,35,'00000/stut0/ttc0d/8tegf/88de8'],
        [66,35,'700000/70ctst/8d0ctt/8fget8/88ed88'],
        [62,41,'68886/86668']
    ],
    Left: [[55,34,'000000/70t0s6/8c0ett/8efgt7/88d887'],[54,40,'8886/6678']],
    Right: [[66,33,'00000/stut0/ttc0c/8tefe/88de8/88888'],[70,40,'6888/8667']]
};

const full = {
    Front: [
        [84,64,'00000000/sst00000/tttutt0u/tttuc00d/tttcd00e/8ttedeef/88tefggf/8889ded8/88888888'],
        [101,64,'00000000/00000sss/0uttcttt/cc00cttt/de00dttt/feceftt8/9fgget88/88ded888/88888888'],
        [92,75,'6788888876/8867886788/8888668888']
    ],
    Left: [
        [80,62,'00000000/0utc0sss/8ctc0ttt/8dc0cttt/8ed0dttt/8efgett8/88efet88/888d8888/8888888./8888888.'],
        [78,74,'888768/666888']
    ],
    Right: [
        [100,61,'00000000/sssttc00/tttuttu0/tttc00c8/tttdu0d8/8tteefe8/88tegf88/888ded88/88888888'],
        [106,73,'876888/888666']
    ]
};


async function bakeBattle() {
    const dir = path.join(dest, 'Equip');
    const manifest = json(path.join(dir, 'manifest.json'));
    const refs = {G:await get(path.join(input, 'G.png')), M:await get(path.join(input,'M.png'))};
    const sheet = [];
    for (const [i, pose] of manifest.poses.entries()) {
        const file = path.join(dir, pose.body);
        const body = await get(file);
        const generated = await get(path.join(passes, pose.file));
        face(body, refs[pose.id[0]], generated, i);
        detail(body,...centers[i],accents[pose.id]);
        await write(body, file);
        const frame = path.join(dir, pose.file);
        const stack = [pose.body, pose.gear, pose.front].map(f => ({input:path.join(dir,f),left:0,top:0}));
        await compose(stack, manifest.cell, manifest.cell, frame);
        sheet.push({input:frame, left:pose.rect[0], top:pose.rect[1]});
        pose.face = {center:centers[i], shiftY:shifts[i], pass:'Passes/' + pose.file};
    }
    await compose(sheet, manifest.cols * manifest.cell, manifest.rows * manifest.cell, path.join(dir,manifest.sheet));
    save(path.join(dir,'manifest.json'), manifest);
}

function summary(frame, base) {
    const colors = new Set();
    let changed = 0;
    for (let p = 0; p < frame.data.length; p += 4) {
        if (frame.data[p + 3]) {
            const code = frame.data.readUIntBE(p, 3);
            colors.add(code);
            changed += Number(code !== base.data.readUIntBE(p, 3));
        }
    }
    return {colors:colors.size,changedByRGB:changed};
}

async function bakeTurn(size) {
    const dir = path.join(dest, 'Turn' + size);
    const manifest = json(path.join(dir, 'manifest.json'));
    const ref = await get(path.join(input,'Turn.png'));
    const sheet = [];
    for (const [i, entry] of manifest.entries.entries()) {
        const framePath = path.join(dir, entry.file);
        sheet.push({input:framePath,left:i * size,top:0});
        if (entry.id === 'Back') {
            continue;
        }
        const generated = await get(path.join(passes, entry.file));
        const file = path.join(dir,entry.layers.Head.file);
        const head = await get(file);
        turn(head,ref,generated,manifest,entry);
        await write(head,file);
        const layers = manifest.order.map(name => ({input:path.join(dir,entry.layers[name].file),left:0,top:0}));
        await compose(layers, size, size, framePath);
        const base = await get(path.join(dir,entry.id + '-base.png'));
        Object.assign(entry, summary(await get(framePath), base));
    }
    await compose(sheet, size * 4, size, path.join(dir,'sheet.png'));
    save(path.join(dir,'manifest.json'),manifest);
}

async function main() {
    verify();
    fs.mkdirSync(dest,{recursive:true});
    for (const folder of ['Equip','Turn128','Turn192']) {
        fs.cpSync(path.join(src,folder),path.join(dest,folder),{recursive:true});
    }
    for (const folder of ['Equip','Turn128','Turn192']) {
        const baseline = path.join(dest,'Baseline',folder);
        fs.mkdirSync(baseline,{recursive:true});
        for (const f of fs.readdirSync(path.join(src,folder))) {
            if (/^([GM]\d\d|Front|Right|Left|Back)\.png$/.test(f)) {
                fs.copyFileSync(path.join(src,folder,f),path.join(baseline,f));
            }
        }
    }
    await bakeBattle();
    await bakeTurn(128);
    await bakeTurn(192);
    console.log('규루 원화 정합 완료  24자세 + 3방향 × 2크기');
}

main().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
