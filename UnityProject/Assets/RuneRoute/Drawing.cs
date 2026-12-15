using System;
using UnityEngine;
using UnityEngine.UI;
using RuneMotionV5;

namespace RuneRoute
{
    public sealed partial class RuneRouteDraft
    {
        const string Ink="0C1B2D", Night="102640", Panel="19354F", Edge="36546A",
           Ivory="FFF6E3", Muted="ACC7D6", Gold="FFD18A", Coral="FF9682", Mint="84ECD8", Teal="166563";
        static Color C(string s)
        {
            if(!ColorUtility.TryParseHtmlString("#"+s,out var c)) throw new ArgumentException(s);
            return c;
        }
        static RectTransform RectUnder(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.gameObject.layer=5;
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,-y);
            return r;
        }
        Image ImageAt(Sprite s,float x,float y,float w,float h,string color="FFFFFF")
        {
            var rt=RectUnder(root,s?s.name:"Fill",x,y,w,h);
            var im=rt.gameObject.AddComponent<Image>();
            im.sprite=s;im.color=C(color);im.raycastTarget=false;
            if(s&&s.border.sqrMagnitude>0)
            {
                im.type=Image.Type.Sliced;
                im.pixelsPerUnitMultiplier=s==art[13]?2f:2.5f;
            }
            return im;
        }
        Image Pic(int id,float x,float y,float w,float h,string color="FFFFFF")=>ImageAt(art[id],x,y,w,h,color);
        Image Fill(float x,float y,float w,float h,string color)=>ImageAt(null,x,y,w,h,color);
        void Box(float x,float y,float w,float h,string color=Panel,string border=null)
        {
            Pic(72,x,y,w,h,color);
            if(border!=null)Pic(62,x,y,w,h,border);
        }
        void Disc(int id,float x,float y,float d,string color=Panel,string rim=Edge,string tint="FFFFFF")
        {
            Pic(60,x,y,d,d,color);Pic(70,x,y,d,d,rim);
            Pic(id,x+d*.18f,y+d*.18f,d*.64f,d*.64f,tint);
        }
        Text Label(string s,float x,float y,float w,float h,int size,string tint=Ivory,TextAnchor a=TextAnchor.MiddleCenter,bool bold=true)
        {
            var t=RectUnder(root,s.Replace('\n',' '),x,y,w,h).gameObject.AddComponent<Text>();
            t.font=face;t.fontSize=size;t.text=s;t.alignment=a;t.color=C(tint);
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.raycastTarget=false;t.supportRichText=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Max(11,size-4);t.resizeTextMaxSize=size;
            return t;
        }
        void Tap(string title,float x,float y,float w,float h,Action action)
        {
            var hit=Fill(x,y,w,h,"FFFFFF00"); hit.name="Tap "+title;hit.raycastTarget=true;
            var b=hit.gameObject.AddComponent<Button>();
            hit.color=Application.isPlaying?Color.white:Color.clear;
            var colors=b.colors;colors.normalColor=colors.selectedColor=Color.clear;
            colors.highlightedColor=C("FFFFFF0A");colors.pressedColor=C("FFE4A845");colors.fadeDuration=0f;
            b.colors=colors;b.targetGraphic=hit;b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(()=>action());
        }
        void Button(string label,float x,float y,float w,float h,Action action,bool hot=false,bool enabled=true,int size=19)
        {
            string bg=enabled?hot?Gold:Panel:"1A2B3D";
            Box(x,y,w,h,bg,hot&&enabled?Ivory:Edge);
            Label(label,x+6,y,w-12,h,size,enabled?hot?Ink:Ivory:"728998");
            if(enabled)Tap(label,x,y,w,h,action);
        }
        void MainButton(string label,Action action,bool enabled=true) => Button(label,24,1088,492,78,action,true,enabled,23);
        void Header(string label,Action back,bool menu=true)
        {
            Pic(58,214,-184,590,590,"90C8E009");
            Fill(0,0,540,108,"10263DF8");
            Fill(0,107,540,1,Edge);
            Disc(1033,20,29,54,Panel,Edge,Ivory);
            Tap("뒤로",12,18,76,80,back);
            Label(label,78,22,384,67,26);
            if(menu)
            {
                Disc(1067,466,29,54,Panel,Edge,Gold);
                Tap("화면 목록",450,16,90,82,AtlasButton);
            }
        }
        void Cap(string s,float y)
        {
            Label(s,48,y,444,29,14,Gold);
        }
        void Heading(string name,int y,string right="")
        {
            Pic(78,23,y+12,18,18,Gold);
            Label(name,50,y,316,42,20,Ivory,TextAnchor.MiddleLeft);
            if(right!="") Label(right,286,y,230,42,16,Mint,TextAnchor.MiddleRight);
        }
        void Resource(int id,int amount,int x,int y,int w=154)
        {
            Box(x,y,w,49,"0A1F36EE","BDCED75C");
            Pic(id,x+7,y+4,41,41);
            Label(amount.ToString("N0"),x+45,y,w-57,48,19,Ivory,TextAnchor.MiddleRight);
        }
        void Message(string normal,int y=1020)
        {
            Label(feedback.Length>0?feedback:normal,17,y,506,52,16,feedback.Length>0?Gold:Muted);
        }
        void Merchant()
        {
            var previous=root;
            root=RectUnder(previous,"Merchant",0,108,540,297);
            root.gameObject.AddComponent<RectMask2D>();
            booth=Pic(1004,0,-42,540,789);
            fox=Pic(1014,95,3,483,706);
            Pic(1024,0,121,540,292);
            Pic(80,0,215,540,90,Ink);
            root=previous;
            Fill(0,404,540,1,Edge);
        }
        void PressIcon(int icon,int x,int y,int w,string label,Action action)
        {
            Pic(15,x,y,w,112,"0B213BF3");Pic(16,x,y,w,112,"A9C7DB");
            Pic(icon,x+w/2-30,y+9,60,60);
            Label(label,x+1,y+66,w-2,38,17);
            Tap(label,x,y,w,112,action);
        }
        void Backdrop(int sprite,int y,int h,string overlay)
        {
            var prev=root;
            root=RectUnder(root,"Landscape",0,y,540,h);
            root.gameObject.AddComponent<RectMask2D>();
            Pic(sprite,0,0,540,960);
            Fill(0,0,540,h,overlay);
            Pic(80,0,h*.48f,540,h*.52f,Ink);
            root=prev;
        }
        void Stage(int id,int affinity,int enemy,int y,bool loop=true)
        {
            bool studio=Current==Page.Studio;
            int fx=affinity;
            int first=new[]{719,722,690,693,696}[fx];
            var parent=root;
            root=RectUnder(parent,"Panorama",0,y,540,240);
            root.gameObject.AddComponent<RectMask2D>();
            for(int i=0;i<3;i++)Pic(first+i,-90,i==2?0:-1,720,240);
            Fill(0,0,540,240,"08183032");
            Pic(725,80,180,125,13,"000000C0");Pic(725,335,180,124,13,"000000C0");
            var anchor=RectUnder(root,"Pivot",0,0,540,240);
            anchor.pivot=Vector2.one*.5f; anchor.anchoredPosition=new Vector2(270,-120);
            anchor.localScale=Vector3.one*1.53f;
            Player=Instantiate(art.stage,anchor,false);
            Player.model=art.models[id].Motion;
            Player.element=(RuneMotionPreview.Element)affinity;
            Player.target=(RuneMotionPreview.Target)enemy;
            Player.pattern=(RuneMotionPreview.Pattern)pattern;
            Player.swingSpeed=(RuneMotionPreview.SwingSpeed)(48+speed*12);
            Player.useSwingLayers=!studio||split;Player.showHeroFX=!studio||showFX;
            Player.showImpact=!studio||showImpact;Player.showEnemyHurt=!studio||showHurt;
            Player.startMode=loop?RuneMotionPreview.Mode.Repeat:RuneMotionPreview.Mode.Idle;
            Player.gameObject.SetActive(true);
            if(loop) Player.PlayRepeatedly(); else Player.ShowIdle();
            root=parent;
            Fill(0,y,540,2,"FFE3A6BE");Fill(0,y+238,540,2,"FFE3A6BE");
        }
    }
}
