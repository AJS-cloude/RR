// 규루의 항해복. 두 발과 벨트, 견갑, 스카프를 서로 다른 관절에 연결한다.
const {pen}=require('./ink.cjs');
const {elbow}=require('./pose.cjs');
function boots(layer,p){
    const {poly:g,line:l,path:s,box:b,dot:d}=pen(layer);
    for(const side of [1,-1]){
        const heel=side===1?75:51;
        const thigh=64+side*6+Math.round(p.dx/2);
        const knee=heel+Math.round(p.dx*.6)+side*2;
        const pant=side===1?1:2;
        l(0,6,thigh,77+p.dy,knee,86,heel,92);
        l(pant,5,thigh,77+p.dy,knee,86,heel,92);
        s(4,thigh-4,80+p.dy,knee-4,85,knee,85);
        s(25,knee+4,84,knee+4,87);
        g(30,knee-6,87, knee+5,87,heel+5,92,heel+10,95,heel+10,98,heel-7,98,heel-7,94);
        g(31,knee-5,89,knee+4,90,heel+3,94,heel+7,94,heel+8,96,heel-4,96);
        l(30,2,knee-5,88,knee+5,88);
        l(33,1,knee-5,87,knee+5,87);
        s(16,knee-5,87,knee-3,87);
        g(24,heel-3,91,heel+2,91,heel+4,95,heel-2,96);
        b(15,heel-2,92,4,2);d(17,heel-2,92);
        s(34,heel+4,94,heel+6,94,heel+8,96);
        s(0,heel-7,97,heel+10,97);
        s(25,heel-4,98,heel+8,98);
        b(28,heel+4,98,4,1);
    }
}
function scarfTails(layer,pose){
    const {poly:p,path:s}=pen(layer,pose.dx,pose.dy);
    const flow=(t,stretch)=>Math.round(3*Math.sin(2*pose.phase-t)+1.6*Math.sin(pose.phase-t)
        -pose.surge*stretch+pose.kick*2+4*Math.sin((pose.f-29)*.55-t)*pose.tilt);
    const a=flow(.5,3),b=flow(1.75,4),c=flow(3,6);
    p(12,54,62,40,63,33,68+a,21,68+b,13,76+c,27,74+b,34,75+a,45,71,53,67);
    p(14,52,63,39,65,33,69+a,22,69+b,16,74+c,26,72+b,34,73+a,42,70);
    s(16,23,69+b,33,69+a,39,65);
    p(13,55,62,43,54+a,33,54+a,22,49+b,8,54+c,16,56+c,10,61+c,22,59+b,34,65+a,45,63,52,68);
    p(16,52,61,41,55+a,33,55+a,22,50+b,10,54+c,19,55+c,13,59+c,22,57+b,34,63+a,45,61,53,66);
    p(15,21,54+b,31,57+a,40,57+a,34,62+a,22,57+b);
    p(14,39,59+a,45,58,52,61,46,61,35,63+a);
    s(17,13,53+c,22,50+b,32,55+a,41,55+a);
    s(12,25,52+b,21,56+b);s(17,27,53+b,23,57+b);
}
function base(layer,pose) {
    scarfTails(layer,pose);
    if(pose.bow){
        const bow=pen(layer,pose.x,pose.y,pose.angle);
        bow.path(11,-6,-29,Math.round(-21-pose.pull*14),-1,-6,29);
    }
    boots(layer,pose);
    const {poly:g,line:l,path:s,box:b,oval:o}=pen(layer,pose.dx,pose.dy);
    g(24,50,59,72,60,80,81,75,84,66,80,60,84,46,84,50,73);
    g(26,52,60,69,60,73,73,68,78,54,77,52,70);
    g(25,55,66,68,69,65,78,53,76);
    s(27,51,62,53,70,53,73);
    g(11,62,64,73,64,69,72,67,73);
    s(16,69,72,70,77,74,82);s(15,59,76,56,81,49,82);
    l(0,2,54,68,71,76);l(31,1,54,68,71,76);s(34,54,67,70,75);
    l(0,2,52,77,71,78);l(31,1,52,77,71,78);
    b(15,63,76,7,5);b(0,64,77,5,3);b(21,65,78,3,1);
    b(30,52,74,8,7);b(32,53,75,6,5);b(34,53,75,6,2);
    o(18,69,72,3);o(20,69,72,2);o(22,69,71,1);
    // 3/4 시점의 반대쪽 팔은 머리와 스카프 뒤에서 그린다.
    const xx=pose.x-pose.dx,yy=pose.y-pose.dy;
    l(0,5,70,65,75,73,xx,yy);
    l(24,4,70,65,75,73,xx,yy);
    l(26,2,70,63,75,71,xx,yy-2);
}
function collar(layer,pose){
    const {poly:g,oval:o,path:s}=pen(layer,pose.dx,pose.dy);
    g(12,48,57,54,55,63,59,75,58,74,64,65,69,55,66,49,63);
    g(15,49,58,55,56,63,60,74,59,73,63,64,67,53,64);
    g(16,52,58,62,61,74,60,70,63,64,65,55,63);
    s(17,53,58,61,61,72,60);s(14,55,61,64,64,70,62);
    o(30,53,62,4);o(16,53,62,3);o(18,53,62,2);s(22,52,62,53,61,54,61);
}
function grip(p) {
    const h=p.hand;
    let x=p.x,y=p.y;
    if(p.bow){
        x=Math.round(p.x-21-14*p.pull);
        y=69+p.dy;
    }else if(p.gun&&(p.id[1]==='3'||p.id[1]==='2')){
        x=46+p.dx;y=76+p.dy;
    }else if(p.gun){
        x-=3;y+=2;
    }
    return [Math.round((1-h)*x+h*(50+p.hx)),Math.round((1-h)*y+h*(33+p.hy))];
}
function arm(layer,p) {
    const [x,y]=grip(p);
    const {line:l,path:s,oval:o}=pen(layer);
    const sx=53+p.dx,sy=68+p.dy;
    let [mx,my]=elbow(sx,sy,x,y);
    if(x<sx) {mx=sx-10;my=Math.round(.52*(sy+y)+6);}
    if(p.hand>.3){mx=sx-12;my=Math.round((sy+y)/2)+1;}
    l(0,5,sx,sy,mx,my,x,y);
    l(25,4,sx,sy,mx,my,x,y);
    l(26,2,sx-2,sy-1,mx-2,my-1,x,y);
    s(27,mx-3,my,mx-1,my+2);
    o(0,sx,sy,7,6);o(31,sx,sy,6,5);o(33,sx,sy-1,6,4);o(15,sx,sy-2,5,3);
    s(17,sx-4,sy-3,sx-2,sy-4,sx+2,sy-4);
    s(30,sx-6,sy+1,sx+1,sy+2,sx+6,sy);
    o(18,sx,sy,3);o(20,sx,sy,2);o(22,sx-1,sy-1,1);
}
function cuff(layer,pose){
    const [x,y]=grip(pose);
    const {line:l,path:s,oval:o}=pen(layer);
    const tx=Math.round(x*.74+(pose.dx+53)*.26),ty=Math.round(y*.74+(pose.dy+68)*.26);
    l(30,4,tx,ty,x,y);
    o(31,tx,ty,4);
    s(33,tx-4,ty-1,tx-2,ty-4,tx+2,ty-4);
    s(16,tx-4,ty-1,tx-2,ty-3);
    s(14,tx-4,ty+1,tx-3,ty+3,tx+1,ty+4);
}
function hand(layer,pose){
    const {oval:o,path:s,box:b}=pen(layer);
    const [x,y]=grip(pose);
    o(1,x,y,4);o(3,x,y-1,3);
    s(5,x-2,y-2,x-1,y-3,x+2,y-3);
    b(31,x-2,y+1,5,2);s(33,x-2,y+1,x+1,y+1);
    if(pose.hand>.7) {
        b(31,x+1,y-6,3,6);b(9,x+2,y-6,2,3);s(10,x+2,y-6,x+3,y-6);
    } else {
        o(30,x+3,y-1,2);s(8,x+3,y-2,x+4,y-1);
    }
    if(!pose.free&&(x!==pose.x||y!==pose.y)&&!pose.swing) {
        o(1,pose.x,pose.y+2,3);s(5,pose.x-2,pose.y+1,pose.x,pose.y);
    }
}
module.exports={base,collar,arm,cuff,hand};
