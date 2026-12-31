using System;
using System.Globalization;
using SubTerra.Shared;
using SubTerra.Shared.Audio;
using UnityEngine;

namespace SubTerra.Gameplay.Player
{
    /// <summary>붕괴·가스·체력 피해를 Player 행동불능 입력으로 정규화한다.</summary>
    public sealed class PlayerSurvivalController :
        MonoBehaviour,
        IPlayerHealthSource,
        IPlayerHealthCommand,
        IPlayerOxygenCommand,
        ICollapseDamageReceiver
    {
        private const float DamageFlashInterval = 0.08f;
        private const float DamageFlashAlphaMultiplier = 0.35f;

        [SerializeField] private PlayerSurvivalSettings settings;
        [SerializeField] private Transform playerTarget;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerCameraFollow cameraFollow;

        private int tokenSequence;
        private IPlayerHealthUpgradeProvider healthUpgrades;
        private IPlayerOxygenUpgradeProvider oxygenUpgrades;
        private bool wasGrounded;
        private bool trackingFall;
        private bool usedLadderDuringFall;
        private float fallApexY;
        private SpriteRenderer[] flashRenderers = Array.Empty<SpriteRenderer>();
        private Color[] flashBaseColors = Array.Empty<Color>();
        private float damageFlashStartedAt;
        private float damageFlashUntil;
        private float cargoFallImpactMultiplier = 1f;
        private Func<float> oxygenDepth;
        private Func<bool> isOxygenGasExposed;
        private PlayerOxygenState oxygen;
        private OxygenRiskLevel oxygenRisk;
        private float oxygenCargoLoadRatio;

        public PlayerSurvivalState State { get; private set; }
        public event Action<PlayerSurvivalState> StateChanged;
        public event Action<PlayerHealthReadModel> HealthChanged;
        public event Action<RunFailureInputDto> FailureRequested;
        /// <summary>
        /// B-207: 체력이 실제로 깎였을 때만(원인, 실제 피해, 행동불능 여부) 알린다.
        /// 화면 연출은 App/통합 쪽이 원인을 보고 고른다. 무적으로 막힌 피해는 알리지 않는다.
        /// </summary>
        public event Action<RunFailureCause, float, bool> DamageApplied;
        public event Action<OxygenRiskLevel> OxygenRiskChanged;
        public OxygenRiskLevel OxygenRisk => oxygenRisk;
        /// <summary>산소 값이 바뀔 때마다(현재, 최대) 알린다. HUD 게이지용 읽기 전용 통지.</summary>
        public event Action<float, float> OxygenChanged;
        public float OxygenRemaining => oxygen != null ? (float)oxygen.Remaining : 0f;
        public float OxygenMaximum => oxygen != null ? oxygen.Maximum : 0f;
        public float CurrentCargoFallImpactMultiplier => cargoFallImpactMultiplier;
        /// <summary>B-210: 가스·낙하·붕괴 피해 직후 조작을 막는 중. 기절(CanAct false)이면 false다.</summary>
        public bool IsHitStunned => State != null && State.IsHitStunned(Time.unscaledTime);
        public float HitStunEndsAt => State != null ? State.HitStunEndsAt : float.NegativeInfinity;
        public float HitStunSeconds => settings != null ? settings.HitStunSeconds : PlayerSurvivalSettings.DefaultHitStunSeconds;

        private void Awake()
        {
            EnsureState();
            ResetFallTracking();
            if (playerMovement != null) playerMovement.BindHitStunSource(this);
        }

        private void Update()
        {
            EnsureState();
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;
            if ((oxygenDepth == null || oxygen.Remaining > 0d) && State.AdvanceRegeneration(deltaTime))
            {
                PublishStateChanged();
            }

            UpdateDamageFlash();
            TrackFall();
            AdvanceOxygen(deltaTime);
        }

        public void BindOxygenDepth(Func<float> readDepth, Func<bool> isGasExposed = null)
        {
            oxygenDepth = readDepth;
            isOxygenGasExposed = isGasExposed;
            if (readDepth != null)
            {
                EnsureState();
                oxygen ??= new PlayerOxygenState(ResolveMaximumOxygen());
            }
            if (playerMovement != null)
                playerMovement.SetLadderSpeedMultiplier(readDepth == null ? 1f : settings.ExpeditionLadderSpeedMultiplier);
        }

        public void SetOxygenCargoLoadRatio(float ratio) => oxygenCargoLoadRatio = Mathf.Clamp01(ratio);

        public void RefillOxygen()
        {
            if (oxygen != null)
            {
                oxygen.Refill();
                OxygenChanged?.Invoke(OxygenRemaining, OxygenMaximum);
            }
            RefreshOxygenRisk();
        }

        public bool RefillOxygenToMaximum()
        {
            var changed = oxygen != null && oxygen.Remaining < oxygen.Maximum;
            RefillOxygen();
            return changed;
        }

        public void RestoreOxygen(float remaining)
        {
            EnsureState();
            oxygen ??= new PlayerOxygenState(ResolveMaximumOxygen());
            oxygen.RestoreRemaining(remaining);
            OxygenChanged?.Invoke(OxygenRemaining, OxygenMaximum);
            RefreshOxygenRisk();
        }

        private void AdvanceOxygen(float deltaTime)
        {
            if (oxygenDepth == null || !State.CanAct || deltaTime <= 0f) return;
            var inputs = ReadOxygenInputs();
            double before = oxygen.Remaining;
            int hits = oxygen.Advance(deltaTime, inputs.Depth, settings.OxygenPerSecond,
                settings.OxygenPerSecondPerMeter, settings.OxygenDamageInterval,
                settings.ShallowOxygenRecoveryPerSecond, inputs.DrainMultiplier);
            if (oxygen.Remaining != before) OxygenChanged?.Invoke(OxygenRemaining, OxygenMaximum);
            RefreshOxygenRisk();
            if (hits > 0)
                ApplyDamage(RunFailureCause.OxygenDepleted, hits * settings.OxygenDepletionDamage, false,
                    "oxygen:" + (++tokenSequence).ToString(CultureInfo.InvariantCulture), "oxygen");
        }

        private (float Depth, bool Climbing, float Cargo, float Activity, float Gas, float Upgrade,
            float DrainMultiplier) ReadOxygenInputs()
        {
            bool climbing = playerMovement != null && playerMovement.IsMovingOnLadder
                && Mathf.Abs(playerMovement.VerticalSpeed) > 0.05f;
            bool moving = playerMovement != null && !playerMovement.IsClimbing
                && (playerMovement.IsJumpInProgress || playerMovement.HorizontalSpeed > 0.05f);
            var (cargo, activity) = PlayerOxygenState.DrainFactors(climbing, moving, oxygenCargoLoadRatio,
                settings.OxygenMovementMultiplier, settings.OxygenLadderMultiplier,
                settings.OxygenFullCargoMultiplier, settings.OxygenLadderCargoCap);
            float gas = isOxygenGasExposed?.Invoke() == true ? settings.GasOxygenDrainMultiplier : 1f;
            float upgrade = ResolveOxygenDrainMultiplier();
            return (oxygenDepth(), climbing, cargo, activity, gas, upgrade, activity * cargo * gas * upgrade);
        }

        private void RefreshOxygenRisk()
        {
            if (oxygen == null) return;
            var next = oxygen.GetRisk(settings.OxygenCautionRatio, settings.OxygenCriticalRatio);
            if (next == oxygenRisk) return;
            oxygenRisk = next;
            OxygenRiskChanged?.Invoke(next);
        }

        private void OnDisable()
        {
            RestoreDamageFlash();
        }

        public void BindTarget(Transform target)
        {
            RestoreDamageFlash();
            playerTarget = target;
            CacheFlashRenderers();
        }

        public void BindCameraFollow(PlayerCameraFollow follow)
        {
            cameraFollow = follow;
        }

        public void BindMovement(PlayerMovement movement)
        {
            playerMovement = movement;
            if (movement != null) movement.BindHitStunSource(this);
            ResetFallTracking();
        }

        public void BindUpgradeEffects(IPlayerHealthUpgradeProvider upgrades)
        {
            healthUpgrades = upgrades;
            EnsureState();
            if (State.ApplyUpgradeEffects(ResolveMaximumHealth(), ResolveRegeneration()))
            {
                PublishStateChanged();
            }
        }

        /// <summary>산소 최대량·소모 감소 업그레이드를 연결한다. 최대가 늘면 증가분만큼만 현재량이 오른다.</summary>
        public void BindOxygenUpgradeEffects(IPlayerOxygenUpgradeProvider upgrades)
        {
            oxygenUpgrades = upgrades;
            if (oxygen == null)
            {
                return;
            }

            if (oxygen.ApplyMaximum(ResolveMaximumOxygen()))
            {
                OxygenChanged?.Invoke(OxygenRemaining, OxygenMaximum);
                RefreshOxygenRisk();
            }
        }

        public void SetCargoFallImpactMultiplier(float multiplier)
        {
            cargoFallImpactMultiplier = Mathf.Max(0f, multiplier);
        }

        public void Configure(PlayerSurvivalSettings survivalSettings, Transform target)
        {
            settings = survivalSettings;
            playerTarget = target;
            State = null;
            EnsureState();
            ResetFallTracking();
        }

        public bool ApplyCollapse(StructuralCollapseEventDto collapse)
        {
            int hitCount = CountCollapseHits(collapse);
            if (hitCount == 0)
            {
                return false;
            }

            // 멀리서 함께 무너진 칸은 피해에 포함하지 않는다. 직접 맞은 2칸 이상도 50으로 제한한다.
            int damage = hitCount == 1
                ? settings.MinorCollapseDamage
                : settings.MajorCollapseDamage;
            var token = "collapse:" + collapse.worldSeed.ToString(CultureInfo.InvariantCulture)
                + ":" + CollapseCellKey(collapse);
            return ApplyDamage(
                RunFailureCause.StructuralCollapse,
                damage,
                false,
                token,
                "structural_collapse");
        }

        public bool IsCollapseContact(float fromX, float fromY, float toX, float toY)
        {
            if (settings == null || playerTarget == null)
            {
                return false;
            }

            return DistanceToSegment(
                    playerTarget.position,
                    new Vector2(fromX, fromY),
                    new Vector2(toX, toY))
                <= settings.CollapseHitRadius;
        }

        public bool ApplyCollapseImpact(float damageMultiplier = 1f)
        {
            EnsureState();
            tokenSequence++;
            return ApplyDamage(
                RunFailureCause.StructuralCollapse,
                settings.MinorCollapseDamage * damageMultiplier,
                false,
                "collapse-impact:" + tokenSequence.ToString(CultureInfo.InvariantCulture),
                "structural_falling_rock");
        }

        private static bool suppressDamageCameraShake;

        /// <summary>
        /// 디버그 명령(hit·hitgas·falling)용: 안에서 받은 피해는 무적·피격음·깜빡임을 그대로 두고 카메라 흔들림만 뺀다.
        /// 동기 호출 안에서만 유효하며, 중첩돼도 이전 값으로 돌아간다.
        /// </summary>
        public static void RunWithoutDamageCameraShake(Action action)
        {
            if (action == null)
            {
                return;
            }

            var previous = suppressDamageCameraShake;
            suppressDamageCameraShake = true;
            try
            {
                action();
            }
            finally
            {
                suppressDamageCameraShake = previous;
            }
        }

        public bool ApplyCollapseImpactWithoutCameraShake(float damageMultiplier = 1f)
        {
            var applied = false;
            RunWithoutDamageCameraShake(() => applied = ApplyCollapseImpact(damageMultiplier));
            return applied;
        }

        public bool ApplyGasFailure(GasExposureFailureInputDto input)
        {
            if (input == null)
            {
                return false;
            }

            var token = "gas:" + (input.gasZoneId ?? string.Empty)
                + ":" + input.cumulativeExposureSeconds.ToString("0.###", CultureInfo.InvariantCulture);
            return ApplyDamage(
                RunFailureCause.GasExposure,
                input.severity == GasExposureFailureSeverity.Damage
                    ? Math.Max(1, input.damage)
                    : 0,
                input.severity == GasExposureFailureSeverity.RescueRequired,
                token,
                input.gasZoneId);
        }

        public bool ApplyFall(float fallDistance, bool usedLadder = false)
            => ApplyFall(fallDistance, usedLadder, stableLanding: false);

        private bool ApplyFall(float fallDistance, bool usedLadder, bool stableLanding)
        {
            EnsureState();
            var damage = PlayerFallDamageRules.ScaleDamage(
                PlayerFallDamageRules.CalculateDamage(
                    fallDistance,
                    usedLadder,
                    settings.MinimumFallDamageHeight,
                    settings.FallDamageAtThreshold,
                    settings.FallDamagePerAdditionalMeter),
                cargoFallImpactMultiplier, stableLanding, settings.CushionLandingDamageRatio);
            if (damage <= 0)
            {
                return false;
            }

            tokenSequence++;
            return ApplyDamage(
                RunFailureCause.Fall,
                damage,
                false,
                "fall:" + tokenSequence.ToString(CultureInfo.InvariantCulture),
                "fall_height");
        }

        public bool ApplyPowerDepletion()
        {
            // Prompt-B 81: 전력 0은 행동불능/RunFailure가 아니다.
            // 구버전 바인딩이 남아 호출해도 걷기·점프·사다리 상태를 바꾸지 않는다.
            return false;
        }

        public void RestoreAfterRescue()
        {
            EnsureState();
            RestoreDamageFlash();
            State.RestoreFull();
            RefillOxygen();
            PublishStateChanged();
            ResetFallTracking();
        }

        public bool RestoreFull()
        {
            EnsureState();
            RestoreDamageFlash();
            var changed = State.RestoreFull();
            if (changed)
            {
                PublishStateChanged();
            }

            return changed;
        }

#if UNITY_EDITOR || SUBTERRA_BUILD_DEVELOPMENT
        public bool TryGetDebugOxygenRates(out (bool Recovering, double BaseRate, double FinalRate,
            bool Climbing, float Cargo, float Activity, float Gas, float Upgrade) rates)
        {
            if (oxygenDepth == null || oxygen == null)
            {
                rates = default;
                return false;
            }

            var inputs = ReadOxygenInputs();
            if (PlayerOxygenState.IsRecoveryDepth(inputs.Depth))
            {
                double recovery = settings.ShallowOxygenRecoveryPerSecond;
                rates = (true, recovery, recovery, false, 1f, 1f, 1f, 1f);
                return true;
            }

            double baseRate = PlayerOxygenState.BaseDrainRate(inputs.Depth, settings.OxygenPerSecond,
                settings.OxygenPerSecondPerMeter);
            rates = (false, baseRate, baseRate * inputs.DrainMultiplier,
                inputs.Climbing, inputs.Cargo, inputs.Activity, inputs.Gas, inputs.Upgrade);
            return true;
        }

        public bool TrySetDebugOxygenPercent(int percent)
        {
            if (oxygenDepth == null || oxygen == null)
            {
                return false;
            }

            oxygen.SetDebugRemainingPercent(percent);
            OxygenChanged?.Invoke(OxygenRemaining, OxygenMaximum);
            RefreshOxygenRisk();
            return true;
        }

        public void SetHealthAbsolute(int health)
        {
            EnsureState();
            State.SetHealthAbsolute(health);
            PublishStateChanged();
        }
#endif

        public void RestoreSavedHealth(float health)
        {
            EnsureState();
            State.RestoreSavedHealth(health);
            PublishStateChanged();
        }

        public PlayerHealthReadModel GetHealth()
        {
            EnsureState();
            return new PlayerHealthReadModel(State.Health, State.MaximumHealth);
        }

        private bool ApplyDamage(
            RunFailureCause cause,
            float damage,
            bool forceIncapacitate,
            string failureToken,
            string sourceId)
        {
            EnsureState();
            float healthBeforeDamage = State.Health;
            if (!State.TryApplyDamage(
                    cause,
                    damage,
                    Time.unscaledTime,
                    settings.InvulnerabilitySeconds,
                    forceIncapacitate,
                    out var becameIncapacitated))
            {
                return false;
            }

            var appliedDamage = healthBeforeDamage - State.Health;
            // B-210: 그림·입력이 HealthChanged에서 경직을 읽도록 알림보다 먼저 건다.
            if (appliedDamage > 0f && !becameIncapacitated)
            {
                State.TryStartHitStun(cause, Time.unscaledTime, HitStunSeconds);
            }

            StartDamageFeedback(appliedDamage);
            var hurtSfx = ResolveHurtSfx(cause, appliedDamage, becameIncapacitated);
            if (hurtSfx != SfxId.None)
            {
                SfxRequests.Play(hurtSfx);
            }

            if (appliedDamage > 0f)
            {
                DamageApplied?.Invoke(cause, appliedDamage, becameIncapacitated);
            }

            PublishStateChanged();
            if (becameIncapacitated)
            {
                FailureRequested?.Invoke(new RunFailureInputDto
                {
                    failureToken = failureToken,
                    cause = cause,
                    sourceId = sourceId ?? string.Empty,
                    damage = Mathf.RoundToInt(damage),
                    remainingHealth = Mathf.CeilToInt(State.Health),
                    returnToElevator = cause != RunFailureCause.PowerDepleted
                });
            }

            return true;
        }

        /// <summary>
        /// B-168: 무너진 돌·가스의 실제 피해만 피격음. 낙하는 착지 LandHeavy가 맡고,
        /// 체력이 0이 되는 마지막 한 방과 전력 고갈은 실패 창 소리에 양보해 무음이다.
        /// </summary>
        public static SfxId ResolveHurtSfx(RunFailureCause cause, float appliedDamage, bool becameIncapacitated)
        {
            if (appliedDamage <= 0f || becameIncapacitated)
            {
                return SfxId.None;
            }

            return cause == RunFailureCause.StructuralCollapse || cause == RunFailureCause.GasExposure
                ? SfxId.PlayerHurt
                : SfxId.None;
        }

        public static float ResolveDamageShakeAmplitude(float damage, int maximumHealth)
        {
            float ratio = Mathf.Clamp01(Mathf.Max(0f, damage) / Mathf.Max(1, maximumHealth));
            return Mathf.Lerp(0.12f, 0.5f, ratio);
        }

        private static float ResolveDamageShakeDuration(float damage, int maximumHealth)
        {
            float ratio = Mathf.Clamp01(Mathf.Max(0f, damage) / Mathf.Max(1, maximumHealth));
            return Mathf.Lerp(0.18f, 0.38f, ratio);
        }

        private void StartDamageFeedback(float appliedDamage)
        {
            if (appliedDamage <= 0f)
            {
                return;
            }

            PlayerCameraFollow follow = ResolveCameraFollow();
            if (follow != null && !suppressDamageCameraShake)
            {
                follow.RequestShake(
                    ResolveDamageShakeAmplitude(appliedDamage, State.MaximumHealth),
                    ResolveDamageShakeDuration(appliedDamage, State.MaximumHealth));
            }

            RestoreDamageFlash();
            CacheFlashRenderers();
            damageFlashStartedAt = Time.unscaledTime;
            damageFlashUntil = damageFlashStartedAt + settings.InvulnerabilitySeconds;
            UpdateDamageFlash();
        }

        private PlayerCameraFollow ResolveCameraFollow()
        {
            if (cameraFollow != null)
            {
                return cameraFollow;
            }

            Camera main = Camera.main;
            return main != null ? main.GetComponent<PlayerCameraFollow>() : null;
        }

        /// <summary>B-211: 높은 곳에서 피해 없이 착지했을 때만 아주 짧고 약하게. 피해 흔들림과 같은 카메라 경로를 쓴다.</summary>
        private void RequestLandingShake(in PlayerLandingInfo landing)
        {
            if (!PlayerLandingFeedbackRules.TryResolveShake(landing, suppressDamageCameraShake,
                    AccessibilityPreferences.ReduceMotion, out var amplitude, out var duration))
            {
                return;
            }

            var follow = ResolveCameraFollow();
            if (follow != null)
            {
                follow.RequestShake(amplitude, duration);
            }
        }

        private void CacheFlashRenderers()
        {
            if (playerTarget == null)
            {
                flashRenderers = Array.Empty<SpriteRenderer>();
                flashBaseColors = Array.Empty<Color>();
                return;
            }

            flashRenderers = playerTarget.GetComponentsInChildren<SpriteRenderer>(true);
            flashBaseColors = new Color[flashRenderers.Length];
            for (var i = 0; i < flashRenderers.Length; i++)
            {
                flashBaseColors[i] = flashRenderers[i] != null
                    ? flashRenderers[i].color
                    : Color.white;
            }
        }

        private void UpdateDamageFlash()
        {
            if (damageFlashUntil <= 0f)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now >= damageFlashUntil || State == null || !State.IsInvulnerable(now))
            {
                RestoreDamageFlash();
                return;
            }

            bool dimmed = Mathf.FloorToInt((now - damageFlashStartedAt) / DamageFlashInterval) % 2 == 0;
            for (var i = 0; i < flashRenderers.Length; i++)
            {
                SpriteRenderer renderer = flashRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Color color = flashBaseColors[i];
                if (dimmed)
                {
                    color.a *= DamageFlashAlphaMultiplier;
                }

                renderer.color = color;
            }
        }

        private void RestoreDamageFlash()
        {
            int count = Mathf.Min(flashRenderers.Length, flashBaseColors.Length);
            for (var i = 0; i < count; i++)
            {
                if (flashRenderers[i] != null)
                {
                    flashRenderers[i].color = flashBaseColors[i];
                }
            }

            damageFlashStartedAt = 0f;
            damageFlashUntil = 0f;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float squaredLength = segment.sqrMagnitude;
            if (squaredLength <= Mathf.Epsilon)
            {
                return Vector2.Distance(point, start);
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / squaredLength);
            return Vector2.Distance(point, start + segment * t);
        }

        private int CountCollapseHits(StructuralCollapseEventDto collapse)
        {
            if (settings == null
                || playerTarget == null
                || collapse == null
                || collapse.cells == null
                || collapse.cells.Count == 0)
            {
                return 0;
            }

            var position = (Vector2)playerTarget.position;
            var radius = settings.CollapseHitRadius;
            int hitCount = 0;
            for (var i = 0; i < collapse.cells.Count; i++)
            {
                var center = new Vector2(collapse.cells[i].x + 0.5f, collapse.cells[i].y + 0.5f);
                if (Vector2.Distance(position, center) <= radius)
                {
                    hitCount++;
                }
            }

            return hitCount;
        }

        private static string CollapseCellKey(StructuralCollapseEventDto collapse)
        {
            if (collapse.cells == null || collapse.cells.Count == 0)
            {
                return "none";
            }

            var first = collapse.cells[0];
            return first.x.ToString(CultureInfo.InvariantCulture)
                + "," + first.y.ToString(CultureInfo.InvariantCulture)
                + ":" + collapse.severity;
        }

        private void EnsureState()
        {
            if (State != null)
            {
                return;
            }

            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PlayerSurvivalSettings>();
            }

            State = new PlayerSurvivalState(ResolveMaximumHealth(), ResolveRegeneration());
            CacheFlashRenderers();
        }

        private int ResolveMaximumHealth()
        {
            var baseMaximum = settings != null ? settings.MaximumHealth : 100;
            return healthUpgrades != null
                ? healthUpgrades.GetMaximumHealth(baseMaximum)
                : baseMaximum;
        }

        private float ResolveMaximumOxygen()
        {
            var baseMaximum = settings != null ? settings.MaximumOxygen : 100f;
            return oxygenUpgrades != null
                ? oxygenUpgrades.GetMaximumOxygen(baseMaximum)
                : baseMaximum;
        }

        private float ResolveOxygenDrainMultiplier()
        {
            if (oxygenUpgrades == null)
            {
                return 1f;
            }

            var reduction = oxygenUpgrades.GetOxygenDrainReduction();
            if (float.IsNaN(reduction) || reduction <= 0f)
            {
                return 1f;
            }

            // 1에 가깝게 올려도 소모가 0이 되지 않도록 제공자 상한과 별도로 한 번 더 막는다.
            return 1f - Mathf.Min(reduction, 0.95f);
        }

        private float ResolveRegeneration()
        {
            return healthUpgrades != null
                ? healthUpgrades.GetHealthRegenerationPerSecond()
                : 0f;
        }

        private void PublishStateChanged()
        {
            StateChanged?.Invoke(State);
            HealthChanged?.Invoke(GetHealth());
        }

        private void TrackFall()
        {
            if (playerMovement == null || playerTarget == null || State == null || !State.CanAct)
            {
                return;
            }

            var grounded = playerMovement.IsGrounded;
            var descendingLadder = playerMovement.IsDescendingLadder;
            var currentY = playerTarget.position.y;
            if (!grounded)
            {
                if (!trackingFall && wasGrounded)
                {
                    trackingFall = true;
                    fallApexY = currentY;
                    usedLadderDuringFall = descendingLadder;
                }

                if (trackingFall)
                {
                    fallApexY = Mathf.Max(fallApexY, currentY);
                    usedLadderDuringFall |= descendingLadder;
                }
            }
            else if (trackingFall && !wasGrounded)
            {
                var distance = Mathf.Max(0f, fallApexY - currentY);
                var ladderExempt = usedLadderDuringFall;
                trackingFall = false;
                usedLadderDuringFall = false;
                ResolveLanding(distance, ladderExempt, playerMovement.IsOnStableLandingPlatform);
            }

            wasGrounded = grounded;
        }

        /// <summary>실제 낙하 착지와 디버그 falling 명령이 함께 쓰는 착지 처리(피해 + 착지음).</summary>
        private bool ResolveLanding(float distance, bool ladderExempt, bool stableLanding = false)
        {
            var damaged = ApplyFall(distance, ladderExempt, stableLanding);
            // B-164: 피해면 LandHeavy만, 아니면 0.3 이상 낙하에 Land. 사다리로 내려옴·치명 낙하는 무음.
            if (playerMovement != null)
            {
                SfxRequests.Play(playerMovement.MoveSfx.ResolveLanding(
                    distance,
                    damaged,
                    ladderExempt,
                    State.CanAct));
            }

            // B-211: 착지 손맛. 피해 착지는 위 피해 흔들림만 쓰고, 찌그러짐·먼지는 이 이벤트를 구독한다.
            var landing = new PlayerLandingInfo(distance, ladderExempt, stableLanding, damaged, State.CanAct);
            RequestLandingShake(landing);
            if (playerMovement != null)
            {
                playerMovement.ReportLanding(landing);
            }

            return damaged;
        }

        /// <summary>
        /// 디버그 falling 명령: 그 높이에서 떨어져 착지한 것과 같은 피해·착지 효과를 준다.
        /// 최소 낙사 높이보다 낮게 주면 최소 높이부터 적용한다.
        /// </summary>
        public bool SimulateFall(float fallHeightMeters, bool stableLanding = false)
        {
            EnsureState();
            if (!State.CanAct)
            {
                return false;
            }

            var landed = false;
            var height = Mathf.Max(fallHeightMeters, settings.MinimumFallDamageHeight);
            RunWithoutDamageCameraShake(() => landed = ResolveLanding(height, false, stableLanding));
            return landed;
        }

        public float MinimumFallHeight
        {
            get
            {
                EnsureState();
                return settings.MinimumFallDamageHeight;
            }
        }

        private void ResetFallTracking()
        {
            trackingFall = false;
            usedLadderDuringFall = false;
            fallApexY = playerTarget != null ? playerTarget.position.y : 0f;
            wasGrounded = playerMovement != null && playerMovement.IsGrounded;
        }
    }
}
