using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BlindsUp.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace BlindsUp.View {
    public class TournamentTimerView {
        private readonly Font font;
        private readonly AudioSource audioSource;
        private readonly List<AudioClip> roundAdvanceClips;
        private readonly Image backgroundImage;
        private readonly Image currentRoundPanelImage;
        private readonly GameObject rootObject;
        private readonly RectTransform primaryContent;
        private readonly RectTransform currentRoundPanel;
        private readonly RectTransform upcomingPanel;
        private readonly RectTransform blindValues;
        private readonly RectTransform controls;
        private readonly Text structureName;
        private readonly Text roundText;
        private readonly Text remainingTimeText;
        private readonly Text smallBlindText;
        private readonly Text bigBlindText;
        private readonly Text anteText;
        private readonly Text nextLevelsText;
        private readonly Button startPauseButton;
        private readonly Text startPauseButtonText;
        private readonly Color normalColor = new(0.06f, 0.08f, 0.1f, 1f);
        private readonly Color panelColor = new(1f, 1f, 1f, 0.08f);
        private readonly Color warningColor = new(0.42f, 0.08f, 0.06f, 1f);
        private const string startSoundName = "Horagai";
        private const string warningSoundName = "Hyoshigi2";
        private int lastScreenWidth;
        private int lastScreenHeight;

        public event Action startPauseRequested;
        public event Action resetRequested;
        public event Action nextRoundRequested;
        public event Action previousRoundRequested;
        public event Action editRequested;
        public event Action structuresRequested;

        public TournamentTimerView(RectTransform parent, Font font, AudioSource audioSource, List<AudioClip> roundAdvanceClips) {
            this.font = font;
            this.audioSource = audioSource;
            this.roundAdvanceClips = roundAdvanceClips;

            rootObject = UiFactory.CreatePanel(parent, "TimerScreen", Color.clear).gameObject;
            var rootTransform = rootObject.GetComponent<RectTransform>();
            UiFactory.Stretch(rootTransform);

            backgroundImage = rootObject.GetComponent<Image>();
            backgroundImage.color = normalColor;

            var content = UiFactory.CreateVertical(rootTransform, "TimerContent", 24, new RectOffset(28, 28, 24, 24));
            UiFactory.Stretch(content);

            var header = UiFactory.CreateHorizontal(content, "TimerHeader", 12, new RectOffset(0, 0, 0, 0));
            header.sizeDelta = new Vector2(0, 64);
            UiFactory.AddLayoutElement(header.gameObject, 0, 64, 0, 0);

            var heading = UiFactory.CreateVertical(header, "Heading", 0, new RectOffset());
            UiFactory.AddLayoutElement(heading.gameObject, 0, 64, 1, 0);
            var title = UiFactory.CreateText(heading, "Blinds Up", font, 30, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            UiFactory.AddLayoutElement(title.gameObject, 0, 36, 1, 0);
            structureName = UiFactory.CreateNameLabel(heading, "", font, 19);
            structureName.color = new Color(0.96f, 0.74f, 0.22f);
            UiFactory.SetLayoutPreferredHeight(structureName.gameObject, 28);
            var structures = UiFactory.CreateButton(header, "Structures", font, () => structuresRequested?.Invoke(), out _);
            UiFactory.AddLayoutElement(structures.gameObject, 128, 46, 0, 0);
            UiFactory.CreateButton(header, "Edit", font, () => editRequested?.Invoke(), out _);

            primaryContent = UiFactory.CreateHorizontal(content, "TimerPrimaryContent", 22, new RectOffset(0, 0, 0, 0));
            UiFactory.AddLayoutElement(primaryContent.gameObject, 0, 0, 1, 1);

            currentRoundPanel = UiFactory.CreateVertical(primaryContent, "CurrentRoundPanel", 16, new RectOffset(20, 20, 18, 18));
            currentRoundPanelImage = currentRoundPanel.GetComponent<Image>();
            currentRoundPanelImage.color = panelColor;
            UiFactory.AddLayoutElement(currentRoundPanel.gameObject, 0, 0, 3, 1);

            roundText = UiFactory.CreateText(currentRoundPanel, "", font, 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UiFactory.AddLayoutElement(roundText.gameObject, 0, 46, 0, 0);

            remainingTimeText = UiFactory.CreateText(currentRoundPanel, "00:00", font, 110, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UiFactory.AddLayoutElement(remainingTimeText.gameObject, 0, 150, 1, 0);

            blindValues = UiFactory.CreateHorizontal(currentRoundPanel, "BlindValues", 12, new RectOffset(0, 0, 0, 0));
            UiFactory.AddLayoutElement(blindValues.gameObject, 0, 96, 0, 0);
            smallBlindText = CreateBlindValueText(blindValues);
            bigBlindText = CreateBlindValueText(blindValues);
            anteText = CreateBlindValueText(blindValues);

            controls = UiFactory.CreateHorizontal(currentRoundPanel, "TimerControls", 10, new RectOffset(0, 0, 0, 0));
            UiFactory.AddLayoutElement(controls.gameObject, 0, 54, 0, 0);
            startPauseButton = UiFactory.CreateButton(controls, "Start", font, () => startPauseRequested?.Invoke(), out startPauseButtonText);
            UiFactory.CreateButton(controls, "Prev", font, () => previousRoundRequested?.Invoke(), out _);
            UiFactory.CreateButton(controls, "Next", font, () => nextRoundRequested?.Invoke(), out _);
            UiFactory.CreateButton(controls, "Reset", font, () => resetRequested?.Invoke(), out _);

            upcomingPanel = UiFactory.CreateVertical(primaryContent, "UpcomingPanel", 10, new RectOffset(18, 18, 18, 18));
            upcomingPanel.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
            UiFactory.AddLayoutElement(upcomingPanel.gameObject, 0, 0, 2, 1);

            UiFactory.CreateText(upcomingPanel, "Next Rounds", font, 24, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            nextLevelsText = UiFactory.CreateText(upcomingPanel, "", font, 22, FontStyle.Normal, new Color(0.88f, 0.92f, 0.95f, 1f), TextAnchor.UpperLeft);
            UiFactory.AddLayoutElement(nextLevelsText.gameObject, 0, 0, 1, 1);

            ApplyResponsiveLayout();
        }

        public void SetActive(bool isActive) {
            rootObject.SetActive(isActive);
            if (isActive) {
                ApplyResponsiveLayout();
            }
        }

        public void Render(TimerSnapshot snapshot) {
            ApplyResponsiveLayout();
            backgroundImage.color = normalColor;
            currentRoundPanelImage.color = snapshot.isWarning ? warningColor : panelColor;

            structureName.text = snapshot.structure.name;
            roundText.text = $"Round {snapshot.currentRoundIndex + 1} / {snapshot.structure.levels.Count}";
            remainingTimeText.text = FormatTime(snapshot.remainingSeconds);
            smallBlindText.text = $"Small\n{FormatNumber(snapshot.currentLevel.smallBlind)}";
            bigBlindText.text = $"Big\n{FormatNumber(snapshot.currentLevel.bigBlind)}";
            anteText.text = $"Ante\n{FormatNumber(snapshot.currentLevel.ante)}";
            startPauseButtonText.text = snapshot.isRunning ? "Pause" : "Start";
            startPauseButton.interactable = !snapshot.isFinished || !snapshot.isRunning;
            nextLevelsText.text = FormatUpcomingRounds(snapshot.currentRoundIndex, snapshot.upcomingLevels);
        }

        public void PlayStartSound() {
            var clip = roundAdvanceClips.FirstOrDefault(clip => clip != null && clip.name == startSoundName);
            if (clip == null) {
                return;
            }

            audioSource.PlayOneShot(clip);
        }

        public void PlayRoundAdvanceSound() {
            var playableClips = roundAdvanceClips
                .Where(clip => clip != null && clip.name != startSoundName && clip.name != warningSoundName)
                .ToList();
            if (playableClips.Count == 0) {
                return;
            }

            var clip = playableClips[UnityEngine.Random.Range(0, playableClips.Count)];
            audioSource.PlayOneShot(clip);
        }

        public void PlayWarningSound() {
            var clip = roundAdvanceClips.FirstOrDefault(clip => clip != null && clip.name == warningSoundName);
            if (clip == null) {
                return;
            }

            audioSource.PlayOneShot(clip);
        }

        private Text CreateBlindValueText(RectTransform parent) {
            var text = UiFactory.CreateText(parent, "", font, 30, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UiFactory.AddLayoutElement(text.gameObject, 0, 88, 1, 1);
            return text;
        }

        private void ApplyResponsiveLayout() {
            if (lastScreenWidth == Screen.width && lastScreenHeight == Screen.height) {
                return;
            }

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;

            var isPhoneLayout = Screen.width < 820 || Screen.height > Screen.width;
            UiFactory.SetLayoutDirection(primaryContent, isPhoneLayout);
            UiFactory.SetLayoutDirection(controls, false);
            UiFactory.SetLayoutDirection(blindValues, false);
            UiFactory.SetChildrenFlexibleWidth(controls, isPhoneLayout);

            remainingTimeText.fontSize = isPhoneLayout ? 74 : 110;
            roundText.fontSize = isPhoneLayout ? 24 : 30;
            smallBlindText.fontSize = isPhoneLayout ? 22 : 30;
            bigBlindText.fontSize = isPhoneLayout ? 22 : 30;
            anteText.fontSize = isPhoneLayout ? 22 : 30;
            nextLevelsText.fontSize = isPhoneLayout ? 18 : 22;

            UiFactory.SetLayoutPreferredHeight(currentRoundPanel.gameObject, isPhoneLayout ? 400 : 0);
            UiFactory.SetLayoutPreferredHeight(upcomingPanel.gameObject, isPhoneLayout ? 230 : 0);
            UiFactory.SetLayoutPreferredHeight(controls.gameObject, 54);
        }

        private string FormatUpcomingRounds(int currentRoundIndex, List<BlindLevel> upcomingLevels) {
            if (upcomingLevels.Count == 0) {
                return "No more rounds";
            }

            return string.Join("\n", upcomingLevels.Select((level, index) => {
                var roundNumber = currentRoundIndex + index + 2;
                return $"R{roundNumber}: {FormatNumber(level.smallBlind)} / {FormatNumber(level.bigBlind)} / Ante {FormatNumber(level.ante)}";
            }));
        }

        private string FormatTime(int seconds) {
            var minutes = seconds / 60;
            var secondPart = seconds % 60;
            return $"{minutes:00}:{secondPart:00}";
        }

        private string FormatNumber(int value) {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
