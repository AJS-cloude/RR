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
        private Texture2D fightShoulder;
        private Texture2D fightBreastplate;
        private float fightJewelUntil;
        private int fightJewelSlot;
        private readonly RuneMotionSheet[] fightImpacts = new RuneMotionSheet[5];
        private readonly RuneMotionSheet[] fightFlashes = new RuneMotionSheet[5];
        private readonly RuneMotionSheet[] fightWait = new RuneMotionSheet[4];
        private readonly RuneMotionSheet[] fightHurt = new RuneMotionSheet[4];

        private void LoadFightArt()
        {
            fightGear = vEquipment;
            RuneMotionLibrary library = vBattle.Library;
            TurnWeapon weapon = battle.Weapons[0];
            var kind = (WeaponKind)weapon.Kind;
            bool swing = weapon.Capacity == 0 || kind == WeaponKind.Staff;
            string hero = $"Hero/{fightGear.WeaponIcon(weapon.Code).name}/";
            fightIdleSheet = library.Find(hero + "Idle");
            fightAction = library.Find(hero + (swing ? "Swing" : "Shot1"));
            fightIdlePixels = PrototypeRunner.Pixel84.LoadHero(fightIdleSheet);
            fightActionPixels = PrototypeRunner.Pixel84.LoadHero(fightAction);
            Element field = battle.TutorialStep >= 0 ? Element.Wind : (Element)((battle.Floor - 1) % 5);
            fightField = PrototypeRunner.Pixel84.BuildField(field);
            if (armorTier > 0)
            {
                BuildFightArmor(armorTier);
            }
            for (int i = 0; i < fightImpacts.Length; i++)
            {
                string prefix = $"FX/{FightElements[i]}/";
                fightImpacts[i] = library.Find(prefix + "Impact");
                fightFlashes[i] = library.Find(prefix + "Flash");
            }
            for (int i = 0; i < fightWait.Length; i++)
            {
                fightWait[i] = library.Find($"Enemy/e{i}/Idle");
                fightHurt[i] = library.Find($"Enemy/e{i}/Hurt");
            }
        }

        private void ReleaseFightView()
        {
            if (fightShoulder != null)
            {
                Destroy(fightShoulder);
                Destroy(fightBreastplate);
                fightShoulder = null;
                fightBreastplate = null;
            }
            fightJewelUntil = 0;
            if (fightField != null)
            {
                Destroy(fightField);
                fightField = null;
            }
            fightIdlePixels = null;
            fightActionPixels = null;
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
            Sprite frame = clip.Frame(index);
            Texture2D sheet = pixels != null ? pixels : frame.texture;
            Rect src = frame.rect;
            Rect uv = new(src.x / sheet.width, src.y / sheet.height, src.width / sheet.width, src.height / sheet.height);
            GUI.DrawTextureWithTexCoords(FightCenter(center, size), sheet, uv, true);
        }

        private float FieldHeight => 248 + FightExtraHeight;
        private Vector2 HeroCenter => new(115, 56 + FieldHeight * (65f / 96f) - HeroSize * (36f / 128f));
        private float HeroSize => Mathf.Min(243, FieldHeight * 0.72f);

        private void DrawFightField()
        {
            Rect field = new(0, 56, 600, FieldHeight);
            if (fightField != null)
            {
                GUI.DrawTexture(field, fightField, ScaleMode.ScaleAndCrop);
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
            for (int i = 0; i < FightEnemies.Length; i++)
            {
                if (FightEnemies[i].Alive)
                {
                    DrawFightForecast(i);
                }
            }
            DrawFightNotices();
        }

        private void DrawFightHero()
        {
            Vector2 center = HeroCenter;
            bool attacking = fightAttack?.Slot == 0 && fightAction != null && AttackAge < fightAction.Count / (float)fightAction.fps;
            if (attacking && battle.Weapons[0].Capacity == 0 && fightAttack.Enemy >= 0 && fightAttack.Enemy < FightEnemies.Length)
            {
                // 연출 좌표만 옮긴다. 타격 직후부터 본래 발 위치로 돌아온다.
                float t = AttackAge * fightAction.fps / fightAction.Count;
                float dash = Mathf.Clamp01(Mathf.Min(t * 2.5f, (1 - t) * 2));
                Vector2 target = EnemyCenter(fightAttack.Enemy);
                target.x -= 69;
                target.y = Mathf.Clamp(target.y, 56 + HeroSize * 0.36f, 56 + FieldHeight * 0.64f);
                center = Vector2.Lerp(center, target, fightCalm ? dash * 0.6f : dash);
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
                FightSprite(fightAction, AttackAge, center, HeroSize, fightActionPixels);
            }
            else
            {
                FightSprite(fightIdleSheet, fightPoseClock, center, HeroSize, fightIdlePixels);
            }
            if (fightShoulder != null)
            {
                DrawFightArmor(center, attacking ? Mathf.FloorToInt(AttackAge * fightAction.fps) : -1);
            }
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

        // 128셀 SD에 맞춘 흉갑과 어깨 보호대. 원본 몸체와 손, 무기의 실루엣을 분리한다.
        private void BuildFightArmor(int tier)
        {
            Color32 trim = tier switch
            {
                1 => new Color32(213, 220, 235, 255),
                2 => new Color32(102, 230, 156, 255),
                3 => new Color32(95, 186, 255, 255),
                4 => new Color32(207, 140, 255, 255),
                _ => new Color32(255, 203, 81, 255)
            };
            Color32[] colors =
            {
                new(0, 0, 0, 0), new(30, 18, 42, 255), new(49, 38, 69, 255),
                new(88, 74, 105, 255), trim, new(255, 240, 186, 255), new(81, 255, 231, 255)
            };
            fightBreastplate = FightPlate(colors,
                "0110000000110", "1431111111341", "1334433344331", "1233345433321",
                "0123366633210", "0123346433210", "0122434322210", "0142222222410",
                "0124444444210", "0012222222100", "0001111111000");
            fightShoulder = FightPlate(colors,
                "000011111000", "001145544110", "014443334441", "143332223341",
                "143222222341", "145444444431", "122222222210", "011111111100");
        }

        private static Texture2D FightPlate(Color32[] colors, params string[] rows)
        {
            int width = rows[0].Length;
            Color32[] pixels = new Color32[width * rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[(rows.Length - 1 - y) * width + x] = colors[rows[y][x] - '0'];
                }
            }
            var plate = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            plate.SetPixels32(pixels);
            plate.Apply(false, true);
            return plate;
        }

        private void DrawFightArmor(Vector2 center, int frame)
        {
            WeaponKind kind = (WeaponKind)battle.Weapons[0].Kind;
            Vector2 chest = new(65, 56);
            Vector2 shoulder = new(57, 53);
            if (frame >= 0 && (battle.Weapons[0].Capacity == 0 || kind == WeaponKind.Staff))
            {
                // 힘 모으기, 내려찍기, 전진과 복귀에 맞춰 두 기준점이 독립적으로 움직인다.
                if (frame >= 4 && frame <= 6)
                {
                    shoulder = new Vector2(60, 50);
                    chest = new Vector2(66, 59);
                }
                else if (frame >= 7 && frame <= 12)
                {
                    shoulder = new Vector2(52, 56);
                    chest = new Vector2(55, 63);
                }
                else if (frame >= 13 && frame <= 18)
                {
                    shoulder = new Vector2(59, 62);
                    chest = new Vector2(56, 66);
                }
            }
            else if (frame >= 3 && frame <= 10)
            {
                chest = new Vector2(57, 57);
                shoulder = new Vector2(56, 50);
                if (kind != WeaponKind.Bow && (frame == 7 || frame == 8))
                {
                    chest.x -= 7;
                    shoulder.x -= 8;
                }
            }
            float scale = HeroSize / 128;
            Vector2 origin = center - Vector2.one * (64 * scale);
            GUI.DrawTexture(new Rect(origin + (chest - new Vector2(6, 5)) * scale, new Vector2(13, 11) * scale), fightBreastplate);
            float size = armorTier > 2 ? 14 : 11;
            GUI.DrawTexture(new Rect(origin + (shoulder - new Vector2(6, 4)) * scale, new Vector2(size, size * 2 / 3) * scale), fightShoulder);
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

        private Vector2 FanPoint(int slot)
        {
            Vector2 point = slot switch
            {
                1 => new Vector2(117, 0.1f),
                2 => new Vector2(51, 0.23f),
                3 => new Vector2(184, 0.21f),
                4 => new Vector2(30, 0.49f),
                _ => new Vector2(207, 0.49f)
            };
            point.y = 56 + FieldHeight * point.y;
            return point;
        }

        private void DrawFightFan()
        {
            for (int i = 1; i < battle.Weapons.Length; i++)
            {
                if (!fightFan[i])
                {
                    continue;
                }
                TurnWeapon weapon = battle.Weapons[i];
                Vector2 point = FanPoint(i);
                if (fightAttack?.Slot == i && AttackAge < 0.34f && fightAttack.Enemy >= 0 && fightAttack.Enemy < FightEnemies.Length)
                {
                    float motion = Mathf.Sin(Mathf.PI * AttackAge / 0.34f);
                    if (weapon.Capacity == 0)
                    {
                        point = Vector2.Lerp(point, EnemyCenter(fightAttack.Enemy) + Vector2.left * 32, motion);
                    }
                    else
                    {
                        point.x -= motion * 11;
                    }
                }
                Matrix4x4 old = GUI.matrix;
                RotateFightImage(point, i % 2 == 0 ? -21 : 18);
                FightPicture(fightGear.WeaponIcon(weapon.Code), FightCenter(point, Mathf.Min(72, FieldHeight * 0.21f)));
                GUI.matrix = old;
            }
        }

        private static void RotateFightImage(Vector2 point, float angle)
        {
            // 논리 좌표에서 회전한 후에만 안전 영역과 화면 배율을 적용한다.
            Vector3 pivot = point;
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, angle), Vector3.one)
                * Matrix4x4.Translate(-pivot);
        }

        private void DrawFightShots()
        {
            if (fightAttack != null && fightAttack.Enemy >= 0 && fightAttack.Enemy < FightEnemies.Length &&
                battle.Weapons[fightAttack.Slot].Capacity > 0)
            {
                float hit = fightAttack.Slot == 0 ? FightDuration(fightAttack) : 0.14f;
                float launch = hit - (fightAttack.Slot == 0 ? 1 / 24f : 0.1f);
                if (AttackAge >= launch && AttackAge < hit + 0.085f)
                {
                    Vector2 muzzle = HeroCenter + new Vector2(0.39f, -0.15f) * HeroSize;
                    if (fightAttack.Slot > 0)
                    {
                        muzzle = FanPoint(fightAttack.Slot) + Vector2.right * 21;
                    }
                    FightSprite(fightFlashes[(int)fightElement], AttackAge - launch, muzzle + Vector2.left * 28, 106);
                    Vector2 end = EnemyCenter(fightAttack.Enemy);
                    Vector2 pellet = Vector2.Lerp(muzzle, end, (AttackAge - launch) / (hit - launch));
                    FightPicture(FightImage(FightElements[(int)fightElement]), FightCenter(pellet, 19));
                }
            }
            if (fightImpact != null && ImpactAge < 0.4f && fightImpact.Enemy >= 0 && fightImpact.Enemy < FightEnemies.Length)
            {
                Vector2 center = EnemyCenter(fightImpact.Enemy);
                FightSprite(fightImpacts[(int)fightElement], ImpactAge, center, 106);
                if (ImpactAge < 0.15f)
                {
                    FightPicture(FightImage("Strike"), FightCenter(center, 66));
                }
                float y = Mathf.Max(56, center.y - 43 - 55 * ImpactAge);
                FightText(new Rect(center.x - 92, y, 90, 37), $"−{fightImpact.Value}", 29, FightGold);
            }
        }
    }
}
