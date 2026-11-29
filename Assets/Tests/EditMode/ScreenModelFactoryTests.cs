using NUnit.Framework;
using TapedLoaded.App.Models;
using TapedLoaded.Domain.Runs;
using TapedLoaded.Domain.Shops;

namespace TapedLoaded.Tests
{
    /// <summary>작업대 가방과 상점에도 보상 화면과 같은 붙이기 미리보기가 붙는다(UC-06, UC-07).</summary>
    public sealed class ScreenModelFactoryTests
    {
        private readonly TestCatalog _catalog = new TestCatalog();
        private readonly ScreenModelFactory _models = new ScreenModelFactory();

        [Test]
        public void Workbench_PreviewsEveryBagPartOnEveryGun()
        {
            RunSession run = NewRun();
            run.Bag.Add(TestData.Instance(_catalog.PartF, 1)); // 피해 +30%
            run.Bag.Add(TestData.Instance(_catalog.PartD, 2)); // 연사 +20%

            WorkbenchViewModel model = _models.CreateWorkbench(run, string.Empty, null);

            Assert.AreEqual(2, model.BagPreviews.Length, "가방과 같은 순서, 같은 수");
            for (int b = 0; b < model.BagPreviews.Length; b++)
            {
                Assert.AreEqual(3, model.BagPreviews[b].Length);
                for (int g = 0; g < 3; g++)
                {
                    Assert.AreEqual(g, model.BagPreviews[b][g].GunIndex);
                    Assert.AreEqual(1, model.BagPreviews[b][g].DpsTrend);
                }
            }

            StringAssert.EndsWith("(+30%)", model.BagPreviews[0][0].DpsText);
            StringAssert.EndsWith("(+20%)", model.BagPreviews[1][0].DpsText);
        }

        [Test]
        public void Workbench_HasNoPreviews_WhenTheBagIsEmpty()
        {
            WorkbenchViewModel model = _models.CreateWorkbench(NewRun(), string.Empty, null);

            Assert.AreEqual(0, model.Bag.Length);
            Assert.AreEqual(0, model.BagPreviews.Length);
        }

        [Test]
        public void Shop_PreviewsUnsoldParts_AndDropsThePreviewOnceSold()
        {
            RunSession run = NewRun();
            run.ChooseRoute(0);
            run.CompleteCurrentStage();
            Shop shop = run.OpenShop();

            ShopViewModel before = _models.CreateShop(run, shop, null);
            Assert.Greater(before.Items.Length, 0);
            foreach (ShopItemViewModel item in before.Items) Assert.AreEqual(3, item.Previews.Length);

            Assert.AreEqual(RunActionResult.Success, run.TryBuyPart(shop, 0));
            ShopViewModel after = _models.CreateShop(run, shop, null);

            Assert.IsTrue(after.Items[0].Sold);
            Assert.AreEqual(0, after.Items[0].Previews.Length, "팔린 부품은 미리보기가 없다");
            for (int i = 1; i < after.Items.Length; i++) Assert.AreEqual(3, after.Items[i].Previews.Length);
        }

        private RunSession NewRun() => new RunSession(_catalog, TestData.RichRules(), 7);
    }
}
