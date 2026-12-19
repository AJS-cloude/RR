// 발을 고정한 상태에서 골반-흉곽-고개를 연결하고 어깨에서 손까지의 팔꿈치 위치를 푼다.
'use strict';
const clamp=x=>Math.min(1,Math.max(0,x));
function ease(t) {
    t=clamp(t);
    return t*t*(3-2*t);
}
function keys(frame,values) {
    for(let i=1;i<values.length;i++){
        const [a,x]=values[i-1], [b,y]=values[i];
        if(frame<=b)return x+(y-x)*ease((frame-a)/(b-a));
    }
    return values.at(-1)[1];
}
const rad=a=>a*Math.PI/180;
function poseAt(clip,f) {
    const [,id,action]=clip.id.split('/');
    const gun=id[0]==='W',bow=id.startsWith('Bow');
    const swing=action==='Swing',idle=action==='Idle';
    const free=id==='Free';
    const phase=idle?f*2*Math.PI/clip.count:0;
    const breath=idle?Math.sin(phase):0;
    const tilt=idle&&!free?keys(f,[[0,0],[21,0],[25,.48],[29,1],[32,1],[38,0]]):0;
    const hand=idle&&!free?keys(f,[[0,0],[18,0],[22,.25],[27,1],[32,1],[37,.35],[41,0]]):0;
    const blink=idle?keys(f/clip.count*48,[[0,0],[12,0],[13,.5],[14,1],[15,1],[16,0]]):0;
    const glint=tilt>.45&&f>=28&&f<=32?f-28:-1;
    const swingCurve=ks=>keys(f,ks);
    const recoil=gun?[.72,1,.47,.42,.60,.52,1.22][+id[1]]:1;
    const shots=clip.events;
    const last=shots.at(-1)??0;
    const fired=shots.filter(t=>t<=f).at(-1)??-20;
    const age=f-fired;
    const kick=idle||swing?0:recoil*keys(age,[[0,1],[1,.86],[3,.24],[6,0]]);
    const pull=bow&&!idle?Math.min(ease((f+1)/6),ease((age-1)/5),ease((last-f)/3)):0;
    const lock=idle||swing?0:ease(f/5)*ease((clip.count-1-f)/10);
    const surge=swing?swingCurve([[0,0],[5,-.58],[7,.1],[10,1],[14,.78],[23,0]]):free&&!idle?
        swingCurve([[0,0],[2,-.4],[4,1],[6,0]]):0;
    const duck=swing?swingCurve([[0,0],[4,4],[8,-2],[11,3],[14,4],[23,0]]):0;
    const core=Math.round(breath*1.36+kick*.85+duck+tilt);
    const dx=Math.round(surge*8+lock*2-kick*4);
    const dy=core;
    const hx=Math.round(dx+Math.sin(phase)*.65-tilt*2-surge);
    const hy=Math.round(core+Math.sin(phase-.4)*.76+tilt*.9);
    const fly=Math.round(Math.sin(phase*2)*1.3+Math.sin(phase-1)-2*surge+kick);
    let x=74+dx,y=74+dy,degrees=4+breath*2;
    if(swing) {
        x=swingCurve([[0,79],[5,44],[7,62],[10,85],[13,83],[23,79]]);
        y=swingCurve([[0,74],[5,54],[7,39],[10,68],[14,75],[23,74]]);
        degrees=swingCurve([[0,-49],[5,-151],[7,-101],[8,-61],[10,-9],[14,14],[23,-49]]);
    } else if(gun) {
        x+=lock*3-kick*2;
        y+=4-8*lock-kick*3;
        degrees+=6-10*lock-12*kick;
    } else if(bow) {
        x+=17+lock*3;
        y-=10+2*lock;
        degrees=9*(1-lock)-kick*5;
    } else if(free) {
        x+=surge*12;
        y-=surge*10;
        degrees=0;
    } else {
        x+=5;
        degrees=-49+breath*2;
    }
    return {id,f,gun,bow,swing,idle,free,phase,breath,tilt,hand,blink,glint,age,kick,pull,lock,surge,dx,dy,hx,hy,fly,
        focus:!idle&&(swing?f>=3&&f<=17:f<=last+3),x:Math.round(x),y:Math.round(y),angle:rad(degrees)};
}

function elbow(sx,sy,x,y) {
    const dx=x-sx,dy=y-sy,d=Math.max(1,Math.hypot(dx,dy));
    const r=Math.sqrt(Math.max(0,14*14-(d/2)**2));
    return [Math.round((x+sx)/2-dy*r/d),Math.round((y+sy)/2+dx*r/d)];
}
module.exports={poseAt,elbow};
