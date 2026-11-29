using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.Content;
using TapedLoaded.Domain.Combat;
using UnityEngine;

namespace TapedLoaded.Tests
{
    /// <summary>R-37: 그림 파일 이름이 콘텐츠 id와 맞는지 본다. 어긋나면 그 개체만 조용히 도형으로 돌아가서 눈치채기 어렵다.</summary>
    public sealed class ArtAssetTests
    {
        [Test]
        public void EveryEnemy_AndThePlayerSide_HaveArt()
        {
            var enemies = new BuiltInEnemies();
            var ids = new List<string> { "player", "junk", "gun", "floor" };
            EnemyDefinition[] all =
            {
                enemies.MiniCleaner, enemies.Drone, enemies.SecurityBot, enemies.BallBot, enemies.DustBunny,
                enemies.RobotDog, enemies.RobotVacuum, enemies.Printer,
            };
            foreach (EnemyDefinition enemy in all) ids.Add(enemy.Id);

            foreach (string id in ids)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>("Art/" + id), "Assets/Art/Resources/Art/" + id + ".png가 없다");
            }
        }
    }
}
