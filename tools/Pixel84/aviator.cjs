// 얼굴 도트는 전신 원화를 유지하고, 렌즈 위로 빛이 지나갈 때만 반사광을 추가한다.
'use strict';
const {pen}=require('./ink.cjs');
const lens=[[63,23],[81,25],[63,23],[59,23],[64,25],[63,26],[51,26],
    [74,31],[66,30],[68,36],[60,25],[64,25],[57,26],[70,29],[63,24],[69,34]];

function shine(layer,cel,frame,dy,size=1) {
    if(frame<0||frame>3)return;
    const [cx,cy]=lens[cel];
    const x=(cx+frame*2-3)*size,y=(cy+dy)*size;
    const {path,dot}=pen(layer);
    const r=(frame===1?3:frame===2?2:1)*size;
    path(23,x-r,y,x+r,y);path(23,x,y-r,x,y+r);
    dot(29,x,y);
    if(size>1) {
        path(29,x-2,y,x+2,y);
        path(29,x,y-2,x,y+2);
    }
}
module.exports={shine};
