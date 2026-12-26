using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlindsUp.View {
    public static class UiFactory {
        public static RectTransform CreatePanel(RectTransform parent, string name, Color color) {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var image = gameObject.GetComponent<Image>();
            image.color = color;
            return gameObject.GetComponent<RectTransform>();
        }

        public static RectTransform CreateVertical(RectTransform parent, string name, int spacing, RectOffset padding) {
            var transform = CreatePanel(parent, name, Color.clear);
            var layout = transform.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return transform;
        }

        public static RectTransform CreateHorizontal(RectTransform parent, string name, int spacing, RectOffset padding) {
            var transform = CreatePanel(parent, name, Color.clear);
            var layout = transform.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return transform;
        }

        public static Text CreateText(RectTransform parent, string text, Font font, int fontSize, FontStyle style, Color color, TextAnchor alignment) {
            var gameObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            var label = gameObject.GetComponent<Text>();
            label.text = text;
            label.font = font;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Text CreateNameLabel(RectTransform parent, string name, Font font, int size) {
            var label = CreateText(parent, name, font, size, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = size;
            AddLayoutElement(label.gameObject, 0, 52, 1, 0);
            return label;
        }

        public static Button CreateButton(RectTransform parent, string labelText, Font font, Action onClick, out Text label) {
            var gameObject = new GameObject(labelText + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            gameObject.transform.SetParent(parent, false);
            var image = gameObject.GetComponent<Image>();
            image.color = new Color(0.96f, 0.74f, 0.22f, 1f);
            var button = gameObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());
            AddLayoutElement(gameObject, 96, 46, 0, 0);

            var textTransform = CreateText(gameObject.GetComponent<RectTransform>(), labelText, font, 18, FontStyle.Bold, new Color(0.06f, 0.06f, 0.06f, 1f), TextAnchor.MiddleCenter).rectTransform;
            Stretch(textTransform);
            label = textTransform.GetComponent<Text>();
            return button;
        }

        public static InputField CreateInput(RectTransform parent, Font font, string value, bool numeric = true) {
            var mobileCell = numeric && Application.isMobilePlatform;
            var fieldType = mobileCell ? typeof(ScrollableInputField) : typeof(InputField);
            var gameObject = new GameObject("Input", typeof(RectTransform), typeof(Image), fieldType);
            gameObject.transform.SetParent(parent, false);
            var image = gameObject.GetComponent<Image>();
            image.color = new Color(0.98f, 0.99f, 1f, 1f);

            var text = CreateText(gameObject.GetComponent<RectTransform>(), value, font, 18, FontStyle.Normal, new Color(0.05f, 0.06f, 0.07f, 1f), TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.supportRichText = false;

            var input = gameObject.GetComponent<InputField>();
            input.textComponent = text;
            input.text = value;
            input.contentType = numeric ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
            input.lineType = InputField.LineType.SingleLine;
            if (numeric && ShouldClearInputOnFirstEdit()) {
                gameObject.AddComponent<InputFieldClearOnFirstEdit>();
            }

            AddLayoutElement(gameObject, 0, 42, 1, 0);
            return input;
        }

        private static bool ShouldClearInputOnFirstEdit() {
            return Application.platform == RuntimePlatform.Android;
        }

        public static ScrollRect CreateScroll(RectTransform parent, string name) {
            var root = CreatePanel(parent, name, new Color(1f, 1f, 1f, 0.06f));
            var viewport = CreatePanel(root, "Viewport", new Color(1f, 1f, 1f, 0.01f));
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateVertical(viewport, "Content", 8, new RectOffset(0, 0, 0, 0));
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, 0f);
            content.offsetMax = new Vector2(0f, 0f);
            content.sizeDelta = new Vector2(0f, 0f);
            var contentSizeFitter = content.gameObject.AddComponent<ContentSizeFitter>();
            contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = root.gameObject.AddComponent<ScrollRect>();
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            return scrollRect;
        }

        public static LayoutElement AddLayoutElement(GameObject gameObject, float preferredWidth, float preferredHeight, float flexibleWidth, float flexibleHeight) {
            var layoutElement = gameObject.GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredWidth = preferredWidth;
            layoutElement.preferredHeight = preferredHeight;
            layoutElement.flexibleWidth = flexibleWidth;
            layoutElement.flexibleHeight = flexibleHeight;
            return layoutElement;
        }

        public static void SetLayoutPreferredHeight(GameObject gameObject, float preferredHeight) {
            var layoutElement = gameObject.GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = preferredHeight;
        }

        public static void SetChildrenFlexibleWidth(RectTransform parent, bool isFlexible) {
            for (var i = 0; i < parent.childCount; i++) {
                var child = parent.GetChild(i);
                var layoutElement = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
                layoutElement.preferredWidth = isFlexible ? 0 : 96;
                layoutElement.flexibleWidth = isFlexible ? 1 : 0;
            }
        }

        public static void ApplyColumnWeights(RectTransform parent, IReadOnlyList<float> columnWeights) {
            for (var i = 0; i < parent.childCount && i < columnWeights.Count; i++) {
                var child = parent.GetChild(i);
                var layoutElement = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
                layoutElement.minWidth = 0;
                layoutElement.preferredWidth = 0;
                layoutElement.flexibleWidth = Mathf.Max(0.01f, columnWeights[i]);
            }
        }

        public static void Stretch(RectTransform transform) {
            transform.anchorMin = Vector2.zero;
            transform.anchorMax = Vector2.one;
            transform.offsetMin = Vector2.zero;
            transform.offsetMax = Vector2.zero;
        }

        public static void SetLayoutDirection(RectTransform transform, bool isVertical) {
            if (isVertical) {
                var horizontal = transform.GetComponent<HorizontalLayoutGroup>();
                if (horizontal != null) {
                    DestroyLayoutGroup(horizontal);
                }

                var vertical = transform.GetComponent<VerticalLayoutGroup>() ?? transform.gameObject.AddComponent<VerticalLayoutGroup>();
                vertical.spacing = 14;
                vertical.childControlWidth = true;
                vertical.childControlHeight = true;
                vertical.childForceExpandWidth = true;
                vertical.childForceExpandHeight = false;
                return;
            }

            var currentVertical = transform.GetComponent<VerticalLayoutGroup>();
            if (currentVertical != null) {
                DestroyLayoutGroup(currentVertical);
            }

            var currentHorizontal = transform.GetComponent<HorizontalLayoutGroup>() ?? transform.gameObject.AddComponent<HorizontalLayoutGroup>();
            currentHorizontal.spacing = 22;
            currentHorizontal.childControlWidth = true;
            currentHorizontal.childControlHeight = true;
            currentHorizontal.childForceExpandWidth = false;
            currentHorizontal.childForceExpandHeight = true;
        }

        private static void DestroyLayoutGroup(Component component) {
            UnityEngine.Object.DestroyImmediate(component);
        }
    }

    [RequireComponent(typeof(InputField))]
    public sealed class InputFieldClearOnFirstEdit : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerClickHandler {
        private static readonly Color normalTextColor = new(0.05f, 0.06f, 0.07f, 1f);
        private static readonly Color selectedTextColor = new(0.48f, 0.52f, 0.56f, 1f);

        private InputField inputField;
        private string originalText = string.Empty;
        private bool isWaitingForFirstEdit;
        private bool isChangingInternally;

        private void Awake() {
            inputField = GetComponent<InputField>();
            inputField.onValueChanged.AddListener(HandleValueChanged);
        }

        private void OnDestroy() {
            if (inputField != null) {
                inputField.onValueChanged.RemoveListener(HandleValueChanged);
            }
        }

        public void OnSelect(BaseEventData eventData) {
            PrepareFirstEditReplacement();
        }

        public void OnDeselect(BaseEventData eventData) {
            isWaitingForFirstEdit = false;
            SetTextColor(normalTextColor);
        }

        public void OnPointerClick(PointerEventData eventData) {
            PrepareFirstEditReplacement();
        }

        private void PrepareFirstEditReplacement() {
            if (inputField == null) {
                inputField = GetComponent<InputField>();
            }

            originalText = inputField.text;
            isWaitingForFirstEdit = true;
            SetTextColor(selectedTextColor);
        }

        private void HandleValueChanged(string nextText) {
            if (!isWaitingForFirstEdit || isChangingInternally) {
                return;
            }

            if (nextText == originalText) {
                return;
            }

            isWaitingForFirstEdit = false;
            SetTextColor(normalTextColor);
            var replacementText = ExtractReplacementText(originalText, nextText);
            isChangingInternally = true;
            inputField.SetTextWithoutNotify(replacementText);
            inputField.caretPosition = inputField.text.Length;
            inputField.selectionAnchorPosition = inputField.text.Length;
            inputField.selectionFocusPosition = inputField.text.Length;
            isChangingInternally = false;
        }

        private void SetTextColor(Color color) {
            if (inputField?.textComponent != null) {
                inputField.textComponent.color = color;
            }
        }

        private static string ExtractReplacementText(string previousText, string nextText) {
            if (string.IsNullOrEmpty(previousText)) {
                return nextText;
            }

            if (string.IsNullOrEmpty(nextText)) {
                return string.Empty;
            }

            var prefixLength = 0;
            while (prefixLength < previousText.Length
                   && prefixLength < nextText.Length
                   && previousText[prefixLength] == nextText[prefixLength]) {
                prefixLength++;
            }

            var suffixLength = 0;
            while (suffixLength < previousText.Length - prefixLength
                   && suffixLength < nextText.Length - prefixLength
                   && previousText[previousText.Length - 1 - suffixLength] == nextText[nextText.Length - 1 - suffixLength]) {
                suffixLength++;
            }

            var replacementLength = nextText.Length - prefixLength - suffixLength;
            return replacementLength > 0
                ? nextText.Substring(prefixLength, replacementLength)
                : string.Empty;
        }
    }
}
