using UnityEngine;
using RuneMotionV5;
using static RuneRoute.VoyageState;

namespace RuneRoute
{
    public sealed partial class RuneRouteDraft
    {
        void Studio()
        {
            Header("모션 공방",()=>Go(studioBack));
            var m=art.models[model];
            bool swing=RuneMotionPreview.SwingFamily(m.Motion)!=null;
            Label(m.key+"   /   "+m.label,18,123,301,56,21,Gold,TextAnchor.MiddleLeft);
            Button("적  "+new[]{"새싹","날개","골렘","수호자"}[foe],334,124,187,51,()=>{foe=(foe+1)%4;Go(Page.Studio);},false,true,16);
            Stage(model,artElement,foe,195);
            for(int i=0;i<5;i++)
            {
                int n=i,x=20+i*65;
                Disc(Stones[i],x,457,56,artElement==i?Teal:Panel,artElement==i?Gold:Edge);
                Tap("속성 "+i,x,450,60,70,()=>{artElement=n;Go(Page.Studio);});
            }
            Button(swing?new[]{"2×  동작","2.5×  동작","3×  동작"}[speed]:new[]{"1회","3회","5회","8회"}[pattern]+" 발사",353,455,167,61,()=>{
                if(swing)speed=(speed+1)%3;else pattern=(pattern+1)%4;
                Go(Page.Studio);
            },true);
            void Toggle(string name,int index,bool on,System.Action act,bool enabled=true)
            {
                Button(name,20+index*127,537,119,52,()=>{act();Go(Page.Studio);},on,enabled,15);
            }
            Toggle("발동 효과",0,showFX,()=>showFX=!showFX);
            Toggle("피격 효과",1,showImpact,()=>showImpact=!showImpact);
            Toggle("피격 동작",2,showHurt,()=>showHurt=!showHurt);
            Toggle("분리 파츠",3,split,()=>split=!split,swing);
            Heading("전체 모델",610,"36종   ·   T"+m.tier);
            for(int i=0;i<36;i++)
            {
                int n=i,x=21+i%6*84,y=662+i/6*83;
                Box(x,y,78,77,model==i?Teal:Panel,model==i?Gold:Edge);
                Pic(art.models[i].icon,x+6,y+5,66,66);
                Tap(art.models[i].key,x,y,78,77,()=>{model=n;Go(Page.Studio);});
            }
        }
    }
}
