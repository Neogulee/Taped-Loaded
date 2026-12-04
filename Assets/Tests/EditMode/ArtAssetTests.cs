using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Parts;
using UnityEditor;
using UnityEngine;

namespace TapedLoaded.Tests
{
    /// <summary>R-37: 그림이 제대로 들어왔는지 본다. 파일 이름이 id와 어긋나거나 들이는 설정이 틀려도 게임은 돌아가서 눈치채기 어렵다.</summary>
    public sealed class ArtAssetTests
    {
        private const string ArtFolder = "Assets/Art/Resources/Art";

        [Test]
        public void EveryEnemy_AndThePlayerSide_HaveArt()
        {
            var enemies = new BuiltInEnemies();
            var ids = new List<string> { "player", "gun", "floor" };
            EnemyDefinition[] all =
            {
                enemies.MiniCleaner, enemies.Drone, enemies.SecurityBot, enemies.BallBot, enemies.DustBunny,
                enemies.Toaster, enemies.Toast, enemies.ServingBot, enemies.Sprinkler,
                enemies.Microwave, enemies.WirelessCharger, enemies.Iron, enemies.Washer,
                enemies.RobotDog, enemies.RobotVacuum, enemies.Printer,
            };
            foreach (EnemyDefinition enemy in all) ids.Add(enemy.Id);

            foreach (string id in ids)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>("Art/" + id), ArtFolder + "/" + id + ".png가 없다");
            }
        }

        /// <summary>아직 카드 아이콘을 뽑지 않은 부품(시너지 부품, R-51~64). 카드는 아이콘 없이 예전 배치로 그린다. 그림을 넣으면 여기서 뺀다.</summary>
        private static readonly HashSet<string> PartsWithoutIconYet = new HashSet<string>
        {
            "super_ball", "spray_bottle", "barbell_plate", "matchbox", "popcorn", "steam_valve", "ice_pick",
            "bellows", "odd_socks", "funnel", "cooking_oil", "highlighter", "dry_ice", "bowling_ball",
        };

        /// <summary>부품 카드 아이콘: 부품마다 part-&lt;id&gt;.png가 있고 모두 32px 판이다(UI가 1배·2배 정수 배로 그린다).</summary>
        [Test]
        public void EveryPart_HasA32pxCardIcon()
        {
            foreach (PartDefinition part in new BuiltInContentCatalog().Parts)
            {
                Texture2D icon = Resources.Load<Texture2D>("Art/part-" + part.Id);
                if (PartsWithoutIconYet.Contains(part.Id))
                {
                    Assert.IsNull(icon, part.Id + " 아이콘이 들어왔으니 PartsWithoutIconYet에서 뺀다");
                    continue;
                }

                Assert.IsNotNull(icon, ArtFolder + "/part-" + part.Id + ".png가 없다");
                Assert.AreEqual(32, icon.width, part.Id + " 아이콘 폭");
                Assert.AreEqual(32, icon.height, part.Id + " 아이콘 높이");
            }
        }

        /// <summary>잡동사니는 물건 여러 가지(junk-1, junk-2 …) 가운데 하나로 그린다. 한 가지뿐이면 "잡동사니"로 안 읽혔다.</summary>
        [Test]
        public void Junk_HasSeveralLooks()
        {
            int looks = 0;
            foreach (Texture2D texture in Resources.LoadAll<Texture2D>("Art"))
            {
                if (texture.name.StartsWith("junk-", StringComparison.Ordinal)) looks++;
            }

            Assert.GreaterOrEqual(looks, 2, ArtFolder + "에 junk-1.png, junk-2.png …가 있어야 한다");
        }

        /// <summary>.meta가 깨지면(머지 충돌 표시 등) Unity는 말없이 기본 설정으로 들인다. 그러면 2의 거듭제곱으로 맞추고 압축해서 22px 그림이 16px로 뭉개진다.</summary>
        [Test]
        public void ArtTextures_ImportWithTheirOwnPixels()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder });
            Assert.IsNotEmpty(guids, ArtFolder + "에 그림이 없다");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale, path + ": 2의 거듭제곱으로 늘이거나 줄이면 안 된다");
                Assert.AreEqual(FilterMode.Point, importer.filterMode, path + ": 점 필터여야 한다");
                Assert.IsFalse(importer.mipmapEnabled, path + ": 밉맵이 없어야 한다");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path + ": 압축하지 않아야 한다");
            }
        }
    }
}
