using System.Reflection;
using NUnit.Framework;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.Shared.Localization;
using UnityEditor;
using UnityEngine;

namespace SubTerra.App.Tests.UI
{
    /// <summary>설정 '대사 표시 속도' 버튼 줄: 값·저장, 두 설정 프리팹의 배치와 초안.</summary>
    public sealed class DialogueTextSpeedSettingsTests
    {
        private const string MainPrefab = "Assets/_Project/Prefabs/UI/MainMenuPanel.prefab";
        private const string SurfacePrefab = "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab";
        private const string PrefKey = SettingsRuntimeApplier.PrefDialogueTextSpeed;

        private GameObject instance;
        private bool hadPref;
        private int savedPref;
        private DialogueTextSpeed savedSpeed;

        [SetUp]
        public void SetUp()
        {
            hadPref = PlayerPrefs.HasKey(PrefKey);
            savedPref = PlayerPrefs.GetInt(PrefKey, 1);
            savedSpeed = TutorialDialoguePreferences.TextSpeed;
        }

        [TearDown]
        public void TearDown()
        {
            if (instance != null) Object.DestroyImmediate(instance);
            if (hadPref) PlayerPrefs.SetInt(PrefKey, savedPref);
            else PlayerPrefs.DeleteKey(PrefKey);
            TutorialDialoguePreferences.TextSpeed = savedSpeed;
        }

        [Test]
        public void Value_DefaultsToFast_AndRoundTrips()
        {
            var values = SettingsValues.CreateDefaults();
            Assert.That(values.DialogueTextSpeed, Is.EqualTo(DialogueTextSpeed.Fast));
            values.DialogueTextSpeed = DialogueTextSpeed.Slow;
            Assert.That(values.Clone().DialogueTextSpeed, Is.EqualTo(DialogueTextSpeed.Slow));

            PlayerPrefs.DeleteKey(PrefKey);
            var loaded = SettingsRuntimeApplier.LoadOrDefaults();
            Assert.That(loaded.DialogueTextSpeed, Is.EqualTo(DialogueTextSpeed.Fast), "예전 저장(키 없음)");
            PlayerPrefs.SetInt(PrefKey, 99);
            Assert.That(SettingsRuntimeApplier.LoadOrDefaults().DialogueTextSpeed, Is.EqualTo(DialogueTextSpeed.Fast));

            loaded.DialogueTextSpeed = DialogueTextSpeed.Instant;
            SettingsRuntimeApplier.Apply(loaded, applyResolution: false);
            Assert.That(TutorialDialoguePreferences.TextSpeed, Is.EqualTo(DialogueTextSpeed.Instant));
            Assert.That(SettingsRuntimeApplier.LoadOrDefaults().DialogueTextSpeed, Is.EqualTo(DialogueTextSpeed.Instant));
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void Buttons_ChangeOnlyTheDraft_UntilApplied(string path)
        {
            Spawn(path);
            TutorialDialoguePreferences.TextSpeed = DialogueTextSpeed.Fast;
            var applied = SettingsValues.CreateDefaults();
            applied.DialogueTextSpeed = DialogueTextSpeed.Normal;
            SetDraft(applied);
            var row = Row();
            Assert.That(row.Value, Is.EqualTo(DialogueTextSpeed.Normal), "열 때 저장값");

            foreach (DialogueTextSpeed speed in System.Enum.GetValues(typeof(DialogueTextSpeed)))
            {
                row.ButtonFor(speed).onClick.Invoke();
                Assert.That(ReadDraft(applied).DialogueTextSpeed, Is.EqualTo(speed));
            }

            Assert.That(TutorialDialoguePreferences.TextSpeed, Is.EqualTo(DialogueTextSpeed.Fast), "적용 전");
            SetDraft(applied);
            Assert.That(row.Value, Is.EqualTo(DialogueTextSpeed.Normal), "취소하면 이전 값");
            SetDraft(SettingsValues.CreateDefaults());
            Assert.That(row.Value, Is.EqualTo(DialogueTextSpeed.Fast), "기본값");
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void Row_IsHorizontal_InsideDisplaySection_AndTranslated(string path)
        {
            Spawn(path);
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var draft = SettingsValues.CreateDefaults();
                draft.LanguageCode = GameLanguageCodes.English;
                SetDraft(draft);
                Assert.That(Labels(), Is.EqualTo("Dialogue Text Speed|Instant|Fast|Normal|Slow"));
                draft.LanguageCode = GameLanguageCodes.Korean;
                SetDraft(draft);
                Assert.That(Labels(), Is.EqualTo("대사 표시 속도|즉시|빠름|보통|느림"));
            });

            var card = (RectTransform)instance.transform.Find("SettingsPanel/SettingsCard");
            var tutorial = (RectTransform)card.Find(SettingsDisplayRows.TutorialGroupName);
            var group = (RectTransform)Row().transform;
            Assert.That(tutorial.anchoredPosition.y - group.anchoredPosition.y, Is.EqualTo(SettingsDisplayRows.RowSpacing));
            Assert.That(Rect(card, (RectTransform)card.Find("SystemTitle")).yMax, Is.LessThan(Rect(card, group).yMin));

            var column = Rect(card, (RectTransform)card.Find("ResolutionDropdown"));
            var previous = column.xMin - 1f;
            foreach (DialogueTextSpeed speed in System.Enum.GetValues(typeof(DialogueTextSpeed)))
            {
                var rect = Rect(card, (RectTransform)Row().ButtonFor(speed).transform);
                Assert.That(rect.xMin, Is.GreaterThan(previous), "왼쪽부터 겹치지 않게");
                Assert.That(rect.center.y, Is.EqualTo(group.anchoredPosition.y).Within(0.5f));
                previous = rect.xMax;
            }

            Assert.That(previous, Is.EqualTo(column.xMax).Within(0.5f), "위 드롭다운과 오른쪽 끝이 같다");
        }

        private string Labels()
        {
            var row = Row();
            var text = row.Label.text;
            foreach (DialogueTextSpeed speed in System.Enum.GetValues(typeof(DialogueTextSpeed)))
                text += "|" + row.ButtonLabelFor(speed).text;
            return text;
        }

        private void Spawn(string path)
        {
            instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var view = View();
            view.GetType().GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
        }

        private Component View()
        {
            var main = instance.GetComponent<MainMenuView>();
            return main != null ? (Component)main : instance.GetComponent<SurfaceBaseView>();
        }

        private SettingsTextSpeedRow Row() =>
            instance.transform.Find("SettingsPanel").GetComponent<SettingsMenuSkin>().EnsureDisplayRows().TextSpeed;

        private void SetDraft(SettingsValues values)
        {
            if (View() is MainMenuView main) main.SetSettingsDraft(values);
            else ((SurfaceBaseView)View()).SetSettingsDraft(values);
        }

        private SettingsValues ReadDraft(SettingsValues fallback) =>
            View() is MainMenuView main
                ? main.ReadSettingsDraft(fallback) : ((SurfaceBaseView)View()).ReadSettingsDraft(fallback);

        private static Rect Rect(RectTransform card, RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = card.InverseTransformPoint(corners[0]);
            Vector2 max = card.InverseTransformPoint(corners[2]);
            return UnityEngine.Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
