using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SubTerra.App.Audio;
using SubTerra.App.Drone.Dialogue;
using SubTerra.App.UI.Drone;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SubTerra.App.Tests.UI
{
    /// <summary>B-220 설정 '드론 말풍선 표시' 토글: 값·저장, 세 설정 창 배치, 말풍선만 숨김(Tab 창 유지).</summary>
    public sealed class PromptB220DroneSpeechBubbleSettingsTests
    {
        private const string MainPrefab = "Assets/_Project/Prefabs/UI/MainMenuPanel.prefab";
        private const string SurfacePrefab = "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab";
        private const string PrefKey = SettingsRuntimeApplier.PrefShowDroneSpeechBubbles;

        private readonly List<GameObject> created = new List<GameObject>();
        private readonly List<SfxId> played = new List<SfxId>();
        private bool hadPref;
        private int savedPref;
        private bool savedShow;
        private bool savedReduceMotion;
        private float now;

        [SetUp]
        public void SetUp()
        {
            hadPref = PlayerPrefs.HasKey(PrefKey);
            savedPref = PlayerPrefs.GetInt(PrefKey, 1);
            savedShow = AccessibilityPreferences.ShowDroneSpeechBubbles;
            savedReduceMotion = AccessibilityPreferences.ReduceMotion;
            AccessibilityPreferences.ShowDroneSpeechBubbles = true;
            now = 10f;
            played.Clear();
            SfxRequests.PlayRequested += Record;
        }

        [TearDown]
        public void TearDown()
        {
            SfxRequests.PlayRequested -= Record;
            for (var i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }

            created.Clear();
            if (hadPref) PlayerPrefs.SetInt(PrefKey, savedPref);
            else PlayerPrefs.DeleteKey(PrefKey);
            AccessibilityPreferences.ShowDroneSpeechBubbles = savedShow;
            AccessibilityPreferences.ReduceMotion = savedReduceMotion;
        }

        private void Record(SfxId id, float pitch) => played.Add(id);

        // ---- 값·저장 ----

        [Test]
        public void Defaults_ShowBubbles_AndCloneCopyKeepTheValue()
        {
            var defaults = SettingsValues.CreateDefaults();
            Assert.That(defaults.ShowDroneSpeechBubbles, Is.True);

            defaults.ShowDroneSpeechBubbles = false;
            Assert.That(defaults.Clone().ShowDroneSpeechBubbles, Is.False);
            var target = SettingsValues.CreateDefaults();
            target.CopyFrom(defaults);
            Assert.That(target.ShowDroneSpeechBubbles, Is.False);
            Assert.That(PrefKey, Is.EqualTo("subterra.settings.showDroneSpeechBubbles"));
        }

        [Test]
        public void Load_MissingKeyIsOn_SavedValueRoundTrips()
        {
            PlayerPrefs.DeleteKey(PrefKey);
            Assert.That(SettingsRuntimeApplier.LoadOrDefaults().ShowDroneSpeechBubbles, Is.True, "이전 저장(키 없음)은 켜짐");

            var values = SettingsRuntimeApplier.LoadOrDefaults();
            values.ShowDroneSpeechBubbles = false;
            SettingsRuntimeApplier.Save(values);
            Assert.That(PlayerPrefs.GetInt(PrefKey, 1), Is.EqualTo(0));
            Assert.That(SettingsRuntimeApplier.LoadOrDefaults().ShowDroneSpeechBubbles, Is.False);
        }

        [Test]
        public void Apply_WritesRuntimeHolder()
        {
            var values = SettingsRuntimeApplier.LoadOrDefaults();
            values.ShowDroneSpeechBubbles = false;
            SettingsRuntimeApplier.Apply(values, applyResolution: false);
            Assert.That(AccessibilityPreferences.ShowDroneSpeechBubbles, Is.False);

            values.ShowDroneSpeechBubbles = true;
            SettingsRuntimeApplier.Apply(values, applyResolution: false);
            Assert.That(AccessibilityPreferences.ShowDroneSpeechBubbles, Is.True);
        }

        // ---- 세 설정 창(타이틀 프리팹, 지상·광산 프리팹) ----

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void Draft_RoundTrips_CancelRestores_DefaultsTurnOn(string path)
        {
            var instance = Spawn(path, out var view);
            var applied = SettingsValues.CreateDefaults();
            applied.ShowDroneSpeechBubbles = false;
            SetDraft(view, applied);
            var toggle = Rows(instance).Toggle;
            Assert.That(toggle.isOn, Is.False, "열 때 저장값 반영");

            toggle.isOn = true;
            Assert.That(ReadDraft(view, applied).ShowDroneSpeechBubbles, Is.True, "읽을 때 토글 값");
            Assert.That(AccessibilityPreferences.ShowDroneSpeechBubbles, Is.True, "토글만으로 게임 값은 바뀌지 않는다(SetUp 켜짐 유지)");

            // 취소 = 적용 전 값으로 다시 연다.
            SetDraft(view, applied);
            Assert.That(toggle.isOn, Is.False, "취소하면 이전 값");
            // 기본값 버튼 = CreateDefaults를 draft로 넣는다.
            SetDraft(view, SettingsValues.CreateDefaults());
            Assert.That(toggle.isOn, Is.True, "기본값은 켜짐");
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void Row_SitsUnderReduceMotion_OnceAndClearOfSystemLanguageControlsFooter(string path)
        {
            var instance = Spawn(path, out _);
            var skin = Skin(instance);
            Invoke(skin, "OnEnable");
            Invoke(skin, "OnEnable");
            var card = Card(instance);

            Assert.That(CountChildren(card, SettingsDisplayRows.GroupName), Is.EqualTo(1), "다시 열어도 한 줄");
            Assert.That(card.sizeDelta.y,
                Is.EqualTo(810f + SettingsAudioRows.CardHeightGrowth + SettingsDisplayRows.CardHeightGrowth));

            var reduce = (RectTransform)card.Find(SettingsDisplayRows.SourceGroupName);
            var row = (RectTransform)card.Find(SettingsDisplayRows.GroupName);
            Assert.That(reduce.anchoredPosition.y - row.anchoredPosition.y, Is.EqualTo(SettingsDisplayRows.RowSpacing));
            Assert.That(row.anchoredPosition.x, Is.EqualTo(reduce.anchoredPosition.x));
            Assert.That(row.GetComponentInChildren<Toggle>(true).name, Is.EqualTo(SettingsDisplayRows.ToggleName));

            var rowRect = CardRect(card, row);
            foreach (var name in new[] { "SystemTitle", "LanguageLabel", "LanguageDropdown", "ControlsTitle",
                         "ChangeControls", "SettingsDefaults", "SettingsCancel", "SettingsApply" })
            {
                var other = CardRect(card, (RectTransform)card.Find(name));
                Assert.That(other.yMax, Is.LessThan(rowRect.yMin), name + "는 새 줄 아래에 겹치지 않고 있다");
            }

            // 하단 버튼과 카드 아래 테두리 사이 여백(원래 29)을 지킨다.
            var footer = CardRect(card, (RectTransform)card.Find("SettingsApply"));
            Assert.That(footer.yMin - card.rect.yMin, Is.EqualTo(29f).Within(0.5f));
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void CardArt_StackedPiecesCoverTheGrownCardWithoutGaps(string path)
        {
            var instance = Spawn(path, out _);
            Invoke(Skin(instance), "OnEnable");
            var card = Card(instance);
            var top = (RectTransform)card.Find(SettingsAudioRows.StretchedArtName);
            var insert = (RectTransform)card.Find(SettingsDisplayRows.InsertArtName);
            // B-228 튜토리얼 안내 줄과 대사 표시 속도 줄이 늘어 가운데 조각이 셋이다.
            var tutorial = (RectTransform)card.Find(SettingsDisplayRows.TutorialInsertArtName);
            var textSpeed = (RectTransform)card.Find(SettingsDisplayRows.TextSpeedInsertArtName);
            var bottom = (RectTransform)card.Find(SettingsDisplayRows.BottomArtName);
            Assert.That(top.GetSiblingIndex(), Is.EqualTo(0));
            Assert.That(insert.GetSiblingIndex(), Is.EqualTo(1));
            Assert.That(tutorial.GetSiblingIndex(), Is.EqualTo(2));
            Assert.That(textSpeed.GetSiblingIndex(), Is.EqualTo(3));
            Assert.That(bottom.GetSiblingIndex(), Is.EqualTo(4));
            Assert.That(top.GetComponent<Image>().type, Is.EqualTo(Image.Type.Sliced));

            var topRect = CardRect(card, top);
            var insertRect = CardRect(card, insert);
            var tutorialRect = CardRect(card, tutorial);
            var textSpeedRect = CardRect(card, textSpeed);
            var bottomRect = CardRect(card, bottom);
            Assert.That(topRect.yMax, Is.EqualTo(card.rect.yMax).Within(0.01f));
            Assert.That(insertRect.yMax, Is.EqualTo(topRect.yMin).Within(0.01f));
            Assert.That(tutorialRect.yMax, Is.EqualTo(insertRect.yMin).Within(0.01f));
            Assert.That(textSpeedRect.yMax, Is.EqualTo(tutorialRect.yMin).Within(0.01f));
            Assert.That(bottomRect.yMax, Is.EqualTo(textSpeedRect.yMin).Within(0.01f));
            Assert.That(bottomRect.yMin, Is.EqualTo(card.rect.yMin).Within(0.5f));
            Assert.That(insertRect.height + tutorialRect.height + textSpeedRect.height, Is.EqualTo(SettingsDisplayRows.CardHeightGrowth).Within(0.01f));

            // 끼운 조각이 연출 감소 줄과 새 줄 사이(구분선 자리)에서 시작해 새 줄을 감싼다.
            var reduce = CardRect(card, (RectTransform)card.Find(SettingsDisplayRows.SourceGroupName));
            var row = CardRect(card, (RectTransform)card.Find(SettingsDisplayRows.GroupName));
            Assert.That(insertRect.yMax, Is.LessThanOrEqualTo(reduce.yMin + 0.5f));
            Assert.That(insertRect.yMax, Is.GreaterThan(row.yMax));
            Assert.That(bottomRect.yMax, Is.LessThanOrEqualTo(row.yMin + 0.5f), "디스플레이 아래 테두리는 새 줄 아래");
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void Label_FollowsDraftLanguage(string path)
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var instance = Spawn(path, out var view);
                var draft = SettingsValues.CreateDefaults();
                draft.LanguageCode = GameLanguageCodes.English;
                SetDraft(view, draft);
                Assert.That(Rows(instance).Label.text, Is.EqualTo("Show Drone Speech Bubbles"));

                draft.LanguageCode = GameLanguageCodes.Korean;
                SetDraft(view, draft);
                Assert.That(Rows(instance).Label.text, Is.EqualTo("드론 말풍선 표시"));
            });
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void LanguageList_StillOpensDownWithoutCoveringChangeControls(string path)
        {
            var instance = Spawn(path, out _);
            var skin = Skin(instance);
            Invoke(skin, "OnEnable");
            var card = Card(instance);
            var language = (RectTransform)card.Find(SettingsMenuSkin.LanguageDropdownName);
            var dropdown = language.GetComponent<TMP_Dropdown>();
            float listBottom = skin.CardRect(language).yMin - SettingsMenuSkin.DropdownListOffset
                - SettingsMenuSkin.ListHeight(dropdown);
            float changeTop = skin.CardRect((RectTransform)card.Find(SettingsMenuSkin.ChangeControlsName)).yMax;
            Assert.That(changeTop, Is.LessThanOrEqualTo(listBottom - SettingsMenuSkin.LanguageListClearance + 0.01f));
            Assert.That(dropdown.template.pivot.y, Is.EqualTo(1f), "아래로 연다");
        }

        // ---- 말풍선만 숨김 ----

        [Test]
        public void HolderOff_HidesSocketBubbleWithoutSound_PanelKeepsDialogue()
        {
            var socket = Socket(out var bubbleText);
            var panel = NewHost("B220_Panel").AddComponent<DroneDialoguePanelView>();
            var panelTextObject = NewHost("B220_PanelText");
            panelTextObject.AddComponent<RectTransform>();
            var panelText = panelTextObject.AddComponent<TextMeshProUGUI>();
            Set(panel, "dialogueText", panelText);

            AccessibilityPreferences.ShowDroneSpeechBubbles = false;
            var dialogue = new DroneDialogueResult("b220.explore", "탐사 계속", false, false);
            socket.SetDialogue(dialogue);
            panel.SetDialogue(dialogue);
            Assert.That(socket.IsShowing, Is.False, "자동 말풍선은 안 뜬다");
            Assert.That(played, Is.Empty, "말풍선 소리도 없다");
            Assert.That(panelText.text, Does.Contain("탐사 계속"), "Tab 창 대사는 그대로");

            socket.ShowOxygenWarning(new DroneDialogueResult("b220.oxygen", "산소 부족", false, false, true));
            Assert.That(socket.IsShowing, Is.False, "산소 빨간 말풍선도 안 뜬다");
            Assert.That(socket.IsOxygenWarningActive, Is.False);
            Assert.That(played, Is.Empty);

            AccessibilityPreferences.ShowDroneSpeechBubbles = true;
            now += 5f;
            socket.SetDialogue(new DroneDialogueResult("b220.return", "귀환 권장", false, false));
            Assert.That(socket.IsShowing, Is.True, "다시 켜면 이후 말풍선이 나온다");
            Assert.That(bubbleText.text, Does.Contain("귀환 권장"));
        }

        [Test]
        public void HolderTurnedOff_HidesAlreadyShownBubbleOnNextFrame()
        {
            var socket = Socket(out _);
            now += 5f;
            socket.SetDialogue(new DroneDialogueResult("b220.explore", "탐사 계속", false, false));
            Assert.That(socket.IsShowing, Is.True);

            AccessibilityPreferences.ShowDroneSpeechBubbles = false;
            Invoke(socket, "LateUpdate");
            Assert.That(socket.IsShowing, Is.False, "적용 즉시 떠 있던 말풍선도 숨는다");
            socket.SetVisible(true);
            Assert.That(socket.IsShowing, Is.False, "다시 바인딩해도 숨김 유지");
        }

        // ---- 도우미 ----

        private GameObject Spawn(string path, out Component view)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            created.Add(instance);
            var main = instance.GetComponent<MainMenuView>();
            view = main != null ? (Component)main : instance.GetComponent<SurfaceBaseView>();
            Invoke(view, "OnEnable");
            return instance;
        }

        private static void SetDraft(Component view, SettingsValues values)
        {
            if (view is MainMenuView main) main.SetSettingsDraft(values);
            else ((SurfaceBaseView)view).SetSettingsDraft(values);
        }

        private static SettingsValues ReadDraft(Component view, SettingsValues fallback)
        {
            return view is MainMenuView main
                ? main.ReadSettingsDraft(fallback)
                : ((SurfaceBaseView)view).ReadSettingsDraft(fallback);
        }

        private static SettingsMenuSkin Skin(GameObject instance) =>
            instance.transform.Find("SettingsPanel").GetComponent<SettingsMenuSkin>();

        private static RectTransform Card(GameObject instance) =>
            (RectTransform)instance.transform.Find("SettingsPanel/SettingsCard");

        private static SettingsDisplayRows Rows(GameObject instance)
        {
            var rows = Skin(instance).EnsureDisplayRows();
            Assert.That(rows, Is.Not.Null);
            Assert.That(rows.IsAlive, Is.True);
            return rows;
        }

        private static Rect CardRect(RectTransform card, RectTransform target)
        {
            Assert.That(target, Is.Not.Null);
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = card.InverseTransformPoint(corners[0]);
            Vector2 max = card.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static int CountChildren(Transform parent, string name)
        {
            var count = 0;
            for (var i = 0; i < parent.childCount; i++)
                if (parent.GetChild(i).name == name) count++;
            return count;
        }

        private DroneDialogueSocket Socket(out TMP_Text label)
        {
            var go = NewHost("B220_Socket");
            go.AddComponent<RectTransform>();
            var group = go.AddComponent<CanvasGroup>();
            var text = new GameObject("Text", typeof(RectTransform));
            created.Add(text);
            text.transform.SetParent(go.transform, false);
            label = text.AddComponent<TextMeshProUGUI>();
            var socket = go.AddComponent<DroneDialogueSocket>();
            Set(socket, "dialogueText", label);
            Set(socket, "canvasGroup", group);
            socket.ConfigureSfxForTests(() => now, id => float.PositiveInfinity, () => false);
            socket.SetVisible(true);
            socket.SetDialogue(new DroneDialogueResult("initial", "초기화", false, false));
            now += 1.1f;
            played.Clear();
            return socket;
        }

        private GameObject NewHost(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        private static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(target, null);

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
