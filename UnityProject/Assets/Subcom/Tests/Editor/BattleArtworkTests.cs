using System;
using System.Collections.Generic;
using NUnit.Framework;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed class BattleArtworkTests
    {
        [Test]
        public void EachEquippedModelSelectsItsOwnActionAndElementEffects()
        {
            var gear = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            var art = Resources.Load<BattleArtwork>("BattleArtwork");
            Assert.That(gear.Weapons, Has.Length.EqualTo(36));
            var models = new HashSet<string>();
            for (int code = 0; code < Gear.Names.Length; code++)
            {
                var kind = (WeaponKind)(code % 12);
                string key = gear.WeaponIcon(code).name;
                Assert.That(models.Add(key), Is.True, key);
                string family = RuneMotionPreview.SwingFamily(Enum.Parse<RuneMotionPreview.Model>(key));
                bool swing = kind == WeaponKind.Sword || kind == WeaponKind.Mace ||
                    kind == WeaponKind.Spear || kind == WeaponKind.Staff;
                Assert.That(family, Is.EqualTo(swing ? kind.ToString() : null));
                string action = swing ? "Swing" : "Shot1";
                var sheet = art.Library.Find($"Hero/{key}/{action}");
                Assert.That(sheet.Count, Is.EqualTo(24), key);
                Assert.That(sheet.events[0] + sheet.hitDelay, Is.EqualTo(swing ? 10 : 7), key);
                var fight = art.Library.Find($"Hero/{key}/{Turns.AttackMotion.Of(code % 12).FightClip}");
                Assert.That(fight, Is.Not.Null, key + " 전투 클립");
                Assert.That(Pixel84.LoadHero(fight), Is.Not.Null, key + " 전투용 그림");
                foreach (string element in Enum.GetNames(typeof(Element)))
                {
                    string prefix = $"FX/{element}/";
                    Assert.That(art.Library.Find(prefix + (family ?? "Flash")), Is.Not.Null);
                    Assert.That(art.Library.Find(prefix + "Impact"), Is.Not.Null);
                }
            }
        }

        [Test]
        public void BattlePicturesRespectBoardColorsAndPotionOrder()
        {
            var art = Resources.Load<BattleArtwork>("BattleArtwork");
            string[] colors = { "Fire", "Water", "Wind", "Earth", "Lightning" };
            for (int color = 0; color < colors.Length; color++)
            {
                var element = (Element)Enum.Parse(typeof(Element), colors[color]);
                Assert.That(art.Runes[(int)element].name, Is.EqualTo(colors[color]));
                Assert.That(art.Potions[2 + (int)element].name, Is.EqualTo("Elixir" + colors[color]));
            }
            Assert.That(art.Potions[0].name, Is.EqualTo("Life"));
            Assert.That(art.Potions[1].name, Is.EqualTo("Ammo"));
            Assert.That(art.Scenery, Has.Length.EqualTo(15));
            Assert.That(art.Scenery, Has.None.Null);
        }
    }
}
