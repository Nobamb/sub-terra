using System.Collections.Generic;
using NUnit.Framework;
using SubTerra.Gameplay.Power;
using SubTerra.Shared;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SubTerra.Gameplay.Hazards.Tests
{
    /// <summary>B-231: 조명 시설의 노멀맵 광원은 후광과 같은 밝기 비율로 움직이고 판정은 바꾸지 않는다.</summary>
    public sealed class LightNormalLight2DTests
    {
        private readonly List<GameObject> spawned = new();
        private bool previousReduceMotion;

        [SetUp]
        public void SetUp()
        {
            previousReduceMotion = AccessibilityPreferences.ReduceMotion;
            AccessibilityPreferences.ReduceMotion = true;
            LightHaloVisual.ResetBudgetForTests();
            LightNormalLight2D.ResetBudgetForTests();
            GasVisionClearanceSource.Viewer = null;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in spawned)
            {
                if (go != null) Object.DestroyImmediate(go);
            }

            spawned.Clear();
            AccessibilityPreferences.ReduceMotion = previousReduceMotion;
            LightHaloVisual.ResetBudgetForTests();
            LightNormalLight2D.ResetBudgetForTests();
            GasVisionClearanceSource.Viewer = null;
        }

        [Test]
        public void LightUsesNormalMapsWithoutShadows()
        {
            var light = LitLight(CreateHalo(Vector3.zero), 1);

            // 공개 setter가 없어 직렬화 필드로 넣은 값이다. URP 필드 이름이 바뀌면 여기서 잡힌다.
            Assert.That(light.normalMapQuality, Is.EqualTo(Light2D.NormalMapQuality.Fast));
            Assert.That(light.normalMapDistance, Is.EqualTo(GasVisualRules.LightNormalDistance).Within(0.0001f));
            Assert.That(light.lightType, Is.EqualTo(Light2D.LightType.Point));
            Assert.That(light.blendStyleIndex, Is.EqualTo(0), "Multiply");
            Assert.That(light.shadowsEnabled, Is.False);
            Assert.That(light.volumetricEnabled, Is.False);
            Assert.That(light.lightCookieSprite, Is.Not.Null, "램프 바로 앞을 낮추는 마스크");
            Assert.That(light.targetSortingLayers, Does.Contain(SortingLayer.NameToID("Default")));
            Assert.That(light.pointLightOuterRadius, Is.EqualTo(GasVisualRules.LightClearRadiusBlocks));
        }

        [Test]
        public void LampLightFollowsTheMinerNotThePower()
        {
            var halo = CreateHalo(Vector3.zero);
            var facility = halo.GetComponentInParent<PowerFacility>();
            Assert.That(LitLight(halo, 1).intensity, Is.EqualTo(GasVisualRules.LightNormalIntensity * 0.3f).Within(0.0001f));

            facility.SetVisualSupplyRange(true);
            facility.SetSupplyRangePowered(true, false);
            Assert.That(LitLight(halo, 2).intensity, Is.EqualTo(GasVisualRules.LightNormalIntensity * 0.3f).Within(0.0001f));

            var miner = PlaceMiner(Vector3.zero);
            Assert.That(LitLight(halo, 3).intensity, Is.EqualTo(GasVisualRules.LightNormalIntensity * 0.6f).Within(0.0001f));
            miner.position = new Vector3(6f, 0f, 0f);
            Assert.That(LitLight(halo, 4).intensity, Is.EqualTo(GasVisualRules.LightNormalIntensity * 0.3f).Within(0.0001f));
        }

        [Test]
        public void MinerLightCoversOnlyTheVisionCircleAndYieldsToLamps()
        {
            var miner = PlaceMiner(new Vector3(20f, 0f, 0f));
            var light = MinerNormalLight.EnsureFor(miner);
            Assert.That(MinerNormalLight.EnsureFor(miner), Is.SameAs(light), "하나만 만든다");
            light.Tick(1f);
            Assert.That(light.Light.enabled, Is.True);
            Assert.That(light.Light.intensity, Is.EqualTo(GasVisualRules.LightNormalIntensity * 0.3f).Within(0.0001f));
            Assert.That(light.Light.pointLightOuterRadius, Is.EqualTo(GasVisualRules.MinerLightRadius));
            Assert.That(light.Light.normalMapQuality, Is.EqualTo(Light2D.NormalMapQuality.Fast));
            Assert.That(light.Light.lightCookieSprite, Is.Not.Null, "광부 자신은 밝히지 않는 마스크");

            CreateHalo(new Vector3(20f, 0f, 0f));
            light.Tick(1f);
            Assert.That(light.Light.enabled, Is.False, "조명 안에서는 조명 빛만 남는다");
            miner.position = new Vector3(40f, 0f, 0f);
            light.Tick(1f);
            Assert.That(light.Light.enabled, Is.True);
        }

        [Test]
        public void DisabledLampTurnsTheLightOff()
        {
            var halo = CreateHalo(Vector3.zero);
            var light = LitLight(halo, 1);
            halo.transform.parent.GetComponentInChildren<GasVisionClearanceSource>().enabled = false;
            halo.Tick(1f, 1f, 2, null);
            halo.Tick(1f, 1f, 3, null);

            Assert.That(light.enabled, Is.False, "조명이 꺼졌는데 빛이 남으면 안 된다");
        }

        [Test]
        public void RevealSpreadsLightTogetherWithHalo()
        {
            AccessibilityPreferences.ReduceMotion = false;
            var halo = CreateHalo(Vector3.zero);
            var source = halo.transform.parent.GetComponentInChildren<GasVisionClearanceSource>();
            source.BeginReveal();
            source.AdvanceReveal(RangeSpreadMath.LightSpreadSeconds * 0.3f);
            var light = LitLight(halo, 1);

            Assert.That(source.IsRevealing, Is.True);
            Assert.That(light.pointLightOuterRadius, Is.EqualTo(source.VisualRadius));
            Assert.That(light.pointLightOuterRadius, Is.LessThan(source.Radius));
            Assert.That(light.intensity, Is.EqualTo(GasVisualRules.LightNormalIntensity * halo.CurrentGlow).Within(0.0001f));

            source.AdvanceReveal(10f);
            halo.Tick(1f, 1f, 2, null);
            Assert.That(light.pointLightOuterRadius, Is.EqualTo(source.Radius));
        }

        [Test]
        public void FlickerDimsLightAndHaloByTheSameRatio()
        {
            var halo = CreateHalo(Vector3.zero);
            var dim = halo.transform.parent.gameObject.AddComponent<FacilityVisualDim>();
            var light = LitLight(halo, 16);
            var fullLight = light.intensity;
            var fullHalo = halo.CurrentAlpha;

            dim.Multiplier = 0.35f;
            halo.Tick(1f, 1f, 17, null);

            Assert.That(light.intensity / fullLight, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(halo.CurrentAlpha / fullHalo, Is.EqualTo(0.35f).Within(0.001f));
        }

        [Test]
        public void HaloIsLoweredOnlyWhileTheNormalLightIsOn()
        {
            var halo = CreateHalo(Vector3.zero);
            LitLight(halo, 1);
            Assert.That(halo.CurrentAlpha, Is.EqualTo(
                GasVisualRules.LightHaloOpacity * GasVisualRules.LightHaloScaleWithNormalLight
                    * GasVisualRules.LightAwayLevel).Within(0.0001f));
        }

        [Test]
        public void LightsBeyondTheCapStayOffAndKeepTheFullHalo()
        {
            var lit = 0;
            LightHaloVisual last = null;
            for (var i = 0; i <= GasVisualRules.MaxVisibleNormalLights; i++)
            {
                last = CreateHalo(new Vector3(i * 0.1f, 0f, 0f));
                last.Tick(1f, 1f, 5, null);
                if (last.NormalLight.Light.enabled) lit++;
            }

            Assert.That(lit, Is.EqualTo(GasVisualRules.MaxVisibleNormalLights));
            Assert.That(last.NormalLight.Light.enabled, Is.False);
            Assert.That(last.CurrentAlpha, Is.EqualTo(GasVisualRules.LightHaloOpacity * GasVisualRules.LightAwayLevel).Within(0.0001f));
        }

        [Test]
        public void OffscreenLightIsDisabled()
        {
            var halo = CreateHalo(Vector3.zero);
            var light = LitLight(halo, 1);
            var cameraObject = Track(new GameObject("Camera"));
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            cameraObject.transform.position = new Vector3(500f, 0f, -10f);

            halo.Tick(1f, 1f, 2, camera);
            Assert.That(light.enabled, Is.False);

            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            halo.Tick(1f, 1f, 3, camera);
            Assert.That(light.enabled, Is.True);
        }

        [Test]
        public void RemovingTheFacilityRemovesTheLightAndRebuildMakesOne()
        {
            var halo = CreateHalo(Vector3.zero);
            var light = LitLight(halo, 1);
            halo.Tick(1f, 1f, 2, null);
            Assert.That(halo.transform.parent.GetComponentsInChildren<Light2D>(true), Has.Length.EqualTo(1));

            Object.DestroyImmediate(halo.transform.parent.gameObject);
            Assert.That(light == null, Is.True);
            Assert.That(LitLight(CreateHalo(Vector3.zero), 3).enabled, Is.True);
        }

        [Test]
        public void JudgementRadiusIgnoresTheLight()
        {
            var halo = CreateHalo(Vector3.zero);
            LitLight(halo, 1);
            var source = halo.transform.parent.GetComponentInChildren<GasVisionClearanceSource>();
            Assert.That(source.Radius, Is.EqualTo(5f));
            Assert.That(source.Contains(new Vector2(4.9f, 0f)), Is.True);
            Assert.That(source.Contains(new Vector2(5.1f, 0f)), Is.False);
        }

        private static Light2D LitLight(LightHaloVisual halo, int frame)
        {
            halo.Tick(1f, 1f, frame, null);
            Assert.That(halo.NormalLight, Is.Not.Null);
            var light = halo.NormalLight.Light;
            Assert.That(light.enabled, Is.True);
            return light;
        }

        private LightHaloVisual CreateHalo(Vector3 position)
        {
            var root = Track(new GameObject("TestLight"));
            root.transform.position = position;
            root.AddComponent<PowerNode>();
            root.AddComponent<PowerFacility>();
            var clearance = new GameObject("GasClearance");
            clearance.transform.SetParent(root.transform, false);
            var source = clearance.AddComponent<GasVisionClearanceSource>();
            var halo = LightHaloVisual.EnsureFor(source);
            return halo;
        }

        private Transform PlaceMiner(Vector3 position)
        {
            var miner = Track(new GameObject("Miner")).transform;
            miner.position = position;
            GasVisionClearanceSource.Viewer = miner;
            return miner;
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }
    }
}
