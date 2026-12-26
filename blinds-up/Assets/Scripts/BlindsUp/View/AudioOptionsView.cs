using System;
using UnityEngine;
using UnityEngine.UI;

namespace BlindsUp.View {
    public sealed class AudioOptionsView {
        private readonly Text toggleText;
        private readonly Text voiceText;
        private readonly Text effectsText;
        private readonly Button preview;
        private bool enabled;
        private int speech;
        private int effects;

        public event Action<bool, int, int> changed;
        public event Action previewRequested;
        public event Action opened;

        public AudioOptionsView(RectTransform parent, RectTransform header, Font font) {
            var overlay = UiFactory.CreatePanel(parent, "AudioOptions", new Color(0, 0, 0, 0.75f));
            UiFactory.Stretch(overlay);
            overlay.gameObject.SetActive(false);
            UiFactory.CreateButton(header, "Sound", font, () => {
                opened?.Invoke();
                overlay.gameObject.SetActive(true);
            }, out _);

            var panel = UiFactory.CreateVertical(overlay, "AudioPanel", 16, new RectOffset(26, 26, 24, 24));
            panel.GetComponent<Image>().color = new Color(0.1f, 0.13f, 0.17f);
            panel.sizeDelta = new Vector2(462, 342);
            var title = UiFactory.CreateText(panel, "Sound", font, 26, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            UiFactory.AddLayoutElement(title.gameObject, 0, 38, 1, 0);
            UiFactory.CreateButton(panel, "Blind announcements", font, () => Change(!enabled, speech, effects), out toggleText);
            voiceText = VolumeRow(panel, font, "Voice", delta => Change(enabled, speech + delta, effects));
            effectsText = VolumeRow(panel, font, "Effects", delta => Change(enabled, speech, effects + delta));

            var actions = UiFactory.CreateHorizontal(panel, "Actions", 14, new RectOffset());
            UiFactory.AddLayoutElement(actions.gameObject, 0, 46, 1, 0);
            preview = UiFactory.CreateButton(actions, "Preview", font, () => previewRequested?.Invoke(), out _);
            UiFactory.CreateButton(actions, "Close", font, () => overlay.gameObject.SetActive(false), out _);
            UiFactory.SetChildrenFlexibleWidth(actions, true);
        }

        private static Text VolumeRow(RectTransform panel, Font font, string name, Action<int> adjust) {
            var row = UiFactory.CreateHorizontal(panel, name, 12, new RectOffset());
            UiFactory.AddLayoutElement(row.gameObject, 0, 46, 1, 0);
            var label = UiFactory.CreateText(row, name, font, 21, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            UiFactory.AddLayoutElement(label.gameObject, 0, 46, 1, 0);
            UiFactory.CreateButton(row, "-", font, () => adjust(-10), out _);
            UiFactory.CreateButton(row, "+", font, () => adjust(10), out _);
            return label;
        }

        private void Change(bool announce, int voiceVolume, int effectsVolume) {
            changed?.Invoke(announce, voiceVolume, effectsVolume);
        }

        public void Render(bool announce, int voiceVolume, int effectsVolume) {
            enabled = announce;
            speech = voiceVolume;
            effects = effectsVolume;
            toggleText.text = "Blind announcements  " + (enabled ? "ON" : "OFF");
            voiceText.text = $"Voice   {speech}%";
            effectsText.text = $"Effects   {effects}%";
            preview.interactable = enabled && speech > 0;
        }
    }
}
