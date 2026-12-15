using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using RuneMotionV5;
using static RuneRoute.VoyageState;

namespace RuneRoute
{
    public sealed partial class RuneRouteDraft
    {
        Page pauseBack=Page.Battle;
        int[] board;
        Image[] stones, frames;
        readonly int[] buffs=new int[5];
        readonly Text[] amounts=new Text[5];
        Text hpText,ammoText,waveText;
        Image hpGauge,ammoGauge,enemyGauge;
        int rowSize,marked=-1, wave=1, enemyHp,clock=1,activeSlot;
        float shotTimer,damageTimer;
        int EnemyMax=>run.fight==2?28:run.fight==1?16:9;
        void StartFight()
        {
            rowSize=new[]{8,7,5}[run.difficulty];
            board=new int[rowSize*rowSize];
            // Leave a legal first swap while avoiding pre-matched lines and squares.
            var rng=new System.Random(877+run.floor*17+run.target*23+run.section);
            int w=rowSize;
            for(int i=0;i<board.Length;i++)
            {
                int x=i%w,y=i/w;
                int v=rng.Next(5);
                while((x>=2&&board[i-1]==v&&board[i-2]==v)||
                      (y>=2&&board[i-w]==v&&board[i-2*w]==v)||
                      (x>=1&&y>=1&&board[i-1]==v&&board[i-w]==v&&board[i-w-1]==v)) v=(v+1)%5;
                board[i]=i==0||i==2||i==w+1?0:i==1?1:v;
            }
            Array.Clear(buffs,0,buffs.Length);
            wave=1;enemyHp=EnemyMax;marked=-1;activeSlot=run.FirstSlot;clock=1;
            shotTimer=.45f;damageTimer=2;
        }
        void Battle()
        {
            if(board==null||rowSize!=new[]{8,7,5}[run.difficulty]||enemyHp<=0)StartFight();
            if(activeSlot<0||run.slots[activeSlot]<0)activeSlot=run.FirstSlot;
            Fill(0,0,540,99,Night);
            waveText=Label("",18,28,203,51,21,Ivory,TextAnchor.MiddleLeft);
            Pic(Stones[run.target],235,29,44,44);
            Label(Elements[run.target]+" 속성",282,27,77,49,17,Swatch[run.target]);
            Button(clock+"×",369,24,77,54,()=>{clock=clock==4?1:clock*2;Go(Page.Battle);});
            Disc(1071,465,24,54,Panel,Edge,Ivory);
            Tap("일시정지",451,7,86,87,()=>PauseFrom(Page.Battle));
            Stage(run.slots[activeSlot],run.affinity[activeSlot],run.fight==2?3:run.fight==1?2:(wave-1)%2,98,false);
            Player.playbackRate=clock;
            Box(336,118,152,10,Ink); enemyGauge=Fill(339,120,146,6,Coral);
            for(int i=0;i<6;i++)
            {
                int id=run.slots[i], x=15+i*86;
                Box(x,351,80,76,i==activeSlot?Teal:Panel,i==activeSlot?Gold:Edge);
                if(id<0)Label("+",x,350,80,76,23,Edge);
                else
                {
                    Pic(art.models[id].icon,x+5,355,68,68);
                    Pic(Stones[run.affinity[i]],x+50,398,28,28);
                }
            }
            Pic(1732,16,445,34,34);Pic(2007,16,505,34,34);
            Label("HP",58,442,70,37,16,Ivory,TextAnchor.MiddleLeft);
            Label("총알",58,503,70,37,16,Ivory,TextAnchor.MiddleLeft);
            hpText=Label("",126,442,125,37,16,Ivory,TextAnchor.MiddleRight);
            ammoText=Label("",126,503,125,37,16,Ivory,TextAnchor.MiddleRight);
            Box(22,482,229,10,Edge);Box(22,543,229,10,Edge);
            hpGauge=Fill(22,482,229,10,Coral);ammoGauge=Fill(22,543,229,10,Gold);
            for(int i=0;i<3;i++)
            {
                int n=i,x=277+i*84;
                Box(x,453,76,94,Panel,Edge);
                Pic(new[]{1049,1050,1052}[i],x+9,460,58,58);
                Label(new[]{"강화","회복","충전"}[i]+" "+run.potions[i],x,516,76,26,13,run.potions[i]>0?Ivory:Muted);
                Tap("포션 "+i,x,453,76,94,()=>{
                    if(run.potions[n]==0)return;
                    run.potions[n]--;
                    if(n==0)buffs[run.affinity[activeSlot]]+=10;
                    if(n==1)run.hp=Mathf.Min(run.maxHp,run.hp+30);
                    if(n==2)run.charge=run.capacity;
                    Go(Page.Battle);
                });
            }
            for(int i=0;i<5;i++)
            {
                int x=17+i*102;
                Pic(Stones[i],x,569,40,40);amounts[i]=Label("",x+38,569,59,40,15,Swatch[i]);
            }
            Box(10,626,520,520,"081423",Edge);
            float stride=504f/rowSize;
            stones=new Image[board.Length];frames=new Image[board.Length];
            for(int i=0;i<board.Length;i++)
            {
                int n=i;
                float x=18+(i%rowSize)*stride,y=634+(i/rowSize)*stride;
                frames[i]=Pic(72,x+2,y+2,stride-4,stride-4,Panel);
                stones[i]=Pic(Stones[board[i]],x+6,y+6,stride-12,stride-12);
                Tap("룬 "+i,x,y,stride,stride,()=>Match(n));
            }
            Label("이웃한 두 룬을 눌러 교환    ·    일렬 3개 또는 2×2",8,1151,524,35,14,Muted);
            RefreshCombat();
        }
        void Match(int n)
        {
            if(marked>=0 && (Math.Abs(marked/rowSize-n/rowSize)+Math.Abs(marked%rowSize-n%rowSize)==1))
            {
                int a=marked;
                (board[n],board[a])=(board[a],board[n]);
                var remove=new bool[board.Length];
                void Check(int p,int q,int r,int s)
                {
                    if(p!=a&&q!=a&&r!=a&&s!=a&&p!=n&&q!=n&&r!=n&&s!=n)return;
                    if(board[p]==board[q]&&board[p]==board[r]&&board[p]==board[s])
                        remove[p]=remove[q]=remove[r]=remove[s]=true;
                }
                int w=rowSize;
                for(int i=0;i<board.Length;i++)
                {
                    if(i%w<w-2) Check(i,i+1,i+2,i);
                    if(i/w<w-2) Check(i,i+w,i+2*w,i);
                    if(i%w<w-1&&i/w<w-1)Check(i,i+1,i+w,i+w+1);
                }
                int count=remove.Count(x=>x);
                if(count==0)(board[n],board[a])=(board[a],board[n]);
                else
                {
                    run.matched++;run.charge=Mathf.Min(run.capacity,run.charge+(count>=5?15:count==4?10:6));
                    for(int i=0;i<board.Length;i++)if(remove[i])
                    {
                        buffs[board[i]]++;board[i]=UnityEngine.Random.Range(0,5);
                    }
                }
                marked=-1;
            }
            else marked=n==marked?-1:n;
            RefreshCombat();
        }
        void RefreshCombat()
        {
            waveText.text=run.fight==2?"보스전":run.fight==1?"정예전":"웨이브   "+wave+" / 3";
            hpText.text=run.hp+" / "+run.maxHp;
            ammoText.text=run.charge==0?"충전 필요":run.charge+" / "+run.capacity;
            hpGauge.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,229f*run.hp/run.maxHp);
            ammoGauge.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,229f*run.charge/run.capacity);
            enemyGauge.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,146f*Mathf.Max(0,enemyHp)/EnemyMax);
            for(int i=0;i<5;i++)amounts[i].text="+"+buffs[i]+"%";
            for(int i=0;i<board.Length;i++)
            {
                stones[i].sprite=art[Stones[board[i]]];frames[i].color=C(i==marked?Gold:Panel);
            }
        }
        void TickBattle()
        {
            if(!Player)return;
            float dt=Time.deltaTime*clock;shotTimer-=dt;damageTimer-=dt;
            if(damageTimer<=0)
            {
                int reduction=Mathf.Min(60,(run.armor<0?0:Defense[run.armor])+(run.plate?4:0)+Data.levels[3]);
                run.hp-=Mathf.CeilToInt((3+2*run.fight)*(100-reduction)/100f);
                damageTimer=2;RefreshCombat();
                if(run.hp<=0){run.hp=0;Go(Page.Defeat);return;}
            }
            if(shotTimer>0 || run.charge==0)return;
            int id=run.slots[activeSlot],attr=run.affinity[activeSlot];
            run.used[id]=true;run.charge--;
            Player.model=art.models[id].Motion;Player.element=(RuneMotionPreview.Element)attr;
            Player.pattern=RuneMotionPreview.Pattern.Shot1;Player.PlayOnce();
            bool strong=Counter[run.target,0]==attr||Counter[run.target,1]==attr;
            enemyHp-=Mathf.CeilToInt((1+art.models[id].tier+run.rank[activeSlot])*(1+(buffs[attr]+Data.levels[0]*2)/100f)*(strong?1.6f:1f));
            do {activeSlot=(activeSlot+1)%6;} while(run.slots[activeSlot]<0);
            shotTimer=1.15f;
            if(enemyHp<=0)
            {
                if(run.fight!=0||wave==3){Go(run.fight==2?Page.BossClear:Page.Victory);return;}
                wave++;enemyHp=EnemyMax;Player.target=(RuneMotionPreview.Target)((wave-1)%2);
            }
            RefreshCombat();
        }
        void PauseFrom(Page page){pauseBack=page;Go(Page.Pause);}
        void Pause()
        {
            Header("일시정지",()=>Go(pauseBack));
            Pic(58,87,173,366,366,"5883A35C");
            Disc(1071,197,283,146,Night,Gold,Gold);
            Label("항해를 잠시 멈췄습니다",12,544,516,62,25);
            Label("구간 "+run.section+"    /    "+run.floor+"층      ·      "+run.coins+" G",20,600,500,42,18,Mint);
            Button("계속하기",24,746,492,80,()=>Go(pauseBack),true);
            Button("화면 목록",24,850,492,76,AtlasButton);
            Message(Data.save!=null?"항구로 돌아가면 마지막 저장 지점부터 이어집니다.":"아직 저장된 지점이 없습니다. 이번 진행은 사라집니다.");
            Button("항구로 돌아가기",24,1088,492,78,()=>Go(Page.Home));
        }
    }
}
