using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SubTerra.App.UI.MainMenu
{
    /// <summary>
    /// 디스플레이 칸의 '드론 말풍선 표시'(B-220)와 '튜토리얼 안내 표시'(B-228) 줄, 대사 표시 속도 줄.
    /// 연출 감소 줄을 런타임에 복제해 차례로 아래에 두고(속도 줄은 버튼 네 개), 시스템 제목부터 아래 칸을 세 줄 내린다. 카드는 세 줄만큼 늘리고 위·아래 칸이 각자 카드 가장자리와의 간격을 유지한다.
    /// 프리팹과 씬 직렬화는 건드리지 않으며 한 번만 만든다. 오디오 줄(SettingsAudioRows) 뒤에 만든다.
    /// </summary>
    public sealed class SettingsDisplayRows
    {
        public const float RowSpacing = SettingsAudioRows.RowSpacing;
        public const int AddedRowCount = 3;
        public const float CardHeightGrowth = RowSpacing * AddedRowCount;
        /// <summary>카드가 가운데 피벗이라 늘린 높이의 절반만큼 위 칸은 올리고 아래 칸은 내린다.</summary>
        public const float HalfGrowth = CardHeightGrowth * 0.5f;

        public const string SourceGroupName = "ReduceMotionGroup";
        public const string GroupName = "DroneSpeechBubbleGroup";
        public const string ToggleName = "DroneSpeechBubbles";
        public const string TutorialGroupName = "TutorialHintGroup";
        public const string TutorialToggleName = "TutorialHints";
        public const string LabelName = "Label";
        public const string InsertArtName = "CardArtDisplayInsert";
        public const string TutorialInsertArtName = "CardArtTutorialInsert";
        public const string TextSpeedInsertArtName = "CardArtTextSpeedInsert";
        public const string BottomArtName = "CardArtDisplayBottom";
        public const string LabelKey = "settings.show_drone_speech_bubbles";
        public const string LabelFallback = "드론 말풍선 표시";
        public const string TutorialLabelKey = "settings.show_tutorial_hints";

        // 카드 그림(1448×1086)에서 위부터의 px. 590은 연출 감소 줄 본문 아래, 디스플레이 아래 테두리(598~603) 바로 위.
        // 그 위 70px(줄 구분선 530 포함 = 줄 하나)를 한 번 더 끼워 넣어 칸 안에 새 줄이 생긴 것처럼 보이게 한다.
        private const float ArtReferenceHeight = 1086f;
        private const float ArtCutPx = 590f;
        private const float ArtInsertPx = 70f;
        private const float ArtAudioBandTopPx = 276f;
        private const float ArtAudioBandBottomPx = 298f;

        public RectTransform Group { get; private set; }
        public Toggle Toggle { get; private set; }
        public TMP_Text Label { get; private set; }
        public RectTransform TutorialGroup { get; private set; }
        public Toggle TutorialToggle { get; private set; }
        public TMP_Text TutorialLabel { get; private set; }

        public SettingsTextSpeedRow TextSpeed { get; private set; }

        public bool IsAlive => Group != null && Toggle != null && TutorialGroup != null && TutorialToggle != null
            && TextSpeed != null;

        /// <summary>이미 만든 줄을 찾는다. 없으면 null.</summary>
        public static SettingsDisplayRows Find(RectTransform card)
        {
            if (card == null) return null;
            var group = card.Find(GroupName) as RectTransform;
            var tutorialGroup = card.Find(TutorialGroupName) as RectTransform;
            if (group == null || tutorialGroup == null) return null;
            var toggle = group.GetComponentInChildren<Toggle>(true);
            var tutorialToggle = tutorialGroup.GetComponentInChildren<Toggle>(true);
            var textSpeed = card.GetComponentInChildren<SettingsTextSpeedRow>(true);
            if (toggle == null || tutorialToggle == null || textSpeed == null) return null;
            return new SettingsDisplayRows
            {
                Group = group,
                Toggle = toggle,
                Label = FindLabel(group),
                TutorialGroup = tutorialGroup,
                TutorialToggle = tutorialToggle,
                TutorialLabel = FindLabel(tutorialGroup),
                TextSpeed = textSpeed
            };
        }

        private static TMP_Text FindLabel(RectTransform group)
        {
            var label = group.Find(LabelName);
            return label != null ? label.GetComponent<TMP_Text>() : null;
        }

        /// <summary>줄이 없으면 만들고, 있으면 그대로 돌려준다. 두 번 불러도 줄·카드 높이는 늘지 않는다.</summary>
        public static SettingsDisplayRows Ensure(RectTransform card)
        {
            if (card == null) return null;
            var existing = Find(card);
            if (existing != null) return existing;

            var source = card.Find(SourceGroupName) as RectTransform;
            if (source == null || source.GetComponentInChildren<Toggle>(true) == null) return null;

            ShiftExistingChildren(card, source.anchoredPosition.y);
            card.sizeDelta = new Vector2(card.sizeDelta.x, card.sizeDelta.y + CardHeightGrowth);

            CloneRow(source, card, GroupName, ToggleName, 1);
            CloneRow(source, card, TutorialGroupName, TutorialToggleName, 2);
            SettingsTextSpeedRow.Create(source, card, FindLabel(source), 3);

            var rows = Find(card);
            rows.RefreshLabel();
            ArrangeCardArt(card);
            return rows;
        }

        private static void CloneRow(RectTransform source, RectTransform card, string groupName, string toggleName, int row)
        {
            var group = Object.Instantiate(source, card, false);
            group.name = groupName;
            group.SetSiblingIndex(source.GetSiblingIndex() + row);
            var position = source.anchoredPosition;
            position.y -= RowSpacing * row;
            group.anchoredPosition = position;

            var toggle = group.GetComponentInChildren<Toggle>(true);
            toggle.name = toggleName;
            // 복제본에는 연출 감소용 이벤트가 따라올 수 있다. 이 줄은 스킨과 뷰가 다시 연결한다.
            var copiedTrigger = toggle.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (copiedTrigger != null) Object.DestroyImmediate(copiedTrigger);
            toggle.onValueChanged.RemoveAllListeners();
            for (var i = 0; i < toggle.onValueChanged.GetPersistentEventCount(); i++)
                toggle.onValueChanged.SetPersistentListenerState(i, UnityEventCallState.Off);
            toggle.SetIsOnWithoutNotify(true);
        }

        public void RefreshLabel()
        {
            if (Label != null) Label.text = LocalizationService.Get(LabelKey, LabelFallback);
            if (TutorialLabel != null) TutorialLabel.text = LocalizationService.Get(TutorialLabelKey);
            if (TextSpeed != null) TextSpeed.RefreshLabel();
        }

        private static void ShiftExistingChildren(RectTransform card, float sourceY)
        {
            for (var i = 0; i < card.childCount; i++)
            {
                var rect = card.GetChild(i) as RectTransform;
                // 가운데 앵커로 놓인 칸만 옮긴다. 늘어난 그림·파티클 루트는 그대로 둔다.
                if (rect == null || rect.anchorMin != new Vector2(0.5f, 0.5f) || rect.anchorMax != new Vector2(0.5f, 0.5f))
                    continue;
                var position = rect.anchoredPosition;
                position.y += position.y >= sourceY - 0.5f ? HalfGrowth : -HalfGrowth;
                rect.anchoredPosition = position;
            }
        }

        /// <summary>
        /// 카드 그림을 조각으로 쌓는다. 위 조각은 오디오 칸 띠를 늘린 9-slice(기존 CardArtStretched),
        /// 가운데는 디스플레이 칸의 줄 하나를 복사한 조각(추가한 줄마다 하나), 아래는 디스플레이 아래 테두리부터 끝까지 원래 크기.
        /// </summary>
        private static void ArrangeCardArt(RectTransform card)
        {
            var art = card.GetComponent<Image>();
            var stretched = card.Find(SettingsAudioRows.StretchedArtName) as RectTransform;
            if (art == null || art.sprite == null || stretched == null) return;
            var source = art.sprite;
            var rect = source.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;

            float k = rect.height / ArtReferenceHeight;
            float cut = ArtCutPx * k;
            float insert = ArtInsertPx * k;
            // 카드 단위/그림 px. 가로 폭 기준 원래 배율.
            float unitsPerPixel = card.sizeDelta.x / rect.width;
            float audioGrowth = card.sizeDelta.y - CardHeightGrowth - rect.height * unitsPerPixel;

            // 위 조각: 그림 0~cut, 오디오 띠만 늘린다. 텍스처 좌표는 아래에서 위로다.
            var topRect = new Rect(rect.x, rect.y + rect.height - cut, rect.width, cut);
            float bandTop = ArtAudioBandTopPx * k;
            float bandBottom = cut - ArtAudioBandBottomPx * k;
            var top = Sprite.Create(source.texture, topRect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0,
                SpriteMeshType.FullRect, new Vector4(0f, bandBottom, 0f, bandTop));
            top.name = source.name + "_AudioStretchTop";
            var topImage = stretched.GetComponent<Image>();
            topImage.sprite = top;
            topImage.type = Image.Type.Sliced;
            PlaceTop(stretched, 0f, cut * unitsPerPixel + Mathf.Max(0f, audioGrowth));

            float y = cut * unitsPerPixel + Mathf.Max(0f, audioGrowth);
            var insertRect = new Rect(rect.x, rect.y + rect.height - cut, rect.width, insert);
            var insertImage = Piece(card, InsertArtName, source, insertRect, art);
            PlaceTop(insertImage.rectTransform, y, RowSpacing);
            insertImage.transform.SetSiblingIndex(stretched.GetSiblingIndex() + 1);

            y += RowSpacing;
            var tutorialImage = Piece(card, TutorialInsertArtName, source, insertRect, art);
            PlaceTop(tutorialImage.rectTransform, y, RowSpacing);
            tutorialImage.transform.SetSiblingIndex(insertImage.transform.GetSiblingIndex() + 1);

            y += RowSpacing;
            var textSpeedImage = Piece(card, TextSpeedInsertArtName, source, insertRect, art);
            PlaceTop(textSpeedImage.rectTransform, y, RowSpacing);
            textSpeedImage.transform.SetSiblingIndex(tutorialImage.transform.GetSiblingIndex() + 1);

            y += RowSpacing;
            var bottomRect = new Rect(rect.x, rect.y, rect.width, rect.height - cut);
            var bottomImage = Piece(card, BottomArtName, source, bottomRect, art);
            PlaceTop(bottomImage.rectTransform, y, (rect.height - cut) * unitsPerPixel);
            bottomImage.transform.SetSiblingIndex(textSpeedImage.transform.GetSiblingIndex() + 1);
        }

        private static Image Piece(RectTransform card, string name, Sprite source, Rect textureRect, Image art)
        {
            var existing = card.Find(name);
            var go = existing != null
                ? existing.gameObject
                : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = card.gameObject.layer;
            go.transform.SetParent(card, false);
            var sprite = Sprite.Create(source.texture, textureRect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0,
                SpriteMeshType.FullRect);
            sprite.name = source.name + "_" + name;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.color = art.color;
            image.raycastTarget = false;
            return image;
        }

        // 카드 위 가장자리에서 offset만큼 내려온 곳부터 height 높이로, 가로는 카드 전체.
        private static void PlaceTop(RectTransform rect, float offset, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -offset);
            rect.sizeDelta = new Vector2(0f, height);
        }
    }
}
