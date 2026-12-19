(function pixelStudio(){
    'use strict';
    const get = id => document.getElementById(id);
    const art = '../../UnityProject/Assets/Subcom/Resources/Pixel84/';
    const data = window.pixel84;
    if (!data) {
        get('error').hidden = false;
        return;
    }
    const names = [
        ['W3','권총','매그넘','핸드캐논'],
        ['W1','샷건','전투 샷건','스톰 샷건'],
        ['W0','쌍발 샷건','도살 샷건','화염 산탄포'],
        ['W2','기관단총','전술 기관단총','레이저 기관단총'],
        ['W4','카빈','전투 카빈','펄스 카빈'],
        ['W5','돌격소총','전투 소총','레일 소총'],
        ['W6','저격총','대물 저격총','레일건'],
        ['Bow','활','장궁','강철 대궁'],
        ['Sword','검','장검','대검'],
        ['Mace','메이스','전투 메이스','워해머'],
        ['Spear','창','장창','할버드'],
        ['Staff','지팡이','마법 지팡이','대마법 지팡이']
    ];
    const motions = {Idle:'대기',Shot1:'단발',Shot3:'3연발',Shot5:'5연발',Shot8:'8연발',Swing:'휘두르기'};
    const themes = {Sky:'바람',Water:'물',Fire:'화염',Lightning:'번개',Earth:'대지'};
    const library = new Map();
    const fields = {};
    const format = value => String(value).padStart(2,'0');
    const selected = (node,state) => node.setAttribute('aria-pressed',String(state));
    let field;
    let clip;
    let action = 'Idle';
    let sheet;
    let frame = 0;
    let playing = !matchMedia('(prefers-reduced-motion: reduce)').matches;
    let editing = false;
    let priorActor = true;
    let priorGrid = false;
    let elapsed = 0;
    let last = 0;

    function makeButton(text,click) {
        const node = document.createElement('button');
        node.textContent = text;
        node.addEventListener('click',click);
        return node;
    }

    function canvas(width,height) {
        const node = document.createElement('canvas');
        node.width = width;
        node.height = height;
        return node;
    }

    function loadImage(path,onReady) {
        const asset = new Image();
        asset.onload = () => onReady(asset);
        asset.onerror = () => {
            get('error').textContent = '원화를 읽을 수 없습니다. ' + path + '.png';
            get('error').hidden = false;
        };
        asset.src = art + path + '.png';
        return asset;
    }

    function arrangeLibrary() {
        for (const entry of data.clips) {
            const [,model,key] = entry.id.split('/');
            if (!library.has(model)) library.set(model,new Map());
            library.get(model).set(key,entry);
        }
        get('stats').textContent = `무기 ${library.size}종　·　동작 ${data.clips.length}개　·　전장 ${Object.keys(data.fields).length}종`;
        for (const [base,...tiers] of names) {
            const group = document.createElement('optgroup');
            group.label = tiers[0];
            tiers.forEach((name,i)=>{
                const id = base + (base.startsWith('W') ? i : i+1);
                if (library.has(id)) group.append(new Option(`T${i+1}　${name}`,id));
            });
            get('weapon').append(group);
        }
        get('weapon').onchange = changeModel;
        changeModel();
    }

    function changeModel() {
        const options = library.get(get('weapon').value);
        get('clips').replaceChildren();
        for (const key of Object.keys(motions)) {
            if (!options.has(key)) continue;
            const button = makeButton(motions[key],()=>changeClip(key));
            button.dataset.motion = key;
            get('clips').append(button);
        }
        changeClip(options.has(action) ? action : 'Idle');
    }

    function changeClip(key) {
        action = key;
        clip = library.get(get('weapon').value).get(key);
        for (const button of get('clips').children) selected(button,button.dataset.motion===action);
        get('source').href = art+clip.id+'.png';
        get('rate').textContent = `${clip.fps} fps  ·  ${(clip.count/clip.fps).toFixed(2)} s`;
        get('seek').max = clip.count;
        get('events').replaceChildren();
        get('ticks').replaceChildren();
        function annotation(title,value) {
            const line = document.createElement('div');
            const valueNode = document.createElement('b');
            valueNode.textContent = value;
            line.append(title,valueNode);
            get('events').append(line);
        }
        if (clip.events.length) {
            for (const n of clip.events) {
                const mark = document.createElement('i');
                mark.style.left = `${n/(clip.count-1)*100}%`;
                get('ticks').append(mark);
            }
            const frames = shift => clip.events.map(n=>format(n+1+shift)).join(' ');
            annotation('발동',frames(0));
            annotation('타격',frames(clip.hitDelay));
        } else {
            annotation('발 기준점',`X ${clip.pivotX}   Y ${clip.pivotY}`);
            annotation('재생','반복');
        }
        sheet = undefined;
        get('lens').removeAttribute('data-clip');
        seek(0);
        loadImage(clip.id,image=>{
            if (image.src !== get('source').href) return;
            sheet = image;
            get('lens').dataset.clip = clip.id;
            last = performance.now();
            drawPose();
        });
    }

    function drawPose() {
        get('seek').value = frame+1;
        get('count').textContent = `${format(frame+1)} / ${clip.count}`;
        for (const id of ['hero','lens']) {
            const ctx = get(id).getContext('2d');
            ctx.clearRect(0,0,clip.w,clip.h);
            if (!sheet) continue;
            ctx.drawImage(sheet,frame%clip.cols*clip.w,Math.floor(frame/clip.cols)*clip.h,
                clip.w,clip.h,0,0,clip.w,clip.h);
        }
    }

    function seek(index) {
        frame = (index+clip.count)%clip.count;
        elapsed = 0;
        drawPose();
    }

    function setPlaying(value) {
        playing = value;
        get('play').classList.toggle('running',playing);
        get('play').setAttribute('aria-label',playing?'일시정지':'재생');
        last = performance.now();
    }

    function tick(now) {
        if (playing && sheet && !document.hidden) {
            elapsed += Math.max(0,now-last)*clip.fps*Number(get('speed').value)/1000;
            const steps = Math.floor(elapsed);
            if (steps > 0) {
                frame = (frame+steps)%clip.count;
                elapsed -= steps;
                drawPose();
            }
        }
        last = now;
        requestAnimationFrame(tick);
    }

    function place(image,id,size,ctx,x=0,y=0) {
        const cols = image.width/size;
        ctx.drawImage(image,id%cols*size,Math.floor(id/cols)*size,size,size,x,y,size,size);
    }

    function drawField(item) {
        if (!item.image) return;
        const {map,thumbnail,image,tiles} = item;
        const context = thumbnail.getContext('2d');
        tiles.forEach((id,n)=>place(image,id,map.size,context,n%map.cols*map.size,Math.floor(n/map.cols)*map.size));
        if (item === field) get('land').getContext('2d').drawImage(thumbnail,0,0);
    }

    function prepareFields() {
        for (const [id,map] of Object.entries(data.fields)) {
            const thumbnail = canvas(map.cols*map.size,map.rows*map.size);
            const button = makeButton(themes[id],()=>changeField(id));
            button.dataset.field = id;
            button.prepend(thumbnail);
            get('fields').append(button);
            const item = {id,map,tiles:map.tiles.slice(),undo:[],thumbnail,button,cell:map.cols*7+15};
            fields[id] = item;
            loadImage('Fields/'+id,image=>{
                item.image = image;
                drawField(item);
                if (item === field && editing) showAtlas();
            });
        }
        changeField('Sky');
    }

    function changeField(id) {
        field = fields[id];
        const map = field.map;
        for (const item of Object.values(fields)) selected(item.button,item===field);
        get('location').textContent = themes[id]+' 전장';
        get('scene').style.setProperty('--foot',`${map.footY/(map.size*map.rows)*100}%`);
        get('scene').style.setProperty('--edgeY',`${map.edgeY/(map.size*map.rows)*100}%`);
        get('feet').dataset.label = `발 Y ${map.footY}`;
        get('edge').dataset.label = `단면 Y ${map.edgeY}`;
        get('land').getContext('2d').clearRect(0,0,240,96);
        drawField(field);
        if (editing) showAtlas();
    }

    function overlays() {
        get('mesh').hidden = !get('grid').checked;
        get('markers').hidden = get('pivot').hidden = !get('guides').checked;
        get('hero').hidden = get('shadow').hidden = !get('actor').checked;
    }

    function setMode(edit) {
        if (editing===edit) return;
        editing = edit;
        selected(get('animate'),!edit);
        selected(get('edit'),edit);
        get('motion').hidden = edit;
        get('tiles').hidden = get('focus').hidden = get('pick').hidden = !edit;
        if (editing) {
            priorActor = get('actor').checked;
            priorGrid = get('grid').checked;
            get('actor').checked = false;
            get('grid').checked = true;
            showAtlas();
        } else {
            get('actor').checked = priorActor;
            get('grid').checked = priorGrid;
        }
        overlays();
    }

    function showAtlas() {
        get('atlas').replaceChildren();
        get('feedback').hidden = true;
        get('import').disabled = !field.image;
        if (!field.image) return;
        const {image,map} = field;
        const count = Math.max(...map.tiles)+1;
        for (let id=0;id<count;id++) {
            const chip = canvas(map.size,map.size);
            place(image,id,map.size,chip.getContext('2d'));
            const button = makeButton('',()=>replaceTile(id));
            button.title = `타일 ${id}`;
            button.setAttribute('aria-label',button.title);
            button.append(chip);
            get('atlas').append(button);
        }
        get('total').textContent = `${count}종`;
        selectCell(field.cell);
    }

    function selectCell(n) {
        const {map,image,tiles} = field;
        if (!image) return;
        get('feedback').hidden = true;
        field.cell = n;
        const id = tiles[n];
        const x = n%map.cols;
        const y = Math.floor(n/map.cols);
        get('cell').textContent = `${y+1}행 ${x+1}열`;
        get('tileId').textContent = `타일 ${id}`;
        get('focus').style.left = `${x/map.cols*100}%`;
        get('focus').style.top = `${y/map.rows*100}%`;
        place(image,id,map.size,get('sample').getContext('2d'));
        const old = get('atlas').querySelector('[aria-pressed=true]');
        if (old) selected(old,false);
        selected(get('atlas').children[id],true);
        const changed = tiles.filter((value,i)=>value!==map.tiles[i]).length;
        get('edits').textContent = `${themes[field.id]} 전장  ·  ${changed}칸 변경`;
        get('reset').disabled = changed===0;
        get('undo').disabled = !field.undo.length;
    }

    function replaceTile(id) {
        const {cell,tiles,undo} = field;
        if (tiles[cell]===id) return;
        undo.push({cell,previous:tiles[cell]});
        tiles[cell] = id;
        drawField(field);
        selectCell(cell);
    }

    function undo() {
        const step = field.undo.pop();
        if (!step) return;
        if (step.layout) field.tiles = step.layout;
        else field.tiles[step.cell] = step.previous;
        drawField(field);
        selectCell(step.cell);
    }

    function applyLayout(tiles) {
        if (tiles.every((id,index)=>id===field.tiles[index])) return;
        field.undo.push({cell:field.cell,layout:field.tiles});
        field.tiles = tiles;
        drawField(field);
        selectCell(field.cell);
    }

    function feedback(message,invalid=false) {
        const output = get('feedback');
        output.textContent = message;
        output.classList.toggle('invalid',invalid);
        output.hidden = false;
    }

    function saveLayout() {
        const {cols,rows,size,footY,edgeY} = field.map;
        const json = JSON.stringify({cols,rows,size,tiles:field.tiles,footY,edgeY})+'\n';
        const file = new Blob([json],{type:'application/json;charset=utf-8'});
        const link = document.createElement('a');
        const url = URL.createObjectURL(file);
        link.href = url;
        link.download = field.id+'-layout.json';
        link.click();
        setTimeout(()=>URL.revokeObjectURL(url),1000);
        feedback(link.download+' 다운로드를 요청했습니다.');
    }

    function validateLayout(layout,map) {
        const fixed = {cols:30,rows:12,size:8,footY:65,edgeY:86};
        if (!layout || typeof layout!=='object' || Object.keys(layout).length!==6 ||
            Object.entries(fixed).some(([key,value])=>layout[key]!==value) ||
            !Array.isArray(layout.tiles) || layout.tiles.length!==360) {
            return '30 × 12 전장과 8px 타일 규격을 확인하세요.';
        }
        const max = Math.max(...map.tiles);
        if (layout.tiles.some(id=>!Number.isInteger(id) || id<0 || id>max)) {
            return `타일 번호는 0부터 ${max}까지의 정수여야 합니다.`;
        }
        return '';
    }

    async function loadLayout() {
        const file = get('file').files[0];
        if (!file) return;
        get('file').value = '';
        const destination = field;
        get('import').disabled = true;
        let layout;
        try {
            const text = new TextDecoder('utf-8',{fatal:true}).decode(await file.arrayBuffer());
            layout = JSON.parse(text);
        } catch {
            if (destination===field) feedback('JSON 파일을 읽지 못했습니다. 현재 배치를 유지합니다.',true);
            return;
        } finally {
            if (destination===field) get('import').disabled = false;
        }
        if (destination!==field || !editing) return;
        const problem = validateLayout(layout,field.map);
        if (problem) {
            feedback(problem+' 현재 배치를 유지합니다.',true);
            return;
        }
        applyLayout(layout.tiles);
        feedback(themes[field.id]+' 전장에 배치를 불러왔습니다.');
    }

    function buildPalette() {
        for (const [index,color] of data.colors.entries()) {
            const swatch = makeButton('',()=>{
                get('hex').textContent = color.toUpperCase();
                const old = document.querySelector('.swatches [aria-pressed=true]');
                if (old) selected(old,false);
                selected(swatch,true);
            });
            swatch.title = color.toUpperCase();
            swatch.setAttribute('aria-label',swatch.title);
            swatch.style.setProperty('--chip',color);
            get(index<36?'ink':'stone').append(swatch);
        }
        get('ink').children[22].click();
    }

    get('pick').onclick = e=>{
        if (!e.detail) return;
        const box = get('land').getBoundingClientRect();
        const row = Math.min(field.map.rows-1,Math.max(0,Math.floor((e.clientY-box.top)/box.height*field.map.rows)));
        const col = Math.min(field.map.cols-1,Math.max(0,Math.floor((e.clientX-box.left)/box.width*field.map.cols)));
        selectCell(row*field.map.cols+col);
    };
    get('pick').onkeydown = e=>{
        const {cols,rows} = field.map;
        const movement = {ArrowLeft:-1,ArrowRight:1,ArrowUp:-cols,ArrowDown:cols}[e.key];
        if (movement) {
            e.preventDefault();
            e.stopPropagation();
            selectCell(Math.max(0,Math.min(cols*rows-1,field.cell+movement)));
        }
    };
    get('edit').onclick = ()=>setMode(true);
    get('animate').onclick = ()=>setMode(false);
    get('undo').onclick = undo;
    get('reset').onclick = ()=>applyLayout(field.map.tiles.slice());
    get('export').onclick = saveLayout;
    get('import').onclick = ()=>get('file').click();
    get('file').onchange = loadLayout;
    for (const id of ['grid','guides','actor']) get(id).onchange = overlays;
    get('play').onclick = ()=>setPlaying(!playing);
    get('prev').onclick = ()=>{ setPlaying(false); seek(frame-1); };
    get('next').onclick = ()=>{ setPlaying(false); seek(frame+1); };
    get('seek').oninput = ()=>{ setPlaying(false); seek(Number(get('seek').value)-1); };
    document.addEventListener('keydown',event=>{
        if (event.ctrlKey || event.altKey || event.metaKey || event.target.matches('select,input')) return;
        if (event.key==='ArrowRight') get('next').click();
        else if (event.key==='ArrowLeft') get('prev').click();
        else if (event.code==='Space' && !event.target.matches('button')) get('play').click();
        else return;
        event.preventDefault();
    });
    document.addEventListener('visibilitychange',()=>{last = performance.now();});
    arrangeLibrary();
    prepareFields();
    buildPalette();
    overlays();
    setPlaying(playing);
    requestAnimationFrame(tick);
})();
