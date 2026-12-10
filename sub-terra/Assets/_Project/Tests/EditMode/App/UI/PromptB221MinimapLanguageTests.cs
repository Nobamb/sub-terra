using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SubTerra.App.Integration;
using SubTerra.Shared.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SubTerra.App.Tests.UI
{
    /// <summary>
    /// B-221: 미니맵 제목·M키 힌트가 적용된 언어를 따르고, 열린 채 언어를 바꿔도 바로 바뀌며
    /// 영어 힌트가 길어도 범례·테두리와 겹치지 않는지 본다.
    /// </summary>
    public sealed class PromptB221MinimapLanguageTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<Object> objects = new();
        private ExplorationMinimap map;
        private Camera camera;
        private Tilemap terrain;
        private Tile tileAsset;
        private GameLanguage previousLanguage;

        [SetUp]
        public void SetUp()
        {
            previousLanguage = LocalizationService.Current;
            LocalizationService.SetLanguage(GameLanguage.Korean);
        }

        [TearDown]
        public void TearDown()
        {
            if (map != null) Call("OnDisable");
            for (int i = objects.Count - 1; i >= 0; i--)
                if (objects[i] != null) Object.DestroyImmediate(objects[i]);
            objects.Clear();
            map = null;
            LocalizationService.SetLanguage(previousLanguage);
        }

        [Test]
        public void Korean_KeepsExistingTitleAndHints()
        {
            Build();
            Open(MinimapBoardMode.Wide);
            Assert.That(map.TitleText, Is.EqualTo("광산 관측"));
            Assert.That(map.HintText, Is.EqualTo("[M] 축소"));
            Open(MinimapBoardMode.Square);
            Assert.That(map.HintText, Is.EqualTo("[M] 닫기"));
            Assert.That(map.TitleText, Is.EqualTo(ExplorationMinimap.TitleLabel));
        }

        [Test]
        public void English_ShowsEnglishTitleAndHints()
        {
            LocalizationService.SetLanguage(GameLanguage.English);
            Build();
            Open(MinimapBoardMode.Wide);
            Assert.That(map.TitleText, Is.EqualTo("Mine Survey"));
            Assert.That(map.HintText, Is.EqualTo("[M] Shrink"));
            Open(MinimapBoardMode.Square);
            Assert.That(map.HintText, Is.EqualTo("[M] Close"));
            Assert.That(map.TitleText, Is.EqualTo("Mine Survey"));
        }

        [Test]
        public void LanguageChange_WhileOpen_UpdatesTitleAndHintImmediately()
        {
            Build();
            Call("OnEnable");
            Assert.That(map.IsLanguageSubscribed, Is.True);
            Open(MinimapBoardMode.Wide);
            Assert.That(map.HintText, Is.EqualTo("[M] 축소"));

            LocalizationService.SetLanguage(GameLanguage.English);
            Assert.That(map.TitleText, Is.EqualTo("Mine Survey"), "닫았다 열지 않아도 제목이 바뀐다");
            Assert.That(map.HintText, Is.EqualTo("[M] Shrink"));
            AssertFooterFits();

            Open(MinimapBoardMode.Square);
            LocalizationService.SetLanguage(GameLanguage.Korean);
            Assert.That(map.TitleText, Is.EqualTo("광산 관측"));
            Assert.That(map.HintText, Is.EqualTo("[M] 닫기"));
            AssertFooterFits();

            LocalizationService.SetLanguage(GameLanguage.English);
            Assert.That(map.HintText, Is.EqualTo("[M] Close"));
            AssertFooterFits();

            Call("OnDisable");
            Assert.That(map.IsLanguageSubscribed, Is.False, "꺼지면 언어 구독을 해제한다");
        }

        [Test]
        public void English_HintBlockGrows_AndLegendStaysLeftOfHint_InBothModes()
        {
            Build();
            Call("OnEnable");
            Open(MinimapBoardMode.Square);
            float koreanHintLeft = map.HintLeftEdge;
            LocalizationService.SetLanguage(GameLanguage.English);
            map.Advance(0f);
            Assert.That(map.HintLeftEdge, Is.LessThanOrEqualTo(koreanHintLeft), "영어 힌트 칸은 한국어보다 좁아지지 않는다");
            AssertFooterFits();

            Open(MinimapBoardMode.Wide);
            AssertFooterFits();
        }

        private void AssertFooterFits()
        {
            Assert.That(map.LegendRightEdge, Is.LessThanOrEqualTo(map.HintLeftEdge), "범례 아이콘이 힌트와 겹치지 않는다");
            var hint = FindText("Hint");
            var hintRect = hint.rectTransform;
            float needed = hint.GetPreferredValues(hint.text, 1000f, 100f).x;
            Assert.That(needed, Is.LessThanOrEqualTo(hintRect.rect.width + 0.5f), "힌트 글자가 칸 안에 들어간다");
            Assert.That(hintRect.anchoredPosition.x, Is.LessThanOrEqualTo(0f), "힌트 칸이 오른쪽 테두리 밖으로 나가지 않는다");
            Assert.That(map.HintLeftEdge, Is.GreaterThanOrEqualTo(0f));

            var title = FindText("Title");
            float titleWidth = title.GetPreferredValues(title.text, 1000f, 100f).x;
            Assert.That(titleWidth, Is.LessThanOrEqualTo(title.rectTransform.rect.width), "제목이 위쪽 칸을 넘지 않는다");
        }

        private TMP_Text FindText(string name)
        {
            foreach (var text in map.GetComponentsInChildren<TMP_Text>(true))
                if (text.name == name) return text;
            Assert.Fail(name + " 글자가 없다");
            return null;
        }

        private void Build()
        {
            var canvas = Create("Canvas", typeof(RectTransform), typeof(Canvas));
            canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1920, 1080);
            var root = Create("ExplorationMinimap", typeof(RectTransform), typeof(CanvasRenderer), typeof(CanvasGroup));
            root.transform.SetParent(canvas.transform, false);
            map = root.AddComponent<ExplorationMinimap>();
            camera = Create("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.aspect = 16f / 9f;
            camera.transform.position = new Vector3(0, 0, -10);
            var grid = Create("Grid", typeof(Grid));
            terrain = Create("Terrain", typeof(Tilemap)).GetComponent<Tilemap>();
            terrain.transform.SetParent(grid.transform, false);
            tileAsset = ScriptableObject.CreateInstance<Tile>();
            objects.Add(tileAsset);
            for (int x = -12; x <= 12; x++) terrain.SetTile(new Vector3Int(x, -1, 0), tileAsset);
            map.Bind(terrain, Create("Player").transform, null);
            typeof(ExplorationMinimap).GetField("worldCamera", Private).SetValue(map, camera);
            map.Advance(0f);
        }

        private void Open(MinimapBoardMode target)
        {
            for (int i = 0; i < 3 && map.Mode != target; i++) map.PressMapKey();
            map.Advance(1f);
            map.Advance(0f);
            Assert.That(map.Mode, Is.EqualTo(target));
        }

        private void Call(string method) => typeof(ExplorationMinimap).GetMethod(method, Private).Invoke(map, null);

        private GameObject Create(string name, params System.Type[] components)
        {
            var value = new GameObject(name, components);
            objects.Add(value);
            return value;
        }
    }
}
