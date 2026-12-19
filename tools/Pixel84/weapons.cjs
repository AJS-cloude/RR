// 몸통과는 별도의 무기 관절. 손잡이를 원점으로 무기별 무게와 길이를 반영한다.
const {pen}=require('./ink.cjs');
function gun(layer,pose,n,c){
    const {poly:g,path:s,line:l,box:b,oval:o}=pen(layer,pose.x,pose.y,pose.angle);
    const kind=+pose.id[1];
    const len=[30,33,27,23,31,35,40][kind]+n;
    const barrel=kind===0||kind===1;
    if(kind!==3){
        g(30,-3,-5,-18,-6,-20,2,-15,2,-10,-1,-2,1);
        g(32,-4,-4,-17,-5,-18,0,-14,-2,-5,-2);
        s(34,-16,-5,-8,-4);
        b(24,-20,-6,3,9);
    }
    g(1,-1,-1,6,0,4,8,-2,8);
    b(31,0,2,3,5);
    b(24,7,-7,len-6,barrel?10:7);b(26,10,-6,len-10,3);
    s(28,11,-6,len-2,-6);
    if(kind===0) {
        b(1,9,-2,len-8,5);b(27,9,-1,len-10,2);b(33,20,-7,3,10);
    }
    if(kind===1||kind===4) {
        b(30,12,-1,13,5);b(32,13,0,11,3);
        for(let i=14;i<24;i+=3)s(30,i,0,i,2);
    }
    if(kind===2||kind===4||kind===5) {
        g(0,6,1,13,1,16,10,10,11);g(25,7,1,12,1,14,9,11,9);s(27,9,2,11,7);
    }
    if(kind>=4) {
        const r=kind===6?19:11;
        b(0,0,-12,r,5);b(26,1,-11,r-2,2);
        b(33,r-3,-13,4,7);b(c,r,-12,2,4);s(29,r,-12,r,-11);
        b(30,3,-9,3,3);
    }
    if(kind===3) {
        g(30,-4,-8,19,-8,19,-3,13,0,3,1,-4,-1);
        b(33,-3,-7,22,3);b(34,2,-7,15,1);b(16,15,-10,3,3);
    }
    g(30,-5,-7,0,-10,10,-8,12,-3,8,3,-3,3);
    g(33,-4,-6,2,-9,10,-7,10,-3,6,1,-3,1);
    s(16,-4,-5,1,-8,9,-6);
    o(0,4,-4,5);o(34,4,-4,4);o(18,4,-4,3);o(c,4,-4,2);o(29,3,-5,1);
    for(let j=0;j<n;j++)b(c,12+j*3,-5,2,3);
    b(1,len-3,-8,5,barrel?12:9);b(33,len-3,-7,2,barrel?10:7);b(34,len-3,-7,2,2);
    b(c,len+1,-5,1,barrel?6:4);
    if(n===2)g(15,7,-7,13,-13,13,-9,19,-12,15,-6);
    if(pose.age===0){
        l(17,1,len+1,-3,len+3,-3);
        s(29,len,-4,len+3,-4);
    }
}
function arrow(layer,pose,n,c){
    const {poly:g,path:s,line:l,oval:o}=pen(layer,pose.x,pose.y,pose.angle);
    const draw=Math.round(-21-pose.pull*14);
    for (const dir of [1,-1]) {
        const k=dir;
        l(30,2,0,0,6,9*k,7,17*k,0,22*k,-5,29*k);
        l(33,1,0,0,6,9*k,7,17*k,0,22*k,-5,29*k);
        s(16,1,2*k,7,8*k,8,16*k);
        g(12,4,4*k,12,9*k,8,18*k,5,12*k);
        g(c,5,5*k,11,9*k,8,15*k);
        if(n)g(16,6,13*k,10,12*k,6,20*k,-2,23*k);
        if(n===2)g(22,5,9*k,0,9*k,-4,14*k,4,11*k);
    }
    if(pose.age>2||pose.age<0){
        s(34,draw,0,19,0);g(c,16,-3,21,0,16,3,18,0);
        s(29,16,-2,20,0);
        g(14,draw,0,draw-4,-4,draw+2,-3,draw+5,0,draw+2,3,draw-4,4);
    }
    o(30,0,0,5);o(c,0,0,3);o(29,0,-2,1);
}
function melee(layer,pose,n,c){
    const {poly:g,path:s,line:l,oval:o,box:b}=pen(layer,pose.x,pose.y,pose.angle);
    const blade=pose.id.startsWith('Sword'),hammer=pose.id.startsWith('Mace');
    const rod=pose.id.startsWith('Staff');
    const end=blade||hammer?10:24;
    const start=blade?-10:-17;
    l(30,2,start,0,end,0);l(32,1,start,0,end,0);s(34,start,-1,end,-1);
    for(let j=start;j<end;j+=5)s(31,j,-1,j-2,1);
    o(33,start,0,3);o(c,start,0,2);
    if(blade) {
        const w=3+n;
        g(24,7,-w,25,-w,35,0,25,w,7,w);
        g(28,9,-w+1,25,-w+1,34,0,24,w-1,9,w-1);
        g(29,9,-w+1,25,-w+1,34,0,21,-1,12,-1);
        g(26,10,0,31,0,23,w-1,10,w-1);
        s(c,10,0,25,0);
        g(30,11,0,5,-9,10,-10,15,-2,15,2,10,10,5,9);
        g(15,12,0,7,-8,10,-8,14,-2,14,2,10,8,7,8);
        o(1,11,0,4);o(c,11,0,3);o(29,10,-1,1);
    } else if(hammer){
        l(24,2,8,0,23,0);
        g(26,17,-8,32,-8,30,1,32,9,17,9,19,0);
        b(25,18,-7,12,15);b(27,20,-6,5,13);
        for(const y of [-10,6]){
            b(30,15,y,19,5);b(33,16,y+1,17,3);b(17,17,y+1,15,1);
        }
        o(0,24,0,6);o(16,24,0,5);o(18,24,0,4);o(c,24,0,3);o(29,23,-1,1);
        if(n)g(28,17,-10,19,-14,21,-10);
        if(n===2)g(29,26,-10,29,-15,31,-10);
    } else if(rod){
        o(30,25,0,9);o(15,25,0,8);o(18,25,0,6);o(c,25,0,5);
        o(23,25,-2,2);s(11,25,-6,28,-5);
        for(const k of [-1,1]) {
            g(33,16,0,15,7*k,24,11*k,18,5*k,20,0);
            if(n)g(17,18,5*k,23,11*k,30,9*k,23,8*k);
            if(n===2)o(22,30,11*k,1);
        }
    } else {
        g(24,17,0,21,-6,36,0,21,6);g(28,18,0,22,-5,35,0,22,5);
        g(27,18,0,34,0,22,5);s(29,22,-4,32,-1);
        g(c,18,0,22,-2,29,0,22,2);
        b(15,15,-3,4,7);g(35,16,2,10,5,3,11,13,8,17,5);
        if(n)g(17,16,0,13,-8,19,-6,19,-1);
        if(n===2)g(17,15,0,13,8,19,6,19,1);
    }
    for(let i=0;i<=n;i++)s(c,5+i*3,-2,5+i*3,1);
}
function weapon(layer,p){
    if(p.free)return;
    const n=Number(p.id.slice(-1))-(p.gun?0:1);
    const c=[21,15,35][n];
    if(p.gun)gun(layer,p,n,c);
    else if(p.bow)arrow(layer,p,n,c);
    else melee(layer,p,n,c);
}
module.exports=weapon;
