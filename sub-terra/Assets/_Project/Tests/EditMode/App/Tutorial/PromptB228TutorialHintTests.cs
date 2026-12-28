using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SubTerra.App.Core.Data;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.Building;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using A = SubTerra.App.Tutorial.TutorialHintAction;
using S = SubTerra.App.Tutorial.TutorialHintState;
using T = SubTerra.App.Tutorial.TutorialHintTarget;

namespace SubTerra.App.Tests.Tutorial
{
    /// <summary>B-228 튜토리얼 스포트라이트·조작키 안내: 안내 표, 키, 건설 버튼 강조, 설정.</summary>
    public sealed class PromptB228TutorialHintTests
    {
        private const string MainPrefab = "Assets/_Project/Prefabs/UI/MainMenuPanel.prefab";
        private const string SurfacePrefab = "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab";
        private const string PrefKey = SettingsRuntimeApplier.PrefShowTutorialHints;

        private readonly List<GameObject> created = new List<GameObject>();
        private bool hadPref;
        private int savedPref;
        private bool savedShow;
        private ControlScheme savedScheme;

        [SetUp]
        public void SetUp()
        {
            hadPref = PlayerPrefs.HasKey(PrefKey);
            savedPref = PlayerPrefs.GetInt(PrefKey, 1);
            savedShow = AccessibilityPreferences.ShowTutorialHints;
            savedScheme = ControlPreferences.Scheme;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created)
                if (item != null) Object.DestroyImmediate(item);
            created.Clear();
            if (hadPref) PlayerPrefs.SetInt(PrefKey, savedPref);
            else PlayerPrefs.DeleteKey(PrefKey);
            AccessibilityPreferences.ShowTutorialHints = savedShow;
            ControlPreferences.Scheme = savedScheme;
        }

        // ---- 안내 표 ----

        [Test]
        public void EveryQuestHasHints()
        {
            Assert.That(TutorialHintCatalog.All.Select(h => h.ObjectiveId), Is.EquivalentTo(DemoObjectiveIds.Ordered));
            Assert.That(TutorialHintCatalog.All.Count, Is.EqualTo(19));
        }

        private static string Sig(T target, params A[] actions) => target + ":" + string.Join("+", actions);

        private static readonly string[] BuildSteps =
        {
            Sig(T.BuildMenuButton, A.OpenBuildMenu), Sig(T.BuildingEntry, A.Click), Sig(T.PlacementSpot, A.Place)
        };

        private static IEnumerable<TestCaseData> Table()
        {
            TestCaseData Row(string id, string building, params string[] steps) =>
                new TestCaseData(id, building, steps).SetName("Steps_" + id);
            string[] Build(params string[] after) => BuildSteps.Concat(after).ToArray();
            // E가 먹히는 거리 밖에서는 이동 키를 먼저 보인다.
            string[] Use(params string[] after) => Build(new[] { Sig(T.PlacedFacility, A.Move), Sig(T.PlacedFacility, A.Interact) }.Concat(after).ToArray());

            yield return Row(DemoObjectiveIds.MineBlock, "", Sig(T.FrontBlock, A.Move, A.Mine), Sig(T.FrontBlock, A.Mine));
            yield return Row(DemoObjectiveIds.MineCopper, "", Sig(T.NearestCopper, A.Move), Sig(T.NearestCopper, A.Mine));
            yield return Row(DemoObjectiveIds.UpgradeDrillSpeed, "", Sig(T.UpgradeMenuButton, A.OpenUpgrades), Sig(T.UpgradeNodes, A.Click));
            yield return Row(DemoObjectiveIds.TravelToSurface, "", Sig(T.Elevator, A.Move), Sig(T.Elevator, A.Interact));
            yield return Row(DemoObjectiveIds.ReturnToMine, "", Sig(T.SurfaceExploreButton, A.Click));
            yield return Row(DemoObjectiveIds.MineIron, "", Sig(T.NearestIron, A.Move), Sig(T.NearestIron, A.Mine));
            yield return Row(DemoObjectiveIds.PlaceSupportInDanger, DataIds.Buildings.SupportBasic, Build());
            yield return Row(DemoObjectiveIds.PlaceLadder, DataIds.Buildings.LadderBasic,
                BuildSteps[0], BuildSteps[1], Sig(T.PlacementSpot, A.Place, A.ClimbAfterPlacing));
            yield return Row(DemoObjectiveIds.PlaceLightAtDepth, DataIds.Buildings.LightBasic,
                new[] { Sig(T.DepthReadout) }.Concat(BuildSteps).ToArray());
            yield return Row(DemoObjectiveIds.StoreMineral, DataIds.Buildings.StorageBasic,
                Use(Sig(T.StorageDepositButton, A.Click)));
            yield return Row(DemoObjectiveIds.InstallOutpostCore, DataIds.Buildings.OutpostCoreBasic, Build());
            yield return Row(DemoObjectiveIds.ChargeNearOutpost, DataIds.Buildings.ChargerBasic, Use());
            yield return Row(DemoObjectiveIds.HealNearOutpost, DataIds.Buildings.ClinicBasic, Use());
            yield return Row(DemoObjectiveIds.OxygenNearOutpost, DataIds.Buildings.OxygenRefillerBasic, Use());
            yield return Row(DemoObjectiveIds.UnlockDeepZone, "", Sig(T.UpgradeMenuButton, A.OpenUpgrades), Sig(T.UpgradeNodes, A.Click));
            yield return Row(DemoObjectiveIds.MineLithium, "", Sig(T.NearestLithium, A.Move), Sig(T.NearestLithium, A.Mine));
            yield return Row(DemoObjectiveIds.PurifyGasWithOutpost, DataIds.Buildings.OutpostCoreBasic,
                Build(Sig(T.GasSourceBlock, A.Move, A.Mine), Sig(T.GasSourceBlock, A.Mine), Sig(T.PurifyRange)));
            yield return Row(DemoObjectiveIds.SellAtSettlement, DataIds.Buildings.SettlementBasic,
                Use(Sig(T.SellButton, A.Click)));
            yield return Row(DemoObjectiveIds.EmergencyEscapeReturn, DataIds.Buildings.EmergencyEscapePortal,
                Use(Sig(T.EscapeDestinations, A.ChooseDestination, A.Confirm)));
        }

        [TestCaseSource(nameof(Table))]
        public void Steps_MatchIssueTable(string id, string buildingId, string[] expected)
        {
            Assert.That(TutorialHintCatalog.TryGet(id, out var hint), Is.True);
            Assert.That(hint.Steps.Select(s => Sig(s.Target, s.Actions.ToArray())), Is.EqualTo(expected));
            Assert.That(hint.BuildingId, Is.EqualTo(buildingId));
        }

        [Test]
        public void HighlightedBuildings_ExistInCatalogAndBuildingMenu()
        {
            var catalog = AssetDatabase.FindAssets("t:GameDataCatalog")
                .Select(g => AssetDatabase.LoadAssetAtPath<GameDataCatalog>(AssetDatabase.GUIDToAssetPath(g))).First();
            foreach (var hint in TutorialHintCatalog.All.Where(h => h.BuildingId.Length > 0))
                Assert.That(catalog.TryGetBuilding(hint.BuildingId, out _), Is.True, hint.BuildingId);
        }

        [Test]
        public void Steps_FollowStateForwardAndBack()
        {
            TutorialHintCatalog.TryGet(DemoObjectiveIds.StoreMineral, out var hint);
            T Target(S state) => TutorialHintCatalog.ResolveStep(hint, state).Target;
            Assert.That(Target(S.None), Is.EqualTo(T.BuildMenuButton), "설치 전에는 짓는 단계부터");
            Assert.That(Target(S.BuildMenuOpen), Is.EqualTo(T.BuildingEntry));
            Assert.That(Target(S.None), Is.EqualTo(T.BuildMenuButton), "창을 닫으면 앞 단계로 돌아간다");
            Assert.That(Target(S.BuildMenuOpen | S.FacilitySelected), Is.EqualTo(T.PlacementSpot));
            Assert.That(Target(S.FacilityReady), Is.EqualTo(T.PlacedFacility));
            Assert.That(Target(S.FacilityReady | S.FacilityWindowOpen), Is.EqualTo(T.StorageDepositButton));
            Assert.That(TutorialHintCatalog.ResolveStep(hint, S.FacilityReady).Actions, Is.EqualTo(new[] { A.Move }));
            Assert.That(TutorialHintCatalog.ResolveStep(hint, S.FacilityReady | S.FacilityInRange).Actions,
                Is.EqualTo(new[] { A.Interact }));
        }

        [Test]
        public void Highlight_TurnsOffAfterPlacement_Quest16OnlyWhenCoreIsNeeded()
        {
            foreach (var hint in TutorialHintCatalog.All)
            {
                Assert.That(TutorialHintCatalog.ResolveHighlight(hint, S.BuildMenuOpen), Is.EqualTo(hint.BuildingId));
                Assert.That(TutorialHintCatalog.ResolveHighlight(hint, S.FacilityReady), Is.Empty);
            }

            TutorialHintCatalog.TryGet(DemoObjectiveIds.PurifyGasWithOutpost, out var purify);
            Assert.That(TutorialHintCatalog.ResolveStep(purify, S.FacilityReady).Target, Is.EqualTo(T.GasSourceBlock));
        }

        [Test]
        public void SettingOffOrDemoComplete_HasNoHint()
        {
            var id = DemoObjectiveIds.PlaceLadder;
            Assert.That(TutorialHintCatalog.ResolveActive(id, false, true), Is.Not.Null);
            Assert.That(TutorialHintCatalog.ResolveActive(id, false, false), Is.Null);
            Assert.That(TutorialHintCatalog.ResolveActive(id, true, true), Is.Null);
            Assert.That(TutorialHintCatalog.ResolveActive(string.Empty, false, true), Is.Null);
            Assert.That(TutorialHintCatalog.ResolveStep(null, S.None), Is.Null);
            Assert.That(TutorialHintCatalog.ResolveHighlight(null, S.None), Is.Empty);
        }

        [Test]
        public void Director_ReportsFacilityOnlyForItsOwnQuest()
        {
            var director = new DemoObjectiveDirector();
            Assert.That(director.IsQuestFacilityPlaced, Is.False);
            Assert.That(director.IsQuestGasReleased, Is.False);
            Assert.That(director.TryGetTrackedOutpostCore(out _, out _), Is.False);
        }

        // ---- 키 ----

        [TestCase(ControlScheme.Classic, "WASD " + TutorialHintKeys.Arrows, "Enter " + TutorialHintKeys.Mouse, "W S " + TutorialHintKeys.UpDownArrows)]
        [TestCase(ControlScheme.WasdMove, "WASD", TutorialHintKeys.Arrows + " " + TutorialHintKeys.Mouse, "W S")]
        [TestCase(ControlScheme.ArrowsMove, TutorialHintKeys.Arrows, "WASD " + TutorialHintKeys.Mouse, TutorialHintKeys.UpDownArrows)]
        public void MoveMineAndClimbKeys_FollowScheme(ControlScheme scheme, string move, string mine, string climb)
        {
            Assert.That(string.Join(" ", TutorialHintKeys.Caps(A.Move, scheme)), Is.EqualTo(move));
            Assert.That(string.Join(" ", TutorialHintKeys.Caps(A.Mine, scheme)), Is.EqualTo(mine));
            Assert.That(string.Join(" ", TutorialHintKeys.Caps(A.ClimbAfterPlacing, scheme)), Is.EqualTo(climb));
        }

        [Test]
        public void FixedKeys_MatchTable()
        {
            string Keys(A action) => string.Join(" ", TutorialHintKeys.Caps(action, ControlScheme.WasdMove));
            Assert.That(Keys(A.Interact), Is.EqualTo("E"));
            Assert.That(Keys(A.OpenBuildMenu), Is.EqualTo("B"));
            Assert.That(Keys(A.OpenUpgrades), Is.EqualTo("U"));
            Assert.That(Keys(A.Place), Is.EqualTo(TutorialHintKeys.Mouse + " C"));
            Assert.That(Keys(A.ChooseDestination), Is.EqualTo(TutorialHintKeys.UpDownArrows));
            Assert.That(Keys(A.Confirm), Is.EqualTo("Enter"));
        }

        [Test]
        public void EveryCaption_IsTranslatedInKoreanAndEnglish()
        {
            var keys = ((A[])System.Enum.GetValues(typeof(A))).Select(TutorialHintKeys.CaptionKey).Where(k => k != null)
                .Concat(new[] { TutorialHintKeys.MouseKey, SettingsDisplayRows.TutorialLabelKey }).Distinct().ToArray();
            foreach (var code in new[] { "ko", "en" })
            {
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Localization/" + code + ".json").text;
                foreach (var key in keys) Assert.That(json, Does.Contain("\"key\":\"" + key + "\""), code + " " + key);
            }
        }

        // ---- 표시 ----

        [Test]
        public void Overlay_NeverBlocksInput_AndFollowsLanguageAndScheme()
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                ControlPreferences.Scheme = ControlScheme.Classic;
                var overlay = TutorialHintOverlay.Create(null, null);
                created.Add(overlay.gameObject);
                var rects = new[] { new Rect(Screen.width * 0.5f, Screen.height * 0.5f, 40f, 40f) };
                overlay.Show(rects, new[] { A.Mine }, UiLayerPriority.TutorialSpotlight);
                Assert.That(overlay.IsShowing, Is.True);
                Assert.That(overlay.ShownText, Does.Contain("Enter").And.Contain("채굴").And.Contain("마우스 클릭"));
                Assert.That(overlay.GetComponentInChildren<GraphicRaycaster>(true), Is.Null);
                Assert.That(overlay.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget), Is.False);
                Assert.That(overlay.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);

                ControlPreferences.Scheme = ControlScheme.ArrowsMove;
                overlay.Show(rects, new[] { A.Mine }, UiLayerPriority.TutorialSpotlight);
                Assert.That(overlay.ShownText, Does.Contain("WASD").And.Not.Contain("Enter"));
                overlay.Hide();
                Assert.That(overlay.IsShowing, Is.False);
            });
        }

        // 9번(깊이 표시)·16번(정화 범위)처럼 키가 없는 단계 다음에 오는 안내의 바탕이 글자보다 짧으면 안 된다.
        [Test]
        public void KeyPanel_AfterStepWithoutKeys_StillWrapsItsText()
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                ControlPreferences.Scheme = ControlScheme.Classic;
                var rects = new[] { new Rect(Screen.width * 0.5f, Screen.height * 0.5f, 40f, 40f) };
                var font = TMPro.TMP_Settings.defaultFontAsset;
                foreach (A action in System.Enum.GetValues(typeof(A)))
                {
                    var fresh = TutorialHintOverlay.Create(null, font);
                    var after = TutorialHintOverlay.Create(null, font);
                    created.Add(fresh.gameObject);
                    created.Add(after.gameObject);
                    fresh.Show(rects, new[] { action }, UiLayerPriority.TutorialSpotlight);
                    after.Show(rects, new A[0], UiLayerPriority.TutorialSpotlight);
                    Assert.That(KeyPanel(after).gameObject.activeSelf, Is.False, action.ToString());
                    after.Show(rects, new[] { action }, UiLayerPriority.TutorialSpotlight);

                    Assert.That(KeyPanel(after).gameObject.activeSelf, Is.True, action.ToString());
                    Assert.That(KeyPanel(after).sizeDelta.x, Is.EqualTo(KeyPanel(fresh).sizeDelta.x).Within(0.5f), action.ToString());
                }
            });
        }

        private static RectTransform KeyPanel(TutorialHintOverlay overlay) =>
            (RectTransform)overlay.transform.Find("KeyPanel");

        [Test]
        public void Pointer_StrokeGoesForwardAndComesBack()
        {
            Assert.That(TutorialHintOverlay.PointerStroke(0f), Is.EqualTo(0f).Within(0.001f));
            Assert.That(TutorialHintOverlay.PointerStroke(0.6f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(TutorialHintOverlay.PointerStroke(1.2f), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void Sorting_SitsBetweenHudAndPopups()
        {
            Assert.That(UiLayerPriority.TutorialSpotlight, Is.GreaterThan(UiLayerPriority.Hud)
                .And.GreaterThan(UiLayerPriority.DroneBubble).And.LessThan(BuildingMenuView.CanvasSortingOrder));
            Assert.That(UiLayerPriority.TutorialSpotlightInBuildingMenu, Is.GreaterThan(BuildingMenuView.CanvasSortingOrder)
                .And.LessThan(UiLayerPriority.QuestPopup).And.LessThan(UiLayerPriority.EmergencyRescueIndicator));
        }

        [Test]
        public void BuildingMenu_GlowIsSeparateFromSelection_AndTurnsOff()
        {
            var menu = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/BuildingMenu.prefab"));
            created.Add(menu);
            var view = menu.GetComponentInChildren<BuildingMenuView>(true);
            string[] Glowing() => menu.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "TutorialGlow" && t.gameObject.activeSelf)
                .Select(t => t.parent.GetComponent<BuildingMenuEntryVisual>()?.BuildingId
                    ?? t.parent.GetComponent<BuildingMenuCatalogRowView>()?.BuildingId).ToArray();

            foreach (var hint in TutorialHintCatalog.All.Where(h => h.BuildingId.Length > 0))
            {
                view.SetTutorialHighlight(hint.BuildingId);
                var glowing = Glowing();
                Assert.That(glowing.Length, Is.EqualTo(2), hint.BuildingId + " 레일 버튼과 목록 줄");
                Assert.That(glowing, Is.All.EqualTo(hint.BuildingId));
            }

            view.SetTutorialHighlight(string.Empty);
            Assert.That(Glowing(), Is.Empty);
        }

        // ---- 설정 ----

        [Test]
        public void Setting_DefaultsOn_MissingKeyIsOn_AndRoundTrips()
        {
            Assert.That(PrefKey, Is.EqualTo("subterra.settings.showTutorialHints"));
            var defaults = SettingsValues.CreateDefaults();
            Assert.That(defaults.ShowTutorialHints, Is.True);
            defaults.ShowTutorialHints = false;
            Assert.That(defaults.Clone().ShowTutorialHints, Is.False);

            PlayerPrefs.DeleteKey(PrefKey);
            var values = SettingsRuntimeApplier.LoadOrDefaults();
            Assert.That(values.ShowTutorialHints, Is.True);
            values.ShowTutorialHints = false;
            SettingsRuntimeApplier.Save(values);
            Assert.That(SettingsRuntimeApplier.LoadOrDefaults().ShowTutorialHints, Is.False);
            SettingsRuntimeApplier.Apply(values, applyResolution: false);
            Assert.That(AccessibilityPreferences.ShowTutorialHints, Is.False);
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void SettingRow_CancelRestores_DefaultsTurnOn_AndDoesNotOverlap(string path)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            created.Add(instance);
            var main = instance.GetComponent<MainMenuView>();
            var surface = instance.GetComponent<SurfaceBaseView>();
            Component view = main != null ? (Component)main : surface;
            Invoke(view, "OnEnable");
            void SetDraft(SettingsValues v) { if (main != null) main.SetSettingsDraft(v); else surface.SetSettingsDraft(v); }
            SettingsValues Read(SettingsValues f) => main != null ? main.ReadSettingsDraft(f) : surface.ReadSettingsDraft(f);

            var applied = SettingsValues.CreateDefaults();
            applied.ShowTutorialHints = false;
            SetDraft(applied);
            var skin = instance.transform.Find("SettingsPanel").GetComponent<SettingsMenuSkin>();
            Invoke(skin, "OnEnable");
            var rows = skin.EnsureDisplayRows();
            Assert.That(rows.TutorialToggle.isOn, Is.False);
            Assert.That(rows.Toggle.isOn, Is.True, "드론 말풍선 토글과 따로 움직인다");
            rows.TutorialToggle.isOn = true;
            Assert.That(Read(applied).ShowTutorialHints, Is.True);
            SetDraft(applied);
            Assert.That(rows.TutorialToggle.isOn, Is.False, "취소하면 이전 값");
            SetDraft(SettingsValues.CreateDefaults());
            Assert.That(rows.TutorialToggle.isOn, Is.True, "기본값은 켜짐");

            Assert.That(rows.Group.anchoredPosition.y - rows.TutorialGroup.anchoredPosition.y, Is.EqualTo(SettingsDisplayRows.RowSpacing));
            var card = (RectTransform)instance.transform.Find("SettingsPanel/SettingsCard");
            var bottom = skin.CardRect(rows.TutorialGroup).yMin;
            foreach (var name in new[] { "SystemTitle", "LanguageDropdown", "ControlsTitle", "ChangeControls", "SettingsApply" })
                Assert.That(skin.CardRect((RectTransform)card.Find(name)).yMax, Is.LessThan(bottom), name);
        }

        private static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(target, null);
    }
}
