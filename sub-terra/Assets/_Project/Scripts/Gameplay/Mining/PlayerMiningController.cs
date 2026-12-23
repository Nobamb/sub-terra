using System.Collections.Generic;
using SubTerra.Gameplay.Player;
using SubTerra.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace SubTerra.Gameplay.Mining
{
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerMiningController : MonoBehaviour
    {
        [SerializeField] private MiningSystem miningSystem;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string mineActionPath = "Player/Attack";
        public const float DefaultReach = 1.35f;
        [SerializeField, Min(0f)] private float reach = DefaultReach;

        private PlayerMovement movement;
        private InputAction mineAction;
        private bool startPending;
        private bool pendingPointerTarget;
        private Vector2 pendingWorldPoint;
        private Vector2 pendingDirection;
        private Vector2 lastMiningDirection;
        private bool miningInputPressedLastFrame;
        private PlayerAnimationController animationController;
        private MiningDebrisVisual debrisVisual;
        private MiningSystem debrisMiningSystem;
        private MiningSystem animationMiningSystem;
        private static readonly List<RaycastResult> PointerHits = new(8);
        private System.Func<bool> pointerMiningBlocker;
        private System.Func<bool> gameplayInputBlocker;
        private bool IsGameplayInputBlocked => gameplayInputBlocker?.Invoke() == true;
        private bool pointerClaimedByPlacement;
        private bool pointerClaimedByDrone;
        private bool enterMiningSuppressed;
        private float enterGuardUntil;
        private bool briefingMiningSuppressed;

        public void GuardBriefingSubmit()
        {
            // The close input belongs to the briefing, not to any mining source.
            briefingMiningSuppressed = true;
            enterGuardUntil = Time.unscaledTime + 0.35f;
            startPending = false;
            miningInputPressedLastFrame = false;
            lastMiningDirection = Vector2.zero;
            SuppressEnterUntilReleased();
        }
        private bool activeMiningOnLadder;
        private bool hasMiningAnimationContext;
        private bool wasHitStunned;
        private readonly MiningTargetPriority targetPriority = new MiningTargetPriority();
        private MiningTargetReticle reticle;
        private Vector2 lastReticleDirection;
        private Vector2? lastReticlePointer;
        private bool reticleErrorLogged;

        /// <summary>B-202: 과녁이 키보드 목표와 마우스 호버 중 누구를 따르는지(가장 최근 입력).</summary>
        public MiningTargetPriority TargetPriority => targetPriority;
        public MiningTargetReticle Reticle => reticle;

        /// <summary>B-166: 창을 Enter로 확인한 뒤 그 누르기가 채굴로 이어지지 않게, Enter를 한 번 뗄 때까지 채굴 키로 보지 않는다.</summary>
        public void SuppressEnterUntilReleased()
        {
            enterMiningSuppressed = true;
        }

        public void SetPointerMiningBlocker(System.Func<bool> blocker)
        {
            pointerMiningBlocker = blocker;
        }

        public void SetGameplayInputBlocker(System.Func<bool> blocker)
        {
            gameplayInputBlocker = blocker;
        }

        public bool CanPrioritizePointerMining(Vector2 worldPoint)
        {
            return isActiveAndEnabled
                && !IsGameplayInputBlocked
                && !ControlPreferences.IsSettingsOpen
                && movement != null
                && miningSystem != null
                && IsLadderPointerTargetAllowed(worldPoint)
                && miningSystem.CanStartMiningAtWorldPoint(worldPoint, movement.Position, reach);
        }

        public void SuppressPointerUntilReleased()
        {
            pointerClaimedByDrone = true;
        }

        public bool IsMining => miningSystem != null && miningSystem.IsMining;
        public float Reach => reach;

        /// <summary>B-164: 채굴 키를 새로 누른 순간(누르기 시작·방향 바꿈). 실패음 반복 판정을 풀 때 쓴다.</summary>
        public event System.Action MiningPressed;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            animationController = GetComponentInChildren<PlayerAnimationController>(true);
            if (inputActions != null) mineAction = inputActions.FindAction(mineActionPath, false);
            EnsureDebrisVisual();
        }

        private void OnEnable()
        {
            mineAction?.Enable();
            BindAnimationEvents();
        }

        private void OnDisable()
        {
            mineAction?.Disable();
            miningSystem?.CancelMining();
            if (animationMiningSystem != null)
                animationMiningSystem.ProgressChanged -= HandleAnimationProgress;
            animationMiningSystem = null;
            if (animationController != null) animationController.SetMining(false);
            startPending = false;
            miningInputPressedLastFrame = false;
            lastMiningDirection = Vector2.zero;
            hasMiningAnimationContext = false;
            wasHitStunned = false;
            lastReticleDirection = Vector2.zero;
            lastReticlePointer = null;
            targetPriority.Reset();
            if (reticle != null) reticle.Present(false, default, Vector2.one, 0f);
        }

        private void Update()
        {
            if (IsGameplayInputBlocked)
            {
                startPending = false;
                miningInputPressedLastFrame = false;
                lastMiningDirection = Vector2.zero;
                miningSystem?.CancelMining();
                animationController?.SetMining(false);
                return;
            }
            if (IsBriefingMiningBlocked()) return;

            if (Mouse.current == null || !Mouse.current.leftButton.isPressed)
            {
                pointerClaimedByPlacement = false;
                pointerClaimedByDrone = false;
            }
            else if (pointerMiningBlocker != null && pointerMiningBlocker())
                pointerClaimedByPlacement = true;

            EnsureDebrisVisual();
            BindAnimationEvents();
            if (miningSystem == null)
            {
                animationController?.SetMining(false);
                return;
            }

            // 사다리/바닥 전환과 등반·점프는 역재생 없이 즉시 끊는다.
            bool onLadder = animationController != null && animationController.CanMineOnLadder;
            if (hasMiningAnimationContext && miningSystem.IsMining
                && ((activeMiningOnLadder != onLadder)
                    || (activeMiningOnLadder && (movement.IsMovementRequested || movement.IsJumpInProgress))))
            {
                miningSystem.CancelMining();
                if (animationController != null) animationController.InterruptMining();
                startPending = false;
                hasMiningAnimationContext = false;
                return;
            }

            if (HandleHitStun())
            {
                return;
            }

            if (ControlPreferences.IsSettingsOpen)
            {
                miningSystem.CancelMining();
                startPending = false;
                miningInputPressedLastFrame = false;
                lastMiningDirection = Vector2.zero;
                if (animationController != null) animationController.SetMining(false);
                return;
            }

            // 설치가 성공해 선택이 풀려도 같은 누르기 동작은 채굴로 재사용하지 않는다.
            if (pointerClaimedByPlacement && pendingPointerTarget)
            {
                miningSystem.CancelMining();
                startPending = false;
                pendingPointerTarget = false;
                miningInputPressedLastFrame = false;
            }

            Vector2 direction = PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme);
            bool miningInputPressed = IsMiningInputPressed();
            bool directionChanged = direction != Vector2.zero && direction != lastMiningDirection;
            if (miningInputPressed && (!miningInputPressedLastFrame || directionChanged))
            {
                MiningPressed?.Invoke();
            }

            if (directionChanged)
            {
                miningSystem.CancelMining();
                CaptureCurrentTarget();
            }
            lastMiningDirection = direction;
            if (miningInputPressed && !miningInputPressedLastFrame && !miningSystem.IsMining)
            {
                CaptureCurrentTarget();
            }

            miningInputPressedLastFrame = miningInputPressed;
            if (movement.IsMovementRequested)
            {
                startPending = false;
                miningSystem.CancelMining();
                animationController?.SetMining(false);
                miningSystem.ClearFailureIfDirectionalTargetMineable(
                    movement.Position,
                    movement.FacingDirection,
                    reach);
                return;
            }

            if (!miningSystem.IsMining && startPending)
            {
                startPending = false;
                TryStartPendingTarget();
            }

            if (!miningSystem.IsMining)
            {
                animationController?.SetMining(false);
                return;
            }

            ShowMiningAnimation();
            miningSystem.TickMining(Time.deltaTime, movement.Position, reach);
        }

        /// <summary>
        /// B-210: 피격 경직 중에는 채굴 진행을 멈추고 새 채굴을 받지 않는다(진행도는 그대로 둔다).
        /// 경직이 끝날 때 채굴 버튼을 계속 누르고 있으면 이어서 채굴하고(그림은 ResumeAfterDamage),
        /// 떼었으면 그 블록 채굴을 끝낸다. 버튼만 누르고 있던 경우에는 새 목표를 다시 잡는다.
        /// </summary>
        private bool HandleHitStun()
        {
            if (movement.IsHitStunned)
            {
                wasHitStunned = true;
                startPending = false;
                miningInputPressedLastFrame = IsMiningInputPressed();
                lastMiningDirection = PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme);
                return true;
            }

            if (!wasHitStunned)
            {
                return false;
            }

            wasHitStunned = false;
            bool held = IsMiningInputPressed();
            miningInputPressedLastFrame = held;
            if (miningSystem.IsMining && !held)
            {
                miningSystem.CancelMining();
                if (animationController != null) animationController.SetMining(false);
                hasMiningAnimationContext = false;
            }
            else if (!miningSystem.IsMining && held)
            {
                CaptureCurrentTarget();
            }

            return false;
        }

        private void LateUpdate()
        {
            try
            {
                UpdateTargetReticle(Time.unscaledDeltaTime);
                reticleErrorLogged = false;
            }
            catch (System.Exception exception)
            {
                // 일시적인 초기화 실패가 이후 모든 프레임의 표시를 막지 않게 한다.
                if (!reticleErrorLogged) Debug.LogException(exception, this);
                reticleErrorLogged = true;
                if (reticle != null) reticle.Present(false, default, Vector2.one, 0f);
            }
        }

        private void UpdateTargetReticle(float deltaTime)
        {
            if (reticle == null)
            {
                reticle = GetComponent<MiningTargetReticle>();
                if (reticle == null) reticle = gameObject.AddComponent<MiningTargetReticle>();
            }

            Tilemap map = miningSystem != null ? miningSystem.ForegroundTilemap : null;
            if (map == null || movement == null || IsGameplayInputBlocked || ControlPreferences.IsSettingsOpen
                || BuildingPlacementActivity.IsActive)
            {
                reticle.Present(false, default, Vector2.one, deltaTime);
                return;
            }

            TrackTargetPriority();
            bool hasTarget = TryResolveReticleCell(out Vector3Int cell);
            reticle.Present(hasTarget, hasTarget ? map.GetCellCenterWorld(cell) : default, map.cellSize, deltaTime);
        }

        private void TrackTargetPriority()
        {
            Vector2 direction = PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme);
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                // 위치만 갱신되고 delta가 0인 입력도 실제 호버 이동으로 본다.
                Vector2 position = mouse.position.ReadValue();
                if ((lastReticlePointer.HasValue && lastReticlePointer.Value != position)
                    || mouse.delta.ReadValue().sqrMagnitude > 0f || mouse.leftButton.wasPressedThisFrame)
                    targetPriority.NotePointerInput();
                lastReticlePointer = position;
            }
            else lastReticlePointer = null;

            bool enterPressed = Keyboard.current != null
                && Keyboard.current.enterKey.wasPressedThisFrame
                && !enterMiningSuppressed;
            if (enterPressed || (direction != Vector2.zero && direction != lastReticleDirection))
            {
                targetPriority.NoteKeyboardInput();
            }

            lastReticleDirection = direction;
        }

        /// <summary>
        /// 과녁을 띄울 칸. 채굴 중이면 그 칸, 마우스가 우선이고 호버 칸이 유효하면 그 칸, 그 외에는 키보드 목표.
        /// 사거리·지형만 보며 전력 부족으로는 숨기지 않는다.
        /// </summary>
        public bool TryResolveReticleCell(out Vector3Int cell)
        {
            cell = default;
            if (miningSystem == null || movement == null) return false;
            if (miningSystem.IsMining)
            {
                cell = miningSystem.ActiveCell;
                return miningSystem.IsCellInRange(cell, movement.Position, reach)
                    && miningSystem.IsTargetTerrainMineable(cell);
            }

            if (targetPriority.Source == MiningTargetSource.Pointer)
            {
                var mouse = Mouse.current;
                var camera = Camera.main;
                if (mouse != null && camera != null
                    && !pointerClaimedByPlacement && !pointerClaimedByDrone && !IsPointerOverUi())
                {
                    Vector3 world = camera.ScreenToWorldPoint(mouse.position.ReadValue());
                    if (TryResolvePointerReticleCell(world, out cell)) return true;
                }
            }

            return TryResolveKeyboardReticleCell(out cell);
        }

        public bool TryResolveKeyboardReticleCell(out Vector3Int cell)
        {
            cell = default;
            if (miningSystem == null || movement == null) return false;
            bool onLadder = animationController != null && animationController.CanMineOnLadder;
            return miningSystem.TryGetKeyboardTarget(
                    movement.Position,
                    movement.FacingDirection,
                    PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme),
                    onLadder,
                    reach,
                    out cell)
                && miningSystem.IsTargetTerrainMineable(cell);
        }

        public bool TryResolvePointerReticleCell(Vector2 worldPoint, out Vector3Int cell)
        {
            cell = default;
            if (miningSystem == null || movement == null) return false;
            bool onLadder = animationController != null && animationController.CanMineOnLadder;
            return miningSystem.TryGetPointerTarget(worldPoint, movement.Position, onLadder, reach, out cell)
                && miningSystem.IsTargetTerrainMineable(cell);
        }

        private void EnsureDebrisVisual()
        {
            // Integration may supply the mining system after this controller's Awake.
            if (miningSystem == null || debrisMiningSystem == miningSystem) return;
            if (debrisVisual == null) debrisVisual = GetComponent<MiningDebrisVisual>();
            if (debrisVisual == null) debrisVisual = gameObject.AddComponent<MiningDebrisVisual>();
            debrisVisual.Configure(miningSystem, transform);
            debrisMiningSystem = miningSystem;
        }

        private void BindAnimationEvents()
        {
            if (animationMiningSystem == miningSystem) return;
            if (animationMiningSystem != null)
                animationMiningSystem.ProgressChanged -= HandleAnimationProgress;
            animationMiningSystem = miningSystem;
            if (animationMiningSystem != null)
                animationMiningSystem.ProgressChanged += HandleAnimationProgress;
        }

        private void HandleAnimationProgress(MiningProgressState progress)
        {
            if (animationController == null) return;
            if (progress.Phase == MiningPhase.Mining) ShowMiningAnimation();
            else if (progress.Phase == MiningPhase.Completed) animationController.NotifyMiningCompleted();
            else if (progress.Phase == MiningPhase.Cancelled) animationController.SetMining(false);
            if (progress.Phase != MiningPhase.Mining) hasMiningAnimationContext = false;
        }

        private void ShowMiningAnimation()
        {
            if (animationController == null) return;
            if (!hasMiningAnimationContext)
            {
                activeMiningOnLadder = animationController.CanMineOnLadder;
                hasMiningAnimationContext = true;
            }
            if (activeMiningOnLadder && miningSystem.ForegroundTilemap != null)
            {
                var playerCell = miningSystem.ForegroundTilemap.WorldToCell(movement.Position);
                animationController.SetLadderMining(miningSystem.ActiveCell.x - playerCell.x);
            }
            else animationController.SetMining(true);
        }

        private bool IsBriefingMiningBlocked()
        {
            if (!briefingMiningSuppressed) return false;
            var keyboard = Keyboard.current;
            if (Time.unscaledTime < enterGuardUntil
                || (keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed
                    || keyboard.escapeKey.isPressed))
                || (Mouse.current?.leftButton.isPressed ?? false)
                || (mineAction?.IsPressed() ?? false)
                || PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme) != Vector2.zero)
                return true;

            briefingMiningSuppressed = false;
            return false;
        }

        private bool IsMiningInputPressed()
        {
            if (IsBriefingMiningBlocked()) return false;
            if (PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme) != Vector2.zero)
                return true;
            var keyboard = Keyboard.current;
            bool enterHeld = keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed);
            if (!enterHeld && Time.unscaledTime >= enterGuardUntil)
            {
                enterMiningSuppressed = false;
            }

            bool enterMining = keyboard != null && keyboard.enterKey.isPressed && !enterMiningSuppressed;
            if (enterMining)
            {
                return true;
            }

            bool mousePressed = Mouse.current != null && Mouse.current.leftButton.isPressed;
            bool actionPressed = mineAction != null && mineAction.IsPressed()
                && !IsGuardedEnterAction(mineAction.activeControl, keyboard, enterHeld, enterMiningSuppressed);
            if (!mousePressed && !actionPressed)
            {
                return false;
            }

            // 머리 위 구출 칩·팝업 등 UI 클릭이 채굴로 통과하지 않게 한다.
            if (mousePressed && (pointerClaimedByPlacement || pointerClaimedByDrone || IsPointerOverUi()))
            {
                return false;
            }

            return true;
        }

        private static bool IsGuardedEnterAction(InputControl control, Keyboard keyboard, bool enterHeld, bool suppressed)
        {
            return suppressed && keyboard != null
                && (control == keyboard.enterKey || control == keyboard.numpadEnterKey || (control == null && enterHeld));
        }

        private static bool IsPointerOverUi()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            if (eventSystem.IsPointerOverGameObject())
            {
                return true;
            }

            if (Mouse.current == null)
            {
                return false;
            }

            var eventData = new PointerEventData(eventSystem)
            {
                position = Mouse.current.position.ReadValue()
            };
            PointerHits.Clear();
            eventSystem.RaycastAll(eventData, PointerHits);
            return PointerHits.Count > 0;
        }

        private void CaptureCurrentTarget()
        {
            pendingDirection = PlayerKeyboardControls.ReadMiningDirection(ControlPreferences.Scheme);
            pendingPointerTarget = Mouse.current != null
                && Mouse.current.leftButton.isPressed && !pointerClaimedByPlacement && !pointerClaimedByDrone
                && pendingDirection == Vector2.zero;
            if (pendingPointerTarget && Camera.main != null)
            {
                Vector3 world = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                pendingWorldPoint = world;
            }
            else
            {
                pendingPointerTarget = false;
            }

            startPending = true;
        }

        private void TryStartPendingTarget()
        {
            if (animationController != null && animationController.CanMineOnLadder)
            {
                if (miningSystem.ForegroundTilemap == null || pendingDirection.y != 0f) return;
                if (pendingPointerTarget)
                {
                    if (!IsLadderPointerTargetAllowed(pendingWorldPoint)) return;
                }
                else
                {
                    // Enter의 위·아래 대체 목표 탐색도 사다리에서는 사용하지 않는다.
                    var direction = pendingDirection != Vector2.zero ? pendingDirection
                        : new Vector2(movement.FacingDirection, 0f);
                    miningSystem.TryStartMiningInDirection(movement.Position, direction, reach);
                    return;
                }
            }
            if (pendingDirection != Vector2.zero)
            {
                miningSystem.TryStartMiningInDirection(movement.Position, pendingDirection, reach);
            }
            else if (pendingPointerTarget)
            {
                miningSystem.TryStartMiningAtWorldPoint(
                    pendingWorldPoint,
                    movement.Position,
                    reach);
            }
            else
            {
                miningSystem.TryStartMiningFrom(
                    movement.Position,
                    movement.FacingDirection,
                    reach);
            }
        }

        private bool IsLadderPointerTargetAllowed(Vector2 worldPoint)
        {
            if (animationController == null || !animationController.CanMineOnLadder) return true;

            var map = miningSystem.ForegroundTilemap;
            if (map == null) return false;

            return MiningSystem.IsLadderPointerCell(map, movement.Position, map.WorldToCell(worldPoint));
        }
    }
}
