using System;
using System.Collections.Generic;
using System.Linq;

namespace BlindsUp.Domain {
    public class TournamentTimerModel {
        private const int warningThresholdSeconds = 30;
        private readonly IBlindStructureRepository repository;
        private BlindStructureLibrary library;
        private BlindStructure structure => library.Active;
        public string ActiveName => structure.name;
        private int currentRoundIndex;
        private float remainingSeconds;
        private bool isRunning;
        private bool hasPlayedStartSound;
        private bool hasPlayedWarningSound;

        public event Action stateChanged;
        public event Action<BlindLevel> roundAdvanced;
        public event Action roundExited;
        public event Action timerStarted;
        public event Action warningReached;

        public TournamentTimerModel(IBlindStructureRepository repository) {
            this.repository = repository;
            library = repository.Load();
            Reset();
        }

        public TimerSnapshot GetSnapshot() {
            var remainingSecondCount = Math.Max(0, (int)Math.Ceiling(remainingSeconds));
            return new TimerSnapshot {
                structure = structure.Clone(),
                currentRoundIndex = currentRoundIndex,
                remainingSeconds = remainingSecondCount,
                isRunning = isRunning,
                isWarning = isRunning && remainingSecondCount <= warningThresholdSeconds && !IsFinished(),
                isFinished = IsFinished(),
                upcomingLevels = GetUpcomingLevels()
            };
        }

        public IReadOnlyList<BlindStructure> GetStructures() {
            return library.Structures.Select(item => item.Clone()).ToList();
        }

        public BlindStructure GetEditableStructure(string name) {
            return name == null
                ? new BlindStructure("", Array.Empty<BlindLevel>())
                : library.Structures.First(item => item.name == name).Clone();
        }

        public void SelectStructure(string name) {
            if (name == ActiveName) {
                return;
            }
            Persist(library.Select(name));
            Reset();
        }

        public void SaveStructure(string originalName, BlindStructure edited, bool asCopy = false) {
            var sameStructure = !asCopy && originalName == ActiveName;
            Persist(library.Save(originalName, edited, asCopy));
            ResetToRound(sameStructure ? currentRoundIndex : 0);
        }

        public void DeleteStructure(string name) {
            Persist(library.Delete(name));
        }

        private void Persist(BlindStructureLibrary next) {
            repository.Save(next);
            library = next;
        }

        public void Start() {
            if (IsFinished()) {
                Reset();
            }

            isRunning = true;
            if (!hasPlayedStartSound) {
                hasPlayedStartSound = true;
                timerStarted?.Invoke();
            }
            PlayWarningSoundIfNeeded();
            NotifyStateChanged();
        }

        public void Pause() {
            isRunning = false;
            NotifyStateChanged();
        }

        public void ToggleRunning() {
            if (isRunning) {
                Pause();
            }
            else {
                Start();
            }
        }

        public void Reset() {
            ResetToRound(0);
        }

        private void ResetToRound(int index) {
            roundExited?.Invoke();
            currentRoundIndex = Math.Clamp(index, 0, structure.levels.Count - 1);
            remainingSeconds = structure.GetLevel(currentRoundIndex).durationSeconds;
            isRunning = false;
            hasPlayedStartSound = false;
            hasPlayedWarningSound = false;
            NotifyStateChanged();
        }

        public void MoveToNextRound() {
            if (currentRoundIndex >= structure.levels.Count - 1) {
                roundExited?.Invoke();
                remainingSeconds = 0;
                isRunning = false;
                NotifyStateChanged();
                return;
            }

            currentRoundIndex++;
            remainingSeconds = structure.GetLevel(currentRoundIndex).durationSeconds;
            hasPlayedWarningSound = false;
            roundAdvanced?.Invoke(structure.GetLevel(currentRoundIndex).Clone());
            NotifyStateChanged();
        }

        public void MoveToPreviousRound() {
            roundExited?.Invoke();
            if (currentRoundIndex <= 0) {
                remainingSeconds = structure.GetLevel(currentRoundIndex).durationSeconds;
                NotifyStateChanged();
                return;
            }

            currentRoundIndex--;
            remainingSeconds = structure.GetLevel(currentRoundIndex).durationSeconds;
            hasPlayedWarningSound = false;
            NotifyStateChanged();
        }

        public void Tick(float deltaTime) {
            if (!isRunning || IsFinished()) {
                return;
            }

            remainingSeconds -= Math.Max(0, deltaTime);
            PlayWarningSoundIfNeeded();
            if (remainingSeconds > 0) {
                NotifyStateChanged();
                return;
            }

            MoveToNextRound();
        }

        private bool IsFinished() {
            return currentRoundIndex >= structure.levels.Count - 1 && remainingSeconds <= 0;
        }

        private List<BlindLevel> GetUpcomingLevels() {
            return structure.levels
                .Skip(currentRoundIndex + 1)
                .Take(6)
                .Select(level => level.Clone())
                .ToList();
        }

        private void PlayWarningSoundIfNeeded() {
            if (hasPlayedWarningSound || IsFinished() || remainingSeconds > warningThresholdSeconds) {
                return;
            }

            hasPlayedWarningSound = true;
            warningReached?.Invoke();
        }

        private void NotifyStateChanged() {
            stateChanged?.Invoke();
        }
    }
}
