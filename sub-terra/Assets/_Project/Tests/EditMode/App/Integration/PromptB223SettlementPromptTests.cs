using System.Collections.Generic;
using NUnit.Framework;
using SubTerra.App.Core.Data;
using SubTerra.App.Integration;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.Shared;
using SubTerra.Shared.Localization;
using UnityEngine;

namespace SubTerra.App.Tests.Integration
{
    // B-223: 자원 정산기 앞에서 HUD에 "상호작용: 광물 정산" 안내를 띄우지 않는다.
    public sealed class PromptB223SettlementPromptTests
    {
        private GameLanguage previousLanguage;

        [SetUp]
        public void SetUp()
        {
            previousLanguage = LocalizationService.Current;
        }

        [TearDown]
        public void TearDown()
        {
            LocalizationService.SetLanguage(previousLanguage);
        }

        [TestCase(GameLanguage.Korean)]
        [TestCase(GameLanguage.English)]
        public void SettlementInRange_Active_InteractionPromptStaysEmpty(GameLanguage language)
        {
            LocalizationService.SetLanguage(language);
            var host = new GameObject("PromptB223_HazardBridge");
            try
            {
                var state = GameState.CreateNew();
                var bridge = host.AddComponent<GameplayHazardStatusBridge>();
                bridge.BindGameState(state);

                bridge.ApplyOutpostStatus(CreateSettlementStatus());

                Assert.That(state.InteractionPrompt, Is.Empty);
                Assert.That(state.InteractionPrompt, Does.Not.Contain("광물 정산"));
                Assert.That(state.InteractionPrompt, Does.Not.Contain("Settle minerals"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void SettlementInRange_LanguageChanged_InteractionPromptStaysEmpty()
        {
            LocalizationService.SetLanguage(GameLanguage.Korean);
            var host = new GameObject("PromptB223_HazardBridge_Language");
            try
            {
                var state = GameState.CreateNew();
                var bridge = host.AddComponent<GameplayHazardStatusBridge>();
                bridge.BindGameState(state);
                bridge.ApplyOutpostStatus(CreateSettlementStatus());

                LocalizationService.SetLanguage(GameLanguage.English);
                Assert.That(state.InteractionPrompt, Is.Empty);

                LocalizationService.SetLanguage(GameLanguage.Korean);
                Assert.That(state.InteractionPrompt, Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(GameLanguage.Korean, true)]
        [TestCase(GameLanguage.Korean, false)]
        [TestCase(GameLanguage.English, true)]
        [TestCase(GameLanguage.English, false)]
        public void DroneRescuePrompt_PreservesInteractionPrompt(
            GameLanguage language,
            bool usedCheckpoint)
        {
            LocalizationService.PreviewLanguage(GameLanguageCodes.ToCode(language), () =>
            {
                foreach (var expected in new[] { string.Empty, "Other" })
                {
                    var state = GameState.CreateNew();
                    var director = new DemoObjectiveDirector();
                    director.BindGameState(state);
                    state.SetInteractionPrompt(expected);

                    director.OnGameplayEvent(new GameplayEventDto
                    {
                        type = GameplayEventType.PlayerRescued,
                        playerRescue = new PlayerRescueResultDto { usedCheckpoint = usedCheckpoint }
                    });

                    Assert.That(state.InteractionPrompt, Is.EqualTo(expected));
                }
            });
        }

        private static OutpostStatusDto CreateSettlementStatus()
        {
            return new OutpostStatusDto
            {
                isActive = true,
                isInInteractionRange = true,
                interactionFacilityInstanceId = "settlement.1",
                interactionFacilityBuildingId = DataIds.Buildings.SettlementBasic,
                connectedFacilities = new List<ConnectedFacilityStatusDto>
                {
                    new ConnectedFacilityStatusDto
                    {
                        instanceId = "settlement.1",
                        buildingId = DataIds.Buildings.SettlementBasic,
                        isActive = true
                    }
                }
            };
        }
    }
}
