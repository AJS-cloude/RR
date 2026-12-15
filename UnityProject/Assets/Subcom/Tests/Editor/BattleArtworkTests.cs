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
                var item = new Gear { Code = code };
                string key = gear.WeaponIcon(code).name;
                Assert.That(models.Add(key), Is.True, key);
                string family = RuneMotionPreview.SwingFamily(Enum.Parse<RuneMotionPreview.Model>(key));
                bool swing = item.Kind == WeaponKind.Sword || item.Kind == WeaponKind.Mace ||
                    item.Kind == WeaponKind.Spear || item.Kind == WeaponKind.Staff;
                Assert.That(family, Is.EqualTo(swing ? item.Kind.ToString() : null));
                string action = swing ? "Swing" : "Shot1";
                var sheet = art.Library.Find($"Hero/{key}/{action}");
                Assert.That(sheet.Count, Is.EqualTo(24), key);
                Assert.That(sheet.events[0] + sheet.hitDelay, Is.EqualTo(swing ? 10 : 7), key);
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
                var element = ElementRules.FromTileColor(color);
                Assert.That(art.Runes[(int)element].name, Is.EqualTo(colors[color]));
                Assert.That(art.Potions[2 + (int)element].name, Is.EqualTo("Elixir" + colors[color]));
            }
            Assert.That(art.Potions[0].name, Is.EqualTo("Life"));
            Assert.That(art.Potions[1].name, Is.EqualTo("Ammo"));
            Assert.That(art.Scenery, Has.Length.EqualTo(15));
            Assert.That(art.Scenery, Has.None.Null);
        }

        [Test]
        public void SameElementSlotsOnlyAnimateOnConfirmedHits()
        {
            var two = new[]
            {
                TrialBattleFactory.CreateWeapon(WeaponKind.Pistol, Element.Fire),
                TrialBattleFactory.CreateWeapon(WeaponKind.Shotgun, Element.Fire)
            };
            var enemy = new EnemyDefinition("target", Element.Earth, 500, 1, .1f, 1, 2);
            var wave = new WaveDefinition(new EnemySpawn(enemy, 2, 0));
            var battle = new BattleModel(two, new[] { wave }, 100, 10, 2, 1);
            var slots = new List<int>();
            int hits = 0;
            battle.ShotFired += (target, element, damage) => hits++;
            battle.SlotFired += (slot, target) =>
            {
                Assert.That(target, Is.SameAs(battle.Enemies[0]));
                slots.Add(slot);
            };

            Assert.That(battle.Start(), Is.True);
            battle.SetPaused(true);
            for (int step = 0; step < 20; step++)
            {
                battle.Tick(.1f);
            }
            Assert.That(slots, Is.Empty);
            battle.SetPaused(false);
            for (int step = 0; step < 40; step++)
            {
                battle.Tick(.1f);
            }
            Assert.That(slots, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(hits, Is.EqualTo(slots.Count));
            Assert.That(battle.Ammo.Count, Is.Zero);
        }
    }
}
