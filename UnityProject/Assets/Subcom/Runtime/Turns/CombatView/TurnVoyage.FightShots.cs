using UnityEngine;

namespace Subcom.Turns
{
    // 보조 무기와 투사체, 피격 표시.
    public sealed partial class TurnVoyage
    {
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
                if (fightAttack?.Slot == i && AttackMotion.Of(weapon.Kind).Burst)
                {
                    point.x -= 5 + FightKick(AttackMotion.Of(weapon.Kind));
                }
                if (fightAttack?.Slot == i && AttackAge < AttackMotion.AssistSeconds && fightAttack.Enemy >= 0 && fightAttack.Enemy < FightEnemies.Length)
                {
                    float motion = Mathf.Sin(Mathf.PI * AttackAge / AttackMotion.AssistSeconds);
                    if (AttackMotion.Of(weapon.Kind).Lunge)
                    {
                        point = Vector2.Lerp(point, EnemyCenter(fightAttack.Enemy) + Vector2.left * 32, motion);
                        fightTrailCenter = point;
                    }
                    else if (!AttackMotion.Of(weapon.Kind).Burst)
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
            AttackMotion motion = fightAttack != null ? AttackMotion.Of(battle.Weapons[fightAttack.Slot].Kind) : null;
            foreach (FightShot shot in fightShots)
            {
                float age = fightPoseClock - shot.Launch;
                if (motion == null || !motion.Projectile || age < 0 || shot.Enemy < 0 || shot.Enemy >= FightEnemies.Length ||
                    fightPoseClock >= shot.Due + AttackMotion.ShotLinger)
                {
                    continue;
                }
                Vector2 muzzle = HeroCenter + new Vector2(0.39f, -0.15f) * HeroSize;
                if (fightAttack.Slot > 0)
                {
                    muzzle = FanPoint(fightAttack.Slot) + Vector2.right * 21;
                }
                FightSprite(fightFlashes[WeaponEffect], age, muzzle + Vector2.left * 28, 106, fightWhiteFlash);
                Vector2 pellet = Vector2.Lerp(muzzle, EnemyCenter(shot.Enemy), age / (shot.Due - shot.Launch));
                FightPicture(fightWhitePellet, FightCenter(pellet, motion.Pellet));
            }
            if (fightImpact != null && ImpactAge < 0.4f && fightImpact.Enemy >= 0 && fightImpact.Enemy < FightEnemies.Length)
            {
                Vector2 center = EnemyCenter(fightImpact.Enemy);
                // 칸 번호가 있는 타격은 무기, 없는 타격은 타일과 지속 피해다.
                bool struck = fightImpact.Slot >= 0;
                FightSprite(fightImpacts[struck ? WeaponEffect : (int)fightElement], ImpactAge, center, 106,
                    struck ? fightWhiteImpact : null);
                if (ImpactAge < 0.15f)
                {
                    FightPicture(FightImage("Strike"), FightCenter(center, 66));
                }
                float y = Mathf.Max(56, center.y - 43 - 55 * ImpactAge);
                bool warded = fightImpact.Text == "면역";
                FightText(new Rect(center.x - 92, y, 90, 37), warded ? "면역" : $"−{fightImpact.Value}", 29,
                    warded ? FightAqua : FightGold);
            }
        }
    }
}
