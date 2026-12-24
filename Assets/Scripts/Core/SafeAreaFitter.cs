using UnityEngine;

namespace LostPassenger.Core
{
    /// <summary>
    /// Keeps HUD and menu roots inside Screen.safeArea (notches/rounded corners).
    /// Exposes ApplyRect so automated phone-readiness checks can feed an inset rect.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplyCurrentSafeArea();
        }

        private void Update()
        {
            Rect sa = Screen.safeArea;
            if (sa != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            {
                ApplyRect(sa, Screen.width, Screen.height);
            }
        }

        public void ApplyCurrentSafeArea()
        {
            ApplyRect(Screen.safeArea, Screen.width, Screen.height);
        }

        public void ApplyRect(Rect safeArea)
        {
            ApplyRect(safeArea, Screen.width, Screen.height);
        }

        public void ApplyRect(Rect safeArea, float screenWidth, float screenHeight)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (screenWidth <= 0f || screenHeight <= 0f) return;

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Mathf.RoundToInt(screenWidth), Mathf.RoundToInt(screenHeight));

            Vector2 anchorMin = new Vector2(
                Mathf.Clamp01(safeArea.x / screenWidth),
                Mathf.Clamp01(safeArea.y / screenHeight));
            Vector2 anchorMax = new Vector2(
                Mathf.Clamp01((safeArea.x + safeArea.width) / screenWidth),
                Mathf.Clamp01((safeArea.y + safeArea.height) / screenHeight));

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
