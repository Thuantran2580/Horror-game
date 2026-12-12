using UnityEngine;
using UnityEngine.EventSystems;

namespace Blackwood.Mobile
{
    public sealed class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public Canvas Canvas { get; set; }
        private int? pointer;
        private Vector2 delta;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (!pointer.HasValue && e.button == PointerEventData.InputButton.Left) pointer = e.pointerId;
        }
        public void OnDrag(PointerEventData e)
        {
            if (pointer == e.pointerId) delta += e.delta / Mathf.Max(0.01f, Canvas.scaleFactor);
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (pointer == e.pointerId) pointer = null;
        }
        private void OnDisable()
        {
            pointer = null;
            delta = Vector2.zero;
        }
        public Vector2 Consume()
        {
            var result = delta;
            delta = Vector2.zero;
            return result;
        }
    }
}
