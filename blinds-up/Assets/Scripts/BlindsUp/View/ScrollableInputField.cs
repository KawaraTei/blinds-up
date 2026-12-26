using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlindsUp.View {
    // Mobile number cells use InputField.OnPointerClick to open the keyboard.
    // A drag must reach the scroll view before the field takes focus.
    public sealed class ScrollableInputField : InputField, IInitializePotentialDragHandler {
        public override void OnPointerDown(PointerEventData eventData) {
            // Wait for the input module to distinguish a tap from a swipe.
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) {
            var scroll = GetComponentInParent<ScrollRect>();
            if (scroll != null && scroll.isActiveAndEnabled) {
                eventData.pointerDrag = scroll.gameObject;
                scroll.OnInitializePotentialDrag(eventData);
            }
        }
    }
}
