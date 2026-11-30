using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthbarPlugin
{
    public sealed class DamageTextManager : MonoBehaviour
    {
        private const int MaximumActiveTexts = 32;
        private const float RiseDistance = 1.4f;
        private const float BaseScale = 0.01f;
        private const float PunchScale = 0.3f;
        private const float PunchDuration = 0.15f;
        private const float CriticalFontScale = 1.3f;

        private sealed class Slot
        {
            internal GameObject Root;
            internal Text Label;
            internal Vector3 StartPosition;
            internal float StartedAt;
            internal float Duration;
            internal bool Active;
            internal int TargetId;
            internal DamageKind Kind;
            internal int Total;
            internal float LastHitAt;
            internal Color BaseColor;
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
            ShowDamageText(null, worldPosition, damage, DamageKind.Normal);
        }

        public void ShowDamageText(HealthManager target, Vector3 worldPosition, int damage, DamageKind kind)
        {
            if (damage <= 0 || !Plugin.ShowDamageText.Value)
            {
                return;
            }

            float now = Time.unscaledTime;
            int targetId = target != null ? target.GetInstanceID() : 0;
            Slot slot = Plugin.DamageTextCombineCombo.Value && targetId != 0 ? FindComboSlot(targetId, kind, now) : null;
            if (slot != null)
            {
                slot.Total += damage;
            }
            else
            {
                slot = AcquireSlot();
                slot.TargetId = targetId;
                slot.Kind = kind;
                slot.Total = damage;
                slot.BaseColor = ColorFor(kind);
                int fontSize = Plugin.DamageTextFontSize.Value;
                slot.Label.fontSize = kind == DamageKind.Critical ? Mathf.RoundToInt(fontSize * CriticalFontScale) : fontSize;
            }

            slot.StartPosition = worldPosition + Vector3.up;
            slot.StartedAt = now;
            slot.LastHitAt = now;
            slot.Duration = Plugin.DamageTextDuration.Value;
            slot.Active = true;
            slot.Label.text = Plugin.DamageTextUseSign.Value ? "-" + slot.Total : slot.Total.ToString();
            slot.Label.color = slot.BaseColor;
            slot.Root.transform.position = slot.StartPosition;
            slot.Root.transform.localScale = Vector3.one * (BaseScale * (1f + PunchScale));
            slot.Root.SetActive(true);
        }

        private Slot FindComboSlot(int targetId, DamageKind kind, float now)
        {
            float window = Plugin.DamageTextComboWindow.Value;
            foreach (Slot slot in slots)
            {
                if (slot.Active && slot.TargetId == targetId && slot.Kind == kind && now - slot.LastHitAt <= window)
                {
                    return slot;
                }
            }

            return null;
        }

        private static Color ColorFor(DamageKind kind)
        {
            Color fallback = new Color(0.86f, 0.08f, 0.24f, 1f);
            Color normal = HealthBarView.ParseColor(Plugin.DamageTextColor.Value, fallback);
            if (!Plugin.DamageTextColorByAttackType.Value)
            {
                return normal;
            }

            switch (kind)
            {
                case DamageKind.Critical:
                    return HealthBarView.ParseColor(Plugin.DamageTextCriticalColor.Value, normal);
                case DamageKind.Tool:
                    return HealthBarView.ParseColor(Plugin.DamageTextToolColor.Value, normal);
                case DamageKind.Skill:
                    return HealthBarView.ParseColor(Plugin.DamageTextSkillColor.Value, normal);
                default:
                    return normal;
            }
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
                float punch = 1f - Mathf.Clamp01((now - slot.LastHitAt) / PunchDuration);
                slot.Root.transform.localScale = Vector3.one * (BaseScale * (1f + PunchScale * punch));
                Color color = slot.BaseColor;
                color.a *= 1f - progress;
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
            root.transform.localScale = Vector3.one * BaseScale;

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
