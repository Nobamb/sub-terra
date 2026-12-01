using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.UI
{
    /// <summary>언어 변경 구독자의 예외를 콘솔에 남긴다. 한 화면의 실패가 설정 적용을 막지 않게 SetLanguage가 예외를 삼키기 때문이다.</summary>
    internal static class LocalizationErrorLogger
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            // 도메인 리로드를 끈 에디터에서 지난 플레이에 남은 구독자를 비운다.
            LocalizationService.ClearSubscribers();
            LocalizationService.SubscriberFailed = Report;
        }

        private static void Report(System.Exception error)
        {
            Debug.LogException(error);
        }
    }
}
