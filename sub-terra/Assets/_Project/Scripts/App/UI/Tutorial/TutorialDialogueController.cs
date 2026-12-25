using System;
using System.Collections.Generic;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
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

        private void LateUpdate() => Tick(Time.unscaledDeltaTime);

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
                    if (SequenceId != null) view.Tick(deltaTime);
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

        /// <summary>글자가 나오는 중이면 전부 보이고, 아니면 다음 줄로 간다.</summary>
        public void Advance()
        {
            if (SequenceId == null) return;
            if (view.IsRevealing)
            {
                view.RevealAll();
                return;
            }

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
            !ControlPreferences.IsSettingsOpen && !QuitConfirmFlow.IsBlockingInput && !UiPauseGate.IsDebugTerminalOpen
            && TutorialHintRects.TopPopup() == null && (isClear == null || isClear());

        private void Open(string sequenceId)
        {
            if (view == null)
            {
                view = TutorialDialogueView.Create();
                view.AdvanceRequested += Advance;
                view.SkipRequested += Skip;
                SceneManager.MoveGameObjectToScene(view.gameObject, gameObject.scene);
            }

            SequenceId = sequenceId;
            lines = TutorialDialogueCatalog.Lines(sequenceId);
            index = 0;
            openedTick = tick;
            holding = false;
            UiPauseGate.Acquire(PauseOwner);
            UiKeyboardSubmitGuard.ClearSelection();
            view.Show(lines[0]);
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

        private void ReadKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || tick <= openedTick || UiPauseGate.IsDebugTerminalOpen
                || ControlPreferences.IsSettingsOpen || QuitConfirmFlow.IsBlockingInput) return;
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
