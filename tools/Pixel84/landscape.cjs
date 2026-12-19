// ART–1219. 각 모듈은 8px 격자에 먼저 배치한다. 합성 이미지는 검수에만 쓴다.
'use strict';

const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const sharp = require('sharp');
const {colors} = require('./palette.json');

const repo = path.resolve(__dirname, '../..');
const output = path.join(repo, 'UnityProject/Assets/Subcom/Resources/Pixel84/Fields');
const review = path.join(repo, 'artifacts/pixel84');
const size = 8;
const cols = 30;
const rows = 12;
const atlasCols = 16;
const channels = 3;
const palette = colors.map(hex => Buffer.from(hex.slice(1), 'hex'));

// 색 0은 조립 중 아래 타일을 남기는 마스크다. 내보낼 때는 불투명한 색만 허용한다.
function motif(w, h, paint) {
    const width = w * size;
    const height = h * size;
    const cells = Array.from({length:w*h}, () => Buffer.alloc(size * size));

    function dot(x, y, color) {
        if (x >= 0 && y >= 0 && x < width && y < height) {
            cells[(y >> 3)*w + (x >> 3)][(y & 7)*size + (x & 7)] = color;
        }
    }
    function rect(x, y, dx, dy, color) {
        for (let j = y; j < y + dy; j++) {
            for (let i = x; i < x + dx; i++) {
                dot(i, j, color);
            }
        }
    }
    function oval(x, y, rx, ry, color) {
        for (let j = -ry; j <= ry; j++) {
            const r = Math.floor(rx * Math.sqrt(1 - j*j / (ry*ry)));
            rect(x-r, y+j, r*2+1, 1, color);
        }
    }
    function line(color, ...vertices) {
        for (let i = 2; i < vertices.length; i += 2) {
            const [x, y, endX, endY] = vertices.slice(i-2, i+2);
            const steps = Math.max(Math.abs(endX-x), Math.abs(endY-y), 1);
            for (let j = 0; j <= steps; j++) {
                dot(Math.round(x+(endX-x)*j/steps), Math.round(y+(endY-y)*j/steps), color);
            }
        }
    }
    function poly(color, ...vertices) {
        for (let y = 0; y < height; y++) {
            const xs = [];
            let p = vertices.length-2;
            for (let i = 0; i < vertices.length; i += 2) {
                const y1 = vertices[p+1];
                const y2 = vertices[i+1];
                if ((y1 > y) !== (y2 > y)) {
                    xs.push(vertices[p] + (vertices[i]-vertices[p]) * (y-y1) / (y2-y1));
                }
                p = i;
            }
            xs.sort((a,b) => a-b);
            for (let i = 0; i < xs.length; i += 2) {
                const x = Math.round(xs[i]);
                rect(x, y, Math.round(xs[i+1])-x, 1, color);
            }
        }
    }
    paint({dot, rect, oval, line, poly});
    return {w, h, cells};
}

function field() {
    const tiles = new Array(cols*rows);
    const painted = new Map();

    function place(tx, ty, module) {
        for (let i = 0; i < module.cells.length; i++) {
            const x = tx + i % module.w;
            const y = ty + Math.floor(i / module.w);
            if (x < 0 || x >= cols || y < 0 || y >= rows) {
                continue;
            }
            const index = y*cols + x;
            const cell = module.cells[i];
            const combined = Buffer.from(tiles[index] || Buffer.alloc(size * size));
            for (let j = 0; j < cell.length; j++) {
                if (cell[j]) {
                    combined[j] = cell[j];
                }
            }
            const key = combined.toString('hex');
            if (!painted.has(key)) {
                painted.set(key, combined);
            }
            tiles[index] = painted.get(key);
        }
    }
    function repeat(y, module, from = 0, to = cols) {
        for (let x = from; x < to; x += module.w) {
            place(x, y, module);
        }
    }
    function finish() {
        const unique = [...new Set(tiles)];
        const ids = new Map(unique.map((cell, i) => [cell, i]));
        return {unique, map:{cols, rows, size, tiles:tiles.map(cell => ids.get(cell)), footY:65, edgeY:86}};
    }
    return {place, repeat, finish};
}

function sky(board, bands) {
    bands.forEach((color, row) => {
        board.repeat(row, motif(1,1, ({rect}) => rect(0,0,8,8,color)));
    });
}

function clouds(high, low) {
    return motif(7,2, ({rect, oval}) => {
        oval(20,9,9,6,high);
        oval(29,10,7,4,high);
        oval(10,12,6,2,high);
        oval(37,12,5,2,high);
        rect(1,13,47,2,high);
        rect(4,15,34,1,low);
        rect(25,13,19,2,low);
        rect(33,11,6,2,low);
        rect(50,14,4,1,high);
        rect(16,2,6,1,high);
        rect(14,3,4,1,high);
    });
}

function haze(ink) {
    return motif(5,1, ({rect}) => {
        rect(1,4,17,1,ink);
        rect(11,3,17,2,ink);
        rect(16,2,7,1,ink);
        rect(24,4,10,1,ink);
        rect(37,4,2,1,ink);
    });
}

function ridge(light, shade) {
    return motif(8,2, ({poly, line}) => {
        poly(light, 0,12, 8,9, 12,10, 21,4, 24,5, 30,2, 45,10, 51,8, 64,12, 64,16, 0,16);
        poly(shade, 15,12, 23,8, 26,10, 30,2, 45,10, 51,8, 64,12, 64,16, 0,16, 0,12);
        line(light, 44,12, 53,10, 61,12);
    });
}

function birds(ink) {
    return motif(3,1, ({line}) => {
        line(ink, 1,4, 3,5, 4,6, 6,4, 8,4);
        line(ink, 12,1, 14,2, 16,1);
        line(ink, 19,5, 20,6, 22,5);
    });
}

// 앞뒤가 호환되는 판석과 판자. 53~85행은 저대비의 상면으로 남긴다.
function platform(board, paint, kind) {
    const {repeat, place} = board;
    const [base, light, dark, rim, side, deep] = paint;
    const wood = kind === 'wood';
    const turf = kind === 'turf';
    const brick = kind === 'brick';

    const rear = motif(4,1, ({rect, dot}) => {
        rect(0,2,32,2,rim);
        rect(0,4,32,4,base);
        rect(1,4,29,1,light);
        rect(4,3,16,1,dark);
        dot(23,3,dark);
        rect(28,6,4,1,light);
        if (turf) {
            rect(0,2,16,2,dark);
            rect(4,1,3,3,rim);
            rect(7,0,1,4,rim);
            rect(10,1,2,3,rim);
        }
    });
    repeat(6,rear);

    function surface(type) {
        return motif(3,1, ({rect,dot}) => {
            rect(0,0,24,8,base);
            if (wood) {
                rect(0,0,24,1,dark);
                rect(1,1,12,1,light);
                if (type === 1) {
                    rect(19,0,1,8,dark);
                    dot(17,3,dark);
                    dot(21,3,dark);
                }
            } else if (!turf && type !== 0) {
                const seam = type === 1 ? 3 : 15;
                rect(seam,0,1,2,dark);
                rect(seam,0,7,1,dark);
                rect(seam+1,1,3,1,light);
                rect(seam-2,0,2,1,dark);
            }
            if (type === 2) {
                rect(8,4,3,1,light);
                dot(12,4,light);
                if (turf) {
                    rect(17,4,5,1,light);
                    rect(18,3,2,2,light);
                    rect(4,2,2,1,dark);
                }
            } else if (type === 1) {
                rect(5,5,4,1,light);
                if (turf) {
                    rect(2,2,3,1,dark);
                    rect(4,1,2,1,dark);
                }
            }
        });
    }
    const surfaces = [0,1,2].map(surface);
    const courses = ['1200102021','2010200100','0102010002'];
    courses.forEach((course,y) => {
        [...course].forEach((id,x) => place(x*3,7+y,surfaces[id]));
    });

    function edge(variant) {
        return motif(3,2, ({rect,dot,poly,line}) => {
            rect(0,0,24,6,base);
            rect(0,6,24,10,deep);
            rect(0,6,24,2,rim);
            rect(1,5,22,1,light);
            rect(0,8,22,8,side);
            rect(0,8,24,1,deep);
            rect(4,2,variant ? 6 : 3,1,light);
            rect(16,3,2,1,dark);
            if (wood) {
                rect(0,0,24,1,dark);
                rect(0,10,24,2,rim);
                rect(0,14,24,2,76);
                rect(3,7,6,9,deep);
                rect(4,7,4,9,77);
                rect(4,7,1,9,78);
                dot(6,10,light);
            } else if (turf) {
                poly(rim, 0,6, 24,6, 24,9, 17,9, 16,13, 14,8, 10,9, 7,12, 4,9, 0,10);
                rect(12,6,8,2,dark);
                rect(6,4,3,2,dark);
                line(44, 2,11, 5,13, 5,15);
                rect(9,11,4,1,45);
                rect(19,12,2,2,46);
                dot(19,12,47);
            } else {
                rect(0,9,22,1,rim);
                rect(1,10,2,6,rim);
                rect(20,11,2,5,deep);
                if (brick || variant) {
                    rect(0,13,24,1,deep);
                    rect(11,13,1,3,deep);
                    rect(0,14,7,1,rim);
                    rect(21,14,3,2,side);
                } else {
                    line(rim, 8,10, 11,13, 14,10);
                    line(deep, 8,13, 11,16, 14,13);
                }
                if (variant) {
                    line(dark, 13,5, 12,3, 14,2);
                }
            }
        });
    }
    const ledges = [edge(false),edge(true)];
    for (let x = 0; x < 10; x++) {
        place(x*3,10,ledges[x%3 === 1 ? 1 : 0]);
    }
}

function islet(shadow, rock, grass, glint) {
    return motif(5,3, ({rect,poly,line,oval}) => {
        poly(shadow, 1,8, 38,8, 34,13, 30,14, 27,19, 24,18, 20,23, 15,18, 9,17, 8,14, 4,13);
        poly(rock, 3,9, 28,9, 24,13, 23,16, 19,19, 17,14, 15,17, 11,14, 10,11, 6,12);
        line(shadow, 12,11, 14,15, 17,11);
        line(shadow, 25,9, 23,13);
        oval(18,7,17,3,grass);
        oval(28,8,10,2,grass);
        rect(5,6,19,1,glint);
        rect(7,5,8,1,glint);
        rect(6,8,3,4,grass);
        rect(29,9,2,6,grass);
        rect(33,8,1,4,grass);
        oval(29,5,4,3,grass);
        oval(34,6,3,2,grass);
        rect(26,4,4,1,glint);
    });
}

function windmill() {
    return motif(5,4, ({rect, line, poly, dot}) => {
        poly(43, 13,30, 15,12, 24,12, 27,30);
        poly(41, 20,30, 20,12, 24,12, 27,30);
        rect(14,20,12,2,40);
        rect(17,25,3,5,40);
        rect(21,16,2,3,40);
        poly(40, 10,13, 19,4, 28,13);
        poly(42, 10,12, 19,4, 16,12);
        rect(11,12,17,2,39);
        rect(30,20,5,10,42);
        poly(40, 28,21, 32,16, 37,21);
        dot(32,24,39);
        const pivotX = 18;
        const pivotY = 13;
        for (let i = 0; i < 4; i++) {
            function turn(x,y) {
                for (let j = 0; j < i; j++) {
                    [x,y] = [-y,x];
                }
                return [pivotX+x,pivotY+y];
            }
            line(39,pivotX,pivotY,...turn(6,-12));
            poly(59,...turn(1,-4),...turn(5,-12),...turn(2,-13),...turn(-1,-5));
            line(41,...turn(0,-8),...turn(4,-7));
        }
        rect(17,12,3,3,39);
        dot(18,13,59);
    });
}

function skyField() {
    const b = field();
    sky(b,[80,81,81,82,82,83,83]);
    const puff = clouds(83,82);
    const streak = haze(82);
    b.place(1,0,puff);
    b.place(23,0,puff);
    b.place(8,0,streak);
    b.place(19,1,streak);
    b.place(6,2,puff);
    b.place(19,3,puff);
    b.place(-3,3,puff);
    b.place(26,2,puff);
    const far = islet(80,81,49,50);
    b.place(5,2,far);
    b.place(23,1,far);
    b.place(12,3,islet(39,40,48,50));
    b.place(12,0,windmill());
    b.place(18,1,birds(80));
    b.place(2,1,birds(80));
    const bank = clouds(83,82);
    for (const x of [-2,3,8,16,21,27]) {
        b.place(x,4,bank);
    }
    platform(b,[41,42,40,39,38,37],'stone');
    return b.finish();
}

function ship() {
    return motif(5,4, ({rect,poly,line}) => {
        poly(79, 1,25, 10,26, 31,26, 38,23, 33,30, 8,30);
        rect(9,27,24,1,80);
        rect(18,3,1,24,79);
        rect(28,10,1,16,79);
        line(79, 3,25, 18,5, 36,24);
        poly(59, 17,5, 17,23, 5,23, 9,15);
        poly(43, 16,6, 10,21, 5,23, 9,15);
        poly(83, 20,7, 26,14, 27,23, 20,23);
        poly(43, 30,13, 37,22, 30,22);
        rect(9,17,8,2,66);
        rect(13,11,4,2,66);
        poly(65, 18,2, 26,3, 18,5);
        rect(21,24,5,2,79);
        rect(7,30,28,1,82);
        rect(11,31,13,1,80);
    });
}

function beacon() {
    return motif(4,4, ({rect,poly,oval,line}) => {
        poly(79, 0,30, 7,24, 19,22, 25,27, 32,29, 32,31, 0,31);
        oval(14,24,10,2,48);
        poly(43, 9,24, 11,7, 16,7, 18,24);
        poly(41, 14,24, 14,7, 16,7, 18,24);
        rect(10,12,7,4,65);
        rect(8,7,11,2,79);
        rect(10,4,7,3,80);
        rect(11,4,4,3,59);
        poly(79, 8,4, 13,0, 19,4);
        rect(12,20,2,4,79);
        rect(18,20,6,4,43);
        poly(65, 17,21, 21,17, 26,21);
        line(81, 4,28, 13,26, 20,26);
    });
}

function waterField() {
    const b = field();
    sky(b,[80,81,81,82,82,80,80]);
    const puff = clouds(83,82);
    b.place(-1,0,puff);
    b.place(8,1,puff);
    b.place(21,0,puff);
    b.place(7,1,haze(82));
    b.place(15,0,haze(82));
    b.place(24,2,haze(83));
    b.place(7,0,birds(79));
    b.place(19,2,birds(80));
    const distant = ridge(81,80);
    b.place(-3,3,distant);
    b.place(3,3,distant);
    b.place(17,3,distant);
    b.place(24,3,distant);
    const waves = motif(6,1, ({rect}) => {
        rect(0,0,48,1,81);
        rect(0,2,13,1,82);
        rect(14,2,7,1,81);
        rect(7,5,9,1,81);
        rect(31,4,5,1,82);
        rect(37,4,2,1,82);
        rect(21,7,8,1,81);
    });
    b.repeat(5,waves);
    b.place(2,1,beacon());
    b.place(13,2,ship());
    b.place(24,3,motif(3,2,({poly,rect}) => {
        poly(83, 12,1, 12,12, 4,12);
        poly(43, 14,4, 14,12, 19,12);
        rect(13,2,1,11,80);
        poly(79, 2,12, 21,12, 18,15, 5,15);
    }));
    const posts = motif(1,2,({rect}) => {
        rect(0,3,7,13,39);
        rect(1,3,2,12,40);
        rect(0,3,7,2,42);
        rect(0,7,7,2,41);
        rect(0,9,7,1,38);
    });
    for (const x of [0,5,24,29]) {
        b.place(x,5,posts);
    }
    platform(b,[40,41,39,38,37,36],'wood');
    return b.finish();
}

function basalt() {
    return motif(4,3, ({rect,poly}) => {
        for (const [x,y,w] of [[0,12,7],[5,5,9],[12,1,8],[17,6,6],[22,11,7],[26,17,6]]) {
            poly(62, x,y+2, x+w,y, x+w,24, x,24);
            rect(x,y+2,2,22-y,63);
            rect(x+w-1,y+1,1,23-y,62);
            poly(64, x,y+2, x+w-3,y, x+w,y+1, x+3,y+3);
        }
    });
}

function volcano() {
    return motif(10,4, ({rect,poly,line}) => {
        poly(64, 0,30, 17,23, 23,18, 28,16, 34,5, 46,5, 51,15, 63,25, 80,31, 80,32, 0,32);
        poly(63, 10,30, 27,18, 30,21, 35,11, 41,6, 46,5, 51,15, 63,25, 80,31, 80,32, 0,32);
        poly(64, 37,22, 44,7, 46,8, 52,21, 42,12);
        poly(64, 30,30, 41,18, 43,20, 57,29, 44,24);
        line(66, 18,25, 31,17, 31,15, 36,7, 43,6, 49,14, 53,17, 55,21, 68,29);
        line(65, 23,24, 32,17, 36,10, 37,8, 39,10, 36,17, 37,19, 31,24);
        line(66, 36,17, 39,10, 38,5);
        rect(34,5,12,2,67);
        rect(32,7,6,1,66);
        rect(42,7,5,1,66);
    });
}

function fireField() {
    const b = field();
    sky(b,[63,64,65,66,66,64,63]);
    b.place(4,0,motif(6,5,({oval,rect}) => {
        oval(22,23,14,14,66);
        oval(22,23,11,11,67);
        rect(0,27,19,1,65);
        rect(10,30,24,1,65);
        rect(0,31,38,6,66);
    }));
    const streak = haze(65);
    b.place(1,1,streak);
    b.place(8,1,streak);
    b.place(23,1,streak);
    b.place(22,2,haze(66));
    b.repeat(4,ridge(65,64));
    b.place(12,2,volcano());
    b.place(16,0,motif(8,3,({oval,rect}) => {
        oval(8,15,3,4,63);
        oval(12,11,6,4,63);
        oval(18,7,8,5,62);
        oval(26,5,9,4,62);
        oval(33,4,8,2,62);
        rect(10,8,20,3,62);
        oval(20,6,5,2,63);
        rect(27,8,12,1,62);
        rect(7,16,2,4,64);
        rect(4,15,2,1,67);
        rect(13,17,1,2,67);
        rect(1,18,1,2,67);
    }));
    const rocks = basalt();
    b.place(-1,3,rocks);
    b.place(3,4,rocks);
    b.place(23,4,rocks);
    b.place(27,3,rocks);
    const glow = motif(6,1,({rect}) => {
        rect(0,4,48,1,65);
        rect(2,4,18,1,66);
        rect(8,6,24,1,64);
        rect(36,2,7,1,65);
        rect(13,1,4,1,64);
    });
    b.repeat(5,glow,6,24);
    platform(b,[63,64,62,61,61,60],'brick');
    return b.finish();
}

function arcades(light, wall, shade) {
    return motif(3,3, ({rect,poly,line}) => {
        poly(wall, 0,0, 24,0, 24,24, 20,24, 20,11, 18,8, 14,6, 10,6, 6,8, 4,11, 4,24, 0,24);
        line(light, 4,10, 6,7, 10,5, 14,5, 18,7, 20,10);
        rect(0,0,24,1,light);
        rect(0,2,24,1,shade);
        rect(0,11,5,2,light);
        rect(19,11,5,2,light);
        rect(20,13,2,11,light);
        rect(20,13,4,1,shade);
        rect(0,13,4,1,shade);
        rect(3,14,1,10,shade);
    });
}

function spire() {
    return motif(5,6, ({oval,poly,line,rect}) => {
        poly(71, 8,48, 10,34, 15,15, 23,15, 28,34, 31,48);
        poly(72, 8,48, 10,34, 15,15, 20,15, 15,37, 14,48);
        for (let y = 17; y < 42; y += 8) {
            const step = (y-17)/4;
            for (let x = 15-step; x < 24+step; x += 4) {
                rect(x,y,2,4,70);
            }
            const left = 11-step;
            const right = 26+step;
            poly(73, left,y+5, right,y-2, right,y+1, left,y+8);
            line(75,left,y+5,right,y-2);
            line(70,left,y+8,right,y+1);
        }
        rect(11,13,16,2,71);
        rect(14,9,10,4,71);
        rect(16,10,2,3,59);
        rect(20,10,2,3,59);
        poly(70, 11,10, 19,4, 27,10);
        line(74, 11,9, 19,4);
        rect(18,1,2,5,72);
        oval(19,3,2,2,59);
        rect(12,14,14,1,74);
    });
}

function lightningField() {
    const b = field();
    sky(b,[70,71,72,73,74,73,73]);
    b.place(11,0,motif(8,5,({oval}) => {
        oval(32,19,18,18,72);
        oval(32,19,15,15,73);
        oval(32,19,12,12,74);
    }));
    const bank = clouds(71,70);
    b.place(-2,0,bank);
    b.place(5,0,bank);
    b.place(19,0,bank);
    b.place(25,0,bank);
    b.place(2,1,clouds(72,71));
    b.place(21,1,clouds(72,71));
    b.place(5,1,motif(5,4,({line}) => {
        line(74, 18,4, 13,11, 17,14, 5,21, 10,22, 1,30);
        line(74, 15,15, 23,19, 25,22);
    }));
    b.repeat(4,ridge(73,72));
    const arch = arcades(73,72,71);
    b.repeat(4,arch,0,12);
    b.repeat(4,arch,18,30);
    b.place(11,4,motif(8,2,({line,poly}) => {
        poly(72, 0,4, 19,4, 23,1, 42,1, 46,4, 64,4, 64,16, 0,16);
        line(73,0,4, 18,4, 24,1, 41,1, 46,4, 64,4);
        line(71,0,6, 18,6, 24,3, 41,3, 46,6, 64,6);
    }));
    b.place(13,0,spire());
    const column = motif(2,4,({rect,poly}) => {
        rect(3,8,10,24,71);
        rect(4,8,3,24,72);
        rect(10,8,1,24,70);
        rect(1,6,14,4,70);
        rect(1,6,14,1,73);
        poly(72, 2,6, 4,1, 11,3, 14,6);
        rect(2,26,12,2,72);
        rect(1,28,14,4,71);
    });
    b.place(0,2,column);
    b.place(28,2,column);
    platform(b,[72,73,71,70,69,68],'stone');
    return b.finish();
}

function grove() {
    return motif(5,2,({oval,rect}) => {
        for (const [x,y] of [[3,12],[12,9],[19,5],[27,9],[34,12]]) {
            oval(x,y+5,7,7,55);
            oval(x,y+3,6,5,56);
            rect(x-3,y-2,4,1,57);
        }
        rect(0,14,40,2,55);
        rect(16,12,2,3,55);
        rect(12,13,4,2,55);
    });
}

function oldTree() {
    return motif(8,5,({rect,poly,oval,line}) => {
        poly(54, 18,39, 27,33, 31,24, 23,21, 16,14, 26,19, 30,19, 27,9, 35,17, 42,12,
            35,23, 49,17, 43,25, 36,26, 35,32, 47,39);
        line(55, 21,38, 31,31, 33,19, 30,15);
        line(56, 35,27, 42,24, 46,20);
        for (const [x,y,r] of [[12,17,11],[23,11,13],[35,10,14],[50,16,10],[43,14,9]]) {
            oval(x,y,r,6,55);
            oval(x-1,y-2,r-1,5,56);
            oval(x-4,y-5,5,2,57);
            rect(x-r+3,y-4,6,2,57);
            rect(x+3,y-2,4,1,57);
            rect(x-1,y,3,1,57);
        }
        for (const [x,y,h] of [[5,19,5],[9,21,6],[12,20,4],[22,15,4],[47,17,5],[53,20,7],[55,20,4]]) {
            rect(x,y,1,h,55);
        }
        oval(33,38,23,3,55);
        oval(18,37,8,2,56);
    });
}

function earthField() {
    const b = field();
    sky(b,[48,49,50,51,50,49,48]);
    const puff = clouds(51,50);
    b.place(0,0,puff);
    b.place(7,1,puff);
    b.place(20,0,puff);
    b.place(24,1,puff);
    b.place(7,0,birds(48));
    b.repeat(3,ridge(49,48));
    const arches = arcades(58,57,56);
    b.repeat(3,arches,0,12);
    b.repeat(3,arches,18,30);
    b.place(11,3,motif(8,3,({rect,poly,line}) => {
        poly(55, 0,13, 8,13, 23,11, 37,11, 53,13, 64,13, 64,24, 0,24);
        poly(54, 10,20, 23,14, 31,16, 37,14, 47,16, 55,15, 64,19, 64,24, 10,24);
        rect(0,14,64,2,56);
        rect(7,17,5,6,56);
        rect(51,17,6,6,56);
        line(55,21,21, 26,17, 35,17, 43,21);
    }));
    b.place(11,0,oldTree());
    const brush = grove();
    for (const x of [-1,25]) {
        b.place(x,4,brush);
    }
    for (const x of [2,7,12,17,22]) {
        b.place(x,5,brush);
    }
    platform(b,[56,57,55,54,53,52],'turf');
    return b.finish();
}

function writeMeta(file, body) {
    if (fs.existsSync(file+'.meta')) {
        return;
    }
    const guid = crypto.randomUUID().replaceAll('-', '');
    fs.writeFileSync(file+'.meta', 'fileFormatVersion: 2\nguid: '+guid+'\n'+body+'\n');
}

const importer = `TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 1
  streamingMipmaps: 0
  textureFormat: 3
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
  alphaUsage: 0
  alphaIsTransparency: 0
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
  userData:
  assetBundleName:
  assetBundleVariant:`;

function assemble(unique, layout, width, height) {
    const raw = Buffer.alloc(width*height*channels);
    for (let i = 0; i < layout.length; i++) {
        const tile = unique[layout[i]];
        const x = (i % (width/size))*size;
        const y = Math.floor(i/(width/size))*size;
        for (let p = 0; p < size*size; p++) {
            const color = tile[p];
            if (color < 36 || color > 83) {
                throw Error('배경 팔레트 범위 이탈 '+color);
            }
            const pixel = (y + Math.floor(p/size))*width + x + (p % size);
            palette[color].copy(raw, pixel*channels);
        }
    }
    return raw;
}

async function exportFields() {
    fs.mkdirSync(output,{recursive:true});
    fs.mkdirSync(review,{recursive:true});
    writeMeta(output,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:');
    const fields = {Sky:skyField, Water:waterField, Fire:fireField, Lightning:lightningField, Earth:earthField};
    const previews = [];
    const used = new Set();
    for (const [name,build] of Object.entries(fields)) {
        const {unique,map} = build();
        for (const tile of unique) for (const color of tile) used.add(color);
        const width = atlasCols*size;
        const height = Math.ceil(unique.length/atlasCols)*size;
        const ids = Array.from({length:height/size*atlasCols}, (_,i) => i < unique.length ? i : 0);
        const rgb = assemble(unique, ids, width, height);
        const png = path.join(output, name+'.png');
        const json = path.join(output, name+'.json');
        await sharp(rgb,{raw:{width,height,channels}}).png({compressionLevel:9}).toFile(png);
        fs.writeFileSync(json, JSON.stringify(map)+'\n');
        writeMeta(png,importer);
        writeMeta(json,'TextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:');
        previews.push(assemble(unique,map.tiles,cols*size,rows*size));
        console.log(name, unique.length, 'tiles,', width+'x'+height);
    }
    if (used.size!==48) throw Error('배경 48색 누락 · '+used.size);
    const w = cols*size;
    const h = rows*size*previews.length;
    await sharp(Buffer.concat(previews),{raw:{width:w,height:h,channels}})
        .resize(w*3,h*3,{kernel:'nearest'}).png().toFile(path.join(review,'fields.png'));
}

exportFields().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
