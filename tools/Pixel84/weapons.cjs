// 전신의 주먹 좌표와 무기의 회전 중심은 같은 128칸 정수 좌표를 쓴다.
'use strict';

const {pen} = require('./ink.cjs');
const grip = (layer, pose) => pen(layer, pose.x, pose.y, pose.angle);
const metal = [
    {edge:28, light:29, body:26, shade:24},
    {edge:34, light:17, body:33, shade:31},
    {edge:16, light:11, body:14, shade:12}
];

function jewel(brush, x, y, r, trim) {
    const {oval, path, dot} = brush;
    oval(1, x,y, r + 2);
    oval(trim.body, x,y, r + 1);
    path(trim.light, x-r-1,y, x-r,y-1, x-1,y-r, x+1,y-r, x+r,y-1);
    oval(18, x,y, r);
    oval(20, x,y, r - 1);
    path(22, x-r+1,y, x,y-r+1, x+r-1,y);
    path(21, x,y, x+1,y+1);
    dot(23, x-1,y-1);
    dot(29, x,y-1);
}

// 포구 기준점은 전투 중 발사 섬광의 기준점과 맞춘다.
const muzzles = [30, 32, 26, 22, 30, 34, 38];

function stock({poly, path}, kind, trim) {
    if (kind === 3) {
        return;
    }
    if (kind === 2) {
        path(25, -2,-6, -13,-5, -13,1, -3,-2);
        path(28, -2,-7, -14,-6, -14,1);
        path(33, -13,-4, -13,0);
        return;
    }
    poly(30, -2,-7, -13,-8, -14,0, -10,0, -7,-3, 0,-1);
    poly(32, -2,-7, -12,-7, -12,-1, -7,-4, -1,-3);
    path(33, -11,-6, -4,-6, -1,-5);
    path(34, -13,-7, -4,-7);
    path(trim.shade, -14,-8, -14,0);
    path(trim.edge, -13,-8, -13,-1);
    path(30, -9,-6, -7,-4, -5,-5);
}

function scope({poly, box, path}, kind, trim) {
    const end = kind === 6 ? 18 : 12;
    if (kind === 5) {
        poly(25, 1,-8, 3,-12, 11,-12, 10,-8);
        path(28, 1,-9, 3,-12, 11,-12);
        path(1, 4,-10, 9,-10);
        return;
    }
    box(24, 4,-11, end-6,4);
    box(25, 1,-14, end,5);
    path(27, 2,-13, end,-13);
    path(28, 3,-14, end,-14);
    path(33, 2,-14, 2,-10);
    poly(24, end-5,-14, end-3,-16, end,-16, end,-9, end-3,-9, end-5,-11);
    path(trim.body, end-3,-15, end-3,-10);
    path(trim.light, end-3,-15, end,-15);
    path(20, end,-14, end,-10);
    path(22, end,-14, end,-12);
}

function magazine({poly, path}, kind, trim) {
    if (kind === 0 || kind === 1) {
        poly(30, 10,-2, 23,-2, 21,3, 11,3);
        path(33, 11,-1, 21,-1);
        for (let x = 12; x <= 21; x += 3) {
            path(trim.edge, x,0, x-1,2);
        }
    } else if (kind === 2 || kind === 4 || kind === 5) {
        const foot = kind === 4 ? 6 : 9;
        const slant = kind === 5 ? 4 : 1;
        poly(1, 7,-3, 14,-3, 14+slant,foot, 9+slant,foot+1);
        poly(25, 8,-2, 13,-2, 13+slant,foot-1, 10+slant,foot);
        path(27, 9,0, 10+slant,foot-2);
        path(trim.body, 9+slant,foot, 14+slant,foot-1);
        path(trim.light, 9+slant,foot, 11+slant,foot);
    }
}

function firearm(brush, pose, tier, trim) {
    const {box, poly, path, dot} = brush;
    const kind = Number(pose.id[1]);
    const end = muzzles[kind];
    const twin = kind === 0;
    const muzzle = twin ? 1 : -2;
    stock(brush, kind, trim);
    if (kind >= 4) {
        scope(brush, kind, trim);
    }
    box(24, 5,-7, end-4,muzzle+8);
    box(26, 6,-7, end-6,3);
    path(28, 8,-7, end-2,-7);
    path(29, 11,-7, 15,-7);
    path(27, 10,-3, end-3,-3);
    if (twin) {
        path(1, 9,-4, end,-4);
        path(26, 9,-2, end,-2);
        path(1, 9,1, end,1);
        box(33, 20,-7, 2,9);
        path(17, 20,-7, 20,-5);
    }
    magazine(brush, kind, trim);
    poly(30, -2,-3, 4,-2, 2,6, -3,6);
    path(33, -1,0, -2,5);
    poly(24, -4,-8, 2,-10, 10,-8, 12,-4, 8,0, -2,0);
    poly(trim.body, -3,-7, 2,-9, 9,-8, 11,-5, 8,-2, 0,-1);
    path(trim.light, -3,-7, 2,-9, 8,-8);
    path(trim.shade, 0,-1, 8,-2, 11,-5);
    if (kind === 3) {
        box(26, 6,-8, 13,5);
        path(28, 6,-8, 18,-8);
        path(29, 7,-8, 11,-8);
        path(33, 7,-3, 16,-3, 19,-5);
        path(31, 2,2, 7,2, 8,-1);
        path(34, 17,-10, 17,-8);
    }
    jewel(brush, 5,-5, 2, metal[1]);
    if (tier > 0) {
        poly(trim.shade, 9,-8, end-5,-8, end-8,-4, 11,-4);
        path(trim.edge, 9,-8, end-5,-8);
        for (let x = 12; x <= end - 8; x += 4) {
            path(21, x,-6, x-1,-5);
            dot(23, x,-6);
        }
    }
    if (tier === 2) {
        poly(31, 8,-7, 13,-11, 17,-12, 15,-9, 21,-10, 16,-6, 11,-5);
        path(34, 9,-7, 13,-10, 17,-12, 14,-8, 20,-10);
        path(35, 11,-7, 16,-8, 18,-9);
        path(17, 10,-7, 14,-9);
    }
    box(24, end-4,-8, 5,muzzle+10);
    path(27, end-3,-8, end,-8);
    path(trim.body, end-3,-7, end-3,muzzle);
    path(trim.edge, end-2,-7, end-2,muzzle);
    path(trim.light, end-2,-7, end-2,-6);
    path(21, end,-6, end,muzzle-1);
    if (pose.age === 0) {
        path(17, end,-4, end+4,-4);
        path(29, end,-5, end+2,-4, end,-3);
    }
}

function bow(brush, layer, pose, tier, trim) {
    const {path, poly, line} = brush;
    pen(layer).path(11,pose.x-6,pose.y-24,pose.drawX,pose.drawY,pose.x-6,pose.y+24);
    for (const dir of [-1, 1]) {
        const y = n => n * dir;
        line(30, 1, 0,0, 4,y(8), 4,y(14), 1,y(18), -6,y(24));
        path(33, 1,0, 5,y(7), 5,y(14), 2,y(18), -5,y(24));
        path(17, 3,y(5), 6,y(8), 6,y(13), 3,y(18), -4,y(24));
        path(34, -3,y(21), -6,y(22), -6,y(24));
        poly(25, 0,y(4), 8,y(8), 6,y(15), 3,y(17), 1,y(11));
        path(28, 0,y(4), 8,y(8), 6,y(14));
        poly(20, 2,y(6), 6,y(9), 5,y(13), 3,y(11));
        path(22, 2,y(6), 6,y(9), 5,y(11));
        path(29, 3,y(7), 5,y(8));
        if (tier >= 1) {
            poly(31, 4,y(14), 10,y(10), 8,y(16), 1,y(20), -1,y(20));
            poly(trim.body, 4,y(15), 10,y(10), 7,y(16), 1,y(19));
            path(trim.light, 10,y(10), 7,y(16), 1,y(19));
            path(34, 4,y(15), 8,y(13));
        }
        if (tier === 2) {
            poly(25, 3,y(8), -5,y(8), -9,y(12), -3,y(11), -5,y(15), 4,y(12));
            path(28, 2,y(8), -5,y(8), -9,y(12));
            path(27, 0,y(10), -5,y(15), 2,y(12));
            path(35, 2,y(10), -3,y(10));
            path(17, 3,y(8), 1,y(11), -2,y(13));
        }
    }
    if (pose.age > 2) {
        const shaft = Math.max(0,pose.x-pose.drawX-27);
        const arrow = pen(layer,pose.drawX+shaft,pose.drawY);
        arrow.path(31,-shaft,1,0,1);
        arrow.path(34,-shaft,0,0,0);
        arrow.path(31, 0,1, 38,1);
        arrow.path(34, 0,0, 39,0);
        arrow.poly(26, 34,-4, 42,0, 34,4, 36,0);
        arrow.path(28, 34,-4, 42,0, 34,4);
        arrow.path(29, 34,-4, 42,0);
        arrow.path(22, 35,-1, 39,0, 35,1);
        const feathers = pen(layer,pose.drawX,pose.drawY);
        feathers.poly(7, -2,-3, 3,-3, 7,0, 3,3, -2,3, 0,0);
        feathers.path(35, -2,-3, 2,-3, 6,0, 2,2);
    }
    jewel(brush, 2,0, 2, trim);
}

function sword(brush, tier, trim) {
    const {poly, path} = brush;
    const width = 3 + tier * 2;
    const shoulder = 26 - tier * 2;
    poly(25, 8,-width, shoulder,-width, 32,0, shoulder,width, 8,width);
    poly(27, 10,0, 32,0, shoulder,width-1, 10,width-1);
    poly(28, 9,-width, shoulder,-width, 32,0, 9,0);
    poly(29, 12,-width, shoulder,-width, 32,0, shoulder-2,-2);
    path(29, 11,-width, shoulder,-width, 32,0);
    path(28, 12,width, shoulder,width, 31,1);
    poly(19, 10,0, 14,-2, 26,0, 14,2);
    path(21, 12,0, 16,-1, 24,0);
    path(23, 13,0, 18,0);
    for (const d of [-1, 1]) {
        const tip = (7 + 2 * tier) * d;
        poly(30, 5,0, 6,tip, 11,tip-d, 9,tip-4*d, 14,0);
        poly(trim.body, 6,0, 7,tip, 10,tip-d, 8,tip-4*d, 13,0);
        path(trim.light, 6,d, 7,tip, 10,tip-d);
        path(trim.edge, 10,tip-d, 9,tip-4*d, 13,d);
        if (tier === 2) {
            poly(31, 9,4*d, 17,6*d, 12,7*d, 8,5*d);
            path(17, 10,4*d, 17,6*d);
            path(35, 11,5*d, 14,6*d);
        }
    }
    jewel(brush, 8,0, 3, metal[1]);
}

function mace(brush, tier, trim) {
    const {poly, path, box, oval} = brush;
    if (tier < 2) {
        oval(24, 24,0, 8);
        oval(26, 24,-1, 7);
        oval(27, 23,-3, 4);
        for (const d of [-1, 1]) {
            poly(25, 16,0, 19,7*d, 27,8*d, 32,0, 27,5*d, 21,5*d);
            path(trim.edge, 16,0, 20,7*d, 27,7*d, 31,d);
            path(28, 18,0, 21,5*d, 26,5*d);
            if (tier === 1) {
                poly(26, 19,6*d, 24,12*d, 29,6*d);
                poly(28, 19,6*d, 24,12*d, 24,6*d);
                path(29, 19,6*d, 24,12*d);
            }
        }
    } else {
        box(24, 17,-8, 15,17);
        box(26, 19,-8, 8,17);
        box(27, 19,-7, 2,15);
        for (const d of [-1, 1]) {
            poly(31, 15,11*d, 17,7*d, 31,7*d, 33,11*d);
            path(33, 17,8*d, 31,8*d);
            path(34, 16,10*d, 32,10*d);
            path(17, 18,10*d, 24,10*d);
            path(35, 24,3*d, 24,7*d);
            path(34, 21,4*d, 24,7*d, 27,4*d);
        }
    }
    jewel(brush, 24,0, 3, metal[1]);
}

function spear(brush, tier, trim) {
    const {poly, path} = brush;
    if (tier === 2) {
        poly(25, 17,-2, 13,-7, 16,-13, 23,-12, 30,-6, 22,-7, 19,0);
        poly(27, 14,-7, 16,-13, 23,-12, 30,-6, 22,-9, 17,-10);
        path(29, 14,-7, 16,-13, 23,-12, 30,-6);
        path(34, 17,-3, 16,-8, 20,-8);
        path(35, 18,-4, 18,-6, 20,-7);
    }
    const span = tier ? 6 : 4;
    poly(26, 16,0, 22,-span, 34,0, 22,span);
    poly(28, 16,0, 22,-span, 34,0);
    path(29, 18,-2, 22,-span, 34,0);
    path(27, 22,span, 34,0);
    poly(19, 17,0, 22,-2, 29,0, 22,2);
    path(22, 19,0, 22,-1, 27,0);
    path(23, 20,0, 22,-1);
    poly(6, 16,2, 15,8, 6,8, 1,12, 6,5);
    poly(7, 16,2, 13,6, 6,7, 1,12, 6,5);
    path(35, 16,2, 12,5, 6,5, 2,10);
    path(8, 14,4, 10,5);
    path(trim.body, 15,-4, 15,4);
    path(trim.light, 16,-4, 16,4);
    jewel(brush, 16,0, 2, trim);
}

function staff(brush, tier, trim) {
    const {poly, path, oval} = brush;
    oval(31, 24,0, 8);
    oval(34, 24,0, 7);
    jewel(brush, 24,0, 5, metal[1]);
    path(22, 21,1, 24,3, 27,1);
    path(23, 21,-2, 23,-3);
    for (const d of [-1, 1]) {
        poly(31, 13,0, 14,7*d, 19,10*d, 23,9*d, 17,5*d, 18,0);
        poly(33, 14,d, 15,6*d, 19,9*d, 21,9*d, 17,5*d, 17,0);
        path(17, 14,d, 15,6*d, 19,9*d, 22,9*d);
        path(34, 17,2*d, 18,5*d, 21,7*d);
        if (tier >= 1) {
            poly(trim.shade, 19,9*d, 25,11*d, 32,6*d, 24,8*d);
            path(trim.light, 19,9*d, 25,11*d, 32,6*d);
            path(21, 26,9*d, 30,7*d);
        }
        if (tier === 2) {
            poly(31, 15,5*d, 18,12*d, 25,14*d, 21,10*d);
            path(35, 16,6*d, 19,11*d, 24,13*d);
            path(17, 16,8*d, 18,12*d, 25,14*d);
        }
    }
    jewel(brush, 14,0, 2, trim);
}

const heads = {Sword:sword, Mace:mace, Spear:spear, Staff:staff};

function weapon(layer, pose) {
    if (pose.free) {
        return;
    }
    const brush = grip(layer, pose);
    const tier = Number(pose.id.at(-1)) - (pose.gun ? 0 : 1);
    const trim = metal[tier];
    if (pose.gun) {
        return firearm(brush, pose, tier, trim);
    }
    if (pose.bow) {
        return bow(brush, layer, pose, tier, trim);
    }
    const family = pose.id.slice(0, -1);
    const start = family === 'Sword' ? -8 : -14;
    const end = family === 'Sword' ? 8 : 18;
    brush.box(30, start,-2, end-start+1,4);
    brush.path(32, start,0, end,0);
    brush.path(34, start,-1, end,-1);
    for (let x = start + 3; x < end; x += 5) {
        brush.path(31, x,-1, x-2,1);
    }
    brush.path(trim.light, 5,-2, 5,1);
    jewel(brush, start,0, 2, trim);
    heads[family](brush, tier, trim);
}

// 손목이 지나가는 동안 칼끝에서부터 호를 펴고 회수할 때는 꼬리부터 줄인다.
weapon.trail = function trail(layer, pose) {
    if (!pose.swing || !pose.id.startsWith('Sword') || pose.f < 7 || pose.f > 16) {
        return;
    }
    const frame = pose.f - 7;
    const span = [22, 55, 82, 102, 97, 88, 72, 50, 29, 14][frame] * Math.PI / 180;
    const width = [4, 8, 13, 17, 15, 12, 9, 6, 4, 2][frame];
    const [x, y] = grip(layer, pose).at(32, 0);
    const radius = Math.hypot(x - 63, y - 65);
    const angle = Math.atan2(y - 65, x - 63);
    const brush = pen(layer);
    function curve(inset, duration = 1, start = 0) {
        const points = [];
        const steps = Math.ceil(span * duration * radius);
        for (let i = 0; i <= steps; i++) {
            const t = i / steps;
            const a = angle - span * (start + duration * t);
            const r = radius + 2 - inset * (1 - t) ** 1.65;
            points.push([63 + r * Math.cos(a), 65 + r * Math.sin(a)]);
        }
        return points;
    }
    const outside = curve(0);
    for (const [shade, fraction] of [[26,1], [27,.82], [22,.59], [23,.34]]) {
        brush.poly(shade, ...outside.flat(), ...curve(width * fraction).reverse().flat());
    }
    brush.path(29, ...curve(1,.78).flat());
    if (width >= 8) {
        brush.path(22, ...curve(width + 1,.44).flat());
        brush.path(23, ...curve(width + 3,.39).flat());
    }
    if (width >= 12) {
        const [u,v] = outside[Math.round(outside.length * .31)];
        brush.path(23, u-3,v, u+3,v);
        brush.path(29, u,v-4, u,v+4);
        brush.oval(29, u,v, 1);
    }
};

module.exports = weapon;
