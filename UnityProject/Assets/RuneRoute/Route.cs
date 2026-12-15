using System;
using UnityEngine;
using static RuneRoute.VoyageState;
using Random = UnityEngine.Random;

namespace RuneRoute
{
    public sealed partial class RuneRouteDraft
    {
        void Roulette()
        {
            Header("원소 룰렛",()=>Go(Page.Home));
            Cap("01     /     VOYAGE",144);
            Label("항해 난이도",20,182,500,51,26);
            for(int i=0;i<3;i++)
            {
                int d=i;
                Button(new[]{"일반   8×8","고수   7×7","초고수   5×5"}[i],18+170*i,256,162,59,()=>{
                    if(!spinning){difficulty=d;Go(Page.Roulette);}
                },difficulty==d,true,17);
            }
            Pic(58,-47,353,634,634,"3F648B83");
            var bg=root;
            wheel=root=RectUnder(root,"다섯 원소",0,0,490,490);
            wheel.pivot=Vector2.one*.5f;wheel.anchoredPosition=new Vector2(270,-660);
            Pic(976,0,0,490,490);
            for(int i=0;i<5;i++)
            {
                float t=i*Mathf.PI*.4f;
                Pic(Jewels[i],203+140*Mathf.Sin(t),203-140*Mathf.Cos(t),84,84);
            }
            root=bg;
            Pic(1002,248,394,44,51);
            Label("룰렛이 이번 회차의 적 속성을 결정합니다.",14,958,512,55,18,Muted);
            MainButton("룰렛 돌리기",()=>{
                if(spinning)return;
                Prepare();target=Random.Range(0,5);element=Counter[target,0];
                rollTime=elapsed;spinning=true;
            });
        }
        void Departure()
        {
            Header("출발 준비",()=>Go(Page.Home));
            Backdrop(1686,108,352,"06152672");
            Disc(Jewels[target],187,158,166,"0B203AEF",Gold);
            Label(Elements[target]+" 속성 항로",20,340,500,59,28);
            Label("추천 속성    "+Elements[Counter[target,0]]+"   ·   "+Elements[Counter[target,1]],20,404,500,36,18,Mint);
            Heading("기본 무기",470,exchanged?"교체 완료":"1회 교체 가능");
            var m=art.models[pending];
            Box(20,528,500,131,Panel,Edge);
            Pic(m.icon,35,541,104,104);
            Label(m.label,147,543,239,50,22,Ivory,TextAnchor.MiddleLeft);
            Label(pending==First?"T1   ·   기본 지급":Data.tickets[pending]>0?"이용권 1개 사용":"출발 시 "+m.cost+"회 차감",148,594,228,39,16,Gold,TextAnchor.MiddleLeft);
            Button("교체",393,564,110,61,()=>OpenCollection(true),false,!exchanged);
            Heading("무기 속성",688,"★  추천");
            for(int i=0;i<5;i++)
            {
                int n=i,x=20+102*i;
                Box(x,747,92,143,i==element?Teal:Panel,i==element?Gold:Edge);
                Pic(Jewels[i],x+12,764,68,68);
                Label(Elements[i],x,836,92,36,20);
                if(Counter[target,0]==n||Counter[target,1]==n)Pic(1754,x+65,743,30,30);
                Tap("속성 "+Elements[i],x,747,92,143,()=>{element=n;Go(Page.Departure);});
            }
            Box(20,920,500,77,Night,Edge);
            Pic(Data.armor<0?1746:2000+Data.armor,33,928,61,61);
            Label("방어구   "+(Data.armor<0?"미착용":ArmorNames[Data.armor]),107,931,290,53,18,Ivory,TextAnchor.MiddleLeft);
            Pic(1064,445,936,44,44,Muted);
            Message("이번 항해는 50 G로 시작합니다.");
            MainButton(Data.save!=null?"저장된 항해 확인":"출발",()=>{
                if(Data.save!=null){Go(Page.Resume);return;}
                if(Data.Depart(pending,target,element,difficulty))Go(Page.Map);
                else Show(Page.Departure,"다른 무기를 선택해 주세요.");
            });
        }

        // Three starts, one boss. The same adjacency rule draws and activates each edge.
        enum Stop { Battle, Elite, Shop, Rest, Bonus, Boss }
        static readonly string[] StopName={"일반전","정예전","상점","휴식","보너스","보스"};
        static readonly int[] StopIcon={1068,1048,1078,-1,1035,1037};
        static readonly string[] StopColor={"B8E8FE","FF9688","6ADCCA","FFD384","FFCE72","FF9079"};
        static readonly int[][] Stops={
           new[]{0,0,0},new[]{4,0,2},new[]{0,3},new[]{1,0,4},new[]{2,0},new[]{0,1,2},
           new[]{3,0},new[]{0,4,1},new[]{2,3},new[]{5}
        };
        int chosenLane=1;
        void StopArt(int index,int x,int y,int size,string tint)
        {
            if(index==3)ImageAt(art.campfire[0],x,y,size,size);
            else Pic(StopIcon[index],x,y,size,size,tint);
        }
        static Vector2 Point(int f,int n)
        {
            float x=270+(n-(Stops[f].Length-1)/2f)*182+(f==2?-19:f==5?17:0);
            return new Vector2(x,946-78*f);
        }
        static bool EdgeOpen(int f,int i,int j)=>Mathf.Abs(Point(f,i).x-Point(f+1,j).x)<=189;
        void Segment(Vector2 a,Vector2 b,string col)
        {
            var line=Fill(a.x,a.y,(a-b).magnitude,3,col).rectTransform;
            line.localEulerAngles=new Vector3(0,0,Mathf.Atan2(a.y-b.y,b.x-a.x)*Mathf.Rad2Deg);
        }
        void Map()
        {
            Header("항로",()=>Go(Page.Pause));
            Backdrop(1682,109,911,"04182699");
            Box(16,126,508,66,"0B1E33EB",Edge);
            Label("구간 "+run.section.ToString("00")+"   /   "+run.floor+"층",31,129,224,58,20,Ivory,TextAnchor.MiddleLeft);
            Pic(Stones[run.target],266,136,47,47);
            Pic(1765,354,136,46,46);
            Label(run.coins+" G",402,129,110,60,19,Gold);
            for(int f=0;f<9;f++)for(int a=0;a<Stops[f].Length;a++)for(int b=0;b<Stops[f+1].Length;b++)
                if(EdgeOpen(f,a,b)) Segment(Point(f,a),Point(f+1,b),f==run.floor-2&&run.last==a?Gold:"83B7C791");
            for(int f=0;f<10;f++)
            {
                int diff=f+1-run.floor;
                Label((f+1).ToString("00"),3,Point(f,0).y-20,42,40,14,diff==0?Gold:Muted);
                for(int i=0;i<Stops[f].Length;i++)
                {
                    int n=i,t=Stops[f][i];
                    bool available=diff==0&&(f==0||run.last<0||EdgeOpen(f-1,run.last,n));
                    int x=(int)Point(f,i).x,y=(int)Point(f,i).y,s=available?74:58;
                    Pic(60,x-s/2,y-s/2,s,s,available?"65442D":Ink);
                    Pic(70,x-s/2,y-s/2,s,s,available?Gold:Edge);
                    if(diff<0 && f==run.floor-2 && i==run.last)Pic(1041,x-18,y-18,36,36,Mint);
                    else StopArt(t,x-18,y-18,36,diff<0?Edge:StopColor[t]);
                    if(available)Tap(StopName[t]+" "+n,x-40,y-36,80,72,()=>PickNode((Stop)t,n));
                }
            }
            Label("빛나는 지점을 선택하세요",20,994,500,47,18,Gold);
            for(int t=0;t<6;t++)
            {
                StopArt(t,29+t*85,1052,55,StopColor[t]);
                Label(StopName[t],12+t*85,1114,90,35,16);
            }
            Tap("범례",0,1044,540,125,()=>{nodeBack=Page.Map;Go(Page.Nodes);});
        }
        void Nodes()
        {
            Header("항로 범례",()=>Go(nodeBack));
            Cap("FIELD GUIDE    /    06",146);
            string[] desc={"전투를 마치고 골드를 받습니다.","강한 적과 싸워 유물을 획득합니다.","회차 골드로 구매하고 장비를 정비합니다.","체력 회복과 무기 등급 상승 중 하나를 고릅니다.","보너스 골드를 한 번 받습니다.","격파 후 체력을 회복하고 다음 구간으로 갑니다."};
            for(int i=0;i<6;i++)
            {
                int y=210+i*134;
                Box(20,y,500,120,Panel,Edge);
                Pic(60,35,y+17,86,86,Ink);StopArt(i,51,y+33,54,StopColor[i]);
                Label(StopName[i],139,y+14,344,38,21,StopColor[i],TextAnchor.MiddleLeft);
                Label(desc[i],139,y+52,355,57,15,Ivory,TextAnchor.MiddleLeft,false);
            }
            MainButton("돌아가기",()=>Go(nodeBack));
        }
        void PickNode(Stop type,int n)
        {
            chosenLane=n;restUpgrade=false;selectedSlot=-1;
            Array.Clear(sold,0,sold.Length);
            switch(type)
            {
                case Stop.Shop: Go(Page.Shop);break;
                case Stop.Rest: Go(Page.Rest);break;
                case Stop.Bonus: Go(Page.Bonus);break;
                default:
                    run.fight=type==Stop.Boss?2:type==Stop.Elite?1:0;
                    StartFight();Go(Page.Battle);break;
            }
        }
        void Advance()
        {
            if(run.floor==10){NextSection();return;}
            run.last=Mathf.Clamp(chosenLane,0,Stops[run.floor-1].Length-1);
            run.floor++;Data.Checkpoint();Go(Page.Map);
        }
        void NextSection()
        {
            run.section++;run.floor=1;run.last=-1;
            run.hp=run.maxHp;run.charge=run.capacity;
            Data.Checkpoint();Go(Page.Map);
        }
        void ResumePage()
        {
            Header("이어하기",()=>Go(Page.Home));
            Backdrop(1682,108,654,"0B1E3455");Pic(1758,146,268,248,248);
            Cap("VOYAGE    /    SAVE",560);
            Label("진행 중인 항해",20,604,500,70,32);
            var s=Data.save;
            if(s==null){MainButton("항구로",()=>Go(Page.Home));return;}
            Label("구간 "+s.section+"   ·   "+s.floor+"층   /   "+Elements[s.target]+" 속성",15,719,510,53,22,Gold);
            Label("HP "+s.hp+" / "+s.maxHp+"       "+s.coins+" G",25,790,490,45,21);
            Button("이어하기",24,898,492,79,()=>{Data.Resume();Go(Page.Map);},true);
            Label("새 항해를 시작하면 저장된 회차를 정산합니다.",10,1014,520,50,16,Muted);
            Button("저장 포기 후 새 항해",24,1088,492,78,()=>{Data.Settle(s);Prepare();Go(Page.Roulette);});
        }
    }
}
