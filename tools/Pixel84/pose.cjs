// 한 포즈의 머리부터 부츠까지 같은 원화 셀을 사용한다. 장비의 회전 중심은 그 셀에서 쥔 손이다.
'use strict';
const {cuts}=require('./atlas.cjs');
const rad=d=>d*Math.PI/180;
const rest={Sword:19,Mace:-32,Spear:-29,Staff:-52};
const angles=[11,6,9,14,7,3,-4];
function poseAt(clip,f) {
    const [,id,action]=clip.id.split('/');
    const gun=id.startsWith('W'),bow=id.startsWith('Bow'),free=id==='Free';
    const kind=Number(id[1]);
    const pistol=gun&&(kind===2||kind===3);
    const swing=action==='Swing',idle=action==='Idle';
    const ready=gun?(pistol?4:10):bow?10:free?0:4;
    const phase=idle?2*Math.PI*f/clip.count:0;
    const dy=idle?Math.round(Math.sin(phase)):0;
    const age=f-(clip.events.filter(t=>t<=f).at(-1)??-100);
    const lead=(clip.events.find(t=>t>f)??100)-f;
    const guard=rest[id.slice(0,-1)]??0;
    let cel=ready;
    let angle=gun?angles[kind]:guard;
    let hold=false;
    if(free) {
        if(!idle)cel=[0,0,2,2,3,3,0][f];
    } else if(idle) {
        if(!bow)angle+=Math.round(2*Math.sin(phase));
    } else if(swing) {
        // 60fps. 대비 → 뒤로 당김 → 머리 위 → 타격 → 무릎을 굽혀 멈춤 → 회수.
        const seq=[4,4,13,13,7,7,14,8,8,8,8,8,8,9,9,15,15,15,15,13,13,4,4,4];
        const arc=[guard,guard-6,-19,-27,-142,-152,174,-73,-57,-32,-13,-3,7,2,1,0,-4,-8,-14,-21,-28,guard-8,guard-4,guard];
        cel=seq[f];angle=arc[f];
    } else if(bow) {
        hold=lead<=5&&age>1;
        cel=hold?11:age<4?5:10;
        angle=0;
    } else {
        const aimed=lead<=3||age<5;
        cel=aimed?(pistol?5:12):10;
        if(!aimed&&pistol)cel=f<2||f>clip.count-4?4:10;
        if(age===1||age===2)cel=6;
        if(aimed)angle=age===0?-3:age===1?-16:age===2?-11:age===3?-5:0;
        else angle=pistol&&cel===10?-6:angles[kind];
    }
    const {gripX,gripY}=cuts[cel];
    const x=bow&&cel===10?85:gripX;
    const y=gripY+dy;
    return {id,f,cel,gun,bow,free,swing,idle,age,angle:rad(angle),dy,x,y,
        drawX:hold?46:cel===10?66:x-9,drawY:hold?44:y};
}
module.exports={poseAt};
