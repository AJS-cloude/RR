// 64칸 원화. 실제 시트 한 픽셀의 이동은 정수 두 칸이며, 발 접지는 바꾸지 않는다.
'use strict';
const clamp=n=>Math.min(1,Math.max(0,n));
function ease(t){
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
const rad=d=>d*Math.PI/180;
const round=Math.round;

function poseAt(clip,f){
    const [,id,action]=clip.id.split('/');
    const gun=id[0]==='W',bow=id.startsWith('Bow');
    const swing=action==='Swing',idle=action==='Idle',free=id==='Free';
    const phase=idle?f*2*Math.PI/clip.count:0;
    const tick=idle?f*48/clip.count:f;
    const breath=idle?Math.sin(phase):0;
    const hand=idle&&!free?keys(tick,[[0,0],[17,0],[21,.2],[25,.88],[27,1],[32,1],[35,.75],[40,0]]):0;
    const tilt=idle&&!free?keys(tick,[[0,0],[24,0],[27,1],[31,1],[35,0]]):0;
    const blink=idle?keys(tick,[[0,0],[9,0],[10,.5],[11,1],[12,1],[13,.3],[14,0]]):0;
    const glint=tilt&&tick>=27&&tick<31?Math.floor(tick)-27:-1;
    const impact=clip.events[0]??0;
    const last=clip.events.at(-1)??0;
    const fired=clip.events.filter(t=>t<=f).at(-1)??-20;
    const age=f-fired;
    const recoil=gun?[.85,.9,.55,.55,.65,.75,1.1][+id[1]]:1;
    const kick=idle||swing?0:recoil*keys(age,[[0,1],[1,.85],[3,.25],[6,0]]);
    const pull=bow&&!idle?Math.min(ease(f/5),ease((age-1)/4),ease((last-f)/2)):0;
    const lock=idle||swing?0:ease(f/5)*ease((clip.count-1-f)/9);
    const windup=swing?keys(f,[[0,0],[5,-.72],[7,-.1],[10,1],[13,1],[18,.42],[23,0]]):0;
    const pulse=free&&!idle?keys(f,[[0,0],[2,-.45],[4,1],[6,0]]):0;
    const surge=windup+pulse;
    const duck=swing?keys(f,[[0,0],[4,2],[7,-1],[11,3],[14,3],[19,1],[23,0]]):0;
    const dx=round(surge*4+lock*1.5-kick*2);
    const dy=round(.6*breath+duck+kick*.55);
    const hx=round(surge*5+lock*2-kick*2.6-tilt);
    const hy=round(.8*Math.sin(phase-.3)*Number(idle)+duck+kick*.7-tilt);
    const fly=round(Math.sin(phase*2-.8)*Number(idle)+kick+Math.sin(.8*(tick-29))*tilt-1.5*surge);
    let x=39+dx,y=31+dy,degrees=12;
    if(swing) {
        x=keys(f,[[0,39],[5,23],[7,31],[8,37],[10,43],[14,41],[23,39]]);
        y=keys(f,[[0,32],[5,25],[7,21],[8,23],[10,32],[14,36],[23,32]]);
        degrees=keys(f,[[0,-47],[5,-148],[7,-101],[8,-60],[10,-9],[14,20],[23,-47]]);
    } else if(gun) {
        x+=-kick*1.4;
        y+=breath*.3-lock*1.6-kick*1.3;
        degrees=13+2*breath-13*lock-10*kick;
    } else if(bow) {
        x=44+lock*2-kick;
        y=31+dy-lock;
        degrees=0;
    } else if(free) {
        x+=pulse*4;
        y-=pulse*5;
        degrees=0;
    } else {
        y+=1;
        degrees=-47+breath*2;
    }
    x=round(x);
    y=round(y);
    const drawX=x-8-round(8*pull),drawY=y;
    const focus=!idle&&(swing?f>=3&&f<=16:f>=impact-2&&f<=last+3);
    return {id,f,gun,bow,swing,idle,free,phase,breath,tilt,hand,blink,glint,age,kick,pull,lock,
        surge,dx,dy,hx,hy,fly,focus,x,y,angle:rad(degrees),drawX,drawY};
}

// 두 관절의 길이로 팔꿈치의 위치를 구한다. 어깨보다 높이 들어 올리는 손은 팔꿈치가 바깥을 지난다.
function elbow(sx,sy,x,y) {
    const dx=x-sx,dy=y-sy,d=Math.max(1,Math.hypot(dx,dy));
    const r=Math.sqrt(Math.max(0,6.6**2-(d/2)**2));
    const k=x<sx||y<sy-1?Math.sign(dy||1):1;
    return [round((x+sx)/2-Math.abs(dy*r/d)),round((y+sy)/2+Math.abs(dx*r/d)*k)];
}
module.exports={poseAt,elbow};
