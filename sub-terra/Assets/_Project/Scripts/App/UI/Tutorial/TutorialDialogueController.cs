using System;
using System.Collections.Generic;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.MainMenu;
using SubTerra.App.UI.QuitConfirm;
using SubTerra.Shared;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SubTerra.App.UI.Tutorial
{
    /// <summary>
    /// B-230 대화를 언제 열고 어떻게 넘기는지 정한다. 대화 중에는 UiPauseGate를 잡고,
    /// 넘기기에 쓴 키·버튼을 뗀 뒤에 풀어 같은 입력이 채굴·점프·설정창으로 새지 않게 한다.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class TutorialDialogueController : MonoBehaviour
    {
        public const string PauseOwner = "tutorial-dialogue";
        /// <summary>끊긴 프레임 하나로 글자·AUTO 대기가 건너뛰지 않게 한다.</summary>
        private const float MaxStep = 0.1f;

        private GameState state;
        private Func<bool> isReady;
        private Func<bool> isClear;
        private Action recordChanged;
        private TutorialDialogueView view;
        private IReadOnlyList<TutorialDialogueLine> lines;
        private int index;
        private int tick;
        private int openedTick;
        private int finishedTick;
        private float autoSeconds;
        private bool holding;
        private bool failed;

        public static bool IsBlocking => UiPauseGate.IsHeldBy(PauseOwner);

        public string SequenceId { get; private set; }
        public int LineIndex => index;
        public TutorialDialogueView View => view;
        /// <summary>테스트에서 눌린 상태를 대신 넣는다.</summary>
        public Func<bool> AdvanceInputHeld { get; set; } = IsAdvanceInputHeld;

        /// <param name="ready">씬 복원이 끝나 진행 State를 읽고 저장해도 되는지.</param>
        /// <param name="clear">구출·실패·이동 등 대화보다 먼저인 화면이 없는지.</param>
        /// <param name="changed">본 대화 기록이 늘었을 때(저장 요청).</param>
        public void Bind(GameState gameState, Func<bool> ready, Func<bool> clear, Action changed)
        {
            Abort();
            state = gameState;
            isReady = ready;
            isClear = clear;
            recordChanged = changed;
            failed = false;
        }

        private void LateUpdate() => Tick(Mathf.Min(Time.unscaledDeltaTime, MaxStep));

        /// <summary>LateUpdate가 매 프레임 부른다. EditMode 테스트는 직접 부른다.</summary>
        public void Tick(float deltaTime)
        {
            if (failed) return;
            try
            {
                tick++;
                if (SequenceId != null)
                {
                    ReadKeys();
                    if (SequenceId == null) return;
                    view.Tick(deltaTime);
                    TickAuto(deltaTime);
                    return;
                }

                if (holding)
                {
                    if (tick > finishedTick && !AdvanceInputHeld()) Release();
                    return;
                }

                if (state?.Progress == null || isReady != null && !isReady()) return;
                var next = NextSequence();
                if (next != null && !UiPauseGate.IsInputBlocked && IsScreenClear()) Open(next);
            }
            catch (Exception exception)
            {
                // 대화창 오류로 게임이 멈춘 채 남지 않게 풀고 더 열지 않는다.
                failed = true;
                Abort();
                Debug.LogError("[TutorialDialogueController] 대화 처리 실패: " + exception);
            }
        }

        // 문장이 다 나온 뒤부터 센다. 위에 다른 창이 떠 있는 동안은 멈춘다.
        private void TickAuto(float deltaTime)
        {
            if (!TutorialDialoguePreferences.AutoAdvance || view.IsRevealing)
            {
                autoSeconds = 0f;
                return;
            }

            if (IsCovered()) return;
            autoSeconds += deltaTime;
            if (autoSeconds >= TutorialDialoguePreferences.AutoAdvanceSeconds) Advance();
        }

        private void ToggleAuto()
        {
            autoSeconds = 0f;
            SettingsRuntimeApplier.SaveDialogueAutoAdvance(!TutorialDialoguePreferences.AutoAdvance);
            view.RefreshAuto();
            // 선택이 남으면 다음 Space·Enter가 AUTO를 다시 누른다.
            UiKeyboardSubmitGuard.ClearSelection();
        }

        /// <summary>글자가 나오는 중이면 전부 보이고, 아니면 다음 줄로 간다.</summary>
        public void Advance()
        {
            if (SequenceId == null) return;
            if (view.IsRevealing)
            {
                view.RevealAll();
                return;
            }

            autoSeconds = 0f;
            if (index + 1 < lines.Count) view.Show(lines[++index]);
            else Finish();
        }

        /// <summary>지금 대화 묶음을 끝내고 본 것으로 기록한다.</summary>
        public void Skip()
        {
            if (SequenceId != null) Finish();
        }

        private string NextSequence()
        {
            var record = state.Progress.Dialogues;
            var seen = record.Seen.Count;
            var next = TutorialDialogueSchedule.Next(state.Progress, AccessibilityPreferences.ShowTutorialHints);
            if (record.Seen.Count != seen) recordChanged?.Invoke();
            return next;
        }

        private bool IsScreenClear() =>
            !IsCovered() && TutorialHintRects.TopPopup() == null && (isClear == null || isClear());

        private void Open(string sequenceId)
        {
            if (view == null)
            {
                view = TutorialDialogueView.Create();
                view.AdvanceRequested += Advance;
                view.SkipRequested += Skip;
                view.AutoToggleRequested += ToggleAuto;
                SceneManager.MoveGameObjectToScene(view.gameObject, gameObject.scene);
            }

            SequenceId = sequenceId;
            lines = TutorialDialogueCatalog.Lines(sequenceId);
            index = 0;
            openedTick = tick;
            autoSeconds = 0f;
            holding = false;
            UiPauseGate.Acquire(PauseOwner);
            UiKeyboardSubmitGuard.ClearSelection();
            view.Show(lines[0], opening: true);
        }

        private void Finish()
        {
            state.Progress.Dialogues.MarkSeen(SequenceId);
            SequenceId = null;
            holding = true;
            finishedTick = tick;
            recordChanged?.Invoke();
            UiKeyboardSubmitGuard.ClearSelection();
            // 이어지는 대화는 멈춤을 풀지 않고 바로 연다(프롤로그 → Q1).
            var next = NextSequence();
            if (next != null && IsScreenClear()) Open(next);
            else view.Hide();
        }

        private static bool IsCovered() =>
            UiPauseGate.IsDebugTerminalOpen || ControlPreferences.IsSettingsOpen || QuitConfirmFlow.IsBlockingInput;

        private void ReadKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || tick <= openedTick || IsCovered()) return;
            if (keyboard.escapeKey.wasPressedThisFrame) Skip();
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame) Advance();
        }

        private static bool IsAdvanceInputHeld()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            return keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed
                    || keyboard.spaceKey.isPressed || keyboard.escapeKey.isPressed)
                || mouse != null && mouse.leftButton.isPressed;
        }

        private void Release()
        {
            holding = false;
            UiPauseGate.Release(PauseOwner);
        }

        /// <summary>씬 전환·비활성화: 본 것으로 기록하지 않고 닫는다.</summary>
        private void Abort()
        {
            SequenceId = null;
            if (view != null) view.Hide();
            Release();
        }

        private void OnDisable() => Abort();

        private void OnDestroy()
        {
            Abort();
            if (view == null) return;
            if (Application.isPlaying) Destroy(view.gameObject);
            else DestroyImmediate(view.gameObject);
        }
    }
}
