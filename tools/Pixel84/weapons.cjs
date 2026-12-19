// 손목이 무기의 원점이다. 셀의 왼쪽 위 64칸에 그린 뒤 hero.cjs에서 두 배로 키운다.
'use strict';

const {pen} = require('./ink.cjs');

// 공백은 개머리판, 몸통, 총열을 구분한다. 각 줄의 일곱 번째 칸은 손목 바로 위다.
// 철은 d~w, 황동과 가죽은 r~g, 보석은 c와 h로 표시한다.
const metal = {d:24, b:25, s:26, l:27, p:28, w:29, r:30, a:31, o:33, g:34};
const jewels = [
    {c:21, h:23},
    {c:14, h:17},
    {c:35, h:11}
];

const guns = [
    // 쌍발 샷건
    [
        '...... ..g... .......g',
        '...... .gggop ppppllgpld',
        'ggoogg ogchob ssssssosbd',
        'oaaara agccad ddddddrddd',
        'ar.... rdoord llllssosbd',
        '...... rd...r bbbbbbobbd',
    ],
    // 펌프 샷건
    [
        '...... ..g... .........g',
        '.....o ggggpl llllppppgpd',
        'gggogo ochoss ssssssssood',
        'oaaaro accadb bdddddddrdd',
        'ar...r rrrrdo gogogoa',
        '...... rd...r aaaaaar',
    ],
    // 기관단총
    [
        '...... g....g',
        '...... ogggpp pll...g',
        '....gg chasls ssspgppd',
        'oolloo ccbdcd cddboood',
        'ar...a aaddbb bbbdrrrd',
        '...... rd..dl bd',
        '.....r rd..dl bd',
        '...... .....g od',
        '...... .....r rd',
    ],
    // 권총
    [
        '...... g..... ...g',
        '.....g gpppww ppgpld',
        '....og ochsss ssosbd',
        '.....a accobb bbrood',
        '...... rroord ddd',
        '.....a ord..d',
        '.....a ard',
        '.....g or',
    ],
    // 카빈
    [
        '...... .....g hl',
        '.....g pppppg cd',
        '...... ..drdd ......g',
        '.....g ggggpl lllpppglpd',
        'gggoos ochoss ssssssoobd',
        'oaaara accadd ddddbbrddd',
        'ar...r aarrdo gogaa',
        '...... rr..dl bdd',
        '...... .....g od',
    ],
    // 돌격소총
    [
        '...... .gpppg',
        '...... .o...o ......g',
        '.....g ggggpl llpgppopppld',
        'gggooo ochoss ssosssssoosd',
        'oorrrr accadd ddodddddrrrd',
        'ar...r aarrdl bbbgooo',
        '...... rr..dl bbdrra',
        '...... .....d lbbd',
        '...... ...... dgod',
    ],
    // 저격총
    [
        '...... ...g.. .gp',
        '...... .ogplp ogh',
        '...... .radbb aoc',
        '...... ...rrr ..........gppd',
        '.....g ggggpl ppppppllllgssd',
        'gggogo ochoss sssbbbbbbbobbd',
        'orrraa accodd ddd......arrrd',
        'ar...r aarrra oor',
        '...... rr..dd dr',
    ]
].map(rows => rows.map(row => row.replaceAll(' ', '')));

const barrels = [15, 16, 13, 11, 15, 17, 19];
const tops = [-5, -5, -5, -5, -6, -5, -7];

function firearm(layer, pose, tier, gem) {
    const family = Number(pose.id[1]);
    const muzzle = barrels[family];
    const {dot} = pen(layer, pose.x, pose.y);
    // 얕은 각도에서 열 단위로 기울여 한 칸짜리 총열과 가늠쇠가 끊기지 않게 한다.
    const slope = Math.tan(pose.angle);
    function pixel(x, y, color) {
        dot(color, x, y + Math.round(slope * x));
    }
    const colors = {...metal, ...gem};
    guns[family].forEach((row, j) => {
        for (let i = 0; i < row.length; i++) {
            if (row[i] !== '.') {
                pixel(i - 6, tops[family] + j, colors[row[i]]);
            }
        }
    });

    if (tier >= 1) {
        for (let x = 4; x <= muzzle - 4; x += 2) {
            pixel(x, -3, gem.c);
        }
        pixel(muzzle - 1, -4, 34);
        pixel(muzzle - 1, -3, gem.h);
        pixel(muzzle - 1, -2, gem.c);
    }
    if (tier === 2) {
        const x = muzzle - 5;
        pixel(x, -4, 33);
        pixel(x + 1, -4, 34);
        pixel(x + 1, -5, 15);
        pixel(x + 2, -5, gem.c);
        pixel(x + 2, -6, gem.h);
        pixel(muzzle, -4, 28);
        pixel(muzzle, -1, 25);
    }
    if (pose.age === 0) {
        pixel(muzzle, -2, 17);
        pixel(muzzle + 1, -2, 29);
        pixel(muzzle + 2, -2, 17);
    }
}

function bow(layer, pose, tier, gem) {
    const {path, poly} = pen(layer, pose.x, pose.y, pose.angle);
    // 활 끝 (-3, ±12)는 몸 뒤로 지나는 시위와 같은 좌표다.
    for (const dir of [-1, 1]) {
        const y = n => n * dir;
        path(31, 0,0, 2,y(4), 2,y(7), -3,y(12));
        path(34, 1,y(1), 3,y(4), 3,y(7), -2,y(12));
        poly(25, 1,y(2), 4,y(4), 3,y(8), 1,y(6));
        path(27, 4,y(4), 3,y(7), 2,y(8));
        path(gem.c, 2,y(3), 3,y(5), 2,y(6));
        path(gem.h, 2,y(3), 3,y(4));
        if (tier >= 1) {
            poly(33, 2,y(6), 5,y(5), 3,y(9), -1,y(10));
            path(17, 5,y(5), 3,y(8), 0,y(10));
        }
        if (tier === 2) {
            poly(26, 2,y(4), -3,y(5), 0,y(6), 2,y(8));
            path(28, 1,y(4), -3,y(5));
            path(35, 0,y(5), 1,y(6));
        }
    }
    if (pose.age > 2) {
        const arrow = pen(layer, pose.drawX, pose.drawY);
        arrow.path(34, 0,0, 20,0);
        arrow.poly(26, 17,-2, 21,0, 17,2, 18,0);
        arrow.path(gem.c, 17,-1, 20,0, 17,1);
        arrow.path(29, 17,-2, 21,0);
        arrow.poly(35, -1,-1, 1,-1, 3,0, 1,1, -1,1, 0,0);
    }
    jewel(pen(layer, pose.x, pose.y), 1, 0, gem);
}

function jewel(brush, x, y, gem) {
    brush.oval(30, x, y, 2);
    brush.oval(34, x, y - 1, 1);
    brush.oval(gem.c, x, y, 1);
    brush.dot(gem.h, x, y - 1);
}

function sword(brush, tier, gem) {
    const {poly, path, dot} = brush;
    const width = tier + 1;
    const shoulder = 13 - tier;
    poly(26, 4,-width, shoulder,-width, 16,0, shoulder,width, 4,width);
    poly(28, 5,-width, shoulder,-width, 16,0, 5,0);
    path(29, 5,-width, shoulder,-width, 16,0);
    path(27, 5,width, shoulder,width, 15,1);
    path(gem.c, 5,0, 11,0);
    path(gem.h, 7,0, 9,0);
    for (const dir of [-1, 1]) {
        const tip = (4 + tier) * dir;
        poly(31, 3,0, 3,tip, 6,tip, 5,2*dir, 7,0);
        path(34, 4,tip, 4,2*dir, 6,0);
        path(15, 5,tip, 5,tip-dir);
        dot(17, 4,tip);
    }
    jewel(brush, 4, 0, gem);
}

function mace(brush, tier, gem) {
    const {poly, path, box, oval} = brush;
    if (tier < 2) {
        oval(25, 12, 0, 4);
        oval(27, 12, -1, 3);
        for (const dir of [-1, 1]) {
            path(33, 9,2*dir, 10,4*dir, 14,4*dir, 15,2*dir);
            path(28, 9,0, 10,3*dir, 13,3*dir);
            if (tier === 1) {
                poly(27, 10,3*dir, 12,6*dir, 14,3*dir);
                path(29, 10,3*dir, 12,6*dir);
            }
        }
    } else {
        box(25, 9, -4, 7, 9);
        box(26, 10, -4, 4, 9);
        for (const dir of [-1, 1]) {
            path(33, 8,4*dir, 16,4*dir);
            path(34, 8,5*dir, 16,5*dir);
            path(17, 9,5*dir, 12,5*dir);
            path(gem.c, 12,dir, 12,3*dir);
        }
    }
    jewel(brush, 12, 0, gem);
}

function spear(brush, tier, gem) {
    const {poly, path} = brush;
    if (tier === 2) {
        poly(26, 8,-2, 7,-4, 8,-6, 12,-5, 15,-3, 11,-3, 10,0);
        path(29, 8,-6, 12,-5, 15,-3);
        path(34, 8,-2, 8,-4, 10,-4);
    }
    const span = tier ? 3 : 2;
    poly(26, 8,0, 11,-span, 17,0, 11,span);
    poly(28, 9,0, 11,-span, 17,0);
    path(29, 11,-span, 17,0);
    path(gem.c, 9,0, 14,0);
    path(gem.h, 10,0, 11,-1);
    path(34, 8,-2, 8,2);
    poly(7, 8,1, 7,4, 3,4, 1,6, 3,3);
    path(35, 8,1, 6,3, 3,3, 1,5);
}

function staff(brush, tier, gem) {
    const {path, poly, oval, dot} = brush;
    oval(31, 12, 0, 4);
    oval(34, 12, 0, 3);
    oval(18, 12, 0, 2);
    oval(gem.c, 12, 0, 1);
    dot(gem.h, 12, -1);
    for (const dir of [-1, 1]) {
        poly(33, 7,0, 7,4*dir, 11,5*dir, 9,3*dir, 9,0);
        path(17, 7,dir, 8,3*dir, 11,5*dir);
        if (tier >= 1) {
            path(34, 10,5*dir, 13,5*dir, 15,4*dir);
            dot(gem.c, 15, 4*dir);
        }
        if (tier === 2) {
            path(35, 9,3*dir, 10,6*dir, 12,7*dir);
            path(17, 10,5*dir, 12,7*dir);
        }
    }
}

const heads = {Sword:sword, Mace:mace, Spear:spear, Staff:staff};

function weapon(layer, pose) {
    if (pose.free) {
        return;
    }
    const tier = Number(pose.id.at(-1)) - (pose.gun ? 0 : 1);
    const gem = jewels[tier];
    if (pose.gun) {
        return firearm(layer, pose, tier, gem);
    }
    if (pose.bow) {
        return bow(layer, pose, tier, gem);
    }
    const brush = pen(layer, pose.x, pose.y, pose.angle);
    const family = pose.id.slice(0, -1);
    const start = family === 'Sword' ? -4 : -7;
    const end = family === 'Sword' ? 4 : 9;
    brush.path(30, start,0, end,0);
    brush.path(33, start,-1, end,-1);
    brush.oval(31, start, 0, 1);
    brush.dot(34, start, -1);
    brush.dot(gem.c, start, 0);
    brush.path(34, 3,-1, 3,1);
    heads[family](brush, tier, gem);
}

// 칼끝의 현재 위치에서 호를 역으로 그린다. 타격 순간(f10)에는 넓게 펴고 회수할 때 꼬리부터 지운다.
weapon.trail = function trail(layer, pose) {
    if (!pose.swing || !pose.id.startsWith('Sword') || pose.f < 7 || pose.f > 16) {
        return;
    }
    const frame = pose.f - 7;
    const span = [22, 53, 79, 98, 97, 88, 72, 50, 29, 14][frame] * Math.PI / 180;
    const width = [2, 4, 6, 8, 7, 6, 5, 3, 2, 1][frame];
    const [x, y] = pen(layer, pose.x, pose.y, pose.angle).at(16, 0);
    const radius = Math.hypot(x - 31, y - 32);
    const angle = Math.atan2(y - 32, x - 31);
    const brush = pen(layer);
    function arc(color, inset, length = 1) {
        const points = [];
        const steps = Math.ceil(span * length * radius);
        for (let i = 0; i <= steps; i++) {
            const t = i / steps;
            const a = angle - span * length * t;
            const r = radius + 1 - inset * (1 - t) ** 1.35;
            points.push(31 + r * Math.cos(a), 32 + r * Math.sin(a));
        }
        brush.path(color, ...points);
    }
    const shades = [23, 22, 22, 27, 26];
    for (let i = width; i >= 0; i--) {
        arc(shades[Math.round(4 * i / width)], i);
    }
    if (width >= 4) {
        arc(29, 1, .6);
        arc(22, width + 1, .36);
    }
    if (width >= 6) {
        // 안쪽으로 갈라지는 잔광은 뿌리만 본체에 닿게 한다.
        const points = [];
        for (let i = 0; i <= 12; i++) {
            const a = angle - .12 - i * .043;
            const r = radius - width + 1 + i * .12;
            points.push(31 + r * Math.cos(a), 32 + r * Math.sin(a));
        }
        brush.path(22, ...points);
        brush.path(23, ...points.slice(0, 8));
        const a = angle - .45;
        const sx = Math.round(31 + (radius + 1) * Math.cos(a));
        const sy = Math.round(32 + (radius + 1) * Math.sin(a));
        brush.path(23, sx - 2,sy, sx + 2,sy);
        brush.path(29, sx,sy - 2, sx,sy + 2);
    }
};

module.exports = weapon;
