// RR–ART–1219 §3. 원본은 48칸 격자, 모든 아이콘의 기준점은 정중앙이다.
(function () {
    "use strict";

    const icons = {};
    const ink = "10132b";
    const white = "fffef0";
    const grid = 48;
    let pixels;

    function put(x, y, color) {
        if (x >= 0 && x < grid && y >= 0 && y < grid) {
            pixels[y * grid + x] = color;
        }
    }

    function box(color, x, y, width, height) {
        for (let j = y; j < y + height; ++j) {
            for (let i = x; i < x + width; ++i) {
                put(i, j, color);
            }
        }
    }

    // 픽셀 중심을 기준으로 면을 채워 축소할 때 면 사이로 배경색이 새지 않게 한다.
    function polygon(color, points, border = 0, edge = ink) {
        const spans = [];
        for (let y = 0; y < grid; ++y) {
            const hits = [];
            let a = points.length - 2;
            for (let b = 0; b < points.length; b += 2) {
                const top = points[a + 1];
                const bottom = points[b + 1];
                if ((top > y + 0.5) !== (bottom > y + 0.5)) {
                    const t = (y + 0.5 - top) / (bottom - top);
                    hits.push(Math.ceil(points[a] + t * (points[b] - points[a]) - 0.5));
                }
                a = b;
            }
            hits.sort((x1, x2) => x1 - x2);
            for (let i = 0; i < hits.length; i += 2) {
                const x = hits[i];
                const width = hits[i + 1] - x;
                if (width <= 0) {
                    continue;
                }
                spans.push([x, y, width]);
                for (let j = -border; border && j <= border; ++j) {
                    const dx = border > 1 && Math.abs(j) === border ? border - 1 : border;
                    box(edge, x - dx, y + j, width + 2 * dx, 1);
                }
            }
        }
        for (const [x, y, width] of spans) {
            box(color, x, y, width, 1);
        }
    }

    function sparkle(x, y, color, size = 2) {
        box(color, x - size, y, size * 2 + 1, 1);
        box(color, x, y - size, 1, size * 2 + 1);
        put(x, y, white);
    }

    // 같은 색의 가로 구간을 하나의 경로로 합친다. SVG 간에 공유 ID가 없다.
    function icon(name, draw) {
        pixels = new Array(grid * grid);
        draw();
        const layers = new Map();
        for (let y = 0; y < grid; ++y) {
            let x = 0;
            while (x < grid) {
                const start = x;
                const color = pixels[y * grid + x++];
                while (x < grid && pixels[y * grid + x] === color) {
                    ++x;
                }
                if (color) {
                    const span = `M${start * 2} ${y * 2}H${x * 2}v2H${start * 2}Z`;
                    layers.set(color, (layers.get(color) || "") + span);
                }
            }
        }
        const paths = Array.from(layers, ([color, d]) => `<path fill="#${color}" d="${d}"/>`);
        icons[name] = '<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 96 96" shape-rendering="crispEdges">' + paths.join("") + '</svg>';
    }

    const ruby = ["571331","92142b","c21c27","ed3022","ff5725","ff8c37","ffb958","ffdf86","fff3be"];
    const blue = ["1b2267","153294","154cca","156be9","159afd","40caff","75e7ff","acf7ff","e7ffff"];
    const mint = ["103750","006057","008466","00a46b","14cb85","34edaf","76ffce","adffe1","edffdd"];
    const gold = ["75320f","ad5009","db7800","fa9f00","ffc40b","ffe539","fff36a","fffba1","fffed6"];
    const copper = ["4c2430","743223","9b4824","ba642c","d8883d","eda657","ffc577","ffdb9e","fff1cd"];

    // 절단면의 밝기는 위쪽·왼쪽에서 들어오는 빛과 모서리별 반사광으로 정한다.
    function jewel(palette, outline, tones, cx, cy) {
        const inset = (scale) => outline.map((value, i) => {
            const origin = i % 2 ? cy : cx;
            return origin + (value - origin) * scale;
        });
        const top = outline.map((value, i) => i % 2 ? value - 1 : value);
        const base = outline.map((value, i) => i % 2 ? value + 1 : value);
        polygon(palette[0], base, 2);
        polygon(palette[0], top, 2);
        polygon(palette[0], base);
        polygon(palette[1], outline);
        polygon(palette[5], top);

        const inner = inset(0.73);
        for (let i = 0; i < outline.length; i += 2) {
            const j = (i + 2) % outline.length;
            const tone = tones[i / 2];
            const a = [top[i], top[i + 1]];
            const b = [top[j], top[j + 1]];
            const c = [inner[j], inner[j + 1]];
            const d = [inner[i], inner[i + 1]];
            polygon(palette[tone], [...a, ...b, ...c, ...d]);
            polygon(palette[Math.min(8, tone + 1)], [...a, ...b, ...d]);
        }
        polygon(palette[1], inner);
        polygon(palette[3], inset(0.67));
        polygon(palette[4], inset(0.60));
        polygon(palette[3], inset(0.52));
    }

    icon("Fire", () => {
        jewel(ruby, [22,4, 31,11, 34,19, 39,14, 44,26, 42,35, 34,42, 25,44, 14,42, 6,35, 4,27, 8,16, 12,21, 17,16, 14,10, 20,12],
            [6,4,4,4,2,1,3,4,2,3,5,6,5,4,6,7], 24,27);
        polygon(ruby[5], [9,31, 17,35, 26,32, 37,28, 35,35, 25,40, 16,38]);
        polygon(ruby[0], [16,35, 13,30, 15,24, 19,27, 23,21, 22,14, 29,20, 31,26, 34,23, 35,30, 32,35, 26,38, 21,38], 1, ruby[1]);
        polygon(ruby[7], [16,29, 17,27, 19,30, 24,23, 24,17, 28,22, 29,29, 33,26, 33,31, 29,35, 25,37, 20,35]);
        polygon(white, [18,31, 24,23, 24,17, 28,22, 29,29, 31,28, 27,34, 22,34]);
        polygon(ruby[3], [21,36, 23,31, 26,28, 26,32, 28,34, 26,37]);
        sparkle(9,23, ruby[8]);
        sparkle(25,8, ruby[8], 1);
        box(ruby[7], 36,34, 2,2);
        box(ruby[6], 16,39, 4,1);
        put(38,31, white);
    });

    icon("Water", () => {
        jewel(blue, [24,4, 39,19, 43,26, 42,34, 36,41, 29,44, 19,44, 11,41, 5,34, 5,26, 10,18],
            [4,4,2,1,3,4,2,3,5,6,7], 24,26);
        polygon(blue[5], [10,30, 19,34, 28,33, 39,27, 37,34, 29,39, 19,39]);
        polygon(blue[0], [24,13, 30,17, 36,18, 35,28, 31,34, 24,39, 17,34, 13,28, 12,18, 18,17], 1, blue[1]);
        polygon(blue[7], [24,15, 30,19, 34,20, 33,28, 30,32, 24,37, 18,32, 15,28, 14,20, 19,19]);
        polygon(white, [24,15, 30,19, 34,20, 34,23, 24,20, 20,31, 24,37, 18,32, 15,28, 14,20, 19,19]);
        polygon(blue[1], [24,19, 31,22, 30,28, 24,34, 18,28, 17,22]);
        polygon(blue[6], [24,21, 28,27, 27,30, 24,31, 21,30, 20,27]);
        polygon(white, [24,21, 24,28, 21,29, 20,27]);
        sparkle(14,16, blue[8]);
        sparkle(36,36, blue[7], 1);
        box(blue[7], 7,25, 2,4);
        box(white, 19,10, 2,1);
        put(9,23, white);
    });

    icon("Wind", () => {
        jewel(mint, [24,4, 43,14, 43,34, 24,44, 5,34, 5,14],
            [5,2,3,2,5,7], 24,24);
        polygon(mint[5], [10,28, 19,32, 29,31, 38,25, 38,31, 24,39, 10,32]);
        polygon(mint[0], [10,19, 21,19, 19,17, 22,12, 28,11, 34,14, 35,20, 32,23, 38,23, 37,29, 29,29, 30,33, 26,37, 20,37, 16,32, 17,30, 12,30, 10,26, 14,25, 10,24], 1, mint[1]);
        polygon(white, [10,21, 27,20, 29,18, 27,16, 25,16, 22,18, 23,15, 26,13, 30,14, 33,17, 32,21, 29,23, 15,23]);
        polygon(mint[8], [11,26, 37,25, 33,28, 26,28, 28,31, 26,34, 21,35, 18,31, 23,32, 24,30, 22,28, 15,28]);
        sparkle(9,15, mint[8]);
        sparkle(33,36, mint[7], 1);
        box(mint[6], 7,21, 1,5);
        box(mint[8], 16,10, 3,1);
    });

    icon("Lightning", () => {
        jewel(gold, [19,4, 40,4, 34,17, 45,17, 31,34, 18,44, 10,44, 15,30, 3,30],
            [7,3,6,3,2,4,4,2,6], 24,22);
        polygon(gold[5], [21,8, 33,8, 27,22, 36,21, 17,37, 22,26, 11,26]);
        polygon(gold[0], [22,8, 35,8, 27,19, 38,19, 15,40, 21,26, 11,26], 1, gold[1]);
        polygon(gold[7], [23,10, 32,10, 24,21, 34,21, 19,35, 24,24, 15,24]);
        polygon(white, [23,10, 30,10, 22,22, 30,22, 19,35, 24,24, 15,24]);
        sparkle(19,9, gold[8]);
        sparkle(37,23, gold[7], 1);
        box(white, 26,5, 5,1);
        box(gold[7], 9,26, 1,2);
        box(gold[8], 15,38, 2,1);
    });

    icon("Earth", () => {
        jewel(copper, [15,6, 32,6, 41,15, 45,35, 38,42, 10,42, 3,35, 7,15],
            [7,4,2,3,2,3,5,6], 24,25);
        polygon(copper[5], [11,32, 19,15, 27,13, 36,28, 37,34, 30,37, 16,37]);
        polygon(copper[0], [9,33, 17,19, 20,23, 26,13, 39,33], 1, copper[1]);
        polygon(copper[7], [12,31, 17,22, 20,26, 26,16, 36,31, 31,31, 26,24, 22,31]);
        polygon(white, [13,30, 17,22, 20,26, 26,16, 30,23, 26,21, 22,28, 17,26]);
        polygon(copper[3], [24,31, 26,27, 29,31]);
        box(copper[1], 16,34, 16,2);
        box(copper[7], 18,34, 12,1);
        sparkle(11,14, copper[8]);
        sparkle(37,35, copper[7], 1);
        box(white, 16,8, 6,1);
        box(copper[7], 6,28, 1,4);
    });

    icon("FreezeOverlay", () => {
        const frost = "76d9ff";
        const snow = "e0fbff";
        const shade = "3681c0";
        for (let i = 0; i < 4; i++) {
            function side(color, points) {
                const rotated = [];
                for (let j = 0; j < points.length; j += 2) {
                    let x = points[j];
                    let y = points[j + 1];
                    for (let k = 0; k < i; k++) {
                        [x, y] = [48 - y, x];
                    }
                    rotated.push(x, y);
                }
                polygon(color, rotated);
            }
            const tip = i % 2 === 0 ? 13 : 9;
            side(shade, [1,9, 1,4, 5,1, 44,1, 40,5, 32,5, 30,9, 29,4, 21,5, 18,tip, 16,5, 12,7, 11,11, 8,8, 6,12]);
            side(frost, [1,8, 2,3, 5,1, 44,1, 40,3, 24,4, 20,4, 18,tip-1, 16,4, 9,6, 11,10, 5,8, 4,12]);
            side(snow, [2,7, 4,2, 19,1, 16,3, 6,4, 10,9, 5,6]);
            side(snow, [24,1, 37,1, 33,3, 26,3]);
            side(snow, [6,13, 8,11, 9,15]);
        }
        sparkle(7,7,white);
        sparkle(41,40,white);
    });

    // 행동 예고와 적 특성
    const steel = "83a4df";
    const ice = "c1f3ff";
    const steelDark = "354b86";
    const brass = "d37825";
    const sun = "ffdc5a";
    const lemon = "fff6af";

    icon("Attack", () => {
        polygon(ruby[2], [5,34, 10,31, 17,24, 23,30, 14,40, 13,43, 5,42], 2);
        polygon(brass, [4,35, 9,33, 14,39, 12,44, 6,43], 1);
        polygon(sun, [5,35, 9,34, 13,38, 9,41, 6,39]);
        polygon("fdd3ba", [13,24, 31,6, 44,4, 42,17, 24,35], 2);
        polygon(ruby[3], [18,30, 44,4, 42,17, 24,35]);
        polygon(ruby[5], [18,30, 44,4, 38,16, 22,32]);
        polygon(white, [13,24, 31,6, 44,4, 32,10, 16,27]);
        polygon(brass, [7,22, 12,17, 31,36, 26,41], 2);
        polygon(sun, [7,22, 12,17, 27,32, 24,36, 21,31, 14,24]);
        polygon(lemon, [7,22, 12,17, 15,20, 11,23]);
        polygon(ruby[3], [13,28, 18,24, 23,29, 18,34], 1);
        box(white, 16,27, 3,2);
        sparkle(31,9,white);
    });

    icon("Heavy", () => {
        polygon(brass, [6,39, 28,16, 34,22, 13,44, 7,44], 2);
        polygon(sun, [6,39, 28,16, 30,19, 7,43]);
        polygon(ruby[1], [11,13, 21,3, 27,4, 44,21, 44,27, 34,37, 29,37, 11,19], 2);
        polygon(ruby[4], [11,13, 22,3, 28,6, 44,22, 33,33]);
        polygon(ruby[6], [11,13, 21,3, 26,4, 15,16]);
        polygon(ruby[2], [16,18, 28,6, 39,17, 27,29]);
        polygon(sun, [19,21, 30,9, 35,14, 23,25], 1, ruby[0]);
        polygon(white, [19,21, 30,9, 32,11, 21,23]);
        polygon(ruby[7], [29,31, 40,19, 44,23, 32,34]);
        polygon(ruby[4], [4,8, 10,8, 8,14]);
        polygon(sun, [33,40, 44,35, 43,43]);
        box(ruby[4], 24,39, 4,4);
    });

    icon("Multi", () => {
        for (const [x,y] of [[0,0],[11,1],[22,2]]) {
            polygon(ruby[3], [4+x,35+y, 8+x,18+y, 22+x,5+y, 10+x,33+y, 3+x,41+y], 2);
            polygon(ruby[6], [4+x,35+y, 8+x,18+y, 22+x,5+y, 10+x,22+y]);
            polygon(white, [6+x,26+y, 8+x,18+y, 22+x,5+y, 11+x,20+y]);
        }
    });

    function shield(face, rim) {
        polygon(rim[2], [24,4, 34,9, 43,10, 42,25, 38,33, 31,40, 24,44, 17,40, 10,33, 6,25, 5,10, 14,9], 2);
        polygon(rim[6], [24,4, 34,9, 43,10, 40,25, 35,33, 24,41, 13,33, 8,25, 5,10, 14,9]);
        polygon(white, [5,10, 14,9, 24,4, 34,9, 43,10, 40,13, 24,8, 10,14, 8,25]);
        polygon(face[1], [10,15, 24,10, 38,15, 36,26, 31,33, 24,38, 17,33, 12,26], 1);
        polygon(face[3], [11,16, 24,11, 37,16, 34,26, 24,35, 14,26]);
        polygon(face[5], [11,16, 24,11, 24,35, 14,26]);
        polygon(face[7], [11,16, 24,11, 24,14, 13,20]);
    }

    icon("Defend", () => {
        shield(blue, gold);
        polygon(white, [24,14, 27,21, 33,23, 27,25, 24,33, 21,25, 15,23, 21,21], 1, blue[1]);
    });

    icon("Shield", () => shield(blue, blue));

    function chevrons(palette, down) {
        for (const offset of [0,17]) {
            const flip = (points) => points.map((v, i) => {
                if (i % 2 === 0) {
                    return v;
                }
                return down ? 48 - v - offset : v + offset;
            });
            polygon(palette[2], flip([6,17, 24,4, 42,17, 42,26, 24,15, 6,26]), 2);
            polygon(palette[5], flip([6,17, 24,4, 42,17, 42,22, 24,12, 6,22]));
            polygon(palette[8], flip([6,17, 24,4, 42,17, 24,9, 6,21]));
        }
    }

    const violet = ["3b1a62","512185","6f30a8","8f45cf","a762e4","c88aff","e1acff","f2cbff","ffe6ff"];
    icon("Buff", () => chevrons(gold, false));
    icon("Weaken", () => chevrons(violet, true));

    icon("Heal", () => {
        polygon(mint[2], [17,5, 31,5, 31,17, 43,17, 43,31, 31,31, 31,43, 17,43, 17,31, 5,31, 5,17, 17,17], 2);
        polygon(mint[5], [17,5, 31,5, 31,17, 43,17, 40,27, 28,27, 28,40, 17,40, 17,27, 5,27, 5,17, 17,17]);
        polygon(mint[7], [17,5, 31,5, 28,9, 21,9, 21,21, 9,21, 5,27, 5,17, 17,17]);
        box(white, 20,5, 8,3);
        sparkle(36,11,lemon,3);
    });

    icon("Summon", () => {
        polygon(violet[2], [3,14, 14,19, 21,29, 18,37, 10,32, 5,24], 2);
        polygon(violet[2], [45,14, 34,19, 27,29, 30,37, 38,32, 43,24], 2);
        polygon(violet[6], [3,14, 14,19, 21,29, 10,22, 6,24]);
        polygon(violet[6], [45,14, 34,19, 27,29, 38,22, 42,24]);
        polygon(violet[1], [12,42, 15,30, 12,19, 18,11, 30,11, 36,19, 33,30, 36,42, 28,38, 24,43, 20,38], 2);
        polygon(violet[4], [12,42, 15,30, 12,19, 18,11, 30,11, 36,19, 33,30, 31,35, 24,38, 18,33]);
        polygon(ink, [15,24, 20,17, 28,17, 33,24, 30,31, 24,34, 18,31]);
        box(lemon, 19,23, 3,5);
        box(lemon, 26,23, 3,5);
        polygon(sun, [24,2, 30,9, 24,15, 18,9], 1);
        box(white, 22,7, 4,3);
    });

    icon("Cancel", () => {
        polygon(ruby[2], [6,13, 13,6, 24,17, 35,6, 42,13, 31,24, 42,35, 35,42, 24,31, 13,42, 6,35, 17,24], 2);
        polygon("ff8171", [6,13, 13,6, 24,17, 35,6, 42,13, 28,23, 40,33, 35,38, 24,27, 13,38, 6,35, 19,23]);
        polygon("ffdfbb", [6,13, 13,6, 24,17, 35,6, 42,13, 35,10, 24,21, 13,10]);
    });

    icon("Wait", () => {
        polygon(steel, [11,9, 37,9, 35,17, 28,24, 35,31, 37,39, 11,39, 13,31, 20,24, 13,17], 2);
        polygon(ice, [12,9, 32,9, 30,17, 24,24, 30,31, 33,39, 12,39, 16,30, 22,24, 14,16]);
        polygon(brass, [16,15, 32,15, 25,23, 25,30, 34,37, 14,37, 23,30, 23,23]);
        polygon(sun, [16,15, 32,15, 24,20]);
        polygon(sun, [14,37, 24,30, 31,35]);
        for (const y of [5,37]) {
            polygon(brass, [8,y, 40,y, 40,y+6, 8,y+6], 2);
            box(sun, 8,y, 32,3);
            box(lemon, 11,y, 9,2);
        }
    });


    icon("Thorns", () => {
        polygon("41632d", [4,40, 9,27, 4,18, 15,21, 19,18, 17,7, 25,14, 31,12, 42,4, 40,14, 44,23, 34,20, 29,25, 33,36, 23,31, 17,36, 18,44, 10,40], 2);
        polygon("93c637", [4,40, 9,27, 4,18, 15,21, 19,18, 17,7, 25,14, 31,12, 42,4, 34,17, 25,20, 20,25, 16,26]);
        polygon(lemon, [4,18, 15,21, 12,24]);
        polygon(lemon, [17,7, 25,14, 21,16]);
        polygon("caed62", [24,26, 29,25, 33,36]);
        polygon("caed62", [34,16, 40,14, 44,23]);
        polygon(white, [24,16, 31,12, 42,4, 33,15]);
        polygon(mint[5], [8,35, 17,28, 15,33, 9,38]);
    });

    icon("Counter", () => {
        polygon(ruby[3], [3,22, 20,6, 20,15, 32,15, 40,20, 44,29, 43,36, 39,42, 36,32, 31,27, 20,27, 20,36], 2);
        polygon(ruby[6], [3,22, 20,6, 20,15, 32,15, 40,20, 44,29, 42,36, 39,27, 31,22, 16,22, 17,30]);
        polygon(lemon, [3,22, 20,6, 20,12, 9,23]);
        polygon(lemon, [20,15, 32,15, 39,20, 30,18, 20,18]);
        polygon(sun, [29,39, 25,43, 23,37, 24,31], 1);
    });

    icon("Resist", () => {
        shield(violet, violet);
        for (const x of [17,26]) {
            polygon(white, [x,18, x+5,18, x+5,29, x,29], 1, violet[0]);
        }
    });

    icon("Immune", () => {
        shield(mint, gold);
        polygon(white, [13,23, 17,19, 22,24, 31,15, 35,19, 22,32], 1, mint[0]);
    });

    // 지속 피해와 행동 제약
    icon("Burn", () => {
        polygon(ruby[2], [6,32, 7,21, 13,12, 14,21, 21,13, 21,4, 31,11, 35,22, 40,16, 43,29, 39,38, 31,44, 17,44, 10,39], 2);
        polygon(ruby[4], [8,30, 13,12, 14,21, 21,13, 21,4, 31,11, 35,22, 40,16, 40,27, 37,34, 27,40, 15,38]);
        polygon(ruby[6], [12,34, 16,24, 18,28, 25,17, 24,10, 30,18, 31,28, 36,25, 35,35, 29,42, 21,42]);
        polygon(lemon, [18,37, 26,23, 27,31, 31,33, 29,39, 24,43]);
        box(white, 23,34, 4,5);
        box(sun, 7,6, 3,4);
    });

    function skull(shadow, mid, light) {
        polygon(shadow, [6,16, 12,8, 19,5, 29,5, 36,8, 42,16, 42,28, 34,33, 34,42, 14,42, 14,33, 6,28], 2);
        polygon(mid, [6,16, 12,8, 19,5, 29,5, 36,8, 39,15, 38,27, 31,31, 31,39, 14,39, 14,33, 6,28]);
        polygon(light, [6,16, 12,8, 19,5, 29,5, 36,8, 21,9, 13,14, 10,24, 6,25]);
        polygon(ink, [11,20, 15,18, 21,21, 20,27, 14,28, 11,26]);
        polygon(ink, [37,20, 33,18, 27,21, 28,27, 34,28, 37,26]);
        polygon(ink, [24,26, 28,33, 20,33]);
        box(ink, 19,36, 3,7);
        box(ink, 26,36, 3,7);
        box(white, 14,11, 5,2);
    }
    icon("Skull", () => skull("967388", "f4d0b2", white));
    icon("Poison", () => {
        skull("377036", "93da47", "e1ff92");
        box("c7ff6c", 37,32, 4,7);
        box("84c43c", 7,34, 4,4);
        sparkle(38,6, "bafa69");
    });

    icon("Bleed", () => {
        polygon("751438", [20,4, 34,24, 35,34, 30,41, 23,44, 15,44, 8,39, 5,31, 7,24], 2);
        polygon("d51b43", [20,4, 33,25, 32,34, 25,40, 14,40, 7,34, 7,24]);
        polygon("ff4260", [20,4, 24,15, 13,31, 14,38, 7,34, 7,24]);
        polygon("ffb3a8", [10,27, 19,16, 13,32, 10,32]);
        polygon("ef2945", [38,9, 44,19, 42,24, 36,24, 33,20], 2);
        box(white, 36,17, 3,4);
    });

    icon("Stun", () => {
        polygon("b76b24", [4,28, 15,24, 36,24, 44,30, 41,36, 24,40, 9,36], 2);
        polygon(lemon, [4,28, 15,24, 36,24, 44,30, 41,32, 23,36, 9,33]);
        polygon(ink, [10,29, 15,27, 35,27, 40,30, 23,33]);
        polygon(sun, [21,4, 25,12, 35,13, 28,20, 30,29, 21,24, 12,29, 14,20, 7,13, 17,12], 2);
        polygon(lemon, [21,4, 25,12, 35,13, 23,16, 12,29, 14,20, 7,13, 17,12]);
        sparkle(39,10,white,3);
        sparkle(33,37,sun,5);
        sparkle(7,38,lemon,3);
    });

    icon("Freeze", () => {
        const arm = [22,3, 26,3, 26,10, 31,6, 31,11, 26,15, 26,24, 22,24, 22,15, 17,11, 17,6, 22,10];
        for (const border of [2,0]) {
            for (let i = 0; i < 6; ++i) {
                const angle = i * Math.PI / 3;
                const turn = [];
                for (let j = 0; j < arm.length; j += 2) {
                    const x = arm[j] - 24;
                    const y = arm[j + 1] - 24;
                    turn.push(24 + x * Math.cos(angle) - y * Math.sin(angle), 24 + x * Math.sin(angle) + y * Math.cos(angle));
                }
                polygon(i < 3 ? blue[6] : ice, turn, border);
            }
        }
        polygon(blue[3], [17,24, 24,16, 31,24, 24,32]);
        polygon(white, [20,24, 24,20, 28,24, 24,28]);
    });

    icon("Slow", () => {
        polygon(violet[1], [4,34, 11,31, 16,34, 30,29, 34,19, 43,19, 41,30, 36,38, 28,41, 10,41], 2);
        polygon(violet[6], [4,34, 28,33, 34,20, 38,19, 39,29, 33,36, 23,38, 11,38]);
        polygon(violet[2], [5,18, 12,10, 22,10, 30,17, 30,28, 24,34, 12,34, 5,27], 2);
        polygon(violet[5], [5,18, 12,10, 22,10, 30,17, 30,24, 24,31, 11,31, 5,25]);
        polygon(violet[0], [13,13, 21,13, 27,18, 27,24, 23,28, 15,28, 11,24, 11,20, 15,17, 21,17, 23,22, 18,22, 18,20, 15,22, 18,25, 23,24, 24,20, 20,16, 13,16, 6,21]);
        box(white, 12,11, 8,2);
        box(ink, 33,11, 4,11);
        box(ink, 40,11, 4,11);
        box(lemon, 32,9, 5,6);
        box(lemon, 40,9, 5,6);
    });

    // 소모품 다섯 종은 등급과 무관하게 같은 유리병과 마개를 사용한다.
    function flask(palette, mark) {
        polygon(brass, [16,4, 32,4, 30,14, 18,14], 2);
        box(sun, 16,4, 16,3);
        box("b55c2a", 25,7, 3,4);
        polygon(steelDark, [16,13, 32,13, 32,17, 40,22, 43,28, 43,36, 37,44, 11,44, 5,36, 5,28, 8,22, 16,17], 2);
        polygon(steel, [16,13, 32,13, 32,17, 40,22, 43,28, 41,36, 36,42, 11,42, 5,36, 5,28, 8,22, 16,17]);
        polygon(ice, [16,13, 25,13, 25,17, 12,23, 9,30, 9,36, 5,33, 5,28, 8,22, 16,17]);
        polygon(palette[1], [10,23, 21,23, 34,20, 40,26, 40,35, 35,41, 13,41, 8,35, 8,27]);
        polygon(palette[3], [10,23, 21,23, 34,20, 39,26, 36,34, 31,38, 13,38, 8,34, 8,27]);
        polygon(palette[6], [10,23, 21,23, 34,20, 38,25, 27,24, 15,28, 8,28]);
        polygon(brass, [13,10, 35,10, 35,15, 13,15], 2);
        box(sun, 13,10, 19,3);
        box(lemon, 16,10, 7,3);
        box(white, 9,24, 3,5);
        box(ice, 12,21, 3,3);
        box(palette[6], 35,33, 2,3);
        mark(palette[0]);
    }

    icon("PotionHealth", () => flask(ruby, dark => {
        polygon(white, [21,21, 27,21, 27,27, 33,27, 33,33, 27,33, 27,39, 21,39, 21,33, 15,33, 15,27, 21,27], 1, dark);
    }));
    icon("PotionAmmo", () => flask(gold, dark => {
        for (const x of [15,26]) {
            polygon(lemon, [x,27, x+3,21, x+7,27, x+7,35, x,35], 1, dark);
            box(white, x+1,26, 2,7);
            box(dark, x,34, 7,2);
            box(white, x,36, 7,2);
        }
    }));
    icon("PotionCleanse", () => flask(mint, dark => {
        polygon(white, [23,19, 26,27, 33,30, 26,33, 23,40, 20,33, 13,30, 20,27], 1, dark);
        sparkle(32,22,white,3);
    }));
    icon("PotionAttack", () => flask(["64172b","942623","be3c1f","ee5c0c","ff6c12","ffa833","ffbe4b"], dark => {
        polygon(white, [17,32, 27,22, 34,21, 33,27, 22,37], 1, dark);
        polygon(lemon, [15,31, 18,28, 26,36, 23,39, 20,36, 17,39, 14,36, 17,33], 1, dark);
    }));
    icon("PotionDefense", () => flask(blue, dark => {
        polygon(ice, [15,24, 24,21, 33,24, 32,32, 24,39, 16,32], 1, dark);
        polygon(white, [15,24, 24,21, 24,39, 16,32]);
        polygon(blue[3], [19,26, 24,24, 29,26, 28,31, 24,35, 20,31]);
    }));


    // 조준 표식은 적 원화를 가리지 않도록 중앙을 비운다.
    icon("Target", () => {
        for (const sx of [1,-1]) {
            for (const sy of [1,-1]) {
                const corner = (points) => points.map((v, i) => {
                    const sign = i % 2 === 0 ? sx : sy;
                    return 24 + sign * (v - 24);
                });
                polygon("ef6c20", corner([2,16, 2,6, 6,2, 16,2, 13,7, 7,7, 7,13]), 1);
                polygon(sun, corner([2,16, 2,6, 6,2, 16,2, 13,5, 5,5, 5,13]));
                polygon(white, corner([2,10, 2,6, 6,2, 12,2, 6,4]));
            }
        }
        polygon(sun, [19,46, 24,40, 29,46], 1);
    });

    icon("Lock", () => {
        polygon(steel, [10,24, 10,13, 14,7, 20,4, 28,4, 34,7, 38,13, 38,24, 31,24, 31,14, 27,10, 21,10, 17,14, 17,24], 2);
        polygon(ice, [10,22, 10,13, 14,7, 20,4, 28,4, 34,7, 20,7, 13,14, 13,22]);
        polygon(brass, [7,23, 10,20, 38,20, 41,23, 41,40, 38,43, 10,43, 7,40], 2);
        polygon(sun, [7,23, 10,20, 38,20, 41,23, 37,39, 7,39]);
        polygon(lemon, [7,23, 10,20, 38,20, 41,23, 12,24, 7,32]);
        polygon(ink, [19,28, 21,26, 27,26, 29,28, 28,32, 26,33, 28,38, 20,38, 22,33, 19,31]);
    });

    icon("Pause", () => {
        for (const x of [8,28]) {
            polygon(brass, [x,7, x+12,7, x+12,41, x,41], 2);
            box(sun,x,7,10,31);
            box(white,x,7,10,4);
            box(lemon,x,11,4,25);
        }
    });

    function heart() {
        polygon("881637", [4,15, 11,8, 18,8, 24,14, 30,8, 37,8, 44,15, 44,24, 24,43, 4,24], 2);
        polygon("de2248", [4,15, 11,8, 18,8, 24,14, 30,8, 37,8, 42,13, 41,23, 24,39, 4,21]);
        polygon("ff5262", [4,15, 11,8, 18,8, 24,14, 30,8, 37,8, 40,12, 35,22, 20,32, 4,21]);
        polygon("ff9a8c", [4,15, 11,8, 18,8, 24,14, 15,11, 9,17, 8,24, 4,21]);
        polygon(white, [8,15, 12,11, 17,11, 14,15, 11,18, 8,18]);
        box("ffd6ac", 31,10, 5,3);
    }
    icon("Heart", heart);

    icon("Warning", () => {
        polygon("cc421c", [3,36, 20,6, 28,6, 45,36, 42,42, 6,42], 2);
        polygon(sun, [3,36, 20,6, 28,6, 45,36, 41,38, 7,38]);
        polygon(lemon, [3,36, 20,6, 28,6, 21,11, 8,36]);
        polygon(ink, [20,15, 28,15, 27,29, 21,29]);
        box(ink,21,32,6,5);
    });

    icon("Shuffle", () => {
        polygon(steel, [4,9, 14,9, 34,31, 34,25, 45,35, 34,44, 34,39, 29,39, 11,17, 4,17], 2);
        polygon(ice, [4,9, 14,9, 34,31, 34,25, 45,35, 31,35, 12,13, 4,13]);
        polygon(brass, [4,31, 11,31, 29,9, 34,9, 34,4, 45,13, 34,23, 34,17, 14,39, 4,39], 2);
        polygon(sun, [4,31, 11,31, 29,9, 34,9, 34,4, 45,13, 31,13, 13,36, 4,36]);
        polygon(white, [9,31, 11,31, 29,9, 34,9, 29,12, 13,33]);
    });

    // 승리 보상과 부활
    icon("Gold", () => {
        polygon(brass, [4,17, 10,9, 18,5, 30,5, 38,9, 44,17, 44,31, 38,39, 30,43, 18,43, 10,39, 4,31], 2);
        polygon(sun, [4,17, 10,9, 18,5, 30,5, 38,9, 43,17, 41,30, 35,37, 27,40, 16,39, 10,35, 4,29]);
        polygon(lemon, [4,17, 10,9, 18,5, 30,5, 38,9, 19,9, 9,18, 4,29]);
        polygon(brass, [10,19, 16,13, 26,11, 34,15, 38,22, 36,30, 29,36, 18,36, 10,28]);
        polygon(gold[4], [11,21, 18,15, 28,14, 35,19, 36,30, 29,36, 18,35, 10,28]);
        polygon(lemon, [24,15, 32,23, 24,33, 16,23], 1, brass);
        polygon(sun, [24,15, 32,23, 24,33]);
        sparkle(13,12,white,3);
    });

    icon("Relic", () => {
        polygon(brass, [5,10, 18,15, 24,4, 30,15, 43,10, 40,23, 44,28, 34,34, 24,44, 14,34, 4,28, 8,23], 2);
        polygon(sun, [5,10, 18,15, 24,4, 30,15, 43,10, 35,23, 44,28, 32,29, 24,41, 16,29, 4,28, 13,23]);
        polygon(lemon, [5,10, 18,15, 24,4, 24,18, 12,21]);
        polygon(violet[2], [24,12, 35,22, 24,36, 13,22], 2);
        polygon(violet[5], [24,12, 35,22, 22,30, 13,22]);
        polygon(violet[7], [24,12, 23,24, 13,22]);
        sparkle(20,19,white,3);
    });

    icon("Chest", () => {
        polygon("642935", [4,16, 10,9, 38,9, 44,16, 44,40, 4,40], 2);
        box("ae4d28", 4,16, 40,7);
        box("ae4d28", 4,27, 40,10);
        box("e6803b", 4,16, 40,3);
        box("e6803b", 4,28, 40,2);
        for (const x of [5,36]) {
            polygon(brass, [x,14, x+4,9, x+8,9, x+6,16, x+6,40, x,40], 1);
            box(sun, x,14, 4,24);
            box(lemon, x,14, 4,4);
        }
        box(brass, 4,22, 40,4);
        box(sun, 4,22, 40,2);
        polygon(sun, [17,19, 31,19, 31,30, 24,34, 17,30], 2);
        box(lemon, 17,19,14,3);
        box(ink, 22,24,4,6);
        sparkle(11,10,white,4);
    });

    icon("Revive", () => {
        polygon(sun, [9,8, 14,4, 34,4, 39,8, 33,14, 15,14], 2);
        box(ink, 15,7, 18,4);
        polygon(ice, [3,18, 15,23, 20,34, 8,32, 4,27, 9,27, 4,24], 2);
        polygon(ice, [45,18, 33,23, 28,34, 40,32, 44,27, 39,27, 44,24], 2);
        polygon("f43b58", [11,23, 17,17, 24,22, 31,17, 37,23, 37,29, 24,43, 11,29], 2);
        polygon("fc806d", [11,23, 17,17, 24,22, 31,17, 37,23, 19,34, 11,29]);
        box(white, 22,23,4,13);
        box(white, 17,27,14,5);
    });

    window.turnIcons = icons;
})();
