using System;
using System.Linq;
using UnityEngine;
using static RuneRoute.VoyageState;

namespace RuneRoute
{
    public sealed partial class RuneRouteDraft
    {
        readonly bool[] sold=new bool[4];
        readonly int[] prices={30,40,35,15};
        readonly int[] stock={21,30};
        int selectedSlot=-1;
        bool restUpgrade;
        void Shop()
        {
            Header("여우 상점",()=>PauseFrom(Page.Shop));
            Merchant();Resource(1765,run.coins,360,129);
            Box(18,156,173,102,"10243DF0",Gold);
            Label("이번 항해에 쓸\n물건을 골라 봐요!",25,162,159,89,17);
            Heading("오늘의 상품",425,"구간 "+run.section.ToString("00"));
            for(int i=0;i<4;i++)
            {
                int n=i,x=20+254*(i%2),y=484+202*(i/2);
                Box(x,y,246,193,Panel,Edge);
                var item=i<2?art.models[stock[i]]:null;
                Pic(i<2?item.icon:art[i==2?2009:1050],x+10,y+22,81,81);
                Label(i<2?item.label:i==2?"방호판":"회복 포션",x+99,y+11,137,46,19,Ivory,TextAnchor.MiddleLeft);
                Label(i<2?"T1  ·  일반\n"+Elements[(i+1)%5]+" 속성":i==2?"회차 유물\n방어력 +4%":"소모품\n체력 회복",x+99,y+52,140,61,15,Mint,TextAnchor.MiddleLeft);
                Button(sold[n]?"품절":prices[n]+" G   구매",x+12,y+125,222,54,()=>Purchase(n),true,!sold[n],17);
            }
            Button("정비     "+run.slots.Take(6).Count(x=>x>=0)+" / 6 장착     ·     "+run.slots.Skip(6).Count(x=>x>=0)+" / 3 가방",20,913,500,72,()=>{selectedSlot=-1;Go(Page.Inventory);});
            Message("떠날 때 구매와 정비 결과가 저장됩니다.");
            MainButton("다음",Advance);
        }
        void Purchase(int n)
        {
            if(sold[n])return;
            if(run.coins<prices[n]){Show(Page.Shop,"회차 골드가 부족합니다.");return;}
            if(n<2)
            {
                int slot=Array.IndexOf(run.slots,-1);
                if(slot<0){Show(Page.Shop,"가방이 가득 찼습니다. 먼저 정비하세요.");return;}
                run.slots[slot]=stock[n];run.rank[slot]=0;run.affinity[slot]=n+1;
            }
            if(n==2)
            {
                if(run.plate){Show(Page.Shop,"이미 방호판을 보유하고 있습니다.");return;}
                run.plate=true;
            }
            if(n==3) run.potions[1]++;
            sold[n]=true;run.coins-=prices[n];Show(Page.Shop,"구매 완료");
        }
        void Inventory()
        {
            Header("정비",()=>Go(Page.Shop));
            Heading("장착 무기",147,"6칸");
            for(int i=0;i<9;i++)
            {
                int id=run.slots[i],n=i,x=20+169*(i%3),y=206+155*(i/3)+(i>=6?82:0);
                Box(x,y,162,146,selectedSlot==i?Teal:Panel,selectedSlot==i?Gold:Edge);
                if(id>=0)
                {
                    Pic(art.models[id].icon,x+40,y+4,82,82);
                    Pic(Stones[run.affinity[i]],x+117,y+8,33,33);
                    Label(art.models[id].label,x+4,y+83,154,31,17);
                    Label("T"+art.models[id].tier+"   "+Ranks[run.rank[i]],x+4,y+114,154,24,14,Mint);
                }
                else Label("빈 칸",x,y,162,146,17,Muted);
                Tap("슬롯 "+n,x,y,162,146,()=>SelectSlot(n));
            }
            Heading("가방",533,"3칸");
            Heading("보유 유물",772);
            if(run.plate)Pic(2009,25,829,80,80);
            Label(run.plate?"방호판   ·   방어력 +4%":"보유 중인 유물이 없습니다.",run.plate?128:28,833,375,66,17,Muted,TextAnchor.MiddleLeft);
            if(selectedSlot>=0)
                Button("판매    +15 G",22,934,496,67,()=>{
                    run.slots[selectedSlot]=-1;run.coins+=15;selectedSlot=-1;Go(Page.Inventory);
                },false,selectedSlot>=6||run.slots.Take(6).Count(n=>n>=0)>1);
            Message(selectedSlot<0?"장비를 선택하면 이동하거나 판매할 수 있습니다.":"옮길 칸을 선택하세요. 전투 무기 1개는 남겨둡니다.");
            MainButton("확인",()=>Go(Page.Shop));
        }
        void SelectSlot(int n)
        {
            int prev=selectedSlot;
            if(prev<0){if(run.slots[n]>=0)selectedSlot=n;}
            else
            {
                run.Swap(prev,n);
                if(run.FirstSlot<0){run.Swap(prev,n);Show(Page.Inventory,"전투에 사용할 장비가 한 개 이상 필요합니다.");return;}
                selectedSlot=-1;
            }
            Go(Page.Inventory);
        }
        void Rest()
        {
            Header("모닥불 쉼터",()=>PauseFrom(Page.Rest));
            Backdrop(1682,108,504,"13213966");
            // A broad warm falloff leaves the scene visible between sparks.
            for (int i=0;i<14;i++)
            {
                float size=410-20*i;
                Pic(60,270-size/2,331-size/2,size,size,"FF822809");
            }
            Pic(58,93,152,354,354,"FFD08542");
            for(int i=0;i<11;i++)
            {
                int x=103+(i*79)%323, y=148+(i*139)%245;
                if(Mathf.Abs(x-270)>83||y<211)Pic(78,x,y,6+i%4*3,6+i%4*3,Gold);
            }
            Pic(725,139,430,262,31,"000000B0");
            fire=ImageAt(art.campfire[0],155,205,230,230);
            Label(restUpgrade?"강화할 무기 선택":"잠시 쉬어 갈까요?",12,482,516,61,27);
            if(restUpgrade)
            {
                bool possible=false;
                for(int i=0;i<9;i++)
                {
                    int id=run.slots[i],n=i,x=21+169*(i%3),y=561+147*(i/3);
                    Box(x,y,160,137,Panel,Edge);
                    if(id<0){Label("빈 칸",x,y,160,137,16,Muted);continue;}
                    Label(i<6?"장착":"가방",x+8,y+5,47,27,13,Muted);
                    Pic(art.models[id].icon,x+48,y+4,66,66);
                    Label(art.models[id].label,x+4,y+68,152,29,16);
                    int r=run.rank[i];
                    Label(r>=4?"최고 등급":Ranks[r]+" → "+Ranks[r+1],x+1,y+98,158,31,15,Mint);
                    if(r<4){possible=true;Tap("등급 상승 "+n,x,y,160,137,()=>{run.rank[n]++;Advance();});}
                }
                Message(possible?"한 개를 선택하면 등급이 오르고 맵으로 돌아갑니다.":"등급을 올릴 수 있는 무기가 없습니다.");
                MainButton("선택 취소",()=>{restUpgrade=false;Go(Page.Rest);});
                return;
            }
            int heal=Mathf.Min(run.hp+Mathf.RoundToInt(run.maxHp*.3f),run.maxHp);
            Label("둘 중 한 가지만 선택할 수 있습니다.",20,547,500,49,17,Muted);
            for(int i=0;i<2;i++)
            {
                int n=i,y=650+i*191;
                Box(23,y,494,165,Panel,Edge);
                Disc(i==0?1732:1761,44,y+29,105,Ink,Gold);
                Label(i==0?"체력 회복":"무기 업그레이드",175,y+25,311,52,22,Gold,TextAnchor.MiddleLeft);
                Label(i==0?"HP   "+run.hp+"  →  "+heal+" / "+run.maxHp:"한 무기의 등급을 한 단계 높입니다.",175,y+79,315,56,16,Ivory,TextAnchor.MiddleLeft);
                Tap(i==0?"체력 회복":"무기 업그레이드",23,y,494,165,()=>{
                    if(n==0){run.hp=heal;Advance();}
                    else {restUpgrade=true;Go(Page.Rest);}
                });
            }
            Pic(79,95,1095,350,20,Gold);
        }
        void Result()
        {
            bool bonus=Current==Page.Bonus, defeat=Current==Page.Defeat, boss=Current==Page.BossClear;
            int amount=bonus?25:boss?80:run.fight==1?30:12;
            Backdrop(defeat?1682:1685,0,875,"0B1C386A");
            Pic(4,0,0,540,200,"061427D9");
            Cap("R U N E    V O Y A G E",77);
            Pic(58,38,133,464,464,"FFE2AA99");
            Pic(60,108,203,324,324,"0D203ACD");
            Pic(70,108,203,324,324,Gold);
            Pic(bonus?1763:defeat?1759:1760,149,244,242,242);
            Pic(79,100,705,340,19,Gold);
            Pic(80,0,473,540,247,Ink);
            Label(Titles[(int)Current],10,604,520,82,37,defeat?Coral:Ivory);
            Label(defeat?"남은 골드와 사용 기록을 정산합니다.":boss?"다음 구간에서 체력이 모두 회복됩니다.":bonus?"숨겨진 금화를 발견했습니다.":run.fight==1?"정예전 보상   ·   방호판":"항로의 다음 지점이 열렸습니다.",18,743,504,53,18);
            Box(68,827,404,117,Panel,Edge);Pic(1765,102,843,85,85);
            Label(defeat?run.coins+" G 이월":"+ "+amount+" G",195,843,258,86,27,Gold);
            Label("HP  "+Mathf.Max(run.hp,0)+" / "+run.maxHp+"     ·     구간 "+run.section+"   "+run.floor+"층",10,966,520,49,18,Muted);
            if(defeat)
            {
                Button("항구로",22,1088,235,78,()=>{Data.Settle(run);Go(Page.Home);});
                Button("다시 도전",272,1088,246,78,()=>{Data.Settle(run);Prepare();Go(Page.Roulette);},true);
            }
            else
            {
                if(!bonus)Button("항구로",20,1088,158,78,()=>Go(Page.Home));
                Button(boss?"다음 구간":bonus?"골드 받기":"맵으로",bonus?20:192,1088,bonus?500:328,78,()=>{
                    run.coins+=amount;if(!bonus&&run.fight==1)run.plate=true;
                    if(boss)NextSection();else Advance();
                },true);
            }
        }
    }
}
