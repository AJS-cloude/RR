// 전체 항로의 숫자는 각 분기 상세도로 이어진다.
const {write} = require('./Handoff.cjs');
module.exports = function overview(){
    const dark='#142943',blue='#395c79',teal='#08716b',amber='#935520',red='#904960';
    function box(cx,y,title,subtitle,color,light=false) {
        const fill=light?'#fff':color;
        return `<g><rect x="${cx-125}" y="${y-59}" width="250" height="118" rx="13" fill="${fill}" stroke="${color}" stroke-width="2"/>
        <text x="${cx}" y="${y-5}" fill="${light?color:'#fff'}" font-weight="700" font-size="25">${title}</text>
        <text x="${cx}" y="${y+31}" fill="${light?dark:'#fff3d6'}" font-size="18">${subtitle}</text></g>`;
    }
    function path(d,color,desc='',x=0,y=0){
        const id='nav'+color.slice(1);
        return `<path d="${d}" stroke="${color}" stroke-width="3.5" marker-end="url(#${id})" fill="none"/>${desc?`<text x="${x}" y="${y}" font-weight="700" font-size="19" fill="${color}">${desc}</text>`:''}`;
    }
    const first=[139,445,751,1057,1363];
    const art=`<svg xmlns="http://www.w3.org/2000/svg" width="1504" height="792" viewBox="0 0 1504 792" font-family="Malgun Gothic, sans-serif" text-anchor="middle"><title>항해 전체 흐름</title>
    <defs>${[teal,blue,amber,red].map(c=>`<marker id="nav${c.slice(1)}" markerWidth="6" markerHeight="6" refX="5" refY="3" orient="auto"><path d="M0 0 L6 3 L0 6 Z" fill="${c}"/></marker>`).join('')}</defs>
    ${box(139,166,'체험과 항구','기록실 · 영구 성장  08',dark)}
    ${box(445,166,'출항 준비','시작 무기 · 난이도  01',dark)}
    ${box(751,166,'항로 선택','첫 항해는 일반전  06',teal)}
    ${box(1057,166,'턴제 전투','교환 · FEVER  02~05',amber)}
    ${box(1363,166,'최종 승리','무기 선택 · 보상  07',teal)}
    ${first.slice(0,4).map(c=>path('M'+(c+125)+' 166h52',blue)).join('')}
    ${path('M1363 107V54H751V102',teal,'획득 확정 후 다음 층',1057,39)}
    ${box(445,395,'기착지 방문','상점 · 휴식 · 이벤트  06',teal,true)}
    ${path('M695 225V355H575',teal,'전투 외 경로',625,337)}
    ${path('M570 435H753V230',teal,'처리 완료',660,466)}
    ${box(1057,395,'항해 정산','잔액 환산 · 도달 보상  09',red,true)}
    ${path('M820 225V395H927',red,'종료 확정',874,378)}
    ${path('M1057 225V331',red,'패배',1094,283)}
    ${path('M1057 454V525H139V230',red,'정산 결과 확인 후 항구로 복귀',500,514)}
    ${box(1363,395,'다음 웨이브','탄약 유지 · 보상 대기',amber,true)}
    ${path('M1155 225V278H1328V331',amber,'중간 승리',1240,267)}
    ${path('M1363 454V562H1497V91H1057V102',amber,'전투 재개',1430,549)}
    <path d="M14 597 H1488" stroke="#b4c7c4" stroke-width="2"/>
    ${box(139,697,'중단 후 재접속','앱 종료 시 정산 없음',blue,true)}
    ${box(550,697,'기록 확인','거래와 전투 판 분리  09',blue,true)}
    ${box(961,697,'이어하기 선택','전투 또는 완료 지도',blue,true)}
    ${box(1363,697,'항해 재개','저장된 상태에서 계속',teal)}
    ${path('M264 697H420',blue)}${path('M675 697H831',blue)}${path('M1086 697H1233',teal)}
    </svg>`;
    write('diagrams/00.svg',art);
    write('diagrams/00.mmd',`flowchart LR
 A["체험과 항구"] --> B["출항 준비"] --> C["항로 선택"] --> D["턴제 전투"]
 C --> E["상점 · 휴식 · 이벤트"] --> C
 D -->|중간 승리| F["다음 웨이브"] --> D
 D -->|최종 승리| G["보상과 교체"] --> C
 D -->|패배| H["정산"] --> A
 C -->|종료 확정| H
 I["재접속"] --> J["기록 확인"] --> K{"이어하기"}
 K --> D
 K --> C
`);
    return art;
};
