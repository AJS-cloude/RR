using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using RuneMotionV5;
using static RuneRoute.VoyageState;

namespace RuneRoute
{
    public enum Page
    {
        Title, Atlas, Home, Collection, Roulette, Departure, Map, Battle, Pause, Victory,
        Nodes, Shop, Inventory, Rest, Bonus, BossClear, Defeat, Resume, Armor, Passive,
        Equipment, Studio
    }

    [DisallowMultipleComponent]
    public sealed partial class RuneRouteDraft : MonoBehaviour
    {
        public ArtCatalog art;
        public RectTransform surface;
        public Page firstPage = Page.Title;
        public Page Current {get;private set;}
        public RuneMotionPreview Player {get;private set;}
        public VoyageState Data {get;private set;}=new VoyageState();
        Run run => Data.current;
        public static readonly string[] Titles={
            "룬의 항로","화면 목록","항구 광장","무기 컬렉션","원소 룰렛","출발 준비","항로","전투","일시정지","전투 승리",
            "항로 범례","여우 상점","정비","휴식","보너스","구간 돌파","항해 종료","이어하기","방어구 상점","패시브","내 장비","모션 공방"
        };
        static readonly int[] Stones={1105,1104,1047,1055,1063}, Jewels={1756,1755,1751,1752,1753};
        static readonly string[] Swatch={"83E0B1","7BC9FF","E8B78B","FF907D","FFE478"};
        int tier, selected=First, pending=First, armorChoice=-1, perk=-1, element=0, target=3, difficulty;
        int model=23, foe=0, pattern=1, speed=1, artElement=1;
        bool exchanged, choosing, split=true, showFX=true, showHurt=true, showImpact=true;
        Page beforeAtlas=Page.Home, studioBack=Page.Home, nodeBack=Page.Home;
        float elapsed;
        string feedback="";
        Image fox, booth, fire;
        RectTransform wheel, portrait;
        bool spinning;
        float rollTime;
        RectTransform root;
        Canvas canvas;
        Font face;
        Rect safe;
        int scrW,scrH;
        void Start()
        {
            canvas=GetComponentInParent<Canvas>();
            face=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Noto Sans KR","Noto Sans CJK KR","Apple SD Gothic Neo","Droid Sans Fallback","Arial"},32);
            Fit();
            Show(firstPage);
        }
        void Fit()
        {
            if(canvas==null)return;
            var area=Screen.safeArea;
            if(area.width<=0||area.height<=0) area=new Rect(0,0,Screen.width,Screen.height);
            if(area==safe && scrW==Screen.width && scrH==Screen.height)return;
            safe=area; scrW=Screen.width; scrH=Screen.height;
            canvas.scaleFactor=Mathf.Min(area.width/540f,area.height/1200f);
            surface.anchoredPosition=(area.center-new Vector2(scrW*.5f,scrH*.5f))/canvas.scaleFactor;
        }
        void Update()
        {
            Fit();
            elapsed+=Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.F1))
            {
                AtlasButton();
            }
            if(fox)
            {
                int frame=(int)(elapsed*5)%10;
                fox.sprite=art[1014+frame]; booth.sprite=art[1004+frame];
            }
            if(fire) fire.sprite=art.campfire[(int)(elapsed*7)%art.campfire.Length];
            if (portrait)
            {
                int pose = Subcom.RunArtwork.BreathingFrame(elapsed);
                portrait.anchoredPosition = Vector2.up * Subcom.RunArtwork.BreathingLift(pose);
            }
            if(spinning && wheel)
            {
                float t=Mathf.Clamp01((elapsed-rollTime)/1.5f);
                wheel.localEulerAngles=new Vector3(0,0,(720+72*target)*(1-Mathf.Pow(1-t,3)));
                if(t>=1){spinning=false;Show(Page.Departure);}
            }
            if(Current==Page.Battle) TickBattle();
        }
        void AtlasButton()
        {
            if(Current==Page.Atlas){Show(beforeAtlas);return;}
            beforeAtlas=Current;
            Show(Page.Atlas);
        }
        public void Jump(Page page)
        {
            choosing=false;
            nodeBack=Page.Atlas;studioBack=Page.Atlas;
            if(page==Page.Battle && run.FirstSlot<0)run.slots[0]=First;
            if(page==Page.Studio)model=23;
            if(page==Page.Equipment)armorChoice=Data.armor;
            if(page==Page.Shop) Array.Clear(sold,0,sold.Length);
            if(page==Page.Inventory)selectedSlot=-1;
            if(page==Page.Rest)restUpgrade=false;
            if(page==Page.Pause)pauseBack=Page.Battle;
            if(page==Page.Departure){Prepare();element=Counter[target,0];}
            if(page==Page.Resume && Data.save==null)
            {
                run.floor=2;run.last=1;Data.Checkpoint();
            }
            if(page==Page.Collection || page==Page.Equipment){selected=Data.baseModel;tier=selected%3;}
            if(page==Page.Rest && run.hp==run.maxHp)run.hp-=30;
            if(page==Page.Inventory && run.slots[1]<0){run.slots[1]=23;run.slots[6]=30;}
            Show(page);
        }
        public void Show(Page page,string message="")
        {
            for(int i=surface.childCount-1;i>=0;i--)
            {
                var prev=surface.GetChild(i).gameObject;
                prev.SetActive(false);
                if(Application.isPlaying)Destroy(prev);else DestroyImmediate(prev);
            }
            Player=null;wheel=null;fox=booth=fire=null;portrait=null;
            Current=page;spinning=false;feedback=message;elapsed=0;
            root=RectUnder(surface,page.ToString(),0,0,540,1200);
            Fill(0,0,540,1200,Ink);
            switch(page)
            {
                case Page.Title: Title();break;
                case Page.Atlas: Atlas();break;
                case Page.Home: Home();break;
                case Page.Collection: Collection();break;
                case Page.Equipment: Equipment();break;
                case Page.Armor: Armor();break;
                case Page.Passive: Passive();break;
                case Page.Roulette: Roulette();break;
                case Page.Departure: Departure();break;
                case Page.Map: Map();break;
                case Page.Nodes: Nodes();break;
                case Page.Battle: Battle();break;
                case Page.Pause: Pause();break;
                case Page.Victory: case Page.BossClear: case Page.Bonus: case Page.Defeat: Result();break;
                case Page.Inventory: Inventory();break;
                case Page.Rest: Rest();break;
                case Page.Shop: Shop();break;
                case Page.Resume: ResumePage();break;
                case Page.Studio: Studio();break;
            }
        }
        void Go(Page p)=>Show(p);
        void Title()
        {
            Pic(1680,0,0,540,960);
            Pic(80,0,513,540,440,Ink);
            Fill(0,946,540,254,Ink);
            Pic(59,234,641,72,72,Gold);
            Pic(202,120,747,300,77,Ivory);
            Pic(317,175,852,190,18,Gold);
            Pic(79,101,909,338,18,Gold);
            Pic(333,172,949,195,26,Ivory);
            Box(64,1030,412,85,Gold);
            Pic(300,216,1056,108,32,Ink);
            Pic(82,398,1059,48,27,Ink);
            Tap("시작하기",64,1030,412,85,()=>Go(Page.Home));
        }
        void Atlas()
        {
            Header("화면 목록",AtlasButton,false);
            Cap("ART  REVIEW     /     01",135);
            Label("검수할 화면을 선택하세요",20,161,500,53,26,Ivory);
            for(int i=0;i<Titles.Length;i++)
            {
                var dest=(Page)i;
                int x=20+254*(i%2),y=246+(i/2)*76;
                Box(x,y,246,64,i>=20?Teal:Panel);
                Label((i+1).ToString("00"),x+8,y,46,64,15,Gold);
                Label(i==1?"이전 화면":Titles[i],x+62,y,174,64,18,Ivory,TextAnchor.MiddleLeft);
                Tap("목록 "+Titles[i],x,y,246,64,()=>{if(dest==Page.Atlas)AtlasButton();else Jump(dest);});
            }
            if (Application.CanStreamedLevelBeLoaded("FirstPlayable"))
            {
                Button("게임으로 돌아가기", 20, 1100, 500, 70,
                    () => UnityEngine.SceneManagement.SceneManager.LoadScene("FirstPlayable"), true);
            }
            else
            {
                Label("01 – 20   화면 구성안     /     21 – 22   장비와 모션", 10, 1110, 520, 42, 15, Muted);
            }
        }
        void Prepare()
        {
            pending=Data.baseModel;exchanged=false;choosing=false;
            if(!Data.CanUse(pending))pending=First;
        }
    }
}
