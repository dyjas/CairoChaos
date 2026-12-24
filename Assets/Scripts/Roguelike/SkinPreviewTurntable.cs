using UnityEngine;
using UnityEngine.EventSystems;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Interactive 360-degree drag-to-spin turntable for previewing Peter Rubclub's outfits
    /// inside the 2 Zilla Shop. Pure uGUI pointer events; no legacy Input calls.
    /// </summary>
    public class SkinPreviewTurntable : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Transform modelPivot;
        public PeterSkinApplier previewApplier;
        public Camera previewCamera;
        public float autoRotateSpeed = 30f;
        public float dragSensitivity = 0.65f;

        private bool isDragging;
        private float currentYaw = 180f;

        private void OnEnable()
        {
            currentYaw = 180f;
            if (modelPivot != null) modelPivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
            if (previewCamera != null) previewCamera.enabled = true;
        }

        private void OnDisable()
        {
            isDragging = false;
            if (previewCamera != null) previewCamera.enabled = false;
        }

        public void ShowSkin(PeterSkinId skin)
        {
            if (previewApplier != null)
            {
                previewApplier.ignoreGlobalSkinEvents = true;
                previewApplier.Apply(skin);
            }
        }

        public void ResetAngle()
        {
            currentYaw = 180f;
            if (modelPivot != null) modelPivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isDragging = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isDragging = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            currentYaw -= eventData.delta.x * dragSensitivity;
            if (modelPivot != null) modelPivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
        }

        private void Update()
        {
            if (!isDragging && modelPivot != null)
            {
                currentYaw += autoRotateSpeed * Time.unscaledDeltaTime;
                modelPivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
            }
        }
    }
}
