(() => {
    const $ = id => document.getElementById(id);
    const screen = $('screen');
    const select = $('select');
    const still = new URLSearchParams(location.search).has('export');
    if (still) document.documentElement.classList.add('export');
    const scenes = [...window.battleScenes, ...window.harborScenes];
    window.turnScenes = scenes;
    const list = $('cuts');
    let active;
    for (const s of scenes) {
        if (s.id==='F01'||s.id==='H01') {
            const title = document.createElement('h2');
            title.textContent=s.id==='F01'?'전장과 턴 전환':'항해와 성장';
            list.append(title);
        }
        select.add(new Option(s.id+'　'+s.title,s.id));
        const item=document.createElement('button');
        item.dataset.go=s.id;
        const tag=document.createElement('i');
        tag.textContent=s.id;
        item.append(tag,s.title);
        list.append(item);
    }
    function fit(){
        const box=$('wrapper');
        const scale=still ? 1 : Math.min(box.clientWidth/600,box.clientHeight*9/12000);
        $('phone').style.width=600*scale+'px';
        $('phone').style.height=(12000/9)*scale+'px';
        screen.style.transform='scale('+scale+')';
    }
    function render(id) {
        if (window.endBattlePreview) window.endBattlePreview();
        active = scenes.find(s=>s.id===id) || scenes[0];
        screen.innerHTML=active.render();
        screen.dataset.scene=active.id;
        screen.className='screen';
        select.value=active.id;
        $('still').href='screens/'+active.id+'.png';
        for(const btn of list.querySelectorAll('button')) {
            const selected=btn.dataset.go===active.id;
            btn.classList.toggle('here',selected);
            if(selected&&!still)btn.scrollIntoView({block:'nearest'});
        }
        document.querySelectorAll('[data-layer-toggle]').forEach(b=>{
            b.hidden=!active.id.startsWith('F');
            b.classList.remove('active');
        });
        if(active.id.startsWith('F')) window.bindBattle(screen,active.id,still);
        fit();
    }
    window.go = id => {
        if (location.hash==='#'+id) render(id);
        else location.hash=id;
    };
    function jump(dir){window.go(scenes[(scenes.indexOf(active)+dir+scenes.length)%scenes.length].id);}
    document.addEventListener('click',e=>{
        const item=e.target.closest('[data-go]');
        if(item&&!item.disabled) window.go(item.dataset.go);
        const b=e.target.closest('[data-layer-toggle]');
        if(b) {
            screen.classList.toggle('no-'+b.dataset.layerToggle);
            b.classList.toggle('active');
        }
    });
    $('mono').onclick=e=>{ $('phone').classList.toggle('mono'); e.currentTarget.classList.toggle('active'); };
    $('back').onclick=()=>jump(-1);
    $('forward').onclick=()=>jump(1);
    select.onchange=()=>window.go(select.value);
    window.addEventListener('keydown',e=>{
        if(e.target.tagName==='SELECT')return;
        if (e.key==='ArrowLeft')jump(-1);
        if (e.key==='ArrowRight')jump(1);
    });
    window.addEventListener('resize',fit);
    window.addEventListener('hashchange',()=>render(location.hash.substring(1)));
    render(location.hash.substring(1));
})();
