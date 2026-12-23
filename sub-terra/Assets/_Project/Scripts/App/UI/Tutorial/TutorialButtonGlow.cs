using SubTerra.App.UI.EmergencyRescue;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace SubTerra.App.UI
{
    /// <summary>B-228 버튼 위에 덧그리는 빛·테두리. 버튼 자체의 선택 표시와 크기는 바꾸지 않는다.</summary>
    internal sealed class TutorialButtonGlow : MonoBehaviour
    {
        public const string ObjectName = "TutorialGlow";
        private Image image;

        public static void Set(Transform target, bool on)
        {
            if (target == null) return;
            var existing = target.Find(ObjectName);
            if (existing == null)
            {
                if (!on) return;
                existing = Create(target);
            }

            if (existing.gameObject.activeSelf != on) existing.gameObject.SetActive(on);
        }

        private static Transform Create(Transform target)
        {
            var go = new GameObject(ObjectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                typeof(LayoutElement));
            go.layer = target.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(target, false);
            rect.SetAsLastSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            // 목록 마스크에 잘리지 않도록 테두리 선을 버튼 바로 안쪽에 맞춘다.
            const float outset = TutorialHintArt.FrameGlow - 3f;
            rect.offsetMin = new Vector2(-outset, -outset);
            rect.offsetMax = new Vector2(outset, outset);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var glow = go.AddComponent<TutorialButtonGlow>();
            glow.image = go.GetComponent<Image>();
            glow.image.sprite = TutorialHintArt.Frame();
            glow.image.type = Image.Type.Sliced;
            glow.image.raycastTarget = false;
            glow.Tick();
            return rect;
        }

        private void Update() => Tick();

        private void Tick()
        {
            if (image != null)
                image.color = EmergencyRescueUi.WithAlpha(EmergencyRescueUi.Teal, TutorialHintOverlay.Pulse(0.6f, 1f));
        }
    }
}
