using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BlindsUp.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace BlindsUp.View {
    public class BlindStructureEditorView {
        private const float durationColumnWeight = 0.22f;
        private const float smallBlindColumnWeight = 0.23f;
        private const float bigBlindColumnWeight = 0.23f;
        private const float anteColumnWeight = 0.22f;
        private const float deleteColumnWeight = 0.1f;
        private const float cellSpacing = 8f;
        private const float cellHorizontalPadding = 8f;
        private const float cellVerticalPadding = 6f;

        private readonly Font font;
        private readonly GameObject rootObject;
        private readonly RectTransform rowsContent;
        private readonly ScrollRect scroll;
        private readonly InputField nameInput;
        private readonly Text title;
        private readonly Text message;
        private readonly Button saveAs;
        private readonly Text saveLabel;
        private readonly List<BlindLevelRowView> rows = new();

        public event Action<BlindStructure, bool> saveRequested;
        public event Action refreshRequested;
        public event Action closeRequested;

        public BlindStructureEditorView(RectTransform parent, Font font) {
            this.font = font;
            rootObject = UiFactory.CreatePanel(parent, "EditorScreen", new Color(0.07f, 0.08f, 0.09f, 1f)).gameObject;
            var rootTransform = rootObject.GetComponent<RectTransform>();
            UiFactory.Stretch(rootTransform);

            var content = UiFactory.CreateVertical(rootTransform, "EditorContent", 14, new RectOffset(24, 24, 22, 22));
            UiFactory.Stretch(content);

            var header = UiFactory.CreateHorizontal(content, "EditorHeader", 12, new RectOffset(0, 0, 0, 0));
            UiFactory.AddLayoutElement(header.gameObject, 0, 56, 0, 0);
            title = UiFactory.CreateNameLabel(header, "", font, 28);
            UiFactory.CreateButton(header, "Close", font, () => closeRequested?.Invoke(), out _);

            var nameRow = UiFactory.CreateHorizontal(content, "NameRow", 12, new RectOffset());
            UiFactory.AddLayoutElement(nameRow.gameObject, 0, 48, 0, 0);
            UiFactory.CreateText(nameRow, "Name", font, 19, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            nameInput = UiFactory.CreateInput(nameRow, font, "", false);
            nameInput.gameObject.name = "StructureName";
            nameInput.characterLimit = 32;
            nameInput.onValueChanged.AddListener(_ => ShowError(""));
            message = UiFactory.CreateNameLabel(content, "", font, 18);
            message.color = new Color(1f, 0.68f, 0.48f);
            UiFactory.SetLayoutPreferredHeight(message.gameObject, 26);

            var columnHeader = UiFactory.CreatePanel(content, "ColumnHeader", Color.clear);
            UiFactory.AddLayoutElement(columnHeader.gameObject, 0, 32, 0, 0);
            CreateHeaderText(columnHeader, "Min", 0);
            CreateHeaderText(columnHeader, "Small", 1);
            CreateHeaderText(columnHeader, "Big", 2);
            CreateHeaderText(columnHeader, "Ante", 3);
            CreateCell(columnHeader, 4, 0f, 0f);

            scroll = UiFactory.CreateScroll(content, "EditorRows");
            UiFactory.AddLayoutElement(scroll.gameObject, 0, 0, 1, 1);
            rowsContent = scroll.content;

            var footer = UiFactory.CreateHorizontal(content, "EditorFooter", 10, new RectOffset(0, 0, 0, 0));
            UiFactory.AddLayoutElement(footer.gameObject, 0, 56, 0, 0);
            UiFactory.CreateButton(footer, "Add", font, AddDefaultRow, out _);
            UiFactory.CreateButton(footer, "Revert", font, () => refreshRequested?.Invoke(), out _);
            saveAs = UiFactory.CreateButton(footer, "Save As", font, () => Save(true), out _);
            UiFactory.CreateButton(footer, "Save", font, () => Save(false), out saveLabel);
            UiFactory.SetChildrenFlexibleWidth(footer, true);
        }

        public void SetActive(bool isActive) {
            rootObject.SetActive(isActive);
        }

        public void ShowError(string error) {
            message.text = error;
            message.gameObject.SetActive(!string.IsNullOrEmpty(error));
        }

        public void Render(BlindStructure structure) {
            var isNew = string.IsNullOrEmpty(structure.name);
            title.text = isNew ? "New Structure" : "Edit Structure";
            nameInput.SetTextWithoutNotify(structure.name);
            saveAs.gameObject.SetActive(!isNew);
            saveLabel.text = isNew ? "Save" : "Update";
            ShowError("");
            ClearRows();
            foreach (var level in structure.levels) {
                AddRow(level);
            }
            RefreshRowsLayout();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }

        private void AddDefaultRow() {
            var source = rows[^1].CreateLevel();
            AddRow(new BlindLevel(source.durationSeconds, source.smallBlind * 2, source.bigBlind * 2, source.ante));
            RefreshRowsLayout();
            scroll.verticalNormalizedPosition = 0f;
        }

        private void Save(bool asCopy) {
            var levels = rows.Select(row => row.CreateLevel()).ToList();
            saveRequested?.Invoke(new BlindStructure(nameInput.text, levels), asCopy);
        }

        private void AddRow(BlindLevel level) {
            var row = new BlindLevelRowView(rowsContent, font, level, RemoveRow);
            rows.Add(row);
        }

        private void RemoveRow(BlindLevelRowView row) {
            if (rows.Count <= 1) {
                return;
            }

            rows.Remove(row);
            UnityEngine.Object.Destroy(row.rootObject);
            RefreshRowsLayout();
        }

        private void ClearRows() {
            foreach (var row in rows) {
                row.rootObject.SetActive(false);
                UnityEngine.Object.Destroy(row.rootObject);
            }
            rows.Clear();
        }

        private void RefreshRowsLayout() {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rowsContent);
            var preferredHeight = LayoutUtility.GetPreferredHeight(rowsContent);
            rowsContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(preferredHeight, 1f));
        }

        private void CreateHeaderText(RectTransform parent, string text, int columnIndex) {
            var cell = CreateCell(parent, columnIndex, 0f, 0f);
            var label = UiFactory.CreateText(cell, text, font, 15, FontStyle.Bold, new Color(0.7f, 0.76f, 0.8f, 1f), TextAnchor.MiddleCenter);
            UiFactory.Stretch(label.rectTransform);
        }

        private static RectTransform CreateCell(RectTransform parent, int columnIndex, float verticalPadding, float horizontalPadding) {
            var cell = UiFactory.CreatePanel(parent, $"Cell{columnIndex}", Color.clear);
            cell.GetComponent<Image>().raycastTarget = false;
            var start = GetColumnStart(columnIndex);
            var end = GetColumnEnd(columnIndex);
            var leftGap = columnIndex == 0 ? horizontalPadding : cellSpacing * 0.5f;
            var rightGap = columnIndex == 4 ? horizontalPadding : cellSpacing * 0.5f;

            cell.anchorMin = new Vector2(start, 0f);
            cell.anchorMax = new Vector2(end, 1f);
            cell.offsetMin = new Vector2(leftGap, verticalPadding);
            cell.offsetMax = new Vector2(-rightGap, -verticalPadding);
            return cell;
        }

        private static float GetColumnStart(int columnIndex) {
            return columnIndex switch {
                0 => 0f,
                1 => durationColumnWeight,
                2 => durationColumnWeight + smallBlindColumnWeight,
                3 => durationColumnWeight + smallBlindColumnWeight + bigBlindColumnWeight,
                4 => durationColumnWeight + smallBlindColumnWeight + bigBlindColumnWeight + anteColumnWeight,
                _ => 0f
            };
        }

        private static float GetColumnEnd(int columnIndex) {
            return columnIndex switch {
                0 => durationColumnWeight,
                1 => durationColumnWeight + smallBlindColumnWeight,
                2 => durationColumnWeight + smallBlindColumnWeight + bigBlindColumnWeight,
                3 => durationColumnWeight + smallBlindColumnWeight + bigBlindColumnWeight + anteColumnWeight,
                4 => durationColumnWeight + smallBlindColumnWeight + bigBlindColumnWeight + anteColumnWeight + deleteColumnWeight,
                _ => 1f
            };
        }

        private class BlindLevelRowView {
            public readonly GameObject rootObject;
            private readonly InputField durationMinutesInput;
            private readonly InputField smallBlindInput;
            private readonly InputField bigBlindInput;
            private readonly InputField anteInput;

            public BlindLevelRowView(RectTransform parent, Font font, BlindLevel level, Action<BlindLevelRowView> removeRequested) {
                var row = UiFactory.CreatePanel(parent, "BlindLevelRow", new Color(1f, 1f, 1f, 0.08f));
                rootObject = row.gameObject;
                row.GetComponent<Image>().raycastTarget = false;
                UiFactory.AddLayoutElement(rootObject, 0, Application.isMobilePlatform ? 88 : 54, 0, 0);

                durationMinutesInput = CreateCellInput(row, font, Mathf.Max(1, level.durationSeconds / 60).ToString(CultureInfo.InvariantCulture), 0);
                smallBlindInput = CreateCellInput(row, font, level.smallBlind.ToString(CultureInfo.InvariantCulture), 1);
                bigBlindInput = CreateCellInput(row, font, level.bigBlind.ToString(CultureInfo.InvariantCulture), 2);
                anteInput = CreateCellInput(row, font, level.ante.ToString(CultureInfo.InvariantCulture), 3);
                var deleteCell = CreateCell(row, 4, cellVerticalPadding, cellHorizontalPadding);
                var deleteButton = UiFactory.CreateButton(deleteCell, "Del", font, () => removeRequested?.Invoke(this), out _);
                UiFactory.Stretch(deleteButton.GetComponent<RectTransform>());
            }

            private static InputField CreateCellInput(RectTransform row, Font font, string value, int columnIndex) {
                var cell = CreateCell(row, columnIndex, cellVerticalPadding, cellHorizontalPadding);
                var input = UiFactory.CreateInput(cell, font, value);
                UiFactory.Stretch(input.GetComponent<RectTransform>());
                return input;
            }

            public BlindLevel CreateLevel() {
                var minutes = Math.Max(1, ParsePositiveInt(durationMinutesInput.text, 10));
                var smallBlind = ParsePositiveInt(smallBlindInput.text, 100);
                var bigBlind = ParsePositiveInt(bigBlindInput.text, smallBlind * 2);
                var ante = ParsePositiveInt(anteInput.text, 0);
                return new BlindLevel(minutes * 60, smallBlind, bigBlind, ante);
            }

            private int ParsePositiveInt(string text, int fallback) {
                if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) {
                    return fallback;
                }

                return Math.Max(0, value);
            }
        }
    }
}
