using System;
using System.Collections.Generic;
using SubTerra.App.Audio;
using SubTerra.App.UI.PlayerStatus;
using SubTerra.App.Core.Data;
using SubTerra.App.Economy;
using SubTerra.App.Inventory;
using SubTerra.App.State;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using SubTerra.Shared.Localization;

namespace SubTerra.App.UI.Building
{
    /// <summary>
    /// 시설 목록·선택·비용 가능 여부를 관리한다.
    /// 위치 판정은 A의 DTO를 소비만 하며 설치나 자원 상태를 직접 변경하지 않는다.
    /// </summary>
    public sealed class BuildingMenuPresenter
    {
        private readonly IBuildingMenuView view;
        private readonly List<BuildingMenuItemReadModel> items = new();

        private GameDataCatalog catalog;
        private IResourceWallet wallet;
        private InventoryService inventory;
        private IBuildingPlacementPort placement;
        private GameState gameState;
        private BuildingData selected;
        private BuildingPlacementResultDto latestPlacement;
        private bool unbinding;

        public bool IsBound => catalog != null && placement != null;
        public string SelectedBuildingId => selected != null ? selected.Id : string.Empty;

        public BuildingMenuPresenter(IBuildingMenuView view)
        {
            this.view = view;
        }

        public void Bind(
            GameDataCatalog dataCatalog,
            IResourceWallet resourceWallet,
            InventoryService inventoryService,
            IBuildingPlacementPort placementPort,
            GameState state)
        {
            Unbind();
            catalog = dataCatalog;
            wallet = resourceWallet;
            inventory = inventoryService;
            placement = placementPort;
            gameState = state;

            if (inventory != null)
            {
                inventory.InventoryChanged += OnInventoryChanged;
            }

            if (placement != null)
            {
                placement.PlacementChanged += OnPlacementChanged;
            }

            LocalizationService.LanguageChanged += RefreshLanguage;
            RefreshList();
            ClearSelectionState();
        }

        public void Unbind()
        {
            if (unbinding)
            {
                return;
            }

            unbinding = true;
            try
            {
                LocalizationService.LanguageChanged -= RefreshLanguage;
                if (inventory != null)
                {
                    inventory.InventoryChanged -= OnInventoryChanged;
                }

                if (placement != null)
                {
                    placement.PlacementChanged -= OnPlacementChanged;
                    placement.CancelPreview();
                }

                ClearSelectionState();
                catalog = null;
                wallet = null;
                inventory = null;
                placement = null;
                gameState = null;
                items.Clear();
                view?.SetBuildingList(Array.Empty<BuildingMenuItemReadModel>());
            }
            finally
            {
                unbinding = false;
            }
        }

        public bool SelectBuilding(string buildingId)
        {
            if (catalog == null
                || placement == null
                || string.IsNullOrEmpty(buildingId)
                || !catalog.TryGetBuilding(buildingId, out var data)
                || data == null
                || data.RuntimePrefab == null)
            {
                view?.SetStatusMessage(LocalizationService.Get("building.menu.selection.unavailable"));
                return false;
            }

            if (selected != null)
            {
                placement.CancelPreview();
            }

            selected = data;
            latestPlacement = new BuildingPlacementResultDto
            {
                state = BuildingPlacementState.Previewing,
                buildingId = data.Id
            };

            if (!placement.BeginPreview(data.Id))
            {
                view?.SetStatusMessage(LocalizationService.Get("building.menu.preview.failed"));
                ClearSelectionState();
                return false;
            }

            gameState?.SetBuildingSelection(data.Id, ItemDisplayNames.PreferDisplay(data.Id, data.DisplayName));
            view?.SetSelection(CreateItem(data));
            view?.SetStatusMessage(string.Empty);
            RefreshAvailability();
            return true;
        }

        public void CancelSelection()
        {
            // B-181: 건설창을 닫아 취소하는 플레이어 경로. 들고 있던 시설이 있으면 취소음을 낸다.
            if (placement is IBuildingFacilityMovePort movePort && movePort.IsMoveMode)
            {
                movePort.CancelMove(true);
            }
            else
            {
                placement?.CancelPreview();
            }

            ClearSelectionState();
            // B-191: 취소 문구는 띄우지 않고 상태 칸을 비워 기본 안내로 돌아간다.
            view?.SetStatusMessage(string.Empty);
        }

        private void RefreshList()
        {
            items.Clear();
            if (catalog != null && catalog.Buildings != null)
            {
                for (var i = 0; i < catalog.Buildings.Count; i++)
                {
                    var data = catalog.Buildings[i];
                    if (data != null)
                    {
                        items.Add(CreateItem(data));
                    }
                }
            }

            view?.SetBuildingList(items);
        }

        private BuildingMenuItemReadModel CreateItem(BuildingData data)
        {
            var snapshot = inventory?.GetSnapshot();
            var costs = new List<BuildingCostReadModel>();
            if (data.BuildCosts != null)
            {
                for (var i = 0; i < data.BuildCosts.Count; i++)
                {
                    var cost = data.BuildCosts[i];
                    costs.Add(new BuildingCostReadModel(
                        cost.ItemId,
                        cost.Quantity,
                        snapshot?.GetQuantity(cost.ItemId) ?? 0,
                        ResolveItemIcon(cost.ItemId)));
                }
            }

            return new BuildingMenuItemReadModel(
                data.Id,
                data.DisplayName,
                data.Description,
                data.Icon,
                data.PowerDraw,
                costs);
        }

        private UnityEngine.Sprite ResolveItemIcon(string itemId)
        {
            return catalog != null
                && catalog.TryGetInventoryItem(itemId, out var mineral)
                && mineral != null
                    ? mineral.Icon
                    : null;
        }

        private void OnInventoryChanged(InventorySnapshot _) => RefreshContent();

        private void RefreshLanguage()
        {
            RefreshContent();
            if (latestPlacement?.state == BuildingPlacementState.Failed)
            {
                var canAfford = wallet != null && selected != null
                    && wallet.CanAfford(ItemCostMapping.ToDtoList(selected.BuildCosts));
                var reason = wallet != null && !canAfford ? "cannot_afford" : latestPlacement.reasonId;
                view?.SetStatusMessage(FormatPlacementReason(reason, true));
            }
        }

        private void RefreshContent()
        {
            RefreshList();
            if (selected != null)
            {
                view?.SetSelection(CreateItem(selected));
                RefreshAvailability();
            }
        }

        private void OnPlacementChanged(BuildingPlacementResultDto result)
        {
            if (result == null || selected == null)
            {
                return;
            }

            // 다른 Preview의 늦은 이벤트가 현재 선택 UI를 덮어쓰지 못하게 한다.
            if (!string.IsNullOrEmpty(result.buildingId) && result.buildingId != selected.Id)
            {
                return;
            }

            latestPlacement = result;
            RefreshAvailability();

            if (result.state == BuildingPlacementState.Placed)
            {
                // B-191: 설치 완료 문구는 띄우지 않는다. 설치음은 배치 브리지가 그대로 낸다.
                view?.SetStatusMessage(string.Empty);
                ClearSelectionState();
            }
            else if (result.state == BuildingPlacementState.Failed)
            {
                var resourceShort = wallet != null && selected != null
                    && !wallet.CanAfford(ItemCostMapping.ToDtoList(selected.BuildCosts));
                var message = FormatPlacementReason(resourceShort ? "cannot_afford" : result.reasonId, true);
                view?.SetStatusMessage(message);
                PlayerStatusWarnings.Current?.ShowWarning("building.placement-failed", message);
                // B-168: 마우스 클릭·C 단축키 실패가 모두 여기로 온다. 다시 시도할 때마다 난다.
                FailureFeedback.Play(
                    BuildingPlacementSfx.ResolveFailure(resourceShort, result.reasonId),
                    BuildingPlacementSfx.PlaceFailureKey);
            }
            else if (result.state == BuildingPlacementState.Cancelled)
            {
                ClearSelectionState();
            }
        }

        private void RefreshAvailability()
        {
            if (selected == null)
            {
                return;
            }

            var costs = ItemCostMapping.ToDtoList(selected.BuildCosts);
            var canAfford = wallet != null && wallet.CanAfford(costs);
            var message = FormatPlacementReason(canAfford ? latestPlacement?.reasonId : "cannot_afford", false);

            view?.SetAvailability(new BuildingAvailabilityReadModel(
                latestPlacement?.state ?? BuildingPlacementState.Previewing,
                canAfford,
                message));
        }

        private void ClearSelectionState()
        {
            selected = null;
            latestPlacement = null;
            gameState?.SetBuildingSelection(string.Empty);
            view?.ClearSelection();
            view?.SetAvailability(new BuildingAvailabilityReadModel(
                BuildingPlacementState.None,
                false,
                string.Empty));
        }

        private static string FormatPlacementReason(string reasonId, bool failed)
        {
            switch (reasonId)
            {
                case "occupied":
                    return LocalizationService.Get("building.menu.placement.occupied");
                case "elevator_space":
                    return LocalizationService.Get("building.menu.placement.elevator_space");
                case "missing_ground":
                    return LocalizationService.Get("building.menu.placement.missing_ground");
                case "invalid_definition":
                    return LocalizationService.Get("building.menu.placement.invalid_definition");
                case "instantiate_failed":
                    return LocalizationService.Get("building.menu.placement.instantiate_failed");
                case "spend_failed":
                    return LocalizationService.Get("building.menu.placement.spend_failed");
                case "cannot_afford":
                    return BuildingMenuDisplayFormatter.Detail(BuildingAvailabilityDisplayKind.NeedResources, string.Empty);
                case "wallet_unavailable":
                    return LocalizationService.Get("building.menu.placement.wallet_unavailable");
                case "no_selection":
                    return LocalizationService.Get("building.menu.placement.no_selection");
                case "out_of_range":
                    return LocalizationService.Get("building.menu.placement.out_of_range");
                case "outside_allowed_area":
                    return LocalizationService.Get("building.menu.placement.outside_allowed_area");
                default:
                    return failed ? LocalizationService.Get("building.menu.placement.failed") : string.Empty;
            }
        }
    }
}
