using System;
using UnityEngine;
using UnityEngine.UI;

namespace RuneMotionV5
{
    // Fixed-pivot animation review only. Combat distance and attack timers run separately.
    [DisallowMultipleComponent, DefaultExecutionOrder(30000)]
    [AddComponentMenu("Rune Motion V5/Fixed Preview")]
    public sealed class RuneMotionPreview : MonoBehaviour
    {
        public enum Model
        {
            W00, W10, W20, W30, W40, W50, W60,
            W01, W11, W21, W31, W41, W51, W61,
            W02, W12, W22, W32, W42, W52, W62,
            Sword1, Sword2, Sword3,
            Mace1, Mace2, Mace3,
            Spear1, Spear2, Spear3,
            Bow1, Bow2, Bow3,
            Staff1, Staff2, Staff3
        }
        // The sheet builder and the player share one mapping. Staff models also
        // use the nine-part action format, with their own family-specific local FX.
        public static string SwingFamily(Model selected)
        {
            switch (selected)
            {
                case Model.Sword1: case Model.Sword2: case Model.Sword3: return "Sword";
                case Model.Mace1:  case Model.Mace2:  case Model.Mace3:  return "Mace";
                case Model.Spear1: case Model.Spear2: case Model.Spear3: return "Spear";
                case Model.Bow1:   case Model.Bow2:   case Model.Bow3:   return null; // Shared Shot1/3/5/8 path
                case Model.Staff1: case Model.Staff2: case Model.Staff3: return "Staff";
                default: return null;
            }
        }

        public enum Pattern { Shot1, Shot3, Shot5, Shot8 }
        public enum Target { e0, e1, e2, e3 }
        public enum Element { Wind, Water, Earth, Fire, Lightning }
        public enum Mode { Idle, Once, Repeat }

        public enum SwingSpeed
        {
            [InspectorName("2x (48 fps)")] Double = 48,
            [InspectorName("2.5x (60 fps)")] TwoAndHalf = 60,
            [InspectorName("3x (72 fps)")] Triple = 72
        }

        [Serializable]
        public sealed class Layer
        {
            public bool visible = true;
            public SpriteRenderer world;
            public Image ui;

            public void Draw(Sprite frame)
            {
                if (!visible) frame = null;
                if (world)
                {
                    world.sprite = frame;
                    world.enabled = frame != null;
                }
                if (!ui) return;
                ui.overrideSprite = null;
                ui.sprite = frame;
                ui.enabled = frame != null;
            }
        }

        public RuneMotionLibrary library;
        public Model model = Model.Sword1;
        public Pattern pattern;
        public Target target;
        public Element element;
        public Mode startMode = Mode.Idle;
        public SwingSpeed swingSpeed = SwingSpeed.TwoAndHalf;
        [Min(0.1f)] public float playbackRate = 1f;
        public bool useSwingLayers = true;
        public bool showHeroFX = true, showImpact = true, showEnemyHurt = true;
        public Layer hero = new Layer(), heroFX = new Layer();
        public Layer enemy = new Layer(), impact = new Layer();

        // Optional direct children, from back to front.
        public Layer swingBase = new Layer(), face = new Layer(), hair = new Layer();
        public Layer upper2 = new Layer(), forearm = new Layer(), cuff3 = new Layer();
        public Layer head1 = new Layer(), equipment = new Layer(), hand3 = new Layer();

        private const int BaseRate = RuneMotionSheet.BaseFps;
        private readonly Layer[] parts = new Layer[9];
        private readonly RuneMotionSheet[] partSheets = new RuneMotionSheet[9];
        private readonly Transform[] partTargets = new Transform[9];
        private readonly Layer[] lastPart = { new Layer(), new Layer(), new Layer(),
                                             new Layer(), new Layer(), new Layer(),
                                             new Layer(), new Layer(), new Layer() };
        private RuneMotionSheet idle, action, localFX, enemyIdle, hurt, impactFX;
        private Mode mode;
        private double start;
        private bool ready, swing, canSplit;
        private int actorRate;

        private const float Offset = 82f;
        private static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 CellPivot = new Vector2(0.5f, 0.21875f);
        private static readonly Vector2 CellSize = new Vector2(128f, 128f);
        private static readonly Vector2 StageSize = new Vector2(352f, 144f);
        private Transform originalParent;
        private Vector3 worldOrigin;
        private RectTransform panel;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            originalParent = transform.parent;
            worldOrigin = transform.position;
            panel = transform as RectTransform;
            Begin(startMode);
        }

        private void LateUpdate()
        {
            if (!ready) return;
            if (!PinLayout(false)) { StopPreview(); return; }
            Sample(Math.Max(0d, Time.timeAsDouble - start) * playbackRate);
        }

        private void OnDisable()
        {
            if (Application.isPlaying) StopPreview();
        }

        private void StopPreview()
        {
            if (!ready) return;
            ready = false;
            Hide(hero);
            Hide(heroFX);
            Hide(enemy);
            Hide(impact);
            foreach (Layer layer in lastPart) Hide(layer);
        }

        private void Hide(Layer layer)
        {
            Transform t = Child(layer);
            if (t && t.parent == transform) layer.Draw(null);
        }

        // Keep the preview isolated. Never move an external actor or its parent.
        private Transform Child(Layer layer)
        {
            if (layer == null) return null;
            if (panel && layer.ui && !layer.world) return layer.ui.rectTransform;
            if (!panel && layer.world && !layer.ui) return layer.world.transform;
            return null;
        }

        private bool PinLayout(bool order)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return false;
            Transform h = Child(hero), f = Child(heroFX), e = Child(enemy), i = Child(impact);
            if (transform.parent != originalParent || !h || !f || !e || !i ||
                h.parent != transform || f.parent != transform || e.parent != transform || i.parent != transform ||
                h == f || h == e || h == i || f == e || f == i || e == i)
            {
                Debug.LogError("The four main layers must be distinct direct children of one " +
                    "dedicated root. Use SpriteRenderers or UI Images consistently.", this);
                return false;
            }

            // All models and speeds use the same two stage pixels, (94,112) and (258,112).
            if (panel) PinUI(panel, Centre, StageSize, Vector3.zero);
            else
            {
                transform.position = worldOrigin;
                transform.rotation = Quaternion.identity;
                transform.localScale = Vector3.one;
            }
            PinChild(h, -Offset);
            PinChild(f, -Offset);
            PinChild(e,  Offset);
            PinChild(i,  Offset);

            // Do not let a partial optional stack hide the complete hero.
            parts[0] = swingBase; parts[1] = face; parts[2] = hair;
            parts[3] = head1; parts[4] = upper2; parts[5] = forearm;
            parts[6] = equipment; parts[7] = cuff3; parts[8] = hand3;
            canSplit = swing;
            for (int k = 0; k < parts.Length; k++)
            {
                Transform t = Child(parts[k]);
                if (!t || t.parent != transform || t == h || t == f || t == e || t == i) t = null;
                for (int j = 0; j < k && t; j++) if (partTargets[j] == t) t = null;
                if (partTargets[k] != t)
                {
                    Hide(lastPart[k]);
                    lastPart[k].world = t ? parts[k].world : null;
                    lastPart[k].ui = t ? parts[k].ui : null;
                    order = true;
                }
                partTargets[k] = t;
                if (t) PinChild(t, -Offset);
                if (!t || !t.gameObject.activeInHierarchy || !partSheets[k] || partSheets[k].Count != action.Count)
                    canSplit = false;
            }
            if (order)
            {
                Order(hero, 0);
                for (int k = 0; k < parts.Length; k++)
                    if (partTargets[k]) Order(parts[k], k + 1);
                Order(heroFX, 10);
                Order(enemy, 11);
                Order(impact, 12);
            }
            return true;
        }

        private void Order(Layer layer, int number)
        {
            if (panel) layer.ui.rectTransform.SetAsLastSibling();
            else
            {
                layer.world.sortingLayerID = hero.world.sortingLayerID;
                layer.world.sortingOrder = number;
            }
        }

        private void PinChild(Transform child, float x)
        {
            if (panel)
                PinUI((RectTransform)child, CellPivot, CellSize, new Vector3(x, -40f, 0f));
            else
            {
                child.localPosition = new Vector3(x / 96f, 0f, 0f);
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
            }
        }

        private static void PinUI(RectTransform rect, Vector2 pivot, Vector2 size, Vector3 point)
        {
            rect.anchorMin = rect.anchorMax = Centre;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition3D = point;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        [ContextMenu("Show Idle")]
        public void ShowIdle() => Begin(Mode.Idle);
        [ContextMenu("Play Once")]
        public void PlayOnce() => Begin(Mode.Once);
        [ContextMenu("Play Repeatedly")]
        public void PlayRepeatedly() => Begin(Mode.Repeat);

        private void Begin(Mode next)
        {
            if (!Application.isPlaying) return;
            StopPreview();
            if (!library)
            {
                Debug.LogWarning("Assign the generated Library.asset to RuneMotionPreview.", this);
                return;
            }
            string family = SwingFamily(model);
            swing = family != null;
            string actor = "Hero/" + model + "/";
            string foe = "Enemy/" + target + "/";
            string fx = "FX/" + element + "/";
            idle = library.Find(actor + "Idle");
            action = library.Find(actor + (swing ? "Swing" : pattern.ToString()));
            enemyIdle = library.Find(foe + "Idle");
            hurt = library.Find(foe + "Hurt");
            localFX = library.Find(fx + (family ?? "Flash"));
            impactFX = library.Find(fx + "Impact");
            if (!idle || !action || !enemyIdle || !hurt || !localFX || !impactFX || action.Count == 0)
            {
                Debug.LogError("Missing motion sheet. Check motion.json and the selected library.", this);
                return;
            }
            Array.Clear(partSheets, 0, partSheets.Length);
            if (swing)
            {
                string[] names = { "Base", "Face", "Hair", "Head1", "Upper2", "Forearm", model.ToString(), "Cuff3", "Hand3" };
                for (int i = 0; i < names.Length; i++)
                    partSheets[i] = library.Find("Layer/" + names[i] + "/Swing");
            }
            actorRate = swing ? (int)swingSpeed : BaseRate;
            if (swing && actorRate != 48 && actorRate != 60 && actorRate != 72) actorRate = 60;
            if (!PinLayout(true)) return;
            mode = next;
            start = Time.timeAsDouble;
            ready = true;
            Sample(0d);
        }

        private static int Tick(double seconds, int fps)
            => Math.Max(0, (int)Math.Floor(seconds * fps + 1e-7));

        // Event start is measured on the actor clock. Its own animation can use another rate.
        private int EventAge(double phase, int delay, int rate)
        {
            if (mode == Mode.Idle || action.events == null) return -1;
            for (int i = action.events.Length - 1; i >= 0; --i)
            {
                double eventTime = (action.events[i] + delay) / (double)actorRate;
                if (phase + 1e-9 >= eventTime) return Tick(phase - eventTime, rate);
            }
            return -1;
        }

        private void Sample(double elapsed)
        {
            double duration = action.Count / (double)actorRate;
            // All shipped event tails end within this period, including 12-frame Hurt at 24 fps.
            double period = swing ? 1d : duration;
            double phase = mode == Mode.Repeat ? elapsed % period : elapsed;
            if (mode == Mode.Repeat && phase + 1e-9 >= period) phase = 0d;
            int frame = Tick(phase, actorRate);
            bool active = mode != Mode.Idle && frame < action.Count;
            bool split = active && swing && useSwingLayers && canSplit;
            int idleFrame = Tick(mode == Mode.Idle ? elapsed : phase - duration, BaseRate);

            if (split) hero.Draw(null);
            else hero.Draw(active ? action.Frame(frame) : idle.Frame(idleFrame));
            for (int k = 0; k < parts.Length; k++)
                if (partTargets[k]) parts[k].Draw(split ? partSheets[k].Frame(frame) : null);

            int age = EventAge(phase, 0, actorRate);
            int hitAge = EventAge(phase, action.hitDelay, BaseRate);
            heroFX.Draw(showHeroFX && age >= 0 && age < localFX.Count ? localFX.Frame(age) : null);
            enemy.Draw(showEnemyHurt && hitAge >= 0 && hitAge < hurt.Count ?
                hurt.Frame(hitAge) : enemyIdle.Frame(Tick(elapsed, BaseRate)));
            impact.Draw(showImpact && hitAge >= 0 && hitAge < impactFX.Count ? impactFX.Frame(hitAge) : null);
        }
    }
}
