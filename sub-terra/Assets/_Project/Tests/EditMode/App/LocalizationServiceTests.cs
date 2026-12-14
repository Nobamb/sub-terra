using System;
using NUnit.Framework;
using SubTerra.Shared.Localization;

namespace SubTerra.Shared.Tests
{
    public sealed class LocalizationServiceTests
    {
        [Test]
        public void DefaultLanguage_IsKorean_AndEnglishFallbackWorks()
        {
            LocalizationService.SetLanguage(GameLanguage.Korean);
            Assert.That(
                LocalizationService.Get("settings.master_volume"),
                Is.EqualTo("마스터 음량"));
            Assert.That(
                LocalizationService.FormatMasterVolume(1f),
                Is.EqualTo("마스터 음량: 100%"));

            LocalizationService.SetLanguage(GameLanguage.English);
            Assert.That(
                LocalizationService.Get("settings.master_volume"),
                Is.EqualTo("Master Volume"));
            Assert.That(
                LocalizationService.FormatMasterVolume(0.5f),
                Is.EqualTo("Master Volume: 50%"));

            // 테스트 후 기본 한국어로 복구.
            LocalizationService.SetLanguage(GameLanguage.Korean);
        }

        [Test]
        public void MenuLanguageFiles_ResolveKeysDuringPreviewAndRestoreAppliedLanguage()
        {
            var applied = LocalizationService.CurrentCode;
            try
            {
                LocalizationService.SetLanguageCode(GameLanguageCodes.Korean);
                Assert.That(LocalizationService.FileLanguageCodes, Does.Contain("ko").And.Contain("en"));
                Assert.That(LocalizationService.Get("main_menu.start_expedition"), Is.EqualTo("새 탐사 시작"));
                LocalizationService.PreviewLanguage(GameLanguageCodes.English, () =>
                {
                    Assert.That(LocalizationService.Get("main_menu.start_expedition"), Is.EqualTo("Start Expedition"));
                    Assert.That(LocalizationService.Get("settings.section.audio"), Is.EqualTo("Audio"));
                });
                Assert.That(LocalizationService.CurrentCode, Is.EqualTo(GameLanguageCodes.Korean));
                Assert.That(LocalizationService.Get("main_menu.start_expedition"), Is.EqualTo("새 탐사 시작"));
            }
            finally
            {
                LocalizationService.SetLanguageCode(applied);
            }
        }

        [Test]
        public void SetLanguage_FailingSubscriberDoesNotBlockOthersOrTheSwitch()
        {
            LocalizationService.SetLanguage(GameLanguage.Korean);
            var reported = 0;
            var reachedLater = false;
            var previousReporter = LocalizationService.SubscriberFailed;
            Action failing = () => throw new InvalidOperationException("stale subscriber");
            Action later = () => reachedLater = true;
            LocalizationService.SubscriberFailed = _ => reported++;
            LocalizationService.LanguageChanged += failing;
            LocalizationService.LanguageChanged += later;
            try
            {
                Assert.DoesNotThrow(() => LocalizationService.SetLanguage(GameLanguage.English));
                Assert.That(LocalizationService.Current, Is.EqualTo(GameLanguage.English));
                Assert.That(reachedLater, Is.True);
                Assert.That(reported, Is.EqualTo(1));
            }
            finally
            {
                LocalizationService.LanguageChanged -= failing;
                LocalizationService.LanguageChanged -= later;
                LocalizationService.SubscriberFailed = previousReporter;
                LocalizationService.SetLanguage(GameLanguage.Korean);
            }
        }
    }
}
