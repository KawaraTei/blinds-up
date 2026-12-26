using BlindsUp.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlindsUp.Editor {
    public class ScrollableInputFieldTests {
        [Test]
        public void DragFromACellGoesToTheListWithoutFocusingTheField() {
            var root = new GameObject("List", typeof(RectTransform), typeof(ScrollRect));
            var events = new GameObject("Events", typeof(EventSystem));
            try {
                var scroll = root.GetComponent<ScrollRect>();
                var field = new GameObject("Cell", typeof(RectTransform), typeof(ScrollableInputField));
                field.transform.SetParent(root.transform, false);
                var system = events.GetComponent<EventSystem>();
                var pointer = new PointerEventData(system) {
                    button = PointerEventData.InputButton.Left,
                    pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(field)
                };
                Assert.AreSame(field, pointer.pointerDrag);
                ExecuteEvents.Execute(field, pointer, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(field, pointer, ExecuteEvents.initializePotentialDrag);
                Assert.AreSame(scroll.gameObject, pointer.pointerDrag);
                Assert.IsNull(system.currentSelectedGameObject);
                Assert.AreSame(field, ExecuteEvents.GetEventHandler<IPointerClickHandler>(field));
            }
            finally {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(events);
            }
        }
    }
}
