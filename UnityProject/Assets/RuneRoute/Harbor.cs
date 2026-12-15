using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static RuneRoute.VoyageState;

namespace RuneRoute
{
    public sealed partial class RuneRouteDraft
    {
        void PortraitLayer(Image.OriginVertical origin, float fraction)
        {
            Image body = Pic(393, -6.5f, 79, 553.5f, 808);
            body.type = Image.Type.Filled;
            body.fillMethod = Image.FillMethod.Vertical;
            body.fillOrigin = (int)origin;
            body.fillAmount = fraction;
        }

        void Home()
        {
            Pic(13,-39,0,618,1200);
            Pic(4,0,0,540,280,"081E46DA");
            Pic(725,143,821,298,28);
            // V5.2 DressForm의 하체와 장화는 제자리에 두고 상체 파츠만 따라갑니다.
            var canvasRoot = root;
            PortraitLayer(Image.OriginVertical.Bottom, 691f / 1516f);
            Pic(444,151.5f,550,273,299.5f);
            portrait = root = RectUnder(root, "규루 상체", 0, 0, 540, 1200);
            PortraitLayer(Image.OriginVertical.Top, 831f / 1516f);
            Pic(440,141.5f,257,257,144);
            Pic(454,175,423.5f,146,149);
            Pic(438,151.5f,340,272,110);
            Pic(446,200.5f,120.5f,170.5f,92.5f);
            root=canvasRoot;
            Pic(80,0,724,540,476,"081C34FA");
            Box(18,30,159,67,"0A1F36EE");
            Pic(1772,21,32,62,62);
            Label("규루",87,34,77,30,19,Ivory,TextAnchor.MiddleLeft);
            Label("항해사",87,61,77,26,13,Gold,TextAnchor.MiddleLeft);
            Resource(1765,Data.bank,184,39,125);
            Resource(1767,Data.gems,315,39,136);
            Disc(1067,463,36,54,"0A203BDB",Gold,Ivory);
            Tap("화면 목록",450,18,86,96,AtlasButton);
            void Diamond(int ic,int y,string text,Action act)
            {
                Pic(2,14,y,83,83,"0C1D3CE5");Pic(3,14,y,83,83,Gold);Pic(ic,30,y+16,51,51);
                Box(8,y+75,96,32,"0B2038E8");Label(text,8,y+74,96,32,15);
                Tap(text,6,y,101,109,act);
            }
            Diamond(1764,205,"항로 범례",()=>{nodeBack=Page.Home;Go(Page.Nodes);});
            Diamond(1776,336,"모션 공방",()=>{model=Data.baseModel;studioBack=Page.Home;Go(Page.Studio);});
            if(Data.save!=null)Diamond(1758,467,"이어하기",()=>Go(Page.Resume));
            Box(17,859,506,71,"0A1F36EE","B0C5D080");
            Pic(art.models[Data.baseModel].icon,30,866,58,58);
            Label("기본 무기",97,865,155,25,13,Gold,TextAnchor.MiddleLeft);
            Label(art.models[Data.baseModel].label,97,888,155,35,18,Ivory,TextAnchor.MiddleLeft);
            Fill(266,872,1,46,Edge);
            Pic(Data.armor>=0?2000+Data.armor:1746,282,866,55,55,Data.armor<0?"ACBDCEAA":"FFFFFF");
            Label("방어구",347,865,156,25,13,Gold,TextAnchor.MiddleLeft);
            Label(Data.armor>=0?ArmorNames[Data.armor]:"미착용",347,888,155,35,18,Ivory,TextAnchor.MiddleLeft);
            Tap("장착 정보",17,859,506,71,OpenEquipment);
            Pic(7,17,943,506,92,Gold);Pic(8,17,943,506,92,Ivory);
            Pic(1761,55,951,76,76);
            Label("전투 입장",132,950,280,74,28,Ink);
            Pic(82,429,973,56,30,Ink);
            Tap("전투 입장",17,943,506,92,()=>{if(Data.save!=null)Go(Page.Resume);else{Prepare();Go(Page.Roulette);}});
            PressIcon(1034,17,1050,119,"내 장비",OpenEquipment);
            PressIcon(1757,146,1050,119,"컬렉션",()=>OpenCollection(false));
            PressIcon(1746,275,1050,119,"상점",()=>Go(Page.Armor));
            PressIcon(1768,404,1050,119,"패시브",()=>Go(Page.Passive));
        }
        void Pic(Sprite sprite,float x,float y,float w,float h)=>ImageAt(sprite,x,y,w,h);
        void OpenEquipment()
        {
            armorChoice=Data.armor;
            Go(Page.Equipment);
        }
        void Equipment()
        {
            // 장비 목록 뒤로 원본 Locker의 석문을 비춥니다.
            Pic(742, -141, 0, 822, 1200);
            Fill(0, 0, 540, 1200, "0C1B2DAD");
            Header("내 장비",()=>Go(Page.Home));
            Heading("기본 무기",132);
            var m=art.models[Data.baseModel];
            Box(22,187,496,139,Panel,Edge);
            Pic(m.icon,39,206,100,100);
            Label("T"+m.tier+"   "+m.label,156,199,238,48,22,Gold,TextAnchor.MiddleLeft);
            Label("출발 전에 한 번 교체 가능",156,246,280,42,15,Muted,TextAnchor.MiddleLeft);
            Button("변경",408,225,92,62,()=>OpenCollection(false));
            Heading("방어구",356,"동시에 1개 장착");
            for(int i=-1;i<5;i++)
            {
                int n=i,x=22+((i+1)%2)*253,y=416+((i+1)/2)*156;
                bool owned=i<0||Data.owned[i];
                Box(x,y,243,143,n==armorChoice?Teal:Panel,n==armorChoice?Gold:Edge);
                Pic(i<0?1746:2000+i,x+14,y+27,78,78,owned?"FFFFFF":"8195AE");
                Label(i<0?"미착용":ArmorNames[i],x+94,y+27,140,42,18,Ivory,TextAnchor.MiddleLeft);
                Label(i<0?"기본 외형":owned?"방어력 +"+Defense[i]+"%":"상점에서 구매",x+94,y+70,145,35,15,owned?Mint:Muted,TextAnchor.MiddleLeft);
                Tap("방어구 "+n,x,y,243,143,()=>{if(!owned)Go(Page.Armor);else{armorChoice=n;Go(Page.Equipment);}});
            }
            Button("방어구 상점",22,912,496,72,()=>Go(Page.Armor));
            Message("장착한 방어구는 회차 도중에 바꿀 수 없습니다.");
            MainButton("착용 완료",()=>{if(armorChoice<0||Data.owned[armorChoice])Data.armor=armorChoice;Go(Page.Home);});
        }
        void OpenCollection(bool exchange)
        {
            choosing=exchange;selected=exchange?pending:Data.baseModel;
            tier=selected%3;Go(Page.Collection);
        }
        void Collection()
        {
            Header(choosing?"무기 교체":"무기 컬렉션",()=>Go(choosing?Page.Departure:Page.Home));
            for(int i=0;i<3;i++)
            {
                int t=i;
                Button("T"+(i+1)+"  ·  "+(10+5*i)+"회",20+i*169,135,162,59,()=>{tier=t;selected=selected/3*3+t;Go(Page.Collection);},i==tier);
            }
            for(int j=0;j<12;j++)
            {
                int id=j*3+tier,x=20+j%3*169,y=214+j/3*142;
                var entry=art.models[id];bool pick=selected==id;
                Box(x,y,162,134,pick?Teal:Panel,pick?Gold:Edge);
                Pic(entry.icon,x+45,y+7,72,72);
                if(Data.baseModel==id)Pic(1041,x+125,y+7,24,24,Gold);
                Label(entry.label,x+3,y+73,156,31,17);
                Label(id==First?"기본 지급":Data.uses[id]+" / "+entry.cost+(Data.tickets[id]>0?"  +"+Data.tickets[id]:""),x+3,y+102,156,24,14,Data.CanUse(id)?Mint:Muted);
                Tap(entry.label,x,y,162,134,()=>{selected=id;Go(Page.Collection);});
            }
            var m=art.models[selected];
            Box(20,800,500,193,Night,Edge);
            Label("T"+m.tier+"   "+m.label,36,811,265,47,22,Gold,TextAnchor.MiddleLeft);
            Resource(1767,Data.gems,362,813,145);
            Label(selected==First?"출발해도 사용 횟수가 줄지 않습니다.":"출발 시 "+m.cost+"회 차감   ·   보유 이용권 "+Data.tickets[selected]+"개",38,864,457,39,16,Muted,TextAnchor.MiddleLeft);
            Button("모션 보기",36,918,176,56,()=>{model=selected;studioBack=Page.Collection;Go(Page.Studio);});
            Button("이용권    "+Price[tier]+" 보석",224,918,277,56,()=>Show(Page.Collection,Data.BuyTicket(selected)?"이용권 1개를 받았습니다.":"보석이 부족합니다."),false,selected!=First,17);
            Message(choosing?"이번 출발에만 적용됩니다.":"사용 횟수는 최종 출발 시에만 차감됩니다.");
            bool can=Data.CanUse(selected);
            MainButton(!can?"사용 횟수 부족":choosing?"이 무기로 교체":"기본 무기로 장착",()=>{
                if(choosing){pending=selected;exchanged=true;choosing=false;Go(Page.Departure);}
                else{Data.baseModel=selected;OpenEquipment();}
            },can);
        }
        void Armor()
        {
            Header("방어구 상점",()=>Go(Page.Home));
            Merchant(); Resource(1767,Data.gems,363,128);
            Box(17,152,192,101,"10243DE8",Gold);
            Label("항해사님, 어서 와요!\n오래 쓸 장비를 골라요.",25,157,176,89,16);
            Heading("영구 보유",416,"보석으로 구매");
            string[] effect={"기본 방어구","최대 HP +10%","탄창 +5","최대 HP +20%","탄창 +10"};
            for(int i=0;i<5;i++)
            {
                int n=i,y=470+i*108;bool own=Data.owned[i];
                Box(20,y,500,99,Panel,Data.armor==i?Gold:Edge);
                Pic(2000+i,31,y+9,80,80);
                Label("T"+(i==0?1:i<3?2:3)+"  "+ArmorNames[i],123,y+10,233,37,19,Ivory,TextAnchor.MiddleLeft);
                Label("방어 "+Defense[i]+"%  ·  "+effect[i],123,y+48,236,37,15,Mint,TextAnchor.MiddleLeft);
                Button(own?(Data.armor==i?"장착 중":"장착"):"◆ "+Costs[i].ToString("N0"),367,y+18,139,63,()=>{
                    if(own){Data.armor=n;Show(Page.Armor,ArmorNames[n]+" 장착 완료");}
                    else Show(Page.Armor,Data.BuyArmor(n)?ArmorNames[n]+" 구매 완료":"보석이 부족합니다.");
                },!own,Data.armor!=i,17);
            }
            Message("구매한 방어구는 내 장비에서 변경할 수 있습니다.",1010);
            MainButton("내 장비",OpenEquipment);
        }
        void Passive()
        {
            Header("패시브",()=>Go(Page.Home));
            Backdrop(1685,108,362,"1021394F");
            Resource(1765,Data.bank,361,127);
            Pic(58,139,142,262,262,"FFDA9791");
            Disc(perk<0?1776:2005+perk,199,203,142,Ink,Gold);
            Pic(80,0,334,540,136,Ink);
            Label(perk<0?"영구 강화":Perks[perk]+" 레벨 상승",40,395,460,54,26,Gold);
            Heading("보유 능력",484,"최대 레벨 10");
            for(int i=0;i<4;i++)
            {
                int y=544+i*111,lv=Data.levels[i];
                Box(20,y,500,102,Panel,i==perk?Gold:Edge);
                Pic(2005+i,33,y+11,79,79);
                Label(Perks[i],127,y+10,159,40,19,Ivory,TextAnchor.MiddleLeft);
                Label("Lv."+lv+"    +"+lv*new[]{2,5,1,1}[i]+((i==0||i==3)?"%":""),300,y+10,192,40,18,Mint,TextAnchor.MiddleRight);
                for(int j=0;j<10;j++)Box(128+37*j,y+62,32,12,j<lv?Gold:Ink);
            }
            bool max=Data.levels.All(l=>l>=10);
            Message(max?"모든 능력치가 최대입니다.":Data.bank<100?"이월 골드가 부족합니다.":"최대 레벨을 제외한 한 항목이 무작위로 오릅니다.");
            MainButton("무작위 강화    100 G",()=>{perk=Data.Train();Go(Page.Passive);},Data.bank>=100&&!max);
        }
    }
}
