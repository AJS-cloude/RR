// 같은 원판을 파츠로 구분한다. 경계에서 같은 화소를 두 번 칠하거나 개별 파츠를 늘리지 않는다.
'use strict';
const {empty,surface}=require('./ink.cjs');
const {cuts,art}=require('./atlas.cjs');

function classify(p,x,y,ink) {
    const hand=cuts[p.cel];
    const dist=(x-hand.gripX)**2+(y-hand.gripY)**2;
    if(dist<=16)return 8;
    if(dist<=42)return 7;
    if(y>62)return 0;
    if(y<41){
        if(ink>=12&&ink<=23||ink>=32&&ink<=34)return 3;
        if(ink>=6&&ink<=11||ink===29||ink===35)return 1;
        return 2;
    }
    if(ink>=12&&ink<=23||ink===34)return 4;
    if(ink>=6&&ink<=11)return 5;
    return 0;
}

function body(p,part) {
    const original=art.combat[p.cel];
    if(part===-1&&!p.dy)return original.slice();
    const dest=surface();
    if(part===-1)dest.set(original.subarray(63*128),63*128);
    for(let y=0;y<(part===-1?65:100);y++)for(let x=0;x<128;x++){
        const value=original[y*128+x];
        if(value===empty)continue;
        if(part>=0&&classify(p,x,y,value)!==part)continue;
        dest[(y+p.dy)*128+x]=value;
    }
    return dest;
}
function openGrip(layer,p) {
    const src=art.combat[p.cel];
    // 활을 당길 때 위쪽 시위가 눈을 가리지 않도록 얼굴 뒤로 넘긴다.
    if(p.bow&&p.cel===11){
        for(let y=p.y-26;y<p.drawY-1;y++)for(let x=p.drawX-1;x<p.x-8;x++){
            if(src[(y-p.dy)*128+x]!==empty)layer[y*128+x]=empty;
        }
    }
    for(let y=p.y-6;y<=p.y+6;y++)for(let x=p.x-6;x<=p.x+6;x++){
        const v=src[(y-p.dy)*128+x];
        if(v===empty)continue;
        // 장비 앞에는 손가락만 보이고 손잡이는 손바닥을 통과한다.
        if((x-p.x)**2+(y-p.y)**2<=14 || p.swing&&classify(p,x,y,v)>=7)layer[y*128+x]=empty;
    }
}
module.exports={body,openGrip};
