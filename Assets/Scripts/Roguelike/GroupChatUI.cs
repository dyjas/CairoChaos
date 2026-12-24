using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.Roguelike
{
    /// <summary>
    /// Live Messenger-style Group Chat popup in the corner of the screen ("Cairo Boys GC").
    /// Reacts to Peter's real-time chaos without ever pausing the gameplay!
    /// </summary>
    public class GroupChatUI : MonoBehaviour
    {
        public static GroupChatUI Instance { get; private set; }

        public RectTransform bubbleRoot;
        public Image avatarDot;
        public TextMeshProUGUI senderText;
        public TextMeshProUGUI messageText;
        public TextMeshProUGUI headerText;

        private struct ChatEntry
        {
            public string sender;
            public string text;
            public Color color;
        }

        private readonly Queue<ChatEntry> queue = new Queue<ChatEntry>();
        private readonly HashSet<string> usedTags = new HashSet<string>();
        private float showTimer;
        private float animT;
        private Vector2 basePos;
        private bool isShowing;

        private void Awake()
        {
            Instance = this;
            if (bubbleRoot != null)
            {
                basePos = bubbleRoot.anchoredPosition;
                bubbleRoot.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetRun()
        {
            queue.Clear();
            usedTags.Clear();
            isShowing = false;
            showTimer = 0f;
            animT = 0f;
            if (bubbleRoot != null) bubbleRoot.gameObject.SetActive(false);
        }

        public static void Send(string sender, string text, Color badgeColor, string onceTag = null)
        {
            if (Instance == null) return;
            if (!string.IsNullOrEmpty(onceTag) && !Instance.usedTags.Add(onceTag)) return;
            if (Instance.queue.Count >= 4) return;
            Instance.queue.Enqueue(new ChatEntry { sender = sender, text = text, color = badgeColor });
        }

        private void Update()
        {
            if (bubbleRoot == null) return;
            float dt = Time.unscaledDeltaTime;

            if (!isShowing)
            {
                if (queue.Count > 0)
                {
                    var e = queue.Dequeue();
                    if (senderText != null)
                    {
                        senderText.text = e.sender;
                        senderText.color = e.color;
                    }
                    if (avatarDot != null) avatarDot.color = e.color;
                    if (messageText != null) messageText.text = e.text;
                    isShowing = true;
                    showTimer = 3.6f;
                    animT = 0f;
                    bubbleRoot.gameObject.SetActive(true);
                }
                else
                {
                    return;
                }
            }

            showTimer -= dt;
            animT = Mathf.MoveTowards(animT, showTimer > 0.35f ? 1f : 0f, dt * 7f);
            float ease = animT * animT * (3f - 2f * animT);
            bubbleRoot.anchoredPosition = basePos + new Vector2((1f - ease) * -360f, 0f);

            if (showTimer <= 0f)
            {
                isShowing = false;
                bubbleRoot.gameObject.SetActive(false);
            }
        }
    }
}
