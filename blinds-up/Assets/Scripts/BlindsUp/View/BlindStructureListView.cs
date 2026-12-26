using System;
using System.Collections.Generic;
using BlindsUp.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace BlindsUp.View {
    public class BlindStructureListView {
        private readonly Font font;
        private readonly RectTransform root;
        private readonly RectTransform rows;
        private readonly Text message;
        private readonly RectTransform confirmation;
        private readonly Text deletePrompt;
        private string pendingDelete;

        public event Action<string> selectRequested;
        public event Action<string> editRequested;
        public event Action<string> deleteRequested;
        public event Action closeRequested;

        public BlindStructureListView(RectTransform parent, Font font) {
            this.font = font;
            root = UiFactory.CreateVertical(parent, "StructuresScreen", 14, new RectOffset(24, 24, 22, 22));
            UiFactory.Stretch(root);
            root.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.09f);

            var header = UiFactory.CreateHorizontal(root, "Header", 12, new RectOffset());
            UiFactory.AddLayoutElement(header.gameObject, 0, 56, 0, 0);
            UiFactory.CreateNameLabel(header, "Structures", font, 30);
            UiFactory.CreateButton(header, "New", font, () => editRequested?.Invoke(null), out _);
            UiFactory.CreateButton(header, "Close", font, () => closeRequested?.Invoke(), out _);

            var scroll = UiFactory.CreateScroll(root, "Structures");
            UiFactory.AddLayoutElement(scroll.gameObject, 0, 0, 1, 1);
            rows = scroll.content;
            message = UiFactory.CreateNameLabel(root, "", font, 18);
            message.color = new Color(1f, 0.68f, 0.48f);

            confirmation = UiFactory.CreateHorizontal(root, "ConfirmDelete", 10, new RectOffset());
            UiFactory.AddLayoutElement(confirmation.gameObject, 0, 56, 0, 0);
            deletePrompt = UiFactory.CreateNameLabel(confirmation, "", font, 20);
            UiFactory.CreateButton(confirmation, "Cancel", font, () => confirmation.gameObject.SetActive(false), out _);
            UiFactory.CreateButton(confirmation, "Delete", font, () => deleteRequested?.Invoke(pendingDelete), out _);
        }

        public void SetActive(bool active) {
            root.gameObject.SetActive(active);
        }

        public void Render(IReadOnlyList<BlindStructure> structures, string activeName) {
            ShowError("");
            confirmation.gameObject.SetActive(false);
            foreach (Transform row in rows) {
                row.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(row.gameObject);
            }

            foreach (var item in structures) {
                var active = item.name == activeName;
                var row = UiFactory.CreateHorizontal(rows, "Structure", 10, new RectOffset(14, 14, 12, 12));
                UiFactory.AddLayoutElement(row.gameObject, 0, 84, 1, 0);
                row.GetComponent<Image>().color = active ? new Color(0.96f, 0.74f, 0.22f, 0.16f) : new Color(1, 1, 1, 0.06f);
                var details = UiFactory.CreateVertical(row, "Details", 2, new RectOffset());
                UiFactory.AddLayoutElement(details.gameObject, 0, 60, 1, 0);
                var name = UiFactory.CreateNameLabel(details, item.name, font, 22);
                UiFactory.SetLayoutPreferredHeight(name.gameObject, 32);
                var first = item.levels[0];
                var summary = $"{item.levels.Count} rounds   ·   {first.smallBlind}/{first.bigBlind}/{first.ante}   ·   {first.durationSeconds / 60} min";
                var info = UiFactory.CreateNameLabel(details, summary, font, 16);
                info.color = new Color(0.72f, 0.78f, 0.84f);
                UiFactory.SetLayoutPreferredHeight(info.gameObject, 26);
                var use = UiFactory.CreateButton(row, active ? "Active" : "Use", font, () => selectRequested?.Invoke(item.name), out _);
                use.interactable = !active;
                UiFactory.CreateButton(row, "Edit", font, () => editRequested?.Invoke(item.name), out _);
                var delete = UiFactory.CreateButton(row, "Delete", font, () => {
                    pendingDelete = item.name;
                    deletePrompt.text = $"Delete “{item.name}”?";
                    confirmation.gameObject.SetActive(true);
                }, out _);
                delete.interactable = !active;
                delete.image.color = new Color(0.85f, 0.56f, 0.5f);
            }
        }

        public void ShowError(string error) {
            message.text = error;
            message.gameObject.SetActive(!string.IsNullOrEmpty(error));
        }
    }
}
