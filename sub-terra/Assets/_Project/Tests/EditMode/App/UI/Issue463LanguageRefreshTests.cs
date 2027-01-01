using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SubTerra.App.Core.Data;
using SubTerra.App.Editor.DataValidation;
using SubTerra.App.Save;
using SubTerra.App.UI.Building;
using SubTerra.App.UI.Guide;
using SubTerra.App.UI.MainMenu;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SubTerra.App.Tests.UI
{
    public sealed class Issue463LanguageRefreshTests
    {
        private const string ExtraLanguage = "test-extra";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void MainMenu_AppliedLanguageCodeRefreshesLabelsAndPrimaryAction()
        {
            using var language = new ExtraLanguageScope();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/MainMenuPanel.prefab");
            var menu = Object.Instantiate(prefab);
            try
            {
                var view = menu.GetComponentInChildren<MainMenuView>(true);
                var binder = menu.GetComponentInChildren<MainMenuBinder>(true) ?? menu.AddComponent<MainMenuBinder>();
                var path = Path.Combine(Path.GetTempPath(), "SubTerra463-" + Guid.NewGuid().ToString("N"));
                var loader = new LoadService(new PhysicalSaveFileSystem(), new SavePathPolicy(path),
                    new SaveDataMapper(new SystemSaveClock()), new SaveJsonCodec(new SaveMigrationService()));
                using var presenter = new MainMenuPresenter(view, loader, "test");
                typeof(MainMenuBinder).GetField("view", PrivateInstance).SetValue(binder, view);
                typeof(MainMenuBinder).GetField("presenter", PrivateInstance).SetValue(binder, presenter);
                var refresh = typeof(MainMenuBinder).GetMethod("RefreshAfterLanguageApplied", PrivateInstance);
                var newGameLabel = ButtonLabel(view, "newGameButton");
                var primaryLabel = ButtonLabel(view, "continueButton");

                var englishCode = GameLanguageCodes.English;
                LocalizationService.SetLanguageCode(englishCode);
                view.RefreshMenuLabels();
                presenter.Refresh();

                LocalizationService.SetLanguageCode(ExtraLanguage);
                refresh.Invoke(binder, new object[] { englishCode });
                Assert.That(newGameLabel.text, Is.EqualTo("Fixture new game"));
                Assert.That(primaryLabel.text, Is.EqualTo("Fixture start"));

                LocalizationService.SetLanguageCode(englishCode);
                refresh.Invoke(binder, new object[] { ExtraLanguage });
                Assert.That(newGameLabel.text, Is.EqualTo(LocalizationService.Get("main_menu.new_game")));
                Assert.That(primaryLabel.text, Is.EqualTo(LocalizationService.Get("main_menu.start_expedition")));
            }
            finally
            {
                Object.DestroyImmediate(menu);
            }
        }

        [Test]
        public void Guide_AdditionalLanguageUpdatesCardsWhileOpenAndWhenReopening()
        {
            using var language = new ExtraLanguageScope();
            LocalizationService.SetLanguageCode(GameLanguageCodes.English);
            using var rig = new PromptB140GuideCaptureRig(960, 540);
            var popup = rig.Popup;
            popup.Show();
            rig.Advance(1.5f);
            string MoveTitle() => popup.Cards(GuideTabKind.Controls).Single(card => card.Def.Id == "ctrl.move")
                .Rect.Find("Title").GetComponent<TMP_Text>().text;
            var originalTitle = MoveTitle();

            LocalizationService.SetLanguageCode(ExtraLanguage);
            Assert.That(MoveTitle(), Is.EqualTo("Fixture move"));
            Assert.That(popup.BeginClose(), Is.True);

            // 미리보기는 언어 변경 이벤트를 보내지 않으므로 다시 열 때 언어 코드 비교가 필요하다.
            LocalizationService.PreviewLanguage(GameLanguageCodes.English, () =>
            {
                Assert.That(popup.Show(), Is.True);
                Assert.That(MoveTitle(), Is.EqualTo(originalTitle));
            });
            popup.HideImmediate();
        }

        [Test]
        public void CatalogLabels_RefreshByCodeAndKeepFallbacks()
        {
            using var language = new ExtraLanguageScope();
            var chargerId = DataIds.Buildings.ChargerBasic;
            var guideFacility = new GuideBuildingInfo(chargerId, "카탈로그 이름", null, null, 0, null);
            var constructionRow = new BuildingMenuItemReadModel(chargerId, "카탈로그 이름", null, null, 0, null);
            var guideCost = new GuideCost("카탈로그 광물", 2, DataIds.Minerals.Copper);
            var withoutTranslation = new GuideBuildingInfo("building.custom", "Custom facility", null, null, 0, null);

            LocalizationService.SetLanguageCode(GameLanguageCodes.Korean);
            Assert.That(guideFacility.DisplayName, Is.EqualTo("충전기"));
            Assert.That(constructionRow.DisplayName, Is.EqualTo("충전기"));
            Assert.That(guideCost.DisplayName, Is.EqualTo("구리"));
            Assert.That(ItemDisplayNames.LocalizedUpgrade(DataIds.Upgrades.DrillSpeed, "카탈로그 업그레이드"),
                Is.EqualTo("드릴 속도"));

            LocalizationService.SetLanguageCode(ExtraLanguage);
            Assert.That(guideFacility.DisplayName, Is.EqualTo("Fixture charger"));
            Assert.That(constructionRow.DisplayName, Is.EqualTo(guideFacility.DisplayName));
            Assert.That(guideCost.DisplayName, Is.EqualTo("Fixture copper"));
            Assert.That(ItemDisplayNames.LocalizedUpgrade(DataIds.Upgrades.DrillSpeed, "카탈로그 업그레이드"),
                Is.EqualTo("Fixture drill speed"));
            Assert.That(ItemDisplayNames.LocalizedMineral(DataIds.Minerals.Iron, "카탈로그 철"), Is.EqualTo("Iron"));
            Assert.That(withoutTranslation.DisplayName, Is.EqualTo("Custom facility"));
            Assert.That(ItemDisplayNames.LocalizedMineral("mineral.custom", "Custom mineral"), Is.EqualTo("Custom mineral"));

            LocalizationService.SetLanguageCode(GameLanguageCodes.English);
            Assert.That(guideFacility.DisplayName, Is.EqualTo(LocalizationService.Get("building.charger.basic.name")));
            Assert.That(constructionRow.DisplayName, Is.EqualTo(guideFacility.DisplayName));
            Assert.That(guideCost.DisplayName, Is.EqualTo("Copper"));
        }

        private static TMP_Text ButtonLabel(MainMenuView view, string field)
        {
            var button = (Button)typeof(MainMenuView).GetField(field, PrivateInstance).GetValue(view);
            return button.GetComponentInChildren<TMP_Text>(true);
        }

        private sealed class ExtraLanguageScope : IDisposable
        {
            private readonly string priorCode = LocalizationService.CurrentCode;
            private readonly Func<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> priorLoader;

            public ExtraLanguageScope()
            {
                priorLoader = (Func<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>>)
                    typeof(LocalizationService).GetField("loadFiles", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                var tables = priorLoader().ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
                tables[ExtraLanguage] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["language.name"] = "Fixture",
                    ["main_menu.new_game"] = "Fixture new game",
                    ["main_menu.start_expedition"] = "Fixture start",
                    ["guide.ctrl.move.title"] = "Fixture move",
                    ["building.charger.basic.name"] = "Fixture charger",
                    ["quest.reward_copper"] = "Fixture copper",
                    ["upgrade.name.drill_speed"] = "Fixture drill speed"
                };
                LocalizationService.SetLanguageFileLoader(() => tables);
            }

            public void Dispose()
            {
                LocalizationService.SetLanguageFileLoader(priorLoader);
                LocalizationService.SetLanguageCode(priorCode);
            }
        }
    }
}
