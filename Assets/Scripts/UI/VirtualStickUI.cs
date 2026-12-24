using UnityEngine;
using UnityEngine.EventSystems;
using LostPassenger.Player;

namespace LostPassenger.UI
{
    /// <summary>
    /// On-screen virtual thumbstick for mobile/touch builds.
    /// Hidden on desktop by default (Application.isMobilePlatform).
    /// </summary>
    public class VirtualStickUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public PeterController peterController;
        public RectTransform stickBase;
        public RectTransform stickKnob;
        public float maxRadius = 64f;

        private Vector2 pointerStart;
        private bool dragging;

        public void OnPointerDown(PointerEventData eventData)
        {
            dragging = true;
            if (stickBase != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    stickBase, eventData.position, eventData.pressEventCamera, out pointerStart);
            }
            UpdateKnob(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            UpdateKnob(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            dragging = false;
            if (stickKnob != null) stickKnob.anchoredPosition = Vector2.zero;
            peterController?.SetMoveInput(Vector2.zero);
        }

        private void UpdateKnob(PointerEventData eventData)
        {
            if (stickBase == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                stickBase, eventData.position, eventData.pressEventCamera, out Vector2 localPoint);
            Vector2 delta = Vector2.ClampMagnitude(localPoint, maxRadius);
            if (stickKnob != null) stickKnob.anchoredPosition = delta;
            peterController?.SetMoveInput(delta / Mathf.Max(1f, maxRadius));
        }
    }
}
