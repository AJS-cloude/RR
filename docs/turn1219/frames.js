/* 600 기준 부품 설계도. border는 논리 픽셀, 출력 파일과 Unity 스프라이트는 2배. */
(() => {
    const parts = {};
    function part(id, w, h, border, shapes) {
        parts[id] = {
            border, w, h,
            svg: `<svg xmlns="http://www.w3.org/2000/svg" width="${w*2}" height="${h*2}" viewBox="0 0 ${w} ${h}" shape-rendering="crispEdges">${shapes}</svg>`
        };
    }
    const path = (d, c) => `<path d="${d}" fill="${c}"/>`;
    const rect = (x,y,w,h,c) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${c}"/>`;
    const diamond = (x,y,r,c) => path(`M${x} ${y-r}l${r} ${r} -${r} ${r} -${r} -${r}Z`,c);
    const mirror = (x,y,sx,sy,out) => `<g transform="translate(${x} ${y}) scale(${sx} ${sy})">${out}</g>`;
    function corners(w,h,out) {
        return out + mirror(w,0,-1,1,out) + mirror(0,h,1,-1,out) + mirror(w,h,-1,-1,out);
    }
    function plate(w,h,i,r,c,bottom=0) {
        const right=w-i, end=h-i-bottom;
        return path(`M${i+r} ${i}H${right-r}v2h${r-2}v${r-2}h2V${end-r}h-2v${r-2}h-${r-2}v2H${i+r}v-2h-${r-2}v-${r-2}h-2V${i+r}h2v-${r-2}h${r-2}Z`,c);
    }
    const dark='#060d1e', bronze='#97512c', gold='#edab50', pale='#fff2ae';
    const collars=path('M2 16V7h3V4h3V2h10v3h-7v3H8v3H5v5Z',gold)+path('M5 8V5h3V3h7v1H9v3H7v2Z',pale)+diamond(9,9,4,bronze)+diamond(9,9,3,pale)+diamond(9,9,2,'#3998ae');
    function panel(key,w,h,colors,decor) {
        let shape='';
        colors.forEach((color,i) => shape+=plate(w,h,i*2,Math.max(3,9-i),color));
        shape+=rect(14,7,w-28,2,'#ffffff24')+rect(12,h-9,w-24,3,'#02061880');
        if(decor)shape+=corners(w,h,collars);
        part(key,w,h,18,shape);
    }
    panel('Panel',72,72,[dark,'#93603d','#f3bf6a','#09172b','#132c46'],true);
    panel('Tray',64,64,[dark,'#405979','#1d3654','#0c1b31'],false);
    panel('Cell',48,48,[dark,'#375270','#19304c'],false);
    panel('CellAlt',48,48,[dark,'#314965','#132942'],false);
    panel('SlotT1',60,60,[dark,'#a5bace','#475a76','#172d4a'],false);
    panel('SlotT2',60,60,[dark,'#72efe6','#1c939e','#0e3d50'],false);
    panel('SlotT3',60,60,[dark,'#fed278','#bf7435','#412a35'],false);
    panel('SlotEmpty',60,60,[dark,'#303e54','#0b1829'],false);
    panel('Intent',68,52,[dark,'#68849d','#13223b'],false);
    panel('IntentNow',68,52,[dark,'#ff9067','#442039'],false);
    panel('IntentSafe',68,52,[dark,'#59dbc3','#0c3544'],false);
    for(const [key,shade,edge,top,mid,base] of [
        ['Action',bronze,pale,'#ffe185','#ffc34f','#e78326'],
        ['Secondary','#104264','#95ffef','#258b9f','#126680','#144460'],
        ['Disabled','#15243d','#7b8896','#47566e','#354863','#223950'],
        ['Burst','#70234e','#fff1ab','#ff9474','#fb564d','#ce3659']
    ]) {
        const w=86,h=62;
        part(key,w,h,16,plate(w,h,0,10,dark)+plate(w,h,2,9,shade)+plate(w,h,3,8,edge,4)+plate(w,h,5,7,base,5)+plate(w,h,6,6,mid,8)+
            path('M8 14h3v-4h64v4h3v10H8Z',top)+rect(14,8,58,3,edge)+rect(14,48,58,2,shade)+diamond(10,30,3,edge)+diamond(76,30,3,edge));
    }
    for(const [key,c1,c2] of [['Hint','#78edff','#69bbff'],['Chosen','#fffeca','#ffac29'],['Invalid','#ffe8d1','#ff5646'],['Complete','#bbffce','#39fac9']]){
        part(key,64,64,15,corners(64,64,path('M1 16V4h3V1h12v6H7v9Z',dark)+path('M2 15V5h3V2h10v4H6v9Z',c2)+path('M3 12V5h2V3h7v1H6v2H4v6Z',c1))+
          rect(16,2,32,2,c2)+rect(16,60,32,2,c2)+rect(2,16,2,32,c2)+rect(60,16,2,32,c2));
    }
    part('Selected',64,26,0,path('M0 14L20 8l12-8 12 8 20 6-20 2-12 10-12-10Z',dark)+path('M6 13l16-3 10-7 10 7 16 3-17 1-9 8-9-8Z',gold)+diamond(32,12,7,pale)+diamond(32,12,4,'#26dace'));
    part('Order',40,40,0,diamond(20,20,20,dark)+diamond(20,20,18,gold)+diamond(20,20,15,'#382332'));
    part('Medal',64,64,0,corners(64,64,path('M30 1h2v28L4 6l14 4L13 1l16 13Z',bronze))+diamond(32,32,29,gold)+diamond(32,32,26,dark)+diamond(32,32,22,'#193652'));
    part('Gauge',48,16,7,plate(48,16,0,5,dark)+plate(48,16,2,4,'#435577')+plate(48,16,3,3,'#0b152c'));
    for(const [key,base,mid,top] of [['LifeFill','#931d44','#e34157','#ffb089'],['SkillFill','#147177','#3cdbbc','#c6ffcc'],['FeverFill','#c3355e','#ff773e','#ffe86b']]){
        part(key,32,10,0,path('M1 0H31V1H32V9H31V10H1V9H0V1H1Z',base)+path('M1 0H31V1H32V7H0V1H1Z',mid)+rect(1,1,30,2,top));
    }
    for (const [key,coords] of Object.entries({
        Line4:[[0,2],[1,2],[2,2],[3,2]], Line5:[[0,2],[1,2],[2,2],[3,2],[4,2]], Square:[[1,1],[2,1],[1,2],[2,2]],
        ShapeL:[[1,1],[1,2],[1,3],[2,3],[3,3]],ShapeT:[[1,1],[2,1],[3,1],[2,2],[2,3]]
    })) {
        const cell=key==='Square'?14:key==='Line5'?7:key==='Line4'?9:11;
        const cols=Math.max(...coords.map(c=>c[0]))-coords[0][0]+1;
        const rows=Math.max(...coords.map(c=>c[1]))-coords[0][1]+1;
        part(key,40,40,0,coords.map(([x,y])=>{
            const l=20+(x-coords[0][0]-cols/2)*cell,t=20+(y-coords[0][1]-rows/2)*cell;
            return rect(l-1,t-1,cell+1,cell+1,dark)+rect(l,t,cell-1,cell-1,'#fff4c7');
        }).join(''));
    }
    part('Strike',96,96,0,corners(96,96,path('M48 0l6 33 31-21-21 27 29 9H48Z','#ff92368a'))+
        path('M50 3l4 37 39-12-33 22 17 23-25-14-10 35-2-37-38 7 32-18-11-24 20 15Z','#ffdb65')+diamond(48,48,16,'#fff9d8'));
    for(const [name,c,bright] of [['FeverAura','#ff8a28','#fff593'],['GuardAura','#3cebdd','#b9ffff'],['EliteAura','#ad68ff','#f9c7ff']]){
        let spark='';
        for(let i=0;i<12;i++)spark+=diamond(8+(i*7)%80,11+(i*31)%70,1+i%3,bright);
        part(name,96,96,0,`<defs><radialGradient id="a"><stop stop-color="${bright}" stop-opacity=".1"/><stop offset=".62" stop-color="${c}" stop-opacity=".67"/><stop offset="1" stop-color="${c}" stop-opacity="0"/></radialGradient></defs><circle cx="48" cy="48" r="48" fill="url(#a)"/>`+spark);
    }
    // 예고의 시점과 완충을 색 없이도 판별할 수 있도록 실루엣을 분리한다.
    const signs={
        DueNow: {
            palette:['#38142a','#bc2437','#ff6042','#ffebaa'],
            rows:[
                '000000000000',
                '011110011110',
                '014411114410',
                '012341143110',
                '001234431100',
                '011123311110',
                '014412114410',
                '012341143110',
                '001234431100',
                '000123311000',
                '000012110000',
                '000000000000'
            ]
        },
        FeverReady: {
            palette:['#531a25','#e66318','#ffb833','#fff7bf'],
            rows:[
                '000000000000',
                '011100001110',
                '014114411410',
                '014413314410',
                '013314413310',
                '012314413110',
                '001343343100',
                '001234431100',
                '001131131100',
                '001321123100',
                '001210012100',
                '000000000000'
            ]
        }
    };
    for(const [id,{palette,rows}] of Object.entries(signs)){
        const step=48/rows.length;
        let pixels='';
        rows.forEach((row,y)=>{
            if(row.length!==rows.length||/[^0-4]/.test(row))throw Error(id);
            [...row].forEach((v,x)=>{
                if(+v) pixels+=rect(x*step,y*step,step,step,palette[+v-1]);
            });
        });
        part(id,48,48,0,pixels);
    }
    window.turnFrames=parts;
})();
