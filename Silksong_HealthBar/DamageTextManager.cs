using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthbarPlugin
{
    public sealed class DamageTextManager : MonoBehaviour
    {
        private const int MaximumActiveTexts = 32;
        private const float RiseDistance = 1.4f;

        private sealed class Slot
        {
            internal GameObject Root;
            internal Text Label;
            internal Vector3 StartPosition;
            internal float StartedAt;
            internal float Duration;
            internal bool Active;
        }

        private readonly List<Slot> slots = new List<Slot>(MaximumActiveTexts);

        public static DamageTextManager Instance { get; private set; }
        public static Font SharedFont { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SharedFont = LoadFont();
        }

        public void ShowDamageText(Vector3 worldPosition, int damage)
        {
            if (damage <= 0 || !Plugin.ShowDamageText.Value)
            {
                return;
            }

            Slot slot = AcquireSlot();
            slot.StartPosition = worldPosition + Vector3.up;
            slot.StartedAt = Time.unscaledTime;
            slot.Duration = Plugin.DamageTextDuration.Value;
            slot.Active = true;
            slot.Label.text = Plugin.DamageTextUseSign.Value ? "-" + damage : damage.ToString();
            slot.Label.fontSize = Plugin.DamageTextFontSize.Value;
            slot.Label.color = HealthBarView.ParseColor(Plugin.DamageTextColor.Value, new Color(0.86f, 0.08f, 0.24f, 1f));
            slot.Root.transform.position = slot.StartPosition;
            slot.Root.SetActive(true);
        }

        public void ClearAllDamageTexts()
        {
            foreach (Slot slot in slots)
            {
                slot.Active = false;
                if (slot.Root != null)
                {
                    slot.Root.SetActive(false);
                }
            }
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            foreach (Slot slot in slots)
            {
                if (!slot.Active)
                {
                    continue;
                }

                float progress = Mathf.Clamp01((now - slot.StartedAt) / Mathf.Max(0.01f, slot.Duration));
                slot.Root.transform.position = slot.StartPosition + Vector3.up * (RiseDistance * progress);
                Color color = slot.Label.color;
                color.a = 1f - progress;
                slot.Label.color = color;

                if (progress >= 1f)
                {
                    slot.Active = false;
                    slot.Root.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            ClearAllDamageTexts();
            slots.Clear();
            if (Instance == this)
            {
                Instance = null;
                SharedFont = null;
            }
        }

        private Slot AcquireSlot()
        {
            foreach (Slot slot in slots)
            {
                if (!slot.Active)
                {
                    return slot;
                }
            }

            if (slots.Count < MaximumActiveTexts)
            {
                Slot created = CreateSlot(slots.Count);
                slots.Add(created);
                return created;
            }

            Slot oldest = slots[0];
            for (int index = 1; index < slots.Count; index++)
            {
                if (slots[index].StartedAt < oldest.StartedAt)
                {
                    oldest = slots[index];
                }
            }
            return oldest;
        }

        private Slot CreateSlot(int index)
        {
            GameObject root = new GameObject("DamageText." + index, typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            root.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 110;

            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(root.transform, false);
            rect.sizeDelta = new Vector2(500f, 140f);

            Text label = textObject.GetComponent<Text>();
            label.font = SharedFont;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;

            root.SetActive(false);
            return new Slot { Root = root, Label = label };
        }

        private static Font LoadFont()
        {
            string[] builtInNames = { "LegacyRuntime.ttf", "Arial.ttf" };
            foreach (string name in builtInNames)
            {
                try
                {
                    Font font = Resources.GetBuiltinResource<Font>(name);
                    if (font != null)
                    {
                        return font;
                    }
                }
                catch (UnityException)
                {
                    // The built-in font name differs between Unity generations.
                }
            }

            Font[] fonts = Resources.FindObjectsOfTypeAll<Font>();
            return fonts.Length > 0 ? fonts[0] : null;
        }
    }
}
