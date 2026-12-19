(function(){
    'use strict';

    const shots = [];
    const art = '../../UnityProject/Assets/Subcom/Art/';
    const map = 'Backgrounds/Shared/map';
    const port = 'Backgrounds/Lobby/Sunport';
    const locker = 'Characters/Lobby/Portrait/Port';
    const temple = 'Backgrounds/Battle/temple';
    const shrine = 'Backgrounds/Battle/sanctuary';
    const shop = 'Backgrounds/Shop/Scenery/background01';
    const icons = {
        gold:'UI/Lobby/Icons/Map/coin', gem:'UI/Lobby/Icons/Map/energy', wing:'UI/Lobby/Icons/Map/feather',
        chart:'UI/Lobby/Icons/Map/chart', fight:'UI/Lobby/Icons/Map/battle', victory:'Shared/Icons/Loot/victory',
        defeat:'Shared/Icons/Loot/defeat', relic:'Shared/Icons/Loot/compass', chest:'Shared/Icons/Loot/chest',
        elite:'Shared/Icons/Map/elite', boss:'Shared/Icons/Map/boss', rest:'Shared/Icons/Map/spring',
        event:'Shared/Icons/Map/cache', bag:'Shared/Icons/Game/Bag', armor:'Armor/Outfits/Body_T3',
        pistol:'Weapons/Models/W30', pistol2:'Weapons/Models/W31', bow:'Weapons/Models/Bow1',
        shot:'Weapons/TierIcons/Tier1/W10', steel:'Items/Relics/Plate', rations:'Items/Passives/Health',
        ember:'Shared/Icons/Gems/fire', necklace:'Shared/Icons/Control/diamond', ring:'Shared/Icons/Control/point',
        ad:'UI/Shop/Icons/Game/play', seal:'Shared/Frames/Illustrations/compass', fire:'UI/Rest/Campfire1',
        logo:'Shared/Frames/Ornament/logo', divider:'Shared/Frames/Ornament/divider',
        life:'UI/Turn1219/PotionHealth', ammo:'UI/Turn1219/PotionAmmo', cleanse:'UI/Turn1219/PotionCleanse',
        power:'UI/Turn1219/PotionAttack', def:'UI/Turn1219/PotionDefense'
    };
    const elements = ['Fire','Water','Wind','Lightning','Earth'];
    const elementNames = ['화염','물','바람','번개','대지'];
    const tiers = ['일반','고급','희귀','영웅','전설'];
    const gradeMarks = ['○','△','◇','✦','♔'];

    function img(key, width, extra = '') {
        const file = icons[key] || (key.includes('/') ? key : 'Shared/Icons/Control/' + key);
        return `<img class="${extra}" src="${art}${file}.png" width="${width}" alt="">`;
    }

    const el = (n, size = 40) => img(`UI/Turn1219/${elements[n]}`,size);
    const tag = (text, color = '') => `<span class="tag ${color}">${text}</span>`;
    const grade = n => `<span class="quality q${n}">${gradeMarks[n]} ${tiers[n]}</span>`;
    const artLine = () => img('divider',410,'rule');
    const target = id => id ? `data-go="${id}"` : '';
    const spot = (y, h, html, cls = '') => `<div class="spot ${cls}" style="top:${y}px;height:${h}px">${html}</div>`;
    const block = (y,h,html,cls='') => spot(y,h,html,'panel pile ' + cls);
    const line = (left,right) => `<div class="between"><span>${left}</span><b>${right}</b></div>`;
    const row = (...content) => `<div class="rail">${content.join('')}</div>`;
    const label = (icon, text, width = 36) => `<span class="pair">${img(icon,width)}${text}</span>`;
    const cash = (n,gem = false) => label(gem ? 'gem':'gold',n + (gem ? '' : ' G'));
    const btn = (text,id,cls='primary') => `<button class="act ${cls}" ${cls==='off'?'disabled':target(id)}>${text}</button>`;
    const action = (...content) => spot(1207,90,row(...content),'actions');
    const note = text => `<span class="hint">${text}</span>`;
    const tile = (image, title, subtitle, right = '', cls = '', id = '',size = 78) =>
        `<div class="tile ${cls}" ${target(id)}>${image ? img(image,size) : ''}
        <div class="grow"><b>${title}</b>${subtitle ? note(subtitle):''}</div>${right}</div>`;

    function title(y,kicker,heading) {
        return spot(y,135,`<b>${kicker}</b><strong>${heading}</strong>${artLine()}`,'banner');
    }

    function header(text,right = '',back = 'H02') {
        return `<div class="cap">${back ? `<button ${target(back)} aria-label="뒤로">${img('back',48)}</button>`:''}
            <strong>${text}</strong><span>${right}</span></div>`;
    }

    function hero(y,width,armored = false) {
        return `<div class="gyuru ${armored ? 'armored' : ''}" style="top:${y}px;width:${width}px">
            ${armored ? img('Characters/Lobby/Parts/Body_T3_Back',120,'tank'):''}
            ${img('Characters/Lobby/GyuruSteam01/Gyuru_Engineer_Standing',width,'body')}
            ${armored ? img('Characters/Lobby/Parts/Body_T3',200,'jacket'):''}</div>`;
    }

    function crest(y,key,size=196) {
        return spot(y,size,`${img(key,size)}${[34,53,26,36].map(s=>img('spark',s,'twinkle')).join('')}`,'crest');
    }

    function scene(id,name,bg,content,cls='') {
        shots.push({id,title:name,render:()=>`<div class="harbor ${cls}">${img(bg,600,'scenery')}<div class="shade"></div>${content}</div>`});
    }

    function firstVoyage() {
        scene('H01','첫 항해 · 권총 준비',port,
            spot(50,180,img('logo',470),'centered') + hero(185,460) +
            block(840,329,`<h2>첫 항해</h2>
                ${tile('pistol','시작 무기 · 권총','룬을 맞추면 자동으로 발사합니다.',tag('T1'),'inset')}
                ${line(label('fight','공격할 적을 누르세요.'),'')}
                ${line(label('hint','빛나는 룬 두 개의 자리를 바꿔 보세요.'),'')}`) +
            action(btn(label('chart','첫 전투 시작',52),'F03')),'sun');

        for (let i = 0; i < 2; i++) {
            const ids = ['H01b','H01d'];
            const names = ['활','샷건'];
            const pics = ['bow','shot'];
            const cards = names.map((name,j)=>`<button class="choice pile ${j === i?'on':''}" ${target(ids[j])}>
                ${tag(j === i ? label('tick','선택',28):'T1')}${img(pics[j],168)}
                <h2>${name}</h2>${note(j===0 ? '원거리 무기':'탄창 사용')}</button>`);
            scene(ids[i],`첫 승리 · ${names[i]} 선택`,shrine,
                crest(50,'victory',210)+title(268,'첫 항해  ·  1층','첫 승리')+
                spot(420,52,'두 번째 무기를 선택하세요.','centered subtitle')+
                spot(505,365,row(...cards),'actions')+
                block(910,259,`<h3>장착 예정</h3>
                    ${row(label('pistol','권총',88),img('plus',42),label(pics[i],names[i],88))}
                    ${note('확정한 무기는 컬렉션에 등록됩니다.')}`)+
                action(btn(`${names[i]} 장착 확정`,i?'H01e':'H01c')));
            scene(i?'H01e':'H01c',`첫 항해 완료 · ${names[i]} 장착`,port,
                title(76,'첫 항해','장착 완료')+hero(210,405)+
                block(797,378,`<h2>${label('tick','컬렉션 등록 완료',44)}</h2>
                    ${tile(pics[i],`${names[i]} · T1`,'다음 출항부터 시작 무기로 선택 가능',tag('신규'),'on', '',100)}
                    ${line('장착한 무기',`권총 + ${names[i]}`)}
                    ${note('룬을 맞추면 두 무기가 함께 공격합니다.')}`)+
                action(btn('항로 보기','H03c')),'sun');
        }
    }

    function collection() {
        scene('H02','항구 광장',port,
            header('항구 광장',cash(240,true),'')+
            spot(110,195,img('logo',452),'centered')+hero(275,470,true)+
            spot(973,115,row(btn(label('armor','내 장비',65),'H05','alt'),btn(label('chart','컬렉션',64),'H02b','alt')),'actions')+
            spot(1109,62,'새로운 항로를 개척해 보세요.','centered subtitle')+
            action(btn(label('relic','첫 항해 시작',62),'H01')),'sun');

        for (const [id,tier,full] of [['H02b',2,false],['H02c',3,false],['H02d',2,true],['H02e',1,false]]) {
            const table = ['11111','10100','01000'].map((bits,j)=>{
                const cells = [...bits].map((val,n)=>{
                    const locked = !full && val==='0';
                    const picked = tier===j+1 && n===(tier===3?1:0);
                    return `<button class="element ${picked?'on':''} ${locked?'locked':''}" ${locked?'disabled':target(['H02e','H02b','H02c'][j])}>
                        ${el(n,51)}${locked?img('lock',36,'latch'):picked ? img('tick',30,'latch'):''}</button>`;
                });
                return `<b>T${j+1}</b>${cells.join('')}`;
            }).join('');
            const cost = [0,full ? 35:50,300][tier-1];
            scene(id,'컬렉션 · '+(full?'수집 완성':tier===3?'재화 부족':'T'+tier),locker,
                header('무기 컬렉션',cash(240,true))+
                spot(120,199,`${img('Weapons/Models/W3'+(tier-1),190)}
                    <div><h2>권총　T${tier}</h2>${label('tick',elementNames[tier===3?1:0]+' 선택')}
                    ${note(tier===1?'기본 사격':'직선 4개로 충전 · 같은 속성 +2')}</div>`,'centered focus')+
                block(343,488,`<div class="types">${['pistol','bow','shot','Weapons/Models/Sword1','Weapons/Models/Staff1'].map((key,j)=>`<span class="${j?'inset':'on'}">${img(key,70)}</span>`).join('')}${img('arrow',39)}</div>
                    ${line('권총 수집',full?'15 / 15  ·  완성':'8 / 15')}
                    <div class="matrix"><span></span>${elementNames.map(s=>`<span>${s}</span>`).join('')}${table}</div>`)+
                block(848,216,`${line(label('point','권총 조각'),'18개')}
                    ${note(full?'모든 속성을 모아 T2와 T3 출항 비용이 할인됩니다.':tier===1?'이 티어의 모든 속성을 모았습니다.':'보유 티어에서 미등록 속성 하나를 무작위로 엽니다.')}
                    ${full?row(btn('영구 재화로 교환','','alt'),btn('다른 조각으로 교환','','alt')):btn(tier===1?'해금 완료':`T${tier} 속성 해금`,tier===2?'H02f':'',tier===1?'off':'alt')}`)+
                block(1081,104,line('출항 비용',cost?cash(cost,true):'무료'))+
                action(btn(tier===3?'영구 재화 부족':'이 무기로 출항',tier===3?'':'H03b',tier===3?'off':'primary')),'dusk');
        }
    }

    function drawResult() {
        scene('H02f','컬렉션 · 무작위 해금',locker,
            header('속성 해금',cash(240,true),'H02b')+
            crest(171,'UI/Turn1219/Water',214)+title(440,'권총  ·  T2','물 속성 해금')+
            block(613,553,`${tile('pistol2','T2 물 권총','컬렉션에 영구 등록되었습니다.',tag('신규'),'on','',96)}
                ${line('권총 조각','18개 → 8개')}
                ${line('T2 속성 수집','2 / 5 → 3 / 5')}
                ${artLine()}
                ${note('다음 출항부터 시작 무기로 선택할 수 있습니다.')}`)+
            action(btn('항구로','H02')),'dusk');
    }

    function chart(floor) {
        const groups = [
            [[300,'boss','보스','F07']],
            [[168,'rest','휴식','H04'],[425,'event','이벤트','H04b']],
            [[100,'elite','정예','F01'],[300,'fight','일반','F01'],[508,'bag','상점','H07']],
            [[196,'fight','일반','F01'],[412,'chest','특수','F08']],
            [[300,'relic','현재','H11']]
        ];
        // 복귀 지도와 첫 항해에서는 먼 층을 접고 다음 갈림길부터 표시한다.
        const floors = [10,floor+3,floor+2,floor+1,floor];
        let paths = '';
        let nodes = '';
        groups.forEach((group,r)=>group.forEach(([x,key,name,id],i)=>{
            const y = 161+r*177;
            for (const [next] of groups[r+1] || []) {
                if (Math.abs(next-x)>217) continue;
                const angle = Math.atan2(177,next-x);
                paths += `<i class="segment ${r===3?'lit':''}" style="left:${x}px;top:${y}px;width:${Math.hypot(177,next-x)}px;transform:rotate(${angle}rad)"></i>`;
            }
            nodes += `<button ${target(id)} class="waypoint ${r===3&&i===1?'marked':''} ${r===4?'here':''}" style="left:${x}px;top:${y}px">
                ${img(key,80)}<span>${floors[r]}층 ${name}</span></button>`;
        }));
        return paths + nodes;
    }

    function routes() {
        for (const floor of [6,1,4]) {
            scene(floor===4?'H12b':floor===1?'H03c':'H03',floor===4?'복귀 · 완료 지도':`항로 · ${floor}층 완료`,map,
                header('항로 선택',floor===1?'첫 항해':`일반　${floor}층 완료`,'H11')+
                chart(floor)+
                block(965,219,`${line(`${floor+1}층  ·  특수 전투`,tag('2웨이브'))}
                ${tile('armor','주요 보상 · 장비',floor===4?'4층 완료 지도에서 돌아왔습니다.':'마지막 웨이브에서 승리하면 획득','','inset')}`)+
                action(btn('일반 전투','F01','alt'),btn('특수 전투','F08')),'route');
        }
        scene('H03b','출항 · 난이도 선택',temple,
            crest(99,'seal',230)+header('출항 준비',label('pistol2','권총 T2',62),'H02b')+
            title(341,'시작 무기 1 / 1','난이도 선택')+
            block(494,670,`${['쉬움','일반','어려움','최고'].map((name,i)=>tile(
                ['wing','fight','elite','boss'][i],name,`${8-i}×${8-i}  ·  ${['3초 후 힌트','5초 후 힌트','10초 후 힌트','힌트 없음'][i]}`,
                i===1?tag(label('tick','선택')):i>1?label('lock','잠김'):'',i===1?'on':'inset')).join('')}
                ${note('하위 난이도에서 목표 층에 도달하면 다음 난이도가 열립니다.')}`)+
            action(btn('일반 난이도로 출항','H03')));
    }

    function camp() {
        for (const i of [0,1]) {
            scene(i?'H04d':'H04',i?'휴식 · 강화 선택':'휴식 · 추가 회복',map,
                header('휴식','5층  ·  일반','H03')+crest(160,'fire',227)+
                block(424,250,`<h3>도착 회복 완료</h3>
                    <h2>${label('heart','HP 32   →   52',52)}　<b class="aqua">+20</b></h2>
                    <div class="hp"><span></span></div>`)+
                block(699,460,`<h3>한 가지를 고르세요</h3>
                    ${tile('heart','추가 회복','HP 52 → 72',!i?tag('선택'):'',i?'inset':'on','H04')}
                    ${tile('fight','강화','이번 항해 동안 공격력 +5%',i?tag('선택'):'',i?'on':'inset','H04d')}
                    ${btn(label('life','체력 포션 사용',50),'','alt')}`)+
                action(btn(i?'강화 확정':'추가 회복 확정','H03')));
        }
        for (const done of [false,true]) {
            scene(done?'H04c':'H04b',done?'이벤트 · 교환 결과':'이벤트 · 선택',temple,
                header('항로 이벤트','5층','H03')+crest(160,'event',234)+
                title(420,'버려진 선착장','봉인된 상자')+
                block(590,578,done?`<h2>봉인이 풀렸습니다</h2>
                    ${tile('gold','항해 골드','320 G → 400 G',tag('+80 G'),'inset')}
                    ${tile('heart','남은 체력','52 → 42',tag('−10','risk'),'inset')}
                    ${note('상자 안에서 금화를 발견했습니다.')}`:
                    `<h3>체력을 써서 봉인을 푸시겠습니까?</h3>
                    ${tile('gold','상자 열기','골드 +80 G',tag('HP −10','risk'),'on')}
                    ${tile('wing','지나가기','체력과 골드를 유지합니다.','','inset','H03')}
                    ${line('현재 체력','52 / 100')}${line('보유 골드',cash(320))}`)+
                (done?action(btn('항로로','H03')):action(btn('지나가기','H03','alt'),btn('상자 열기','H04c'))));
        }
    }

    function equipment() {
        for (const capped of [false,true]) {
            const step = capped?25:15;
            scene(capped?'H05b':'H05',capped?'영구 장비 · 최대 강화':'내 장비 · 방어구',locker,
                header('내 장비',label('gear','강화 재료 120'))+
                hero(78,383,true)+
                spot(617,141,row(...['방어구','목걸이','반지'].map((name,i)=>
                    `<div class="worn ${i?'panel':'choice on'}">${img(['armor','necklace','ring'][i],67)}
                    <b>${name} +${[step,5,10][i]}</b>${i===2?note('미착용'):''}</div>`)),'actions')+
                block(772,416,`${line('보일러 재킷',grade(3))}
                    ${line('추가 옵션  2 / 2',tag('착용 중'))}
                    ${line('최대 HP +10%',label('lock','잠금'))}
                    ${line('화상 저항 +15%','변경 가능')}
                    ${line('고유 능력','강철의 의지')}
                    ${row(btn('분해','H05e','alt'),btn('옵션 재설정','H05f','alt'))}
                    ${note(capped?'최대 단계 +25에 도달했습니다.':'+15 → +16　재료 80　성공률 60%')}`)+
                action(btn('보관함','H05c','alt'),btn(capped?'강화 완료':'슬롯 강화',capped?'':'H05d',capped?'off':'primary')),'fitting');
        }
        scene('H05c','보관함 · 등급과 옵션',locker,
            header('장비 보관함',label('bag','방어구'),'H05')+
            block(167,1002,`<h2>방어구 +15</h2>
                ${tiers.map((name,i)=>tile(['Armor/Icons/Training','Armor/Icons/Light','Armor/Icons/Bandolier','armor','Armor/Icons/Heavy'][i],
                ['훈련복','경장갑','탄띠 조끼','보일러 재킷','중장갑'][i],`추가 옵션 ${[1,1,2,2,3][i]}개${i>2?'  ·  고유 능력 1개':''}`,grade(i),i===3?'on':'inset','',89)).join('')}
                ${note('장비를 바꾸거나 분해해도 슬롯 강화 단계는 유지됩니다.')}`)+action(btn('내 장비','H05')),'dusk');
        scene('H05d','영구 장비 · 강화 확인',locker,
            header('슬롯 강화',label('gear','강화 재료 120'),'H05')+crest(176,'armor',236)+
            title(474,'방어구 슬롯','+15  →  +16')+
            block(644,529,`${line('성공 확률','60%')}${line('강화 재료','120 → 40')}${artLine()}
                <h3>실패해도 +15를 유지합니다.</h3>
                ${note('성공 여부와 관계없이 재료 80개를 사용합니다. 강화 단계는 방어구를 바꿔도 유지됩니다.')}`)+
            action(btn('취소','H05','alt'),btn('강화하기','H05')),'dusk');
    }

    function manageEquipment() {
        for (const salvage of [true,false]) {
            scene(salvage?'H05e':'H05f',salvage?'장비 분해 · 확인':'옵션 재설정 · 잠금',locker,
                header('항구  ·  내 장비',label('gear','강화 재료 120'),'H05')+
                crest(139,'armor',220)+
                title(392,'영웅  ·  보일러 재킷',salvage?'장비를 분해할까요?':'옵션 재설정')+
                block(566,607,salvage?`${line('획득 재료',label('gear','+20'))}
                    ${line('방어구 슬롯','+15 유지')}
                    ${artLine()}
                    <h3>분해하면 장비가 사라집니다.</h3>
                    ${note('장비에 부여된 추가 옵션과 고유 능력은 복구할 수 없습니다.')}`:
                    `${tile('lock','최대 HP +10%','잠근 옵션은 유지됩니다.',tag('잠금'),'on')}
                    ${tile('replay','화상 저항 +15%','이 옵션만 다시 정합니다.','','inset')}
                    ${line('잠근 옵션','1 / 2')}
                    ${line('재설정 비용',cash(25,true))}
                    ${note('잠근 옵션이 많을수록 비용이 늘어납니다. 기본 능력치와 고유 능력은 바뀌지 않습니다.')}`)+
                action(btn('취소','H05','alt'),btn(salvage?'분해 확정':'재설정','',salvage?'stop':'primary')),'dusk');
        }
    }

    const relics = [
        ['ember','잔불','FEVER 종료 시 45 유지',3],
        ['steel','강철 비늘','얻는 방어도 증가',2],
        ['rations','비상 식량','치명 피해를 막은 뒤 소멸',1],
        ['relic','바다 나침반','전투당 재배치 1회',4],
        ['wing','깃털 장식','전투 시작 시 방어도 증가',0],
        ['bag','가죽 가방','소모품 칸 1개 추가',1],
        ['rest','푸른 성배','체력 회복량 증가',2],
        ['hourglass','모래시계','전투당 추가 행동 1회',3]
    ];
    function relicList() {
        scene('H06','유물 · 보유 목록',shrine,
            header('보유 유물',label('relic','8개'),'H03')+
            block(136,1045,`<h3>이번 항해의 유물</h3>
                <div class="relicScroll">${relics.map(([key,name,info,q],i)=>tile(key,name,info,grade(q),i===2?'on':'inset')).join('')}</div>
                ${note('사용해 사라진 유물은 이번 항해에 다시 나오지 않습니다.')}`)+
            action(btn('항로로','H03')));
    }

    const goods = [
        ['pistol2','화염 권총 T2',90,'잠금'],['bow','바람 활 T1',0,'품절'],
        ['armor','보일러 재킷',70,'잠금'],['ember','잔불',40,'잠금'],
        ['life','체력 포션',9,'−70%'],['ammo','탄약 포션',30,''],
        ['ring','황동 반지',50,''],['shot','물 샷건 T1',60,'잠금'],
        ['def','방어 포션',30,''],['steel','강철 비늘',40,'이월 만료']
    ];
    function merchant() {
        const stall = `<div class="stall">${img('Characters/Shop/Merchant/character01',480,'fox')}${img('Backgrounds/Shop/Scenery/counter',600,'counter')}</div>`;
        const locked = goods.filter(g=>g[3]==='잠금');
        for (const empty of [false,true]) {
            const cells = goods.map(([key,name,cost,status],j)=>{
                const lock = status==='잠금';
                const sold = !cost || (empty&&!lock);
                return `<div class="product ${sold?'sold':''}" ${target(sold?'':j===6?'H10b':j===4?'H10c':lock?'H08':'')}>
                    ${img(key,74)}<div><b>${name}</b><div class="between">${sold?'품절':cash(cost)}
                    ${!sold && status ? tag(lock?label('lock','잠금',25):status,lock?'':'risk'):''}</div></div></div>`;
            }).join('');
            scene(empty?'H07b':'H07',empty?'상점 · 갱신 불가':'여우 상점 · 상품 10칸',shop,
                stall+header('항로 상점',cash(320),'H08')+
                spot(148,125,'<b>골라 보세요!</b><span>잠금은 무료예요.</span>','panel speech pile')+
                block(382,643,`<div class="products">${cells}</div>
                    ${row(btn(label('replay','갱신 20 G'),'',empty?'off':'alt'),btn(label('ad',`광고 갱신  ${empty?0:3}/3`),'',empty?'off':'alt'))}`)+
                block(1041,146,`${line(label('life','체력 포션 사용',57),tag('HP 52 / 100'))}
                    ${note(empty?'갱신할 수 있는 상품이 없습니다.':'상점에서는 체력 포션만 사용할 수 있습니다.')}`)+
                action(btn('잠금 4개  ·  상점 나가기','H08')),'market');
        }
        for (const count of [0,3]) {
            scene(count?'H08b':'H08',`상점 이월 · 선택 ${count}/3`,shop,
                stall+header('상점 나가기',cash(320),'H07')+
                block(358,823,`<h2>다음 상점에 가져갈 상품</h2>
                    ${line('잠금 상품 4개',tag(`선택 ${count} / 3`))}
                    ${locked.map(([key,name,cost],j)=>tile(key,name,cash(cost),j<count?label('tick','선택'):'미선택',j<count?'on':'inset',count?'H08':'H08b',69)).join('')}
                    ${note('상품은 다음 상점의 무작위 칸에 한 번만 이월됩니다. 잠금 상품이 3개 이하면 자동으로 이월됩니다.')}`)+
                action(btn('돌아가기','H07','alt'),btn(count?'3개 이월':'이월 없이 나가기','H03')),'market');
        }
    }


    const packs = [
        [68,'', '탄약 포션', [3,4,5]],
        [80,'T2 바람 활', '', [0,1,2]],
        [74,'T1 물 권총','체력 포션',[5,6,7]],
        [95,'','',[0,2,3]]
    ];

    function victory() {
        for (const [id,index,rest] of [['H09',1,0],['H09c',0,0],['H09d',2,0],['H09e',3,0],['H09f',0,3]]) {
            const [money,weapon,potion,candidates] = packs[index];
            const tabs = ['최초','1회차','2회차','3회차'].map((name,i)=>
                `<button class="bundle ${i===index?'on':'inset'}" ${target(['H09c','H09','H09d','H09e'][i])}>
                <b>${name}</b>${cash(packs[i][0])}</button>`).join('');
            scene(id,rest?'광고 취소 · 횟수 유지':`정예전 승리 · ${index?index+'회차':'최초'} 보상`,shrine,
                header('정예전 승리',label('ad',`전투 광고 ${rest} / 3`),'')+
                crest(111,'victory',148)+
                spot(266,70,rest?'광고가 중단되어 횟수를 유지합니다.':'받을 묶음을 고르세요.','centered subtitle')+
                block(354,834,`${rest?'<h3>최초 보상</h3>':`<div class="rail bundles">${tabs}</div>`}
                    ${line('항해 골드',cash(money))}
                    ${line('추가 무기',weapon || '없음')}
                    ${line('소모품',potion || '없음')}
                    ${artLine()}
                    ${line('유물 후보',tag('1개 선택 가능'))}
                    ${candidates.map(k=>tile(...relics[k].slice(0,3),grade(relics[k][3]),'inset','',61)).join('')}
                    ${note('한 묶음만 확정할 수 있습니다.')}`)+
                action(btn(rest?'광고 재추첨':'광고 소진',rest?'H09':'',rest?'alt':'off'),btn('묶음 확정',index===1?'H09b':'H03')));
        }
        for (const [i,id] of ['H09b','H09g','H09h'].entries()) {
            scene(id,`유물 선택 · ${relics[i][1]}`,shrine,
                header('정예전 보상','1회차 묶음 확정','')+
                crest(138,relics[i][0],196)+
                title(356,'유물 선택','하나를 고르세요')+
                block(511,671,`${relics.slice(0,3).map(([key,name,info,q],j)=>tile(key,name,info,
                    i===j?tag(label('tick','선택',26)):grade(q),i===j?'on':'inset',['H09b','H09g','H09h'][j],79)).join('')}
                    ${line('다음 보상',label('Weapons/Models/Bow2','T2 바람 활',60))}
                    ${note('유물을 포기해도 다른 보상은 받을 수 있습니다.')}`)+
                action(btn('선택 포기','H10','alt'),btn(relics[i][1]+' 획득','H10')));
        }
    }

    function acquisitions() {
        const slots = [
            ['pistol','화염 권총','T1'],['bow','바람 활','T1'],['shot','물 샷건','T1'],
            ['Weapons/Models/Staff2','번개 지팡이','T2'],['Weapons/Models/Sword2','대지 검','T2'],['Weapons/Models/W41','물 카빈','T2']
        ];
        scene('H10','무기 획득 · 교체 대상',temple,
            header('무기 획득','장착  6 / 6','')+
            block(138,290,`<h3>새 무기</h3>
                ${tile('Weapons/Models/Bow2','T2 바람 활','장착 시 컬렉션에 등록',tag('신규'),'inset','',105)}`)+
            block(454,727,`<h2>교체할 무기 선택</h2>
                <div class="slotgrid">${slots.map(([imgKey,name,tier],i)=>
                    `<div class="weapon ${i===2?'on':'inset'}">
                    <span>${i+1}번　${tier}</span>${img(imgKey,94)}<b>${name}</b></div>`).join('')}</div>
                ${line('3번 칸  ·  물 샷건',tag('교체 시 사라짐','risk'))}
                ${note('포기하면 새 무기가 등록되지 않으며 조각도 받지 않습니다.')}`)+
            action(btn('획득 포기','H03','alt'),btn('3번 칸 교체','H03')));
        scene('H10b','영구 장비 · 즉시 착용 또는 보관',locker,
            header('장비 획득','반지 슬롯 +10','H07')+crest(151,'ring',183)+
            title(357,'영구 장비','황동 반지')+
            block(534,638,`${line('등급',grade(1))}
                ${line('추가 옵션  1 / 1','최대 HP +5%')}
                ${artLine()}
                ${tile('ring','즉시 착용','착용하던 반지는 보관함으로 이동합니다.','','on')}
                ${tile('bag','보관','항구에 돌아가면 착용할 수 있습니다.','','inset')}
                ${note('두 경우 모두 장비를 영구 보유합니다.')}`)+
            action(btn('보관','H07','alt'),btn('즉시 착용','H07')),'dusk');
        scene('H10c','소모품 · 교체 또는 구매 포기',shop,
            header('체력 포션 구매',cash(320),'H07')+crest(140,'life',167)+
            title(335,'소모품  3 / 3','교체할 포션 선택')+
            block(488,683,`${[['power','공격'],['cleanse','정화'],['ammo','탄약']].map(([key,name],j)=>tile(key,`${j+1}번  ·  ${name} 포션`,j===1?'교체 시 사라집니다.':'',j===1?tag('선택'):'',j===1?'on':'inset')).join('')}
                ${line('체력 포션 1개',cash(9))}
                ${note('구매를 포기하면 골드를 사용하지 않습니다.')}`)+
            action(btn('구매 포기','H07','alt'),btn('2번 칸 교체','H07')));
    }

    function resume() {
        const savings = line('도달 층 / 난이도','5층 / 일반')+line('항해 골드 잔액',cash(320));
        const records = tile('chart','마지막 완료','4층 완료 지도',tag('지도'),'inset')+
            tile('fight','진행 중','5층 전투  ·  두 번째 교환 완료',tag('전투'),'on');
        scene('H11','항해 중단 · 이어하기',map,
            crest(109,'relic',196)+title(328,'일반  ·  5층','항해 일시정지')+
            block(502,682,`${savings}${artLine()}
                ${line('광고 남은 횟수',label('ad','이번 항해'))}
                ${line('일반 · 정예 · 특수 전투','0 / 3')}${line('보스 전투','2 / 3')}${line('상점','3 / 3')}
                ${btn(label('relic','보유 유물 보기'),'H06','alt')}
                ${btn('항해 종료 후 정산','H11b','stop')}`)+
            action(btn('이어하기','F01')));
        for (const defeated of [false,true]) {
            scene(defeated?'H11c':'H11b',defeated?'패배 · 일부 정산':'항해 종료 · 환산 예정',defeated?map:port,
                crest(135,defeated?'defeat':'hourglass',209)+
                title(402,defeated?'항해 종료':'항해 정산',defeated?'전투 패배':'항해를 종료할까요?')+
                block(569,589,`${savings}
                    ${line('환산 대상',defeated?'잔액 일부':'잔액 전체')}
                    ${artLine()}
                    ${line(defeated?'영구 재화 획득':'영구 재화 환산 예정',cash(defeated?16:32,true))}
                    ${note(defeated?'영구 장비와 무기 수집 기록은 유지됩니다.':'종료 후에는 이번 항해를 이어갈 수 없습니다.')}`)+
                (defeated?action(btn('항구로 돌아가기','H02')):action(btn('취소','H11','alt'),btn('종료 확정','H11d'))),'dusk');
        }
        scene('H11d','항해 종료 · 정산 완료',port,
            title(90,'일반  ·  5층','정산 완료')+hero(205,401,true)+
            block(816,352,`${line('항해 골드 잔액',cash(320))}
                ${line('영구 재화 획득',cash(32,true))}
                ${artLine()}${note('장비와 수집 기록은 항구에 남습니다.')}`)+
            action(btn('항구로 돌아가기','H02')),'sun');
        scene('H12','복귀 · 전투 이어하기',port,
            header('항구 광장',cash(240,true),'')+hero(113,425,true)+
            block(492,803,`<h2>진행 중인 항해</h2>
                ${records}
                <h3>진행 중인 전투를 이어하시겠습니까?</h3>
                ${note('마지막으로 확정한 교환 직후부터 이어집니다.')}
                ${btn('5층 전투 이어하기','F01r')}
                ${btn('4층 완료 지도로','H12b','alt')}
                ${btn('항해 종료 후 정산','H11b','stop')}`),'sun');
    }

    firstVoyage();
    collection();
    drawResult();
    routes();
    camp();
    equipment();
    manageEquipment();
    relicList();
    merchant();
    victory();
    acquisitions();
    resume();
    shots.sort((a,b)=>a.id.localeCompare(b.id));

    window.harborScenes = shots;
})();
