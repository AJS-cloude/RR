/* RR–ART–1219. 검수용 스냅샷. 모델, 계정, 저장 파일에 연결하지 않는다. */
(() => {
    'use strict';
    const art='../../UnityProject/Assets/Subcom/Art/';
    const kit=art+'UI/Turn1219/';
    const pixelRoot='../../UnityProject/Assets/Subcom/Resources/Pixel84/';
    function drawMap(battle,theme){
        const map=window.pixel84.fields[theme];
        const tiles=battle.querySelector('.mapTiles');
        const target=battle.querySelector('.plane');
        const ctx=target.getContext('2d');
        const size=map.size;
        const paint=()=>{
            const stride=tiles.naturalWidth/size;
            ctx.imageSmoothingEnabled=false;
            map.tiles.forEach((tile,i)=>{
                ctx.drawImage(tiles,tile%stride*size,Math.floor(tile/stride)*size,size,size,
                    i%map.cols*size,Math.floor(i/map.cols)*size,size,size);
            });
            target.dataset.ready=theme;
        };
        if(tiles.complete&&tiles.naturalWidth)paint();
        else tiles.addEventListener('load',paint,{once:true});
    }
    const element=['Fire','Water','Wind','Lightning','Earth'];
    const names=['화염','물','바람','번개','대지'];
    const picture=(file,c='')=>`<img class="${c}" src="${file}.png" alt="" draggable="false">`;
    const icon=(id,c='')=>picture(kit+id,c);
    const old=(id,c='')=>picture(art+id,c);
    const hit=(go,c,t)=>`<button class="${c}" data-go="${go}">${t}</button>`;
    const sprite=(dir,w,x,b,frame=0,c='')=>`<i class="sheet ${c}" style="--size:${w}px;left:${x}px;top:${b-w*100/128}px"><img src="${dir.startsWith('Hero/')?pixelRoot:art+'Animations/Sheets/'}${dir}.png" style="left:${-100*(frame%8)}%;top:${-100*Math.floor(frame/8)}%" alt=""></i>`;
    const basePack=[
        ['W30','권총',1,0,'4/6'],['W11','샷건',2,1,'2/6','Square',4,5],
        ['W51','돌격소총',2,2,'0/9','Line4',2,6],['W62','저격총',3,4,'3/6','Line5',3,4],
        ['Bow3','장궁',3,3,'2/4','ShapeL',1,3],['Sword2','장검',2,0,'∞','ShapeT',2,3]
    ];
    const six=[5,0,2,1,3,4].map((pt,i)=>['W31','권총',2,0,`${[4,6,0,2,5,1][i]}/6`,'Line4',pt,6]);
    const actions={
        Attack:'공격',Heavy:'강타',Multi:'연타',Buff:'강화',Summon:'소환',Heal:'회복',
        Defend:'방어',Weaken:'약화',Cancel:'취소됨',Wait:'대기'
    };
    const mob=(img,name,hp,kind,val,turn=1,extra='')=>({img,name,hp,kind,val,turn,extra});
    const normal=[mob(0,'돌격병',8,'Attack',12),mob(1,'사수',15,'Attack',10),mob(2,'주술사',20,'Buff',0,2,'staff')];
    const crisis=[mob(2,'주술사',20,'Buff',0,1,'staff'),mob(1,'사수',15,'Attack',10),mob(0,'돌격병',8,'Attack',10)];
    const boss=(phase,kind='Heavy',val=24,turn=1)=>mob('boss','해류왕',phase?45:96,kind,val,turn,phase?'cracked':'');
    const swarm=(kind,val,turn=1)=>[mob(0,'파수꾼',8,'Wait',0,1),boss(true,kind,val,turn),mob(1,'파수꾼',8,'Wait',0,2)];
    const training={
        floor:1,round:1,size:8,moves:3,scene:'Sky',hp:100,shield:0,damage:12,energy:0,
        weapon:[['W30','권총',1,0,'6/6']],foes:[normal[0],mob(1,'사수',15,'Attack',10,2)],tutorial:true
    };
    const defaults={size:7,scene:'Water',floor:4,round:3,hp:50,shield:0,damage:22,moves:3,energy:120,foes:normal,weapon:basePack,target:0};
    const layers=[
        ['F01','일반전 · 행동 예고',{}],
        ['F01r','복귀 · 5층 두 번째 교환',{floor:5,moves:1,energy:126,hp:62,notice:'전투 복귀　·　두 번째 교환 완료',target:1}],
        ['F01s','방어 · 피해 전부 흡수',{shield:25,damage:0,moves:2,energy:123,guard:true,notice:'방어 성공　·　이번 턴 피해 0'}],
        ['F02','위험 · 강화가 먼저 발동',{hp:18,shield:10,damage:20,foes:crisis,target:1,moves:2,scene:'Fire',round:4,energy:132}],
        ['F03','첫 항해 · 바람 룬 교환',{...training,hint:true,notice:'표시된 바람 룬을 위로 옮기세요'}],
        ['F03a','첫 항해 · 무효 교환 복귀',{...training,invalid:true,notice:'다시 시도　·　이동과 탄약 유지'}],
        ['F03b','첫 항해 · 장전 후 사격',{...training,cleared:true,weapon:[['W30','권총',1,0,'5/6']],energy:3,moves:2,damage:0,foes:[training.foes[1]],target:-1,notice:'바람으로 장전　·　돌격병 처치'}],
        ['F03c','8×8 · 교환 후보와 힌트',{size:8,scene:'Sky',hint:true,selectCell:44,notice:'교환 가능　·　바람 룬 세 개'}],
        ['F04','여섯 권총 · 순차 발동',{weapon:six,attack:true,moves:2,energy:129,scene:'Earth',target:1,chain:12,hurt:'128',notice:'연쇄 2　·　스킬 발동'}],
        ['F04a','6×6 · 낙하와 자연 연쇄',{size:6,chain:8,hurt:'84',fall:true,energy:140,scene:'Lightning',moves:1,notice:'자연 연쇄　·　룬 효과 발동'}],
        ['F05','적 차례 · 공격과 반격',{size:5,enemy:true,scene:'Earth',hp:36,round:5,moves:0,damage:0,energy:133,target:1,foes:[mob(1,'사수',15,'Attack',10,0),mob(2,'수호병',22,'Defend',0,2,'wait')],counter:true}],
        ['F05b','적 차례 · 부활과 행동 보호',{size:5,enemy:true,scene:'Fire',hp:1,round:8,moves:0,damage:0,energy:142,elite:true,guard:true,foes:[mob(2,'정예병',39,'Multi','5×3',0)],revive:true,notice:'부활　·　이번 공격이 끝날 때까지 보호'}],
        ['F06a','마지막 수 · FEVER 완충',{moves:0,energy:150,popup:'charged'}],
        ['F06b','각성 · 마지막 수에서 발동',{moves:0,energy:0,burst:true,enter:true}],
        ['F06e','마지막 수 · 조작 10초',{moves:0,energy:0,burst:true,seconds:10}],
        ['F06f','각성 · 이동 2회 보존',{moves:2,energy:0,burst:true,enter:true}],
        ['F06','FEVER · 조작 시작',{moves:2,energy:0,burst:true,seconds:10}],
        ['F06c','FEVER 종료 · 일반 이동 복귀',{moves:2,energy:0,notice:'FEVER 종료　·　남은 이동 2회'}],
        ['F06d','완충 보관 · 수동 발동',{moves:2,energy:150,notice:'FEVER 준비 완료'}],
        ['F07a','보스 · 첫 구간 예고',{floor:10,round:1,scene:'Lightning',size:6,foes:[boss(false,'Heavy',24,2)],damage:0,boss:'before',notice:'강타 준비 2턴　·　직선 4개로 취소'}],
        ['F07s','보스 · 외형 전환과 소환',{floor:10,round:5,scene:'Lightning',size:6,foes:swarm('Heavy',24),target:1,damage:24,boss:'danger',notice:'강타까지 1턴　·　직선 4개로 취소'}],
        ['F07','보스 · 강타 취소',{floor:10,round:5,scene:'Lightning',size:6,foes:swarm('Cancel',0,0),target:1,damage:0,boss:'cancel',moves:2,energy:124,notice:'직선 4개　·　강타 취소됨'}],
        ['F07b','보스 · 강타 약화',{floor:10,round:5,scene:'Lightning',size:6,foes:swarm('Heavy',12),target:1,damage:12,boss:'weaken',moves:2,energy:124,notice:'사각형 완성　·　강타 약화됨'}],
        ['F08','웨이브 전환 · FEVER 반환',{floor:6,round:1,scene:'Sky',energy:90,moves:3,wave:true,damage:10,foes:[normal[1],normal[2]],notice:'FEVER 잔여 6초　·　90 / 150 반환'}],
        ['F08b','마지막 웨이브 · 보상 진입',{floor:6,round:3,scene:'Sky',energy:90,moves:0,wave:true,damage:0,foes:[],popup:'victory'}],
        ['F09','턴 종료 · 남은 이동 확인',{moves:2,foes:[normal[1],normal[2]],damage:10,popup:'end'}],
        ['F10','무기 상세 · 잔탄 0과 스킬',{popup:'weapon',inspect:2}],
        ['F11','상태와 특성 · 턴과 중첩',{popup:'traits',status:true}],
        ['F12','일시정지 · 배속과 잠금',{popup:'pause'}],
        ['F13','재배치 · 수동 사용 가능',{shuffle:true,size:6,scene:'Sky',notice:'재배치 가능　·　1회 남음'}],
        ['F13b','재배치 · 유효한 수 없음',{auto:true,size:6,scene:'Sky',notice:'자동 재배치　·　이동 소모 없음'}]
    ];

    // 완성된 모양 없이 시작하고, 쉬움의 지정 교환 한 쌍은 실제로 세 칸을 완성한다.
    function board(n,offset=0){
        const tiles=[];
        const seed=(n*7831+offset+45)>>>0;
        let x=seed;
        const next=()=>{ x=(Math.imul(x,1664525)+1013904223)>>>0; return x>>>16; };
        const fixed=new Map([[26,2],[27,0],[28,2],[35,2],[25,1],[29,4],[19,3]]);
        function choose(i){
            if(i===n*n)return true;
            const row=Math.floor(i/n),col=i%n,start=next()%5;
            for(let k=0;k<5;k++){
                const val=(start+k)%5;
                if(n===8&&fixed.has(i)&&fixed.get(i)!==val) continue;
                if((col>=2&&tiles[i-1]===val&&tiles[i-2]===val)||
                   (row>=2&&tiles[i-n]===val&&tiles[i-n*2]===val)||
                   (row&&col&&tiles[i-1]===val&&tiles[i-n]===val&&tiles[i-n-1]===val))continue;
                tiles[i]=val;
                if(choose(i+1))return true;
            }
            return false;
        }
        if(!choose(0))throw Error('교환 예시를 만들 수 없습니다');
        return tiles;
    }
    function header(d){
        return `<header class="watch" data-layer="hud">
          <div class="depth">${icon('Medal')}<b>${d.floor}</b>층</div>
          <span class="turn-n">${d.round}턴</span>
          <strong class="side">${d.wave?'웨이브 2 / 2':d.enemy?'적의 차례':d.tutorial?'첫 항해':d.boss?'보스전':'내 차례'}</strong>
          <button class="speed" aria-label="배속">×1</button>${hit('F12','pause',icon('Pause'))}</header>`;
    }
    function intent(m,i,d){
        const danger=['Attack','Heavy','Multi'].includes(m.kind);
        const now=danger&&m.turn===1;
        const status=m.kind==='Cancel'?'취소됨':m.turn===0?'발동':m.extra==='wait'?'3→2턴':m.turn+'턴';
        const label=m.kind==='Cancel'?'강타':actions[m.kind]+(danger?' '+m.val:'');
        return `<button data-target="${i}" class="intent ${now?'now':''} ${m.kind==='Cancel'?'cancelled':''} ${d.target===i?'picked':''}" aria-pressed="${d.target===i}">
           <div class="forecast">${icon(m.kind)}<b>${label}</b> <span>${now?icon('DueNow','due-mark'):''}${status}</span></div>
           <div class="enemy-name"><b>${i+1}</b>${m.name}<span>HP <strong>${m.hp}</strong></span></div>
        </button>`;
    }
    function summons(){
        return [[92,43,-21],[42,80,-33],[149,72,11],[5,163,-12],[179,145,30]].map(([x,y,angle],i)=>
            `<span class="summoned" style="left:${x}px;top:${y}px;transform:rotate(${angle}deg);--shot:${i*140}ms">${old('Weapons/Models/W31')}</span>`).join('');
    }
    function field(d){
        const env=pixelRoot+'Fields/'+d.scene;
        const rows=d.foes.length===1?[162]:d.foes.length===2?[100,224]:[62,166,270];
        const hero=d.attack?'Hero/W31/Shot1':'Hero/W30/Idle';
        return `<section class="sea">
          <div class="world" data-layer="field"><img hidden class="mapTiles" src="${env}.png" alt=""><canvas class="plane" width="240" height="96"></canvas>
           <i class="shadow"></i>${d.attack?summons():''}
           ${d.guard||d.burst?icon(d.burst?'FeverAura':'GuardAura','aura'):''}
           ${sprite(hero,d.attack?208:247,d.attack?31:0,254,d.attack?7:0,'hero')}
           ${d.attack?sprite('FX/Fire/Flash',105,123,222,1,'flash'):''}
          </div>
          ${d.foes.map((m,i)=>{
            const king=m.img==='boss',size=king?d.foes.length===1?170:139:d.boss?98:d.elite?168:126;
            const x=king?d.foes.length===1?271:264:d.boss?256:d.elite?215:243;
            const y=rows[i];
            return `<div class="foe" style="top:${y}px">
                <div data-layer="field" class="enemy-art">
                <i class="footing ${y<185?'raised':''}" style="left:${x+(king?0:size/2)}px;top:${Math.round(size*(king ? .34 : .25))}px;width:${Math.round(size*.60)}px"></i>
                ${(m.extra==='staff'||d.elite)?icon('EliteAura','elite'):''}
                ${king?`<div class="crab ${m.extra}" style="width:${size}px;height:${size}px;left:${x-size/2}px">${old('Enemies/Turn1219/TideCrown')}</div>`:
                    sprite('Enemy/e'+m.img+'/Idle',size,x,Math.round(size*.29),0,'enemy')}
                ${m.extra==='staff'?old('Weapons/Models/Staff3','staff'):''}
                </div>
                <div class="aim ${i===d.target?'on':''}" data-layer="hud" style="left:${x+(king?0:size/2)}px;width:${king?size:Math.min(110,size*.85)}px">${icon('Target')}${icon('Selected','pointer')}</div>
                <div data-layer="hud">${intent(m,i,d)}</div></div>`;
          }).join('')}
          <div data-layer="fx">
          ${d.hurt?`<div class="combo"><b>${d.hurt}</b> / ${d.chain}타</div>${icon('Strike','flare')}<strong class="strike-text">−18</strong>`:''}
          ${d.counter?'<div class="hits"><span>반격 −4</span><b>일반 공격 −10</b></div>':''}
          ${d.revive?icon('Revive','revival'):''}
          ${d.burst?'<div class="stardust"></div>':''}
          </div>
          ${d.target===-1?'<span class="random">무작위 조준</span>':''}
          ${d.status?`<div class="ailments">${icon('Burn')} 2턴　${icon('Poison')} 3중첩</div>`:''}
          ${d.notice?hit(d.boss?({before:'F07s',danger:'F07',cancel:'F07b',weaken:'F07a'})[d.boss]:d.wave?'F08b':d.cleared?'H01b':d.tutorial?'F03':'F01','notice',d.notice):''}
        </section>`;
    }
    function health(d){
        const risk=d.damage>=d.hp;
        return `<div class="life" data-layer="hud">
            <span class="hearts">${icon('Heart')}<b>${d.hp}<small> / 100</small></b><i><u style="width:${d.hp}%"></u></i></span>
            <button class="armor" data-go="F11">${icon('Shield')} 방어 <b>${d.shield}</b></button>
            <button data-go="F11" class="taken ${risk?'risk':''} ${d.damage===0?'safe':''}">${risk?icon('Warning')+'위험 · ':''}예상 피해 <b>${d.damage}</b></button>
        </div>`;
    }
    function slot(weapon,i){
        if(!weapon)return `<div class="slot empty">${i+1}</div>`;
        const [model,name,tier,elem,ammo,shape,level,max]=weapon;
        return `<button data-weapon="${i}" class="slot t${tier}" aria-label="${i+1}번 ${name} T${tier} ${ammo}">
            <small>${i+1}</small>${icon(element[elem],'gem')}${old('Weapons/Models/'+model,'tool')}
            <div class="amount ${ammo.startsWith('0/')?'depleted':''}">${ammo}${shape?icon(shape):''}</div>
            ${shape?`<div class="charge">${Array.from({length:max},(_,j)=>`<i class="${j<level?'full':''}"></i>`).join('')}</div>`:''}
        </button>`;
    }
    function weapons(d){
        return `<section class="equipment" data-layer="hud">${Array.from({length:6},(_,i)=>slot(d.weapon[i],i)).join('')}</section>`;
    }
    function meter(d){
        const ready=d.energy===150&&!d.enemy;
        return `<div class="moves" data-layer="hud">
        <span>${d.burst?'무제한':'남은 이동'} <b>${d.burst?'∞':d.moves+'회'}</b></span>
        ${d.shuffle?hit('F13b','shuffle',icon('Shuffle')+' 1'):''}
        <button class="fever ${ready?'ready':''}" ${ready?'data-go="F06f"':'disabled'}>
        <b>${ready?icon('FeverReady','ready-mark'):''}FEVER</b><span class="timer">${d.burst?d.enter?'각성 중':'10.0초':ready?'발동 150/150':d.energy+' / 150'}</span>
        <i><u style="width:${d.burst?100:d.energy/1.5}%"></u></i></button></div>`;
    }
    function grid(d){
        const cells=board(d.size);
        if(d.cleared){cells[27]=2;cells[35]=0;}
        if(d.boss==='cancel') [13,14,15,16].forEach(i=>cells[i]=1);
        if(d.boss==='weaken') [14,15,20,21].forEach(i=>cells[i]=4);
        return `<section class="gridwrap" data-layer="board"><div class="tiles" style="--n:${d.size}">${cells.map((e,i)=>{
            const hint=d.hint&&[27,35].includes(i),match=(d.cleared&&[26,27,28].includes(i))||(d.boss==='cancel'&&[13,14,15,16].includes(i))||(d.boss==='weaken'&&[14,15,20,21].includes(i));
            const box=hint?(i===35?'Chosen':'Hint'):match?'Complete':d.invalid&&[34,35].includes(i)?'Invalid':d.selectCell===i?'Chosen':'';
            return `<button class="tile ${(Math.floor(i/d.size)+i%d.size)%2?'alt':''} ${match?'matching':''} ${d.fall&&[2,7,13].includes(i)?'fall':''}"
              data-cell="${i}" aria-label="${Math.floor(i/d.size)+1}행 ${i%d.size+1}열 ${names[e]}" ${d.enemy||d.enter||d.popup?'disabled':''}>
              ${icon(element[e],'rune')}${d.status&&[3,13,25].includes(i)?icon('FreezeOverlay','marker'):''}
              ${box?icon(box,'marker'):''}${hint&&i===35?'<span class="swap-arrow">↑</span>':''}
            </button>`;
        }).join('')}</div></section>`;
    }
    function footer(d){
        const locked=d.enemy||d.burst||d.tutorial;
        const items=d.tutorial?['','','']:d.revive?['Health','Cleanse','Ammo','Defense','Attack']:['Health','Ammo',''];
        return `<footer class="supply" data-layer="hud"><div class="pockets">${Array.from({length:5},(_,i)=>
          `<button class="potion ${i>=items.length?'sealed':''}" ${locked||!items[i]?'disabled':''} data-potion="${items[i]||''}">
          ${items[i]?icon('Potion'+items[i]):i>=items.length?icon('Lock'):'<i>＋</i>'}${locked&&items[i]?icon('Lock','seal'):''}</button>`).join('')}</div>
          <button class="end key" ${locked?'disabled':'data-confirm="end"'}>${d.burst?'FEVER':d.enemy?'적 행동 중':'턴 종료'}</button></footer>`;
    }

    function overlay(type,d) {
        const button=(id,label,sub=false)=>hit(id,'key'+(sub?' secondary':''),label);
        const close='<button class="key secondary" data-dismiss>계속하기</button>';
        const dialog=(heading,content,foot)=>`<div class="veil"><div class="dialog">
            <h2>${heading}</h2><div class="copy">${content}</div>
            <div class="answers">${foot}</div></div></div>`;
        switch(type){
            case 'charged':return dialog('FEVER 준비 완료',`마지막 이동으로 게이지가 찼습니다.<br><strong>150 / 150</strong><br>지금 발동하거나 다음 턴까지 보관하세요.`,
                button('F06b','FEVER 발동')+button('F05','턴 종료',true));
            case 'end':return dialog('턴을 종료할까요?',`남은 이동 <strong>${d.moves}회</strong>　·　예상 피해 <strong>${d.damage}</strong><br>사용하지 않은 이동은 사라집니다.`,close+button('F05','턴 종료'));
            case 'victory':return dialog('모든 웨이브 완료',`${icon('Chest','reward')}<br>두 번째 전투까지 승리했습니다.`,button('H09c','보상 확인'));
            case 'weapon':{
                const [model,name,tier,elem,ammo,shape,charge,max]=d.weapon[d.inspect];
                return dialog(`${d.inspect+1}번　${names[elem]} ${name} T${tier}`,
                    `${old('Weapons/Models/'+model,'reward')}<br>${ammo==='∞'?'근접 무기　·　탄약 소모 없음':'잔탄　'+ammo} <br>${shape?
                    `${icon(shape,'inline')} 스킬 충전　<strong>${charge} / ${max}</strong><br>모양 +1　·　속성까지 맞으면 총 +2<br>탄약이 없어도 스킬은 발동합니다.`:'기본 공격 전용'}`, close);
            }
            case 'traits':return dialog('적 특성과 상태',`<div class="ledger">${[
                ['Thorns','가시','생존한 적에게 무기 적중 시 4 피해'],
                ['Counter','반격','처치한 타격에는 반격 없음'],
                ['Resist','저항','화상 피해 20% 감소'],
                ['Immune','면역','빙결 무효'],
                ['Burn','화상','남은 시간 2턴'],
                ['Poison','중독','3중첩　·　각각 유지']
            ].map(([k,v,a])=>`<div>${icon(k)}<b>${v}</b><span>${a}</span></div>`).join('')}</div>`,close);
            case 'pause':return dialog('일시정지',`전투 연출 속도<div class="speedset"><b>×1</b><b>×2</b><b>${icon('Lock')}×3</b></div>FEVER는 조작 시간만 흐릅니다.`,close+button('H11','항해 중단',true));
        }
        return '';
    }
    function layout(d){
        return `<div class="battle ${d.enemy?'enemy-turn':''} ${d.burst?'blazing':''} ${d.boss?'boss':''}">
           ${header(d)}${field(d)}${health(d)}${weapons(d)}${meter(d)}${grid(d)}${footer(d)}
           ${d.enter?'<div class="awakening" data-layer="fx">FEVER!</div>':''}
           ${d.auto?'<span class="rearrange" data-layer="fx">↻</span>':''}
           ${overlay(d.popup,d)}</div>`;
    }
    window.battleScenes=layers.map(([id,title,options])=>{
        const d={...defaults,...options};
        return {id,title,data:d,render:()=>layout(d)};
    });
    // 검수 상태만 전환한다. 실제 회차 데이터는 읽거나 쓰지 않는다.
    window.bindBattle=(root,id,still)=>{
        const state=window.battleScenes.find(s=>s.id===id).data;
        const battle=root.firstElementChild;
        drawMap(battle,state.scene);
        if(still)return;
        const $=sel=>battle.querySelector(sel);
        const loop=[];
        const later=(fn,delay)=>loop.push(setTimeout(fn,delay));
        let selected=null;
        // 기둥에 가려지지 않도록 적 초상과 예고판은 같은 대상을 가리킨다.
        battle.querySelectorAll('.enemy-art,.aim').forEach(node=>node.addEventListener('click',()=>{
            node.closest('.foe').querySelector('.intent').click();
        }));
        function open(type,data=state){battle.insertAdjacentHTML('beforeend',overlay(type,data));}
        function modal(){return $('.veil');}
        if(state.burst)document.addEventListener('visibilitychange',onVisibility);
        let shouldReset=false;
        function onVisibility(){shouldReset=true;}
        window.endBattlePreview=()=>{
            loop.forEach(timer=>clearTimeout(timer));
            document.removeEventListener('visibilitychange',onVisibility);
        };
        if(state.enter)later(()=>window.go(state.moves?'F06':'F06e'),700);
        if(state.auto)later(()=>window.go('F01'),1300);
        if(state.burst&&!state.enter) {
            let remain=10, then=performance.now();
            function tick(){
                const now=performance.now();
                if(!shouldReset&&!document.hidden&&!modal()&&!battle.classList.contains('resolving'))remain-=(now-then)/1000;
                shouldReset=false;then=now;
                $('.timer').textContent=Math.max(remain,0).toFixed(1)+'초';
                $('.fever u').style.width=Math.max(0,remain*10)+'%';
                if(remain<=0)window.go(state.moves?'F06c':'F05');else later(tick,50);
            }
            tick();
        }
        battle.addEventListener('click',e=>{
            const btn=e.target.closest('button');
            if(!btn||btn.disabled)return;
            if(btn.matches('[data-dismiss]')){
                modal()?.remove();
                return;
            }
            if(btn.classList.contains('pause')){
                e.stopPropagation();open('pause');return;
            }
            if(btn.matches('[data-weapon]'))open('weapon',{...state,inspect:+btn.dataset.weapon});
            if(btn.matches('[data-confirm]'))open(btn.dataset.confirm);
            if(btn.classList.contains('speed'))btn.textContent=btn.textContent==='×1'?'×2':'×1';
            if(btn.matches('[data-target]')){
                battle.querySelectorAll('[data-target]').forEach(item=>{
                    item.classList.toggle('picked',item===btn);
                    item.setAttribute('aria-pressed',item===btn?'true':'false');
                    item.closest('.foe').querySelector('.aim').classList.toggle('on',item===btn);
                });
                $('.random')?.remove();
            }
            if(btn.dataset.potion){
                const pop=document.createElement('span');
                pop.className='potion-pop';
                pop.textContent=({Health:'체력 회복',Ammo:'무기별 탄약 회복',Cleanse:'해로운 효과 정화',Attack:'이번 턴 공격력 강화',Defense:'방어도 증가'})[btn.dataset.potion];
                battle.append(pop);later(()=>pop.remove(),1200);
            }
            if(!btn.matches('[data-cell]'))return;
            const i=+btn.dataset.cell;
            if(id==='F03b'){window.go('H01b');return;}
            if(id==='F03a'){window.go('F03');return;}
            if(id==='F07s'){window.go('F07');return;}
            if(selected===null){btn.classList.add('candidate');selected=i;return;}
            const first=selected;
            selected=null;
            $('.candidate')?.classList.remove('candidate');
            if(first===i)return;
            if(id==='F03'){
                window.go([i,first].sort((a,b)=>a-b).join(',')==='27,35'?'F03b':'F03a');
            } else {
                battle.classList.add('resolving');
                btn.classList.add('matching');
                later(()=>{btn.classList.remove('matching');battle.classList.remove('resolving');},350);
            }
        });
        // 첫 교환은 두 번 누르거나 강조된 두 칸 사이를 드래그해 확인한다.
        if(id==='F03'){
            let down;
            battle.addEventListener('pointerdown',e=>{down=e.target.closest('[data-cell]')?.dataset.cell;});
            battle.addEventListener('pointerup',e=>{
                const up=document.elementFromPoint(e.clientX,e.clientY)?.closest('[data-cell]')?.dataset.cell;
                if(down&&up&&up!==down)window.go([down,up].sort().join(',')==='27,35'?'F03b':'F03a');
                down=null;
            });
        }
    };
})();
