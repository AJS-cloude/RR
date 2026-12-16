using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using RuneMotionV5;
using RuneMotionV5.Editor;
using Object = UnityEngine.Object;

namespace RuneRoute.Editor
{
    public static class BuildDraft
    {
        public const string Root = "Assets/RuneRoute/";
        public const string ScenePath = Root+"RuneRoute_Art01.unity";
        public const string BookPath = Root+"Art01.asset";
        private const string ArtRoot = "Assets/Subcom/Art/";
#pragma warning disable 0649
        [Serializable] class Binding{public int id;public string path;}
        [Serializable] class Bindings{public Binding[] sprites;public ArtCatalog.Model[] models;}
#pragma warning restore 0649
        private static Sprite Load(string path, bool configureImport)
        {
            if (configureImport)
            {
                var im=(TextureImporter)AssetImporter.GetAtPath(path);
                if(im==null)throw new FileNotFoundException(path);
                if(im.textureType!=TextureImporterType.Sprite || im.filterMode!=FilterMode.Point || im.mipmapEnabled || im.textureCompression!=TextureImporterCompression.Uncompressed)
                {
                    im.textureType=TextureImporterType.Sprite;
                    im.spriteImportMode=SpriteImportMode.Single;
                    im.textureCompression=TextureImporterCompression.Uncompressed;
                    im.mipmapEnabled=false;im.filterMode=FilterMode.Point;
                    im.wrapMode=TextureWrapMode.Clamp;im.spritePixelsPerUnit=100;
                    im.npotScale=TextureImporterNPOTScale.None;im.alphaIsTransparency=true;
                    im.SaveAndReimport();
                }
            }
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite)throw new IOException("Sprite missing "+path);
            return sprite;
        }

        // Draw a three-frame, 21-pixel campfire sign for the new rest node.
        static Sprite Fire(int frame)
        {
            string path = ArtRoot + $"UI/Rest/Campfire{frame}.png";
            if(!File.Exists(path))
            {
                string[] rows={
                    "..........o..........",
                    ".........oro.........",
                    ".........orro....y...",
                    "....r...orrro........",
                    "........oryrro.......",
                    "......o.oryyro.......",
                    ".....orooroyyro..o...",
                    ".....orryyyyro..oro..",
                    "....orryyywyyrororo..",
                    "...orryyywwwyyyyrro..",
                    "...oryyywwwwwyyyro...",
                    "...orrywwwwwwwyrro...",
                    "....orrywwwwwyrro....",
                    ".....ooryyyyrroo.....",
                    "..ooooxorrrroxxoooo..",
                    ".oxhxxbbboobbbbxhxxo.",
                    ".oxhhhxxxbbxxxhhhxxo.",
                    "..oooxxxhhhhhxxxooo..",
                    "....oxxxbbbbxxxoo....",
                    "...ooooo....oooooo...",
                    "....................."
                };
                var tex=new Texture2D(21,21,TextureFormat.RGBA32,false);
                string chars="orywxbh";
                var pal=new[]{"3C2334","ED5733","FFAE34","FFF19D","794036","AB6237","E79850"}
                    .Select(c=>{ColorUtility.TryParseHtmlString("#"+c,out var value);return value;}).ToArray();
                for(int y=0;y<21;y++)for(int x=0;x<21;x++)
                {
                    int dx=y<5?frame-1:y<10?1-frame:0, j=x+dx;
                    char v=j<0||j>=rows[y].Length?'.':rows[y][j];
                    if(frame==1 && y==7 && j==11)v='w';
                    int k=chars.IndexOf(v);tex.SetPixel(x,20-y,k<0?Color.clear:pal[k]);
                }
                tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            }
            return Load(path, configureImport: true);
        }

        static RuneMotionPreview Stage(RuneMotionLibrary lib)
        {
            var obj=new GameObject("MotionStage",typeof(RectTransform));
            obj.layer=5;obj.SetActive(false);
            ((RectTransform)obj.transform).sizeDelta=new Vector2(352,144);
            var p=obj.AddComponent<RuneMotionPreview>();p.library=lib;
            p.model=RuneMotionPreview.Model.Sword3;
            void Add(string title,RuneMotionPreview.Layer layer)
            {
                var child=new GameObject(title,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                child.layer=5;child.transform.SetParent(obj.transform,false);
                layer.ui=child.GetComponent<Image>();layer.ui.raycastTarget=false;layer.ui.enabled=false;
            }
            Add("Hero",p.hero);Add("Base",p.swingBase);Add("Face",p.face);Add("Hair",p.hair);
            Add("Head",p.head1);Add("Upper",p.upper2);Add("Forearm",p.forearm);Add("Equipment",p.equipment);
            Add("Cuff",p.cuff3);Add("Hand",p.hand3);Add("Local FX",p.heroFX);Add("Enemy",p.enemy);Add("Impact",p.impact);
            var prefab=PrefabUtility.SaveAsPrefabAsset(obj,Root+"MotionStage.prefab");
            Object.DestroyImmediate(obj);
            return prefab.GetComponent<RuneMotionPreview>();
        }
        [MenuItem("Tools/Rune Route/Open Art 01")]
        public static void Open()
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Tools/Rune Route/Refresh Art Catalog")]
        public static void RefreshBook()
        {
            var lib = AssetDatabase.LoadAssetAtPath<RuneMotionLibrary>(RuneMotionBuilder.LibraryPath);
            if(!lib||lib.sheets.Length!=202||lib.sheets.Sum(s=>s.Count)!=7409)throw new InvalidDataException("Expected a complete V5.2 library");
            var data=JsonUtility.FromJson<Bindings>(File.ReadAllText(Root+"Editor/Bindings.json"));
            var book=AssetDatabase.LoadAssetAtPath<ArtCatalog>(BookPath);
            bool create=!book;if(create)book=ScriptableObject.CreateInstance<ArtCatalog>();
            book.models=data.models;
            for(int i=0;i<book.models.Length;i++)
            {
                var m=book.models[i];
                m.icon = Load(ArtRoot + $"Weapons/Models/{m.key}.png", configureImport: true);
                if(m.tier!=i%3+1||m.cost!=10+5*(i%3)||!lib.Find("Hero/"+m.Motion+"/Idle"))
                    throw new InvalidDataException(m.key);
            }
            if(data.models.Length!=36||book.models[VoyageState.First].key!="W30")throw new InvalidDataException("Model order changed");
            // 검수용 방어구, 패시브, 유물만 가져오기 설정을 바꾸고 기존 공용 그림은 유지합니다.
            book.pictures = data.sprites.Select(s => new ArtCatalog.Picture
            {
                id = s.id,
                sprite = Load(s.path, configureImport: s.id >= 2000 && s.id <= 2009)
            }).ToArray();
            book.campfire=Enumerable.Range(0,3).Select(Fire).ToArray();
            if(!book.stage)book.stage=Stage(lib);
            if(create)AssetDatabase.CreateAsset(book,BookPath);
            EditorUtility.SetDirty(book);
            AssetDatabase.SaveAssets();
        }
        public static void Create()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            RefreshBook();
            var book=AssetDatabase.LoadAssetAtPath<ArtCatalog>(BookPath);
            var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=6;
            cam.transform.position=new Vector3(0,0,-10);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.028f,.055f,.096f);
            cam.allowHDR=false;cam.allowMSAA=false;
            var ui=new GameObject("Rune Route · Art 01",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            ui.layer=5;
            var canvas=ui.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var surface=(RectTransform)new GameObject("Portrait 540 × 1200",typeof(RectTransform),typeof(RectMask2D)).transform;
            surface.gameObject.layer=5;surface.SetParent(ui.transform,false);surface.sizeDelta=new Vector2(540,1200);
            var flow=ui.AddComponent<RuneRouteDraft>();flow.art=book;flow.surface=surface;
            flow.Show(Page.Title);
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
            // 기존 FirstPlayable 빌드 목록과 프로젝트 설정을 그대로 유지합니다.
            AssetDatabase.SaveAssets();
            Debug.Log("RuneRoute Build · "+book.pictures.Length+" images, "+book.models.Length+" models, "+book.stage.transform.childCount+" stage nodes");
        }
    }
}
