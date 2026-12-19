const {fs,path,assert,docs,out,root,qa,write,copy,esc,read,chapterNames,frames}=require('./Handoff.cjs');
const menu=chapterNames.map((v,i)=>`<option value="${i}">${i+1}. ${esc(v)}</option>`).join('');
const art=path.join(root,'UnityProject/Assets/Subcom/Art');
function bundle(source,target){
    fs.mkdirSync(path.dirname(path.join(out,target)),{recursive:true});
    copy(source,target);
}
const list=file=>read(path.join(docs,file)).trim().split(/\r?\n/).slice(1).map(l=>l.split(','));
const scenes=list('scenes.csv'),parts=list('parts.csv');
assert(scenes.length===77 && parts.length===81);
for(const [,file] of parts){
    assert(/^(UI|Enemies)\/Turn1219\/[\w]+\.png$/.test(file));
    for(const ext of ['','.meta']) bundle(path.join(art,file+ext),'Art/'+file+ext);
}
for(const [,,file] of scenes){
    assert(/^screens\/[\w]+\.png$/.test(file));
    bundle(path.join(docs,file),file);
}
for(const file of fs.readdirSync(docs).filter(f=>/\.(js|css|html)$/.test(f))){
    bundle(path.join(docs,file),'Source/docs/turn1219/'+file+(file.endsWith('.html')?'.txt':''));
}
for(const file of ['story-steps.json','Routes.cjs','Overview.cjs','FlowGif.cjs','Handoff.cjs','Viewer.cjs','PrintFlow.cjs']){
    bundle(path.join(__dirname,file),'Source/tools/TurnArt/'+file);
}
for(const file of ['PROJECT_CONTEXT.md','IMPLEMENTATION_PLAN.md','docs/VALIDATION.md','docs/UNITY_SETUP.md','docs/CODE_GUIDE.md','docs/planning/turn-1219.json']){
    bundle(path.join(root,file),'Source/'+file);
}
copy(path.join(docs,'screen-map.csv'),'screen-map.csv');
const comparisons=list('screen-map.csv').map(([n,title,concept,live,other,flow,scope],i)=>{
    assert(+n===i+1 && scenes.some(x=>x[0]===concept) && [live,other].every(id=>frames.some(f=>f.id===id)));
    return `<tr><td>${n}　${esc(title)}</td><td><a href="screens/${concept}.png">${concept}</a></td>
    <td><a href="Storyboard.html#${live}">${live}</a><br><a href="Storyboard.html#${other}">${other}</a></td>
    <td><a href="Flowchart.html#flow${+flow}">${flow}</a></td><td>${esc(scope)}</td></tr>`;
});
assert.equal(comparisons.length,26);
const cards=scenes.map(([id,t,file])=>`<a href="${file}"><img alt="${id}" loading="lazy" src="${file}"><b>${id}</b>  ${esc(t)}</a>`).join('');
const style=`*{box-sizing:border-box}body{margin:0;background:#f7f5ec;color:#162b46;font:16px/1.56 'Malgun Gothic',sans-serif;word-break:keep-all}h1,h2,h3,p{margin:0}a{color:#126460;text-underline-offset:4px}
header{background:#122540;color:white;border-bottom:4px solid #f6bc57}nav,.wrap{max-width:1120px;margin:auto;padding:20px 28px}nav{display:flex;align-items:center;gap:24px;flex-wrap:wrap}nav b{color:#ffd079;margin-right:auto;font-size:22px}nav a{color:white;text-decoration:none}nav a:hover{text-decoration:underline}nav small{font:700 13px Arial;color:#84dbd9;letter-spacing:2px}
button,select{border:1px solid #bbcfcf;border-radius:7px;cursor:pointer;background:white;padding:10px 14px;font:600 15px 'Malgun Gothic';color:#172b44}button:hover,select:hover{border-color:#14645f}#play{background:#f6bc57;border-color:#e3b263;min-width:88px}input{accent-color:#176c6b;width:100%;margin:14px 0}
main{display:grid;grid-template-columns:minmax(245px,36%) 1fr;gap:clamp(25px,6vw,82px);align-items:center;padding-top:12px;margin:0 auto 38px}
figure{background:#101f35;display:flex;justify-content:center;margin:0;border-radius:16px;overflow:hidden}#pic{display:block;max-height:76vh;max-width:100%;object-fit:contain}
#mode{display:inline-block;font-weight:bold;color:#006963;font-size:16px;margin-bottom:10px}#mode.branch{color:#8f3445}h1{font-size:clamp(24px,3vw,35px);line-height:1.35;letter-spacing:-1.2px}
dl{display:grid;grid-template-columns:50px 1fr;gap:12px 15px;padding:18px 0;border-top:1px solid #c1c6bb;font-size:18px}
dt{color:#116961;font-weight:bold}dd{margin:0}#ref{color:#425872}#jump{width:100%;margin-bottom:12px}#control{display:flex;gap:8px;flex-wrap:wrap;align-items:center}
#num{margin-left:auto;font:bold 16px Consolas}#seek{display:block}aside{margin:25px 0 32px;padding:20px 24px;border-left:5px solid #17736b;background:#e1eee8}aside p{margin:5px 0}h2{font-size:24px;margin-top:32px}#assets{display:grid;grid-template-columns:repeat(auto-fill,minmax(175px,1fr));gap:20px;margin-top:18px}
#assets img{width:100%;height:auto;display:block;margin-bottom:6px}#assets a{text-decoration:none;font-size:14px}
table{border-collapse:collapse;min-width:790px;font-size:15px;line-height:1.6}th,td{padding:10px 12px;text-align:left;border-bottom:1px solid #bfcac8}th{color:white;background:#142943}td:first-child{font-weight:bold}tr:nth-of-type(even){background:#e8efe9}
summary{cursor:pointer;font-size:22px;color:#175d61;font-weight:bold;margin-bottom:20px}
@media(max-width:760px){main{display:flex;flex-direction:column;align-items:stretch;gap:20px}#pic{max-height:54vh}nav{gap:12px}nav b{width:100%}.wrap,nav{padding:14px}dl{font-size:16px;gap:10px}#num{font-size:13px}}
`;
write('index.html',`<!doctype html><html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>룬의 항로 · 턴제 전환 인계</title><style>${style}</style></head>
<body><header><nav><b>룬의 항로 &nbsp; <small>12.19 / UNITY</small></b>
<a href="VoyageFlow.gif">전체 GIF</a><a href="Flowchart.pdf">흐름도 10장</a><a href="Storyboard.pdf">스토리보드 35쪽</a><a href="#transfer">인수인계</a></nav></header>
<div class="wrap"><main><figure><a id="open" title="원본 PNG 열기"><img id="pic" alt="게임 화면"></a></figure>
<div><div id="mode"></div><h1></h1><dl><dt>입력</dt><dd id="input"></dd><dt>결과</dt><dd id="result"></dd><dt>다음</dt><dd id="next"></dd></dl>
<select id="jump" aria-label="장면으로 이동">${menu}</select>
<div id="control"><button id="back">이전</button><button id="play">재생</button><button id="forward">다음</button><select id="scope" aria-label="표시할 경로"><option value="all">전체</option><option value="play">첫 항해만</option><option value="branch">조건별 분기만</option></select><span id="num"></span></div>
<input type="range" min="1" max="140" aria-label="장면 위치" id="seek">
<p id="ref"></p><a id="read">이 장면의 스토리보드</a> &nbsp; <a href="Flowchart.html">흐름도 열기</a></div></main>
<aside id="transfer"><h3>12월 19일 턴제 전환 인수인계</h3>
<p>압축을 풀고 이 파일을 열면 오프라인에서 봅니다. 방향키로 장면을 넘기고 스페이스로 멈춥니다. 화면을 누르면 450×1000 원본이 열립니다.</p>
<p>첫 항해 64장은 무기 체험부터 정산과 재출항 준비까지 이어집니다. 가운데 삽입한 76장은 전투와 상점 등의 조건을 별도로 설정한 검수입니다. 화면은 Unity 실행본에서 자동 입력으로 촬영했고 재생 시간은 읽기 편하게 조절했습니다.</p>
<p>별도 Windows ZIP의 폴더를 통째로 풀고 RuneRoute.exe를 실행하세요. 항해 시작을 누르면 새 턴제 항구로 갑니다. 기존 실시간 기록은 항구의 기록실에서 선택합니다.</p>
</aside>
<details open><summary>원문 화면 01~26과 적용 결과</summary>
<p>번호는 전달된 12월 19일 화면구성안 순서입니다. 합성은 아트 시안, 실행은 Unity 장면입니다. <a href="screen-map.csv">대조표 내려받기</a></p>
<div style="overflow-x:auto"><table><thead><tr><th>번호와 목적</th><th>합성</th><th>실행</th><th>흐름도</th><th>확인 범위</th></tr></thead><tbody>${comparisons.join('')}</tbody></table></div></details>
<h2>기획과 개발</h2>
<p><a href="runtime-rules.csv">기획·아트 대조표 55개 항목</a>　<a href="storyboard.csv">장면별 입력과 결과 140행</a>　<a href="frames.tsv">촬영 순서와 상태</a>　<a href="Source/docs/VALIDATION.md">검사 기록</a>　<a href="Source/docs/UNITY_SETUP.md">재현 방법</a></p>
<p>RR–PLAN–1219와 RR–ART–1219 v1.0 기준입니다. 난이도별 계수, 환율, 가격과 확률, 보스 패턴과 해금 문턱은 시험값입니다. 최고 층과 엔딩, 적의 최종 원화 수량, 침묵·부식 등 세부 상태는 미정입니다.</p>
<p>Windows에서 기본 배속과 2배속을 제공합니다. 광고는 검수판에서만 완료·취소를 시험했습니다. 일반판의 광고 서비스와 3배속 구매는 미연동입니다. Android 기기에서 터치 영역, 흑백 구분, 속도별 판독과 전투 소요 시간은 후속 검수 대상입니다.</p>
<h2>아트와 편집 원본</h2>
<p><a href="scenes.csv">합성 화면 목록</a>　<a href="parts.csv">신규 PNG 81개와 기준점</a>　<a href="motion.csv">타격·효과음 시점</a>　<a href="sources.txt">원본 참조 경로</a>　<a href="diagrams/00.svg">흐름도 SVG</a>　<a href="diagrams/00.mmd">Mermaid 원본</a></p>
<p>Art 폴더는 부품 표의 상대 경로를 따릅니다. diagrams에는 00부터 09까지의 도해가 들어 있습니다. Source에는 문서와 편집 코드를 넣었습니다. 기존 그림은 RR 저장소 경로로 참조합니다. 공방은 전체 저장소에서 docs/turn1219/index.html을 열어 편집하세요.</p>
<details><summary>기획 합성 화면 77장 보기</summary><div id="assets">${cards}</div></details>
</div>
<script>
const frames=${JSON.stringify(frames).replaceAll('<','\\u003c')};
const by=id=>document.getElementById(id);
let subset=frames, index=0, timer, playing=false;
function update(){
  const f=subset[index], cond=f.group==='Branch';
  by('pic').src=by('open').href=f.file; by('pic').alt=f.title;
  by('mode').className=cond?'branch':'';
  by('mode').textContent=f.mode+'  /  '+(cond?'조건 설정':'진행 기록')+'    ·    '+f.id;
  document.querySelector('h1').textContent=f.title;
  for(const k of ['input','result','next','ref'])by(k).textContent=f[k];
  by('read').href='Storyboard.html#'+(f.seq?'move'+f.seq[1]:f.id);
  by('jump').value=f.chapter;
  by('num').textContent=(index+1)+' / '+subset.length;by('seek').max=subset.length;by('seek').value=index+1;
  by('play').textContent=playing?'정지':'재생';
  clearTimeout(timer);
  if(playing)timer=setTimeout(()=>{if(index+1>=subset.length){playing=false;}else{index++;}update()},f.delay);
}
function go(i){playing=false;index=(i+subset.length)%subset.length;update()}
by('play').onclick=()=>{if(!playing&&index===subset.length-1)index=0;playing=!playing;update()};
by('back').onclick=()=>go(index-1);by('forward').onclick=()=>go(index+1);
by('seek').oninput=e=>go(+e.target.value-1);
by('jump').onchange=e=>go(subset.findIndex(f=>f.chapter===+e.target.value));
by('scope').onchange=e=>{
    const mode=e.target.value;
    subset=frames.filter(f=>mode==='all'||((mode==='branch')===(f.group==='Branch')));
    for(const v of by('jump').options)v.disabled=!subset.some(f=>f.chapter===+v.value);
    go(0);
};
document.onkeydown=e=>{
    if(['INPUT','SELECT','BUTTON','SUMMARY','A'].includes(e.target.tagName))return;
    if(e.key==='ArrowLeft')go(index-1);else if(e.key==='ArrowRight')go(index+1);
    else if(e.code==='Space'){e.preventDefault();by('play').click()}
};
update();
</script></body></html>`);
console.log('VIEWER_OK',frames.length,parts.length,scenes.length);
