using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Crisp live corner minimap showing Peter, uncollected golden Shrines,
    /// active Bosses, and zone landmarks across the 116x116m Grand Cairo map!
    /// </summary>
    public class MinimapUI : MonoBehaviour
    {
        public RectTransform mapRect;
        public RectTransform peterDot;
        public RectTransform bossDot;
        public Sprite dotSprite;
        public float worldHalfExtent = 46f;

        private readonly List<RectTransform> shrineDots = new List<RectTransform>();
        private bool builtShrines;

        private void Update()
        {
            var dir = ArenaDirector.Instance;
            if (dir == null || mapRect == null) return;

            if (!builtShrines && ShrineBeacon.Active.Count > 0)
            {
                builtShrines = true;
                for (int i = 0; i < ShrineBeacon.Active.Count; i++)
                {
                    var go = new GameObject($"ShrineDot_{i}", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(mapRect, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(10f, 10f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    var img = go.GetComponent<Image>();
                    img.sprite = dotSprite;
                    img.color = Palette.AccentGold;
                    img.raycastTarget = false;
                    shrineDots.Add(rt);
                }
            }

            if (peterDot != null && dir.peterTransform != null)
            {
                peterDot.anchoredPosition = WorldToMap(dir.peterTransform.position);
            }

            if (bossDot != null)
            {
                bool showBoss = dir.ActiveBoss != null && !dir.ActiveBoss.IsDead;
                bossDot.gameObject.SetActive(showBoss);
                if (showBoss)
                {
                    bossDot.anchoredPosition = WorldToMap(dir.ActiveBoss.transform.position);
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 10f) * 0.25f;
                    bossDot.localScale = Vector3.one * pulse;
                }
            }

            for (int i = 0; i < shrineDots.Count && i < ShrineBeacon.Active.Count; i++)
            {
                var s = ShrineBeacon.Active[i];
                bool show = s != null && !s.IsClaimed;
                shrineDots[i].gameObject.SetActive(show);
                if (show) shrineDots[i].anchoredPosition = WorldToMap(s.transform.position);
            }
        }

        private Vector2 WorldToMap(Vector3 worldPos)
        {
            float halfW = mapRect.rect.width * 0.5f - 8f;
            float halfH = mapRect.rect.height * 0.5f - 8f;
            float nx = Mathf.Clamp(worldPos.x / Mathf.Max(1f, worldHalfExtent), -1f, 1f);
            float nz = Mathf.Clamp(worldPos.z / Mathf.Max(1f, worldHalfExtent), -1f, 1f);
            return new Vector2(nx * halfW, nz * halfH);
        }
    }
}
