using System.Reflection;
using NUnit.Framework;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.SurfaceBase;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.Tests.UI
{
    /// <summary>B-219: 설정 언어 미리보기 새로고침(#468)과 언어 드롭다운 아래 열림(#469).</summary>
    public sealed class PromptB219SettingsLanguagePreviewTests
    {
        private const string MainPrefab = "Assets/_Project/Prefabs/UI/MainMenuPanel.prefab";
        private const string SurfacePrefab = "Assets/_Project/Prefabs/UI/SurfaceBasePanel.prefab";

        private sealed class Expected
        {
            public string Title, ChangeControls, Auto, Unlimited, Apply, Cancel, Defaults, Display, Resolution, FrameRate;
        }

        private static readonly Expected Korean = new Expected
        {
            Title = "설정", ChangeControls = "키 조작 변경", Auto = "자동(기본값)", Unlimited = "제한없음",
            Apply = "적용", Cancel = "취소", Defaults = "기본값", Display = "디스플레이",
            Resolution = "해상도", FrameRate = "프레임"
        };

        private static readonly Expected English = new Expected
        {
            Title = "Settings", ChangeControls = "Change Controls", Auto = "Auto (Default)", Unlimited = "Unlimited",
            Apply = "Apply", Cancel = "Cancel", Defaults = "Defaults", Display = "Display",
            Resolution = "Resolution", FrameRate = "Frame Rate"
        };

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void LanguageDropdownPreview_RewritesWholeSettingsWindowBeforeApply(string path)
        {
            // 적용 언어는 한국어로 고정한다. SetLanguage는 이벤트를 내므로 미리보기로 감싼다(B-215 교훈).
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var instance = Spawn(path, out var view);
                try
                {
                    SetDraft(view, GameLanguageCodes.Korean);
                    var card = Card(instance);
                    AssertLabels(card, Korean, "열 때");
                    string outsideBefore = OutsideSettingsLabel(instance);

                    var language = Dropdown(card, "LanguageDropdown");
                    language.value = LanguageOptionLabels.ToIndex(GameLanguageCodes.English);
                    AssertLabels(card, English, "영어 미리보기");
                    Assert.That(ReadDraft(view).LanguageCode, Is.EqualTo(GameLanguageCodes.English));
                    // 언어 목록은 화면 언어와 무관하게 각 언어의 자기 이름으로 고정한다.
                    Assert.That(language.options[0].text, Is.EqualTo("한국어"));
                    Assert.That(language.options[1].text, Is.EqualTo("English"));
                    Assert.That(OutsideSettingsLabel(instance), Is.EqualTo(outsideBefore), "적용 전에는 설정 밖 문구 유지");
                    Assert.That(LocalizationService.Current, Is.EqualTo(GameLanguage.Korean), "미리보기는 적용 언어를 바꾸지 않음");

                    // 취소: 바인더는 적용값으로 되돌린 초안을 다시 넣는다.
                    SetDraft(view, GameLanguageCodes.Korean);
                    AssertLabels(card, Korean, "취소 후");
                    Assert.That(ReadDraft(view).LanguageCode, Is.EqualTo(GameLanguageCodes.Korean));
                    Assert.That(language.options[0].text, Is.EqualTo("한국어"));
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            });
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void SetSettingsDraft_EnglishDraft_DrawsEnglishWhenReopened(string path)
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var instance = Spawn(path, out var view);
                try
                {
                    SetDraft(view, GameLanguageCodes.English);
                    var card = Card(instance);
                    AssertLabels(card, English, "영어 초안으로 다시 열기");
                    var language = Dropdown(card, "LanguageDropdown");
                    Assert.That(language.value, Is.EqualTo(1));
                    Assert.That(language.options[0].text, Is.EqualTo("한국어"), "영어 화면에서도 한국어 이름 유지");
                    Assert.That(language.options[1].text, Is.EqualTo("English"));
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            });
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        [TestCase("Assets/_Project/Scenes/App/Mine_Demo_Integration.unity")]
        public void SettingsHost_DirectlyReferencesSharedPanel(string path)
        {
            Assert.That(AssetDatabase.GetDependencies(path, false),
                Does.Contain("Assets/_Project/Prefabs/UI/SharedSettingsPanel.prefab"), path);
        }

        [TestCase(MainPrefab, SurfacePrefab)]
        [TestCase(SurfacePrefab, MainPrefab)]
        public void AppliedSettings_RoundTripAcrossViewsAndSurviveCancelledPreview(string from, string to)
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var session = new SettingsSession();
                var source = Spawn(from, out var sourceView);
                try
                {
                    var values = SettingsValues.CreateDefaults();
                    values.MasterVolume = 0.7f;
                    values.ReduceMotion = true;
                    values.Controls = SubTerra.Shared.ControlScheme.WasdMove;
                    SetDraft(sourceView, values);
                    var card = Card(source);
                    Dropdown(card, "ResolutionDropdown").value = ResolutionPresets.IndexFor(false, 1280, 720);
                    Dropdown(card, "FrameRateDropdown").value = FrameRatePresets.ToIndex(FrameRateMode.Fps60);
                    Dropdown(card, "LanguageDropdown").value = LanguageOptionLabels.ToIndex(GameLanguageCodes.English);
                    session.Draft.CopyFrom(ReadDraft(sourceView));
                    session.Apply();
                }
                finally
                {
                    Object.DestroyImmediate(source);
                }

                var target = Spawn(to, out var targetView);
                try
                {
                    SetDraft(targetView, session.Applied);
                    var card = Card(target);
                    AssertLabels(card, English, "다른 화면에서 열기");
                    Dropdown(card, "LanguageDropdown").value = LanguageOptionLabels.ToIndex(GameLanguageCodes.Korean);
                    AssertLabels(card, Korean, "한국어 미리보기");
                    session.Draft.CopyFrom(ReadDraft(targetView));
                    Assert.That(session.Draft.LanguageCode, Is.EqualTo(GameLanguageCodes.Korean));
                    session.Cancel();
                    SetDraft(targetView, session.Draft);
                    AssertLabels(card, English, "취소 후 적용 언어 복원");
                    var restored = ReadDraft(targetView);
                    Assert.That(restored.LanguageCode, Is.EqualTo(GameLanguageCodes.English));
                    Assert.That(restored.ResolutionAutomatic, Is.False);
                    Assert.That(restored.ResolutionWidth, Is.EqualTo(1280));
                    Assert.That(restored.ResolutionHeight, Is.EqualTo(720));
                    Assert.That(restored.FrameRate, Is.EqualTo(FrameRateMode.Fps60));
                    Assert.That(restored.MasterVolume, Is.EqualTo(0.7f).Within(0.001f));
                    Assert.That(restored.ReduceMotion, Is.True);
                    Assert.That(restored.Controls, Is.EqualTo(SubTerra.Shared.ControlScheme.WasdMove));
                }
                finally
                {
                    Object.DestroyImmediate(target);
                }
            });
        }

        [Test]
        public void SurfaceApply_RefreshesOpenSettingsWindow()
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.Korean, () =>
            {
                var instance = Spawn(SurfacePrefab, out var view);
                try
                {
                    var surface = (SurfaceBaseView)view;
                    SetDraft(view, GameLanguageCodes.Korean);
                    var card = Card(instance);
                    var title = card.Find("SettingsTitle").GetComponentInChildren<TMP_Text>(true);
                    Dropdown(card, "LanguageDropdown").value = 1;

                    // 닫힌 창은 언어 이벤트로 다시 그리지 않는다.
                    card.parent.gameObject.SetActive(false);
                    title.text = "stale";
                    LocalizationService.PreviewLanguage(GameLanguageCodes.English, surface.RefreshSettingsLanguagePreview);
                    Assert.That(title.text, Is.EqualTo("stale"));

                    // 적용 직후 창이 열려 있으면(닫히는 중 포함) 바인더의 언어 갱신으로 다시 그린다.
                    card.parent.gameObject.SetActive(true);
                    LocalizationService.PreviewLanguage(GameLanguageCodes.English, surface.RefreshSettingsLanguagePreview);
                    AssertLabels(card, English, "적용 후 열린 창");
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            });
        }

        [TestCase(MainPrefab)]
        [TestCase(SurfacePrefab)]
        public void RuntimeSkin_OpensLanguageDownward_WithoutCoveringButtons(string path)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var skin = instance.transform.Find("SettingsPanel").GetComponent<SettingsMenuSkin>();
                Invoke(skin, "OnEnable");
                Invoke(skin, "FitDropdownTemplates");
                var card = Card(instance);

                foreach (var name in new[] { "ResolutionDropdown", "FrameRateDropdown", "LanguageDropdown" })
                {
                    var template = Dropdown(card, name).template;
                    Assert.That(template.anchorMin.y, Is.EqualTo(0f), name);
                    Assert.That(template.anchorMax.y, Is.EqualTo(0f), name);
                    Assert.That(template.pivot.y, Is.EqualTo(1f), name);
                    Assert.That(template.anchoredPosition.y, Is.LessThan(0f), name + " 아래로 연다");
                }

                var language = Dropdown(card, "LanguageDropdown");
                Assert.That(language.template.sizeDelta.y, Is.EqualTo(language.options.Count * 28f).Within(0.01f));
                var list = skin.CardRect(language.template);
                var cardRect = ((RectTransform)card).rect;
                Assert.That(list.yMax, Is.LessThan(skin.CardRect((RectTransform)language.transform).yMin), "버튼 아래");
                Assert.That(list.yMin, Is.GreaterThan(cardRect.yMin), "카드 안에 있어 TMP가 뒤집지 않음");
                foreach (var name in new[] { "ChangeControls", "SettingsApply", "SettingsCancel", "SettingsDefaults" })
                {
                    var other = skin.CardRect((RectTransform)card.Find(name));
                    Assert.That(list.Overlaps(other), Is.False, name + "을(를) 덮지 않음");
                }

                // 키 조작 변경은 하단 버튼과도 겹치지 않고, 다시 열어도 더 내려가지 않는다.
                var change = (RectTransform)card.Find("ChangeControls");
                var changeRect = skin.CardRect(change);
                Assert.That(changeRect.yMin, Is.GreaterThan(skin.CardRect((RectTransform)card.Find("SettingsApply")).yMax));
                float y = change.anchoredPosition.y;
                Invoke(skin, "OnDisable");
                Invoke(skin, "OnEnable");
                Assert.That(change.anchoredPosition.y, Is.EqualTo(y).Within(0.01f));
                Invoke(skin, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static GameObject Spawn(string path, out Component view)
        {
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var main = instance.GetComponent<MainMenuView>();
            view = main != null ? (Component)main : instance.GetComponent<SurfaceBaseView>();
            Invoke(view, "OnEnable");
            return instance;
        }

        private static void SetDraft(Component view, string languageCode)
        {
            var draft = SettingsValues.CreateDefaults();
            draft.LanguageCode = languageCode;
            SetDraft(view, draft);
        }

        private static void SetDraft(Component view, SettingsValues draft)
        {
            if (view is MainMenuView main) main.SetSettingsDraft(draft);
            else ((SurfaceBaseView)view).SetSettingsDraft(draft);
        }

        private static SettingsValues ReadDraft(Component view)
        {
            var fallback = SettingsValues.CreateDefaults();
            return view is MainMenuView main
                ? main.ReadSettingsDraft(fallback)
                : ((SurfaceBaseView)view).ReadSettingsDraft(fallback);
        }

        private static void AssertLabels(Transform card, Expected expected, string step)
        {
            Assert.That(Text(card, "SettingsTitle"), Is.EqualTo(expected.Title), step + " 제목");
            Assert.That(Text(card, "ChangeControls"), Is.EqualTo(expected.ChangeControls), step + " 키 조작");
            Assert.That(Text(card, "SettingsApply"), Is.EqualTo(expected.Apply), step + " 적용");
            Assert.That(Text(card, "SettingsCancel"), Is.EqualTo(expected.Cancel), step + " 취소");
            Assert.That(Text(card, "SettingsDefaults"), Is.EqualTo(expected.Defaults), step + " 기본값");
            Assert.That(Text(card, "DisplayTitle"), Is.EqualTo(expected.Display), step + " 디스플레이");
            Assert.That(Text(card, "ResolutionLabel"), Is.EqualTo(expected.Resolution), step + " 해상도 라벨");
            Assert.That(Text(card, "FrameRateLabel"), Is.EqualTo(expected.FrameRate), step + " 프레임 라벨");
            var resolution = Dropdown(card, "ResolutionDropdown");
            var frame = Dropdown(card, "FrameRateDropdown");
            Assert.That(resolution.options[0].text, Is.EqualTo(expected.Auto), step + " 해상도 0번");
            Assert.That(frame.options[0].text, Is.EqualTo(expected.Auto), step + " 프레임 0번");
            Assert.That(frame.options[frame.options.Count - 1].text, Is.EqualTo(expected.Unlimited), step + " 프레임 끝");
        }

        private static string OutsideSettingsLabel(GameObject instance)
        {
            foreach (var button in instance.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "SettingsButton") continue;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) return label.text;
            }

            Assert.Fail("SettingsButton 없음");
            return null;
        }

        private static Transform Card(GameObject instance) => instance.transform.Find("SettingsPanel/SettingsCard");

        private static string Text(Transform card, string name)
        {
            var target = card.Find(name);
            Assert.That(target, Is.Not.Null, name);
            return target.GetComponentInChildren<TMP_Text>(true).text;
        }

        private static TMP_Dropdown Dropdown(Transform card, string name)
        {
            var target = card.Find(name);
            Assert.That(target, Is.Not.Null, name);
            return target.GetComponent<TMP_Dropdown>();
        }

        private static void Invoke(object target, string method)
        {
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }
    }
}
