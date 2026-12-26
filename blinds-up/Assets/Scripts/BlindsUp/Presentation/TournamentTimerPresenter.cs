using BlindsUp.Domain;
using BlindsUp.View;
using UnityEngine;

namespace BlindsUp.Presentation {
    public class TournamentTimerPresenter {
        private readonly TournamentTimerModel model;
        private readonly TournamentTimerView view;

        public TournamentTimerPresenter(TournamentTimerModel model, TournamentTimerView view) {
            this.model = model;
            this.view = view;

            view.startPauseRequested += model.ToggleRunning;
            view.resetRequested += model.Reset;
            view.nextRoundRequested += model.MoveToNextRound;
            view.previousRoundRequested += model.MoveToPreviousRound;
            model.stateChanged += Render;
            model.timerStarted += view.PlayStartSound;
            model.warningReached += view.PlayWarningSound;
            model.roundAdvanced += view.PlayRoundAdvanceSound;

            Render();
        }

        public void Tick(float deltaTime) {
            model.Tick(deltaTime);
        }

        private void Render() {
            view.Render(model.GetSnapshot());
        }
    }
}
