using System;
using System.Collections.Generic;
using SubTerra.App.State;
using SubTerra.App.Tutorial;
using SubTerra.App.UI.QuitConfirm;
using SubTerra.App.UI.Tutorial;
using SubTerra.Shared;
using TMPro;
using UnityEngine;

namespace SubTerra.App.UI.SurfaceBase
{
    /// <summary>B-228 지상 기지 안내. 5번 퀘스트에서 '지하 탐사 시작' 버튼만 비춘다.</summary>
    public sealed class SurfaceTutorialHint : MonoBehaviour
    {
        private readonly List<Rect> rects = new List<Rect>();
        private SurfaceBaseView view;
        private GameState state;
        private Func<bool> isBlocked;
        private TutorialHintOverlay overlay;

        public TutorialHintOverlay Overlay => overlay;

        public void Bind(SurfaceBaseView surfaceView, GameState gameState, Func<bool> blocked)
        {
            view = surfaceView;
            state = gameState;
            isBlocked = blocked;
        }

        private void LateUpdate()
        {
            var step = ResolveStep();
            rects.Clear();
            if (step == null || !TutorialHintRects.TryAdd((RectTransform)view.ExploreButton.transform, rects))
            {
                if (overlay != null) overlay.Hide();
                return;
            }

            if (overlay == null)
            {
                var label = view.ExploreButton.GetComponentInChildren<TMP_Text>(true);
                overlay = TutorialHintOverlay.Create(null, label != null ? label.font : null);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay.gameObject, gameObject.scene);
            }

            overlay.Show(rects, step.Actions, UiLayerPriority.TutorialSpotlight);
        }

        private TutorialHintStep ResolveStep()
        {
            if (view == null || view.ExploreButton == null || !view.ExploreButton.interactable || state?.Progress == null) return null;
            var hint = TutorialHintCatalog.ResolveActive(
                state.Progress.CurrentObjectiveId, state.Progress.IsDemoComplete, AccessibilityPreferences.ShowTutorialHints);
            var step = TutorialHintCatalog.ResolveStep(hint, TutorialHintState.None);
            if (step == null || step.Target != TutorialHintTarget.SurfaceExploreButton) return null;
            return (isBlocked != null && isBlocked()) || QuitConfirmFlow.IsBlockingInput
                || TutorialHintRects.TopPopup() != null ? null : step;
        }

        private void OnDisable()
        {
            if (overlay != null) overlay.Hide();
        }

        private void OnDestroy()
        {
            if (overlay != null) Destroy(overlay.gameObject);
        }
    }
}
