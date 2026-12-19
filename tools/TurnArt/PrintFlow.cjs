const {fs,path,assert,out,docs,qa,write,copy,esc,pad,url,chapterNames,frames,shots,browser} = require('./Handoff.cjs');
const routes = require('./Routes.cjs');
const gold='#f6bc57', ink='#142943', teal='#006c67';
const style=`
@page{size:1600px 1120px;margin:0}
*{box-sizing:border-box;-webkit-print-color-adjust:exact;print-color-adjust:exact}
body{background:#cbd4d8;margin:0;font-family:'Malgun Gothic',sans-serif;color:${ink};word-break:keep-all}
a{color:inherit;text-decoration:none}
.page{position:relative;width:1600px;height:1120px;background:#f8f6ee;margin:auto;break-after:page;padding:0 48px}
.page:last-child{break-after:auto}
header{height:118px;color:#fff;display:flex;align-items:center;background:${ink};margin:0 -48px;padding:0 48px;border-bottom:5px solid ${gold}}
header h1{font-size:38px;letter-spacing:-1.3px;margin:0 0 1px 30px}
header i{font:bold 21px Arial;letter-spacing:2px;color:#8ce0d3;padding:4px 30px 4px 0;border-right:1px solid #617285}
header span{font-size:21px;margin-left:auto;color:#ffdb93}
footer{position:absolute;left:48px;right:48px;bottom:0;height:59px;border-top:1px solid #c0c6c5;display:flex;align-items:center;gap:24px;font-size:18px;color:#465d6e}
footer strong{color:${teal};font:800 17px Arial;letter-spacing:2px}footer b{margin-left:auto;font:700 20px Consolas,monospace}
section.grid{display:flex;gap:16px;justify-content:center;padding-top:24px}
article{width:364px;background:white;border:1px solid #cbd6d6;border-radius:10px;padding:0 14px;height:898px;position:relative}
.caption{height:40px;display:flex;align-items:center;color:#546778;font:700 16px Consolas}
.caption em{font:700 15px 'Malgun Gothic';margin-left:auto;color:#805032}
figure{height:559px;background:#142943;margin:0 -14px;display:flex;justify-content:center}
figure img{height:559px;width:auto;display:block}
h2{font-size:21px;line-height:1.23;margin:10px 0 7px;display:flex;align-items:center;height:53px;letter-spacing:-.65px}
.row{display:flex;gap:9px;font-size:16px;line-height:1.32;color:#243b51;letter-spacing:-.35px;margin-bottom:6px;min-height:43px}
.row b{color:${teal};min-width:30px}
.ref{position:absolute;bottom:8px;left:14px;right:14px;border-top:1px solid #d9e0df;padding-top:7px;color:#576975;font-size:14px;font-weight:600}
.note{margin:14px 0;line-height:1.55;font-size:23px;padding:19px 24px;background:#e6efeb;border-left:6px solid ${teal}}
.strip{display:grid;grid-template-columns:repeat(5,1fr);padding-top:18px;gap:14px}
.cell{text-align:center;background:#e7ecea;color:#31445a;padding-top:8px;font:700 17px/30px Consolas}
.cell img{display:block;height:404px;margin:auto}
#menu{background:#102036;color:#fff;padding:14px;font-size:16px;display:flex;gap:21px;position:sticky;top:0;z-index:4;justify-content:center}
#menu a:hover{color:${gold}}
@media print{#menu{display:none!important}}
@media screen{.page{margin-bottom:16px;scroll-margin-top:80px}article{scroll-margin-top:80px}article:target{outline:4px solid ${gold}}}
`;
const doc=(title,body,links)=>`<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>룬의 항로 · ${title}</title><style>${style}</style><body>
<nav id="menu"><a href="index.html">룬의 항로  /  인계 홈</a>${links}</nav><main>${body}</main>
<script>function fit(){ document.querySelector('main').style.zoom=Math.min(1,(document.documentElement.clientWidth-5)/1600) } addEventListener('resize',fit);fit();addEventListener('beforeprint',()=>document.querySelector('main').style.zoom=1);addEventListener('afterprint',fit);</script></body></html>`;
const section=(seq,head,title,tag,body,foot,index,n)=>`<div id="${seq}" class="page">
<header><i>${head}</i><h1>${esc(title)}</h1><span>${esc(tag)}</span></header>
${body}
<footer><strong>RUNE VOYAGE</strong>${esc(foot)}<b>${pad(index)} / ${pad(n)}</b></footer></div>`;
function chart(index,[title,start,ref,note,branches]){
    const line=(x,y,xx,yy,arrow=true)=>`<path d="M${x} ${y}L${xx} ${yy}" fill="none" stroke="#568482" stroke-width="3" ${arrow?'marker-end="url(#end'+index+')"':''}/>`;
    function text(x,y,txt,size,color,bold=700){
        return `<text x="${x}" y="${y}" text-anchor="middle" font-weight="${bold}" font-size="${size}" fill="${color}">${esc(txt)}</text>`;
    }
    function node(x,y,w,v,fill,stroke,c1=ink,c2='#40596b'){
        const [label,sub]=v.split('|');
        return `<g><rect x="${x}" y="${y-66}" width="${w}" height="132" rx="13" fill="${fill}" stroke="${stroke}" stroke-width="2"/>
        ${text(x+w/2,y-7,label,Math.min(25,Math.floor((w-30)/(label.replaceAll(' ','').length+1))),c1)}
        ${text(x+w/2,y+31,sub,Math.min(20,Math.floor((w-22)/(sub.replaceAll(' ','').length+1))),c2,500)}</g>`;
    }
    let art=`<svg xmlns="http://www.w3.org/2000/svg" width="1504" height="792" viewBox="0 0 1504 792" role="img" font-family="Malgun Gothic, sans-serif"><title>${esc(title)}</title><defs><marker id="end${index}" markerWidth="8" markerHeight="8" refX="7" refY="4" orient="auto"><path d="M0 0 L8 4 L0 8 Z" fill="#568482"/></marker></defs>
    ${text(118,300,'시작',20,teal)}${node(2,412,232,start,ink,ink,'white',gold)}
    ${line(234,412,265,412,false)}${line(265,145,265,679,false)}
    ${text(485,48,'01   조건과 입력',21,'#8c5527')}${text(894,48,'02   처리와 확인',21,ink)}${text(1303,48,'03   결과와 다음 경로',21,teal)}`;
    branches.forEach(([a,b,c],k)=>{
        const y=145+k*178;
        art+=line(265,y,300,y)+line(666,y,709,y)+line(1075,y,1118,y);
        art+=node(304,y,362,a,'#fff0cf','#eac179')+node(713,y,362,b,'#fff','#cad6d7')+node(1122,y,362,c,'#dcf0ea','#8ec9c1',teal,'#214c53');
    });
    art+='</svg>';
    write('diagrams/'+pad(index+1)+'.svg',art);
    write('diagrams/'+pad(index+1)+'.mmd','flowchart LR\n    A["'+start.replace('|','<br/>')+'"]\n'+branches.map((branch,b)=>'    A --> '+branch.map((x,j)=>'N'+b+j+'["'+x.replace('|','<br/>')+'"]').join(' --> ')).join('\n')+'\n');
    return section('flow'+(index+1),'FLOW  '+pad(index+1),title,ref,art+`<div class="note">${esc(note)}</div>`,'12.19 턴제 전환  /  각 줄은 왼쪽부터 읽습니다. 결과의 두 자리 숫자는 연결되는 흐름도 번호입니다.',index+2,routes.length+1);
}
function card(x){
    const text=[x.input,x.result,x.next].map((s,j)=>`<div class="row"><b>${['입력','결과','다음'][j]}</b><div>${esc(s)}</div></div>`).join('');
    return `<article id="${x.id}"><div class="caption">${pad(x.n)} &nbsp; ${x.id}<em>${x.mode}</em></div>
    <figure><a href="${x.file}"><img src="${x.file}" alt="${x.id}"></a></figure>
    <h2>${esc(x.title)}</h2>${text}<div class="ref">${esc(x.ref)}</div></article>`;
}
function boards(){
    const pages=[];
    chapterNames.forEach((title,j)=>{
        const list=shots.filter(x=>x.chapter===j);
        const count=Math.ceil(list.length/4);
        for(let k=0;k<count;k++){
            const part=list.splice(0,Math.ceil(list.length/(count-k)));
            const branch=part[0].group==='Branch';
            const body='<section class="grid">'+part.map(card).join('')+'</section>';
            const foot=branch?'조건별 재현  /  전투·재화·장비를 따로 설정한 장면입니다. 광고는 검수용이며 보유량은 시작값과 다릅니다.':'첫 항해 기록  /  저장 복원과 정산을 포함합니다. 처음 네 교환의 연속 화면은 뒤쪽 부록에 모았습니다.';
            pages.push([k===0?'ch'+(j+1):'ch'+(j+1)+'-'+k,'STORY  '+pad(j+1),title,(branch?'조건별 검수':'첫 항해')+'   /   '+(k+1)+' of '+count,body,foot]);
        }
    });
    for(let i=1;i<=4;i++){
        const move=frames.filter(x=>x.seq && +x.seq[1]===i);
        const cells=move.map(x=>`<div class="cell"><a href="${x.file}"><img src="${x.file}" alt="${x.id}">${x.id}</a></div>`).join('');
        pages.push(['move'+i,'MOTION  '+pad(i),move[0].title,'첫 전투  /  교환 연속 화면','<section class="strip">'+cells+'</section>','왼쪽 위부터 촬영 순서로 읽습니다. 같은 확정 상태에서 연출이 계속될 수 있습니다. 재생 시간은 GIF용으로 편집했습니다.']);
    }
    return pages.map((p,i)=>section(...p,i+1,pages.length)).join('');
}
async function print(chrome,basename,html){
    write(basename+'.html',html);
    const page=await chrome.newPage({viewport:{width:1600,height:1120}});
    await page.goto(url(basename+'.html'));
    await page.emulateMedia({media:'print'});
    const check=await page.evaluate(async()=>{
        document.querySelector('main').style.zoom=1;
        await document.fonts.ready;
        await Promise.all([...document.images].map(img=>img.decode()));
        const all=s=>Array.from(document.querySelectorAll(s));
        const overlaps=all('article').filter(a=>a.querySelector('.row:last-of-type')?.getBoundingClientRect().bottom>a.querySelector('.ref').getBoundingClientRect().top ||
             a.querySelector('.ref').previousElementSibling.getBoundingClientRect().bottom>a.querySelector('.ref').getBoundingClientRect().top ||
             a.querySelector('h2').scrollHeight>55).map(a=>a.id);
        const bad=all('footer').filter(a=>a.previousElementSibling.getBoundingClientRect().bottom>a.getBoundingClientRect().top).map(a=>a.parentElement.id);
        const wide=all('svg g text').filter(t=>t.getComputedTextLength()>+t.parentElement.querySelector('rect').getAttribute('width')-12).map(t=>t.textContent);
        return {overlaps,bad,wide,pages:all('.page').length,images:document.images.length};
    });
    console.log(basename,check);
    assert(!(check.overlaps.length+check.bad.length+check.wide.length),'clipping');
    // 배포 PDF에 촬영 PC의 절대 경로가 들어가지 않게 한다. HTML은 상대 링크를 유지한다.
    await page.evaluate(()=>document.querySelectorAll('a[href]').forEach(a=>a.removeAttribute('href')));
    await page.pdf({path:path.join(out,basename+'.pdf'),printBackground:true,preferCSSPageSize:true,tagged:true});
    await page.close();
}
async function run(){
    fs.mkdirSync(path.join(out,'diagrams'),{recursive:true});
    const chrome=await browser();
    try{
        const nav=(a,prefix)=>a.map((_,i)=>`<a href="#${prefix}${i+1}">${pad(i+1)}</a>`).join('');
        const start=section('flow0','OVERVIEW','룬의 항로 · 전체 흐름','12.19 턴제 전환',require('./Overview.cjs')()+
            '<div class="note">첫 항해는 화염 권총으로 출발해 첫 승리 후 바람 활 또는 물 샷건을 고릅니다. 상단은 항해의 반복 경로, 하단은 종료 후 복구 경로입니다.</div>',
            '각 상자의 숫자는 상세 흐름도 번호입니다. 전투 중에도 메뉴에서 정산을 선택할 수 있습니다.',1,routes.length+1);
        await print(chrome,'Flowchart',doc('플로우차트',start+routes.map((x,i)=>chart(i,x)).join(''),'<a href="#flow0">전체</a>'+nav(routes,'flow')));
        await print(chrome,'Storyboard',doc('스토리보드',boards(),nav(chapterNames,'ch')+'<a href="#move1">교환 연속 화면</a>'));
    }finally{await chrome.close();}
    for(const file of ['Storyboard.pdf','Flowchart.pdf']) fs.copyFileSync(path.join(out,file),path.join(docs,file));
    const rows=[['GIF 순서','장','플로우','그룹','장면 ID','화면','입력·조건','결과','다음·예외','근거','원본','표시 시간 ms','내부 상태'],
        ...frames.map(x=>[x.n,pad(x.chapter+1),chapterNames[x.chapter],x.mode,x.id,x.title,x.input,x.result,x.next,x.ref,x.file,x.delay,x.detail])];
    write('storyboard.csv','\uFEFF'+rows.map(r=>r.map(v=>'"'+String(v).replaceAll('"','""')+'"').join(',')).join('\r\n')+'\r\n');
    fs.copyFileSync(path.join(out,'storyboard.csv'),path.join(docs,'storyboard.csv'));
    for(const file of ['runtime-rules.csv','motion.csv','scenes.csv','parts.csv','sources.txt']) copy(path.join(docs,file),file);
}
run().catch(e=>{console.error(e);process.exitCode=1});
