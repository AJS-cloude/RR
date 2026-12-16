using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Scripting.LifecycleManagement;
using RuneMotionV5;
using RuneMotionV5.Editor;
using Object=UnityEngine.Object;

namespace RuneRoute.Editor
{
    // Run via -batchmode -executeMethod RuneRoute.Editor.ArtReviewQA.Run (no -quit or -nographics).
    [AutoStaticsCleanup]
    public static partial class ArtReviewQA
    {
        const string Flag="RuneRoute.ArtReviewQA";
        static RuneRouteDraft flow;
        static IEnumerator work;
        static string problem;
        static int lastFrame;
        static void Check(bool ok,string message)
        {
            if(!ok) throw new InvalidDataException(message);
        }
        public static void CreateAndTest()
        {
            BuildDraft.Create();
            Run();
        }
        public static void Run()
        {
            var book=AssetDatabase.LoadAssetAtPath<ArtCatalog>(BuildDraft.BookPath);
            Check(book!=null && book.models.Length==36 && book.pictures.All(x=>x.sprite!=null),"Catalogue");
            var sheets=book.stage.library.sheets;
            Check(sheets.Length==202&&sheets.Sum(s=>s.Count)==7409,"Manifest");
            Check(sheets.All(s=>s.frames.All(f=>f!=null&&f.rect.width==128&&f.rect.height==128)),"Sprite references");
            Check(AssetDatabase.FindAssets("t:AnimationClip", new[] { RuneMotionBuilder.Output }).Length == 612, "Clip count");
            Check(book.stage.transform.childCount==13,"13 layers");
            Debug.Log("RuneRoute QA assets passed");
            EditorSceneManager.OpenScene(BuildDraft.ScenePath);
            EditorApplication.delayCall+=()=>EditorApplication.delayCall+=()=>
            {
                SessionState.SetBool(Flag,true);
                Reload();
                EditorApplication.EnterPlaymode();
            };
        }
        [OnCodeLoaded]
        static void Reload()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update-=Step;
            EditorApplication.update+=Step;
            Application.logMessageReceived+=Listen;
        }
        static void Listen(string message,string stack,LogType kind)
        {
            if(kind==LogType.Exception||kind==LogType.Error||kind==LogType.Assert)problem=message;
        }
        static void Step()
        {
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling||Time.frameCount<3||Time.frameCount==lastFrame)return;
            lastFrame=Time.frameCount;
            try
            {
                if(problem!=null)throw new Exception(problem);
                if(work==null)work=Review();
                if(work.MoveNext())return;
                Debug.Log("RuneRoute QA PASS");
                Finish(0);
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                Finish(2);
            }
        }
        static void Finish(int code)
        {
            SessionState.EraseBool(Flag);
            EditorApplication.update-=Step;
            Application.logMessageReceived-=Listen;
            EditorApplication.Exit(code);
        }
        static void Tap(string name)
        {
            var b=flow.surface.GetComponentsInChildren<Button>().FirstOrDefault(x=>x.name=="Tap "+name);
            Check(b&&b.isActiveAndEnabled,"Missing "+name+" on "+flow.Current);
            var pt=RectTransformUtility.WorldToScreenPoint(null,b.transform.TransformPoint(((RectTransform)b.transform).rect.center));
            var ev=new PointerEventData(EventSystem.current){position=pt,button=PointerEventData.InputButton.Left};
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(ev,hits);
            Check(hits.Any()&&hits.First().gameObject==b.gameObject,"Hit test "+name+" at "+pt+" screen "+Screen.width+"x"+Screen.height+" blocked by "+(hits.Any()?hits.First().gameObject.name:"nothing"));
            ExecuteEvents.Execute(b.gameObject,ev,ExecuteEvents.pointerClickHandler);
            Canvas.ForceUpdateCanvases();
        }
        static void Capture(string name,int width=540,int height=1200)
        {
            string dir="../docs/art01/Preview";
            Directory.CreateDirectory(dir);
            var cam=Camera.main;
            var canvas=flow.GetComponent<Canvas>();
            var pos=flow.surface.anchoredPosition;
            float sf=canvas.scaleFactor;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var prev=RenderTexture.active;
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=5;
                canvas.scaleFactor=Mathf.Min(width/540f,height/1200f);
                flow.surface.anchoredPosition=Vector2.zero;
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                var bytes=image.EncodeToPNG();
                Check(bytes.Length>15000,"Blank render "+name+" size "+bytes.Length);
                File.WriteAllBytes(Path.Combine(dir,name+".png"),bytes);
            }
            finally
            {
                RenderTexture.active=prev;
                cam.targetTexture=null;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
                canvas.scaleFactor=sf;flow.surface.anchoredPosition=pos;
                RenderTexture.ReleaseTemporary(target);Object.Destroy(image);
                Canvas.ForceUpdateCanvases();
            }
        }
        static IEnumerator Review()
        {
            flow=Object.FindAnyObjectByType<RuneRouteDraft>();
            Check(flow&&flow.Current==Page.Title,"Start scene");
            yield return null;
            Tap("시작하기");yield return null;
            Capture("03_Home");yield return null;
            Tap("상점");yield return null;
            Tap("◆ 300");yield return null;Tap("장착");yield return null;
            Check(flow.Data.armor==0&&flow.Data.gems==3900,"Armor");
            Tap("뒤로");yield return null;Tap("패시브");yield return null;Tap("무작위 강화    100 G");yield return null;
            Check(flow.Data.levels.Sum()==1&&flow.Data.bank==500,"Passive");
            Tap("뒤로");yield return null;Tap("컬렉션");yield return null;Tap("검");yield return null;Tap("기본 무기로 장착");yield return null;Tap("착용 완료");yield return null;
            Tap("전투 입장");yield return null;Tap("룰렛 돌리기");yield return null;
            double until=EditorApplication.timeSinceStartup+10;
            while(flow.Current!=Page.Departure&&EditorApplication.timeSinceStartup<until)yield return null;
            Check(flow.Current==Page.Departure,"Roulette timeout");
            Tap("교체");yield return null;Tap("활");yield return null;Tap("이 무기로 교체");yield return null;
            Tap("출발");yield return null;Check(flow.Data.uses[30]==0&&flow.Data.uses[21]==10,"Charge only final model");
            Tap("일반전 1");yield return null;
            Tap("룬 1");yield return null;Tap("룬 9");yield return null;Check(flow.Data.current.matched==1,"Rune swap");
            Tap("일시정지");yield return null;Tap("계속하기");yield return null;
            Check(flow.Player&&flow.Player.model==RuneMotionPreview.Model.Bow1,"Playable battle");
            Tap("1×");yield return null;Tap("2×");yield return null;
            until=EditorApplication.timeSinceStartup+24;
            while(flow.Current==Page.Battle&&EditorApplication.timeSinceStartup<until)yield return null;
            Check(flow.Current==Page.Victory,"First battle did not finish");
            Tap("맵으로");yield return null;
            Check(flow.Data.save.floor==2&&flow.Data.save.coins==62,"Battle checkpoint");
            Debug.Log("RuneRoute QA play flow passed");
            flow.Jump(Page.Rest);yield return null;
            Tap("무기 업그레이드");yield return null;Tap("등급 상승 0");yield return null;
            Check(flow.Data.save!=null&&flow.Data.save.rank[0]==1&&flow.Current==Page.Map,"Upgrade checkpoint");
            flow.Jump(Page.Shop);yield return null;Tap("30 G   구매");yield return null;
            Check(flow.Data.current.slots[1]==21,"Shop");
            flow.Data.Resume();Check(flow.Data.current.slots[1]==-1,"Shop rollback");
            int before=flow.Data.bank, left=flow.Data.current.coins;
            flow.Jump(Page.Defeat);yield return null;
            Tap("항구로");yield return null;
            Check(flow.Data.save==null&&flow.Data.bank==before+left&&flow.Data.uses[30]==1,"Run settlement");
            flow.Jump(Page.BossClear);yield return null;
            Tap("다음 구간");yield return null;
            Check(flow.Data.save.section==2&&flow.Data.save.floor==1&&flow.Data.save.hp==flow.Data.save.maxHp,"Boss checkpoint");
            Debug.Log("RuneRoute QA settlement and boss passed");
            flow.Jump(Page.Studio);yield return null;
            foreach(var m in flow.art.models)
            {
                Tap(m.key);yield return null;
                var player=flow.Player;
                Check(player&&player.model==m.Motion,"Motion "+m.key);
                if(RuneMotionPreview.SwingFamily(m.Motion)!=null)
                    Check(player.equipment.ui.sprite||player.hero.ui.sprite,"Swing "+m.key);
                else Check(player.hero.ui.sprite,"Ranged "+m.key);
            }
            Tap("Sword3");yield return null;
            Tap("분리 파츠");yield return null;
            Check(!flow.Player.useSwingLayers&&flow.Player.hero.ui.sprite,"Combined swing");
            Tap("분리 파츠");yield return null;
            Tap("피격 효과");yield return null;
            Check(!flow.Player.showImpact,"Impact toggle");
            Tap("피격 효과");yield return null;
            Debug.Log("RuneRoute QA 36 models passed");
            // Re-open the actual scene so the published previews start with fresh balances.
            EditorSceneManager.LoadSceneInPlayMode(BuildDraft.ScenePath,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null;yield return null;
            flow=Object.FindAnyObjectByType<RuneRouteDraft>();
            foreach(Page page in Enum.GetValues(typeof(Page)))
            {
                flow.Jump(page);
                yield return null;yield return null;
                string id=((int)page+1).ToString("00")+"_"+page;
                Capture(id);
                if(page==Page.Battle)
                {
                    Capture("Battle_390x844",390,844);
                    Capture("Battle_360x800",360,800);
                    for(int difficulty=1;difficulty<=2;difficulty++)
                    {
                        flow.Data.current.difficulty=difficulty;
                        flow.Jump(Page.Battle);yield return null;yield return null;
                        int cells=difficulty==1?49:25;
                        Check(flow.surface.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Tap 룬 "))==cells,"Board layout");
                        Capture(difficulty==1?"Battle_7x7":"Battle_5x5");
                    }
                }
                if(page==Page.Rest)
                {
                    Tap("무기 업그레이드");yield return null;
                    Capture("Rest_Upgrade");
                }
                Debug.Log("RuneRoute QA rendered "+id);
            }

            // 검수에서 기존 개발판으로 돌아가도 장비 참조와 기본 씬을 유지해야 합니다.
            flow.Jump(Page.Atlas);
            yield return null;
            Tap("게임으로 돌아가기");
            yield return null;
            yield return null;
            Check(Object.FindAnyObjectByType<Subcom.PrototypeRunner>() != null, "FirstPlayable");
            var equipment = Resources.Load<Subcom.EquipmentArtwork>("EquipmentArtwork");
            Check(equipment && equipment.Weapons.Length == 36 && equipment.Weapons.All(icon => icon)
                && equipment.Armor.Length == 5 && equipment.Armor.All(icon => icon)
                && equipment.Passives.Length == 4 && equipment.Passives.All(icon => icon), "FirstPlayable equipment");
            Check(equipment.WeaponIcon(2).name == "W30" && equipment.ArmorIcon(0) == null, "Starter equipment");
            UnityEngine.SceneManagement.SceneManager.LoadScene("RuneRoute_Art01");
            yield return null;
            yield return null;
            flow = Object.FindAnyObjectByType<RuneRouteDraft>();
            Check(flow && flow.Current == Page.Title, "Review scene re-entry");
            Debug.Log("RuneRoute QA FirstPlayable round trip passed");
        }
    }
}
