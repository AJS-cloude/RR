using System;
using System.IO;
using Subcom.Realtime;
using UnityEditor;
using UnityEngine;

namespace Subcom.Editor
{
    public static class EquipmentArtworkBuilder
    {
        private const string AssetPath = "Assets/Subcom/Resources/EquipmentArtwork.asset";

        // V5.2 Bindings.json의 모델 키를 Gear.Code 순서로 배치합니다.
        // 원본의 W 계열은 티어가 0부터, 나머지 계열은 1부터 시작합니다.
        private static readonly string[] ModelKeys =
        {
            "W10", "W20", "W30", "W50", "W60", "W00", "W40", "Sword1", "Mace1", "Spear1", "Bow1", "Staff1",
            "W11", "W21", "W31", "W51", "W61", "W01", "W41", "Sword2", "Mace2", "Spear2", "Bow2", "Staff2",
            "W12", "W22", "W32", "W52", "W62", "W02", "W42", "Sword3", "Mace3", "Spear3", "Bow3", "Staff3"
        };

        [MenuItem("Subcom/Build Equipment Artwork")]
        public static void Build()
        {
            if (ModelKeys.Length != Gear.Names.Length)
            {
                throw new InvalidOperationException("장비 목록과 모델 키 수가 일치하지 않습니다.");
            }

            // 전체 그림이 준비된 경우에만 기존 참조를 갱신합니다.
            Texture2D[] weapons = Load("Weapons/Models", ModelKeys);
            Texture2D[] armor = Load("Armor/Icons", "Training", "Light", "Bandolier", "Heavy", "Supply");
            Texture2D[] passives = Load("Items/Passives", "Power", "Health", "Capacity", "Defense");
            Texture2D[] head = Load("Armor/Outfits", "Head_T1", "Head_T2", "Head_T3");
            Texture2D[] legs = Load("Armor/Outfits", "Boots_T1", "Boots_T2", "Boots_T3");
            EquipmentArtwork artwork = AssetDatabase.LoadAssetAtPath<EquipmentArtwork>(AssetPath);
            if (artwork == null)
            {
                if (File.Exists(AssetPath))
                {
                    throw new InvalidOperationException($"기존 에셋을 읽을 수 없습니다. {AssetPath}");
                }
                artwork = ScriptableObject.CreateInstance<EquipmentArtwork>();
                AssetDatabase.CreateAsset(artwork, AssetPath);
            }

            artwork.Weapons = weapons;
            artwork.Armor = armor;
            artwork.Passives = passives;
            artwork.Head = head;
            artwork.Legs = legs;
            EditorUtility.SetDirty(artwork);
            AssetDatabase.SaveAssetIfDirty(artwork);
            Debug.Log($"SUBCOM_EQUIPMENT_ARTWORK_READY weapons={weapons.Length} armor={armor.Length} passives={passives.Length}");
        }

        private static Texture2D[] Load(string folder, params string[] keys)
        {
            Texture2D[] textures = new Texture2D[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                string path = $"Assets/Subcom/Art/{folder}/{keys[i]}.png";
                textures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (textures[i] == null)
                {
                    throw new FileNotFoundException("장비 그림을 불러올 수 없습니다.", path);
                }
            }
            return textures;
        }
    }
}
