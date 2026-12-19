// 원화의 검은 항해복, 황동 나침반, 공구 가방. 벨트 아래 관절과 부츠는 상체 반동을 따로 받는다.
'use strict';
const {pen}=require('./ink.cjs');
const {elbow}=require('./pose.cjs');
const round=Math.round;
function boots(layer,pose){
    const {poly:p,path:s,line:l,box:b,dot:d,grid}=pen(layer);
    const hip=round(pose.dx*.48);
    const buckle={k:0,e:1,b:2,v:3,g:4,l:5,y:15,w:17,o:30,t:32};
    for(const side of [1,-1]){
        const front=side===1;
        const toe=front?37:26;
        const origin=32+3*side+hip;
        const knee=toe+(front?-1:1)+round(pose.dx*.5)+round(pose.surge*(front?1:0));
        const top=34+round(pose.dy*.35);
        l(1,2,origin,top,knee,40,toe,45);
        l(front?2:3,1,origin,top+1,knee,39,toe,44);
        p(2,origin-2,top,origin+1,top,origin,39,knee,40,knee-2,40);
        if(!front){
            s(3,origin-1,top+1,knee-1,37,knee-1,39);
            s(4,origin-1,top+1,knee-1,37);
            d(3,knee-1,41);d(4,knee-1,40);
        }else{
            s(3,origin,top+1,knee+1,38);
            d(4,knee+1,39);d(3,knee+1,40);
        }
        // 밑창은 y49. 윤곽 외곽 한 칸을 포함한다.
        grid(toe-2,43,[
            'vgvbg..',
            'bvebe..',
            'otwyt..',
            'bvbbv..',
            'bggvvg.',
            'eeebbbb'
        ],buckle);
        if(front)b(2,toe-1,43,3,1);
        s(4,toe-2,43,toe-1,43);d(16,toe-1,45);d(34,toe-2,45);
        d(5,toe,47);
        if(front)s(3,toe-1,39,toe-1,41);
    }
}
function streamers(layer,p){
    const {poly:g,path:s,dot:d}=pen(layer,p.dx,p.dy);
    const wave=(delay,amt)=>round(Math.sin(p.phase*2-delay)*amt+.8*p.fly-
        p.surge*2+2.2*Math.sin((p.f-29)*.67-delay)*p.tilt);
    const a=wave(.3,1),b=wave(1.2,1.6),c=wave(2,2);
    g(12,30,23,25,24,21,26+a,15,26+b,11,30+c,16,29+b,21,29+a,26,26);
    g(14,29,23,21,27+a,15,27+b,12,29+c,18,28+b,21,28+a);
    s(16,14,28+b,16,27+b,19,27+a);
    g(13,28,23,23,22+a,19,19+b,14,19+c,10,23+c,16,22+c,21,25+a,25,25);
    g(15,27,23,22,22+a,19,20+b,15,20+c,11,22+c,16,21+c,22,24+a,25,24);
    s(16,12,21+c,15,19+c,18,19+b);s(17,15,19+c,17,19+b);
    d(14,21,23+a);
}
function base(layer,p){
    streamers(layer,p);
    boots(layer,p);
    const {line:l,path:s,poly:g,box:b,grid,oval:o,dot:d}=pen(layer);
    const x=32+p.dx,y=24+p.dy;
    const belt=32+round(p.dy*.38),bx=32+round(p.dx*.48);
    // 먼 쪽 팔의 손목은 주 무기의 원점이다.
    const elbowX=round((x+4+p.x)/2)+1;
    const elbowY=round((y+1+p.y)/2)+2;
    l(6,2,x+3,y,elbowX,elbowY,p.x,p.y);
    l(8,1,x+3,y,elbowX,elbowY,p.x,p.y);
    s(9,x+4,y,elbowX+1,elbowY,p.x,p.y);
    o(1,p.x-1,p.y,1);
    if(p.bow){
        s(11,p.x-3,p.y-12,p.drawX,p.drawY,p.x-3,p.y+12);
    }
    // 상체는 목 중심과 골반을 각각 따르며 버클은 하체와 함께 움직인다.
    g(7,x-4,y,x+3,y,x+3,y+3,bx+3,belt,bx-4,belt,x-3,y+3);
    g(8,x-3,y+3,x+3,y+3,bx+2,belt-1,bx-3,belt-1);
    g(9,x,y+4,x+3,y+3,bx+2,belt-1,bx,belt-1);
    g(1,x-4,y-1,x+3,y-1,x+5,y+2,x+4,y+4,x-3,y+4,x-5,y+1);
    g(2,x-4,y-1,x+2,y-1,x+4,y+2,x+2,y+3,x-4,y+2);
    s(3,x,y,x+3,y+1,x+3,y+2);
    s(30,x+3,y-1,x+1,y+2,x-3,y+5);
    s(32,x+2,y-1,x,y+2,x-3,y+4);
    b(15,x+1,y,2,2);d(30,x+1,y+1);d(17,x+2,y);
    g(1,bx-5,belt,bx+4,belt,bx+5,belt+3,bx+1,belt+4,bx-5,belt+3);
    b(2,bx-4,belt+1,8,2);s(3,bx-4,belt+2,bx-2,belt+1,bx,belt+1);
    b(30,bx-5,belt-1,11,2);s(32,bx-4,belt-1,bx+4,belt-1);
    b(15,bx,belt-1,3,2);d(30,bx+1,belt);d(17,bx,belt-1);
    const bag={e:1,r:30,b:31,y:33,o:34,t:21,w:23};
    grid(bx-7,belt-1,['.o..t.','eryowt','rbbbbby','ryyyyyr','rbbybbr','.rbbbr.','..rrr..'],bag);
    d(16,bx-4,belt+3);
}
function collar(layer,p){
    const {poly:g,path:l,box:b,dot:d}=pen(layer,p.dx,p.dy);
    g(12,28,22,32,22,37,22,36,24,33,25,29,24);
    g(15,29,22,32,23,36,22,35,24,32,24);
    l(16,29,22,33,23,36,22);
    b(13,28,24,2,2);d(16,28,25);
    b(18,28,22,3,3);b(20,28,22,2,2);d(23,29,22);d(22,28,23);
}
function grip(p) {
    let x=p.x,y=p.y;
    if(p.bow){
        x=p.drawX;
        y=p.drawY;
    }else if((p.gun&&(p.id[1]==='3'||p.id[1]==='2'))||p.free){
        x=28+round(.45*p.dx);
        y=31+round(.42*p.dy);
    }else if(p.gun){
        x=p.x-3;y=p.y+1;
    }
    const h=p.hand;
    return [round((1-h)*x+h*(26+p.hx)-Math.sin(Math.PI*h)*4),
        round((1-h)*y+h*(13+p.hy))];
}
function arm(layer,p){
    const [x,y]=grip(p);
    const {line:l,path:s,oval:o,dot:d}=pen(layer);
    const sx=28+p.dx,sy=25+p.dy;
    let [mx,my]=elbow(sx,sy,x,y);
    if(p.hand>.3){
        mx=21+p.dx;my=round((sy+y)/2)+2;
    }
    o(8,sx,sy,1);
    l(7,1,sx,sy,mx,my,x,y);
    s(9,sx,sy,mx,my,x,y);
    s(8,sx+1,sy,mx+1,my,x,y+1);
    s(9,sx-1,sy,mx,my-1,x,y);
    s(10,sx-1,sy,mx,my-1);
    d(10,sx-1,sy-1);d(10,sx,sy-1);
}
function cuff(layer,p){
    const [x,y]=grip(p);
    const {oval:o,dot:d,box:b}=pen(layer);
    const tx=x-2,ty=y+(p.hand>.6?2:-1);
    o(30,tx,ty,1);b(15,tx-1,ty-1,3,3);
    b(18,tx-1,ty-1,2,2);d(22,tx-1,ty-1);d(21,tx,ty);d(16,tx+1,ty);
}
function hand(layer,p){
    const {oval:o,path:l,dot:d}=pen(layer);
    const [x,y]=grip(p);
    o(8,x,y,1);l(9,x,y-1,x+1,y);d(10,x,y-1);
    if(p.hand>.6){
        l(9,x,y-1,x+1,y-3);d(10,x+1,y-3);
    }
    if(!p.free&&(x!==p.x||y!==p.y)){
        o(7,p.x,p.y+1,1);l(9,p.x,p.y,p.x+1,p.y+1);
    }
}
module.exports={base,collar,arm,cuff,hand};
