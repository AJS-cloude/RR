using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private EquipmentArtwork fightGear;
        private Texture2D fightField;
        private RuneMotionSheet fightIdleSheet;
        private RuneMotionSheet fightAction;
        private Texture2D fightIdlePixels;
        private Texture2D fightActionPixels;
        private HeroArmor fightArmor;
        private AttackMotion fightMotion;
        private float fightJewelUntil;
        private int fightJewelSlot;
        private readonly RuneMotionSheet[] fightImpacts = new RuneMotionSheet[5];
        private readonly RuneMotionSheet[] fightFlashes = new RuneMotionSheet[5];
        private readonly RuneMotionSheet[] fightWait = new RuneMotionSheet[4];
        private readonly RuneMotionSheet[] fightHurt = new RuneMotionSheet[4];
        // 무기 공격 효과는 흰색이다. 흰 원화가 없어 바람 효과를 흰색 계열로 다시 칠한 사본을 쓴다.
        private const int WeaponEffect = (int)Element.Wind;
        private Texture2D fightWhiteFlash;
        private Texture2D fightWhiteImpact;
        private Texture2D fightWhitePellet;
        private readonly Texture2D[] fightWhiteTrails = new Texture2D[6];

        private void LoadFightArt()
        {
            fightGear = vEquipment;
            RuneMotionLibrary library = vBattle.Library;
            TurnWeapon weapon = battle.Weapons[0];
            fightMotion = AttackMotion.Of(weapon.Kind);
            string hero = $"Hero/{fightGear.WeaponIcon(weapon.Code).name}/";
            fightIdleSheet = library.Find(hero + "Idle");
            fightAction = library.Find(hero + fightMotion.FightClip);
            LoadFightTrails(library);
            fightIdlePixels = Pixel84.LoadHero(fightIdleSheet);
            fightActionPixels = Pixel84.LoadHero(fightAction);
            Element field = battle.TutorialStep >= 0 ? Element.Wind : (Element)((battle.Floor - 1) % 5);
            // 훈련 섬은 임시로 대지 배경에 모래색을 덮어 구별한다.
            if (battle.Training)
            {
                field = Element.Earth;
            }
            fightField = Pixel84.BuildField(field);
            if (armorTier > 0)
            {
                fightArmor = new HeroArmor(armorTier);
            }
            for (int i = 0; i < fightImpacts.Length; i++)
            {
                string prefix = $"FX/{VRunes[i]}/";
                fightImpacts[i] = library.Find(prefix + "Impact");
                fightFlashes[i] = library.Find(prefix + "Flash");
            }
            fightWhiteFlash = WhiteCopy(SheetPixels(fightFlashes[WeaponEffect]));
            fightWhiteImpact = WhiteCopy(SheetPixels(fightImpacts[WeaponEffect]));
            fightWhitePellet = WhiteCopy(FightImage(VRunes[WeaponEffect]));
            for (int i = 0; i < fightTrails.Length; i++)
            {
                fightWhiteTrails[i] = WhiteCopy(SheetPixels(fightTrails[i]));
            }
            for (int i = 0; i < fightWait.Length; i++)
            {
                fightWait[i] = library.Find($"Enemy/e{i}/Idle");
                fightHurt[i] = library.Find($"Enemy/e{i}/Hurt");
            }
        }

        private void ReleaseFightView()
        {
            fightArmor?.Release();
            fightArmor = null;
            fightJewelUntil = 0;
            if (fightField != null)
            {
                Destroy(fightField);
                fightField = null;
            }
            fightIdlePixels = null;
            fightActionPixels = null;
            DropCopy(ref fightWhiteFlash);
            DropCopy(ref fightWhiteImpact);
            DropCopy(ref fightWhitePellet);
            for (int i = 0; i < fightWhiteTrails.Length; i++)
            {
                DropCopy(ref fightWhiteTrails[i]);
            }
        }

        private static Texture SheetPixels(RuneMotionSheet clip) => clip == null ? null : clip.Frame(0)?.texture;

        private static void DropCopy(ref Texture2D copy)
        {
            if (copy != null)
            {
                Destroy(copy);
                copy = null;
            }
        }

        // 원본과 배치가 같은 흰색 계열 사본. 밝기 차이와 투명도는 남긴다. 원본 그림은 바꾸지 않는다.
        private static Texture2D WhiteCopy(Texture source)
        {
            if (source == null)
            {
                return null;
            }
            RenderTexture target = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                filterMode = source.filterMode,
                wrapMode = TextureWrapMode.Clamp
            };
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Color32[] pixels = copy.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                int value = Mathf.Max(p.r, Mathf.Max(p.g, p.b));
                byte white = (byte)(value + (255 - value) * 3 / 5);
                pixels[i] = new Color32(white, white, white, p.a);
            }
            copy.SetPixels32(pixels);
            copy.Apply();
            return copy;
        }

        private static void FightSprite(RuneMotionSheet clip, float age, Vector2 center, float size, Texture2D pixels = null)
        {
            if (clip == null || age < 0)
            {
                return;
            }
            int index = Mathf.FloorToInt(age * clip.fps);
            if (!clip.loop && index >= clip.Count)
            {
                return;
            }
            FightFrameOf(clip, index, center, size, pixels);
        }

        private static void FightFrameOf(RuneMotionSheet clip, int index, Vector2 center, float size, Texture2D pixels)
        {
            Texture2D sheet = pixels != null ? pixels : clip.Frame(index)?.texture;
            if (sheet == null)
            {
                return;
            }
            Rect src = clip.FrameRect(index);
            Rect uv = new(src.x / sheet.width, src.y / sheet.height, src.width / sheet.width, src.height / sheet.height);
            GUI.DrawTextureWithTexCoords(FightCenter(center, size), sheet, uv, true);
        }

        // 전장 아래의 상태·이동 칸(y 316~408)과 무기 줄(408~520) 뒤에 판(536~)까지 16을 비운다.
        private float FieldHeight => 260 + FightUpperShift;
        private Vector2 HeroCenter => new(115, 56 + FieldHeight * (65f / 96f) - HeroSize * (36f / 128f));
        private float HeroSize => Mathf.Min(243, FieldHeight * 0.72f);

        private void DrawFightField()
        {
            Rect field = new(0, 56, 600, FieldHeight);
            if (fightField != null)
            {
                GUI.DrawTexture(field, fightField, ScaleMode.ScaleAndCrop);
            }
            if (battle.Training)
            {
                FightBox(field, new Color(0.62f, 0.45f, 0.12f, 0.24f));
            }
            if (FightBurst)
            {
                FightBox(field, new Color(0.43f, 0.07f, 0.24f, 0.34f));
            }
            DrawFightFan();
            DrawFightHero();
            for (int i = 0; i < FightEnemies.Length; i++)
            {
                DrawFightEnemy(i);
            }
            DrawFightShots();
            DrawFightRelease();
            DrawFightTrail();
            DrawFightHeld();
            for (int i = 0; i < FightEnemies.Length; i++)
            {
                if (FightEnemies[i].Alive)
                {
                    DrawFightForecast(i);
                    // 다른 적 그림에 가려지지 않게 모든 그림 뒤에 그린다.
                    DrawFightEnemyLife(i);
                }
            }
            DrawFightNotices();
        }

        private void DrawFightHero()
        {
            Vector2 center = HeroCenter;
            int frame = fightAttack?.Slot == 0 && fightAction != null ? HeroActionFrame() : -1;
            bool attacking = frame >= 0 && frame < fightAction.Count;
            if (attacking && fightMotion.Lunge && fightAttack.Enemy >= 0 && fightAttack.Enemy < FightEnemies.Length)
            {
                // 연출 좌표만 옮긴다. 타격 직후부터 본래 발 위치로 돌아온다.
                float t = AttackAge * fightAction.fps / fightAction.Count;
                float dash = Mathf.Clamp01(Mathf.Min(t * 2.5f, (1 - t) * 2));
                Vector2 target = EnemyCenter(fightAttack.Enemy);
                target.x -= 69;
                target.y = Mathf.Clamp(target.y, 56 + HeroSize * 0.36f, 56 + FieldHeight * 0.64f);
                center = Vector2.Lerp(center, target, fightCalm ? dash * 0.6f : dash);
            }
            if (attacking)
            {
                center.x -= FightKick(fightMotion);
            }
            float hurt = fightPoseClock - fightHurtTime;
            if (hurt < 0.22f && !fightCalm)
            {
                center.x -= 13 * Mathf.Sin(hurt / 0.22f * Mathf.PI);
            }
            float foot = center.y + HeroSize * 36 / 128;
            FightBox(new Rect(center.x - 62, foot - 5, 124, 11), new Color(0.02f, 0.06f, 0.18f, 0.45f), 6);
            if (FightBurst || armorTier >= 4 || (fightEvent?.Armor ?? battle.Armor) > 0)
            {
                string aura = armorTier == 4 ? "EliteAura" : "GuardAura";
                if (FightBurst || armorTier == 5)
                {
                    aura = "FeverAura";
                }
                Vector2 anchor = center + Vector2.down * 8;
                FightPicture(FightImage(aura), FightCenter(anchor, HeroSize * 0.87f));
                if (FightBurst || armorTier == 5)
                {
                    DrawFightParticles(anchor);
                }
            }
            if (attacking)
            {
                FightFrameOf(fightAction, frame, center, HeroSize, fightActionPixels);
                fightTrailCenter = center;
            }
            else
            {
                FightSprite(fightIdleSheet, fightPoseClock, center, HeroSize, fightIdlePixels);
            }
            fightArmor?.Draw(center, HeroSize, fightMotion, attacking ? frame : -1, fightAction?.events);
            DrawFightShield(center);
            DrawFightJewelry(center);
            if (fightEvent?.Kind == Kind.Revive)
            {
                FightPicture(FightImage("Revive"), FightCenter(center, 78));
            }
            if (hurt < 0.24f && fightEvent != null)
            {
                Color tint = fightEvent.Kind == Kind.Absorb ? FightAqua : FightCoral;
                FightText(new Rect(32, center.y - 60 - 45 * hurt, 170, 36), $"{fightEvent.Text} {fightEvent.Value}", 24, tint);
            }
        }

        private void TriggerFightJewelry(int slot, int grade)
        {
            int index = run.Equipped[slot];
            if (index < 0 || run.Inventory[index].Grade != grade)
            {
                return;
            }
            fightJewelSlot = slot;
            fightJewelUntil = fightClock + 0.75f;
        }

        private void DrawFightJewelry(Vector2 center)
        {
            float remaining = fightJewelUntil - fightClock;
            if (remaining <= 0 || FightBurst)
            {
                return;
            }
            int index = run.Equipped[fightJewelSlot];
            if (index < 0)
            {
                return;
            }
            bool legend = run.Inventory[index].Grade == 4;
            float size = fightCalm ? 82 : 65 + 67 * (1 - remaining / 0.75f);
            FightPicture(FightImage(legend ? "FeverAura" : "EliteAura"), FightCenter(center, size));
            string label = fightJewelSlot == 1 ? "목걸이" : "반지";
            FightText(new Rect(9, 62, 214, 29), label + " · " + run.GearUnique(run.Inventory[index]), 17, legend ? FightGold : FightCream);
        }

        private void DrawFightParticles(Vector2 center)
        {
            if (fightCalm)
            {
                return;
            }
            for (int i = 0; i < 15; i++)
            {
                float amount = Mathf.Repeat(fightClock * 0.74f + i * 0.71f, 1);
                float x = center.x + Mathf.Sin(i * 7.6f + amount) * 78;
                float y = center.y + HeroSize * (0.3f - amount * 0.65f);
                FightBox(new Rect(x, y, 4, 6), new Color(1, 0.83f, 0.27f, 1 - amount));
            }
        }
    }
}
