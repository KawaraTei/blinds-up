using BlindsUp.Domain;
using BlindsUp.View;
using BlindsUp.Runtime;

namespace BlindsUp.Presentation {
    public class TournamentTimerPresenter {
        private readonly TournamentTimerModel model;
        private readonly TournamentTimerView view;

        public TournamentTimerPresenter(TournamentTimerModel model, TournamentTimerView view, TournamentAudio audio) {
            this.model = model;
            this.view = view;

            view.startPauseRequested += model.ToggleRunning;
            view.resetRequested += model.Reset;
            view.nextRoundRequested += model.MoveToNextRound;
            view.previousRoundRequested += model.MoveToPreviousRound;
            model.stateChanged += Render;
            model.timerStarted += audio.StartSound;
            model.warningReached += audio.WarningSound;
            model.roundAdvanced += audio.Advance;
            model.roundExited += audio.StopRound;

            var options = view.AudioOptions;
            void RenderAudio() => options.Render(audio.Announce, audio.VoiceVolume, audio.EffectsVolume);
            options.opened += RenderAudio;
            options.changed += (enabled, voice, effects) => {
                audio.SetOptions(enabled, voice, effects);
                RenderAudio();
            };
            options.previewRequested += () => audio.Preview(model.GetSnapshot().currentLevel);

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
