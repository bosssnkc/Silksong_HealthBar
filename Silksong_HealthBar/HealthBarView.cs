using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HealthbarPlugin
{
    internal static class HealthBarCoordinator
    {
        internal static void OnHeroHealthChanged(HealthManager target, int beforeHealth, int afterHealth, DamageKind kind = DamageKind.Normal)
        {
            int damage = beforeHealth - afterHealth;
            if (damage > 0 && Plugin.ShowDamageText.Value && DamageTextManager.Instance != null)
            {
                DamageTextManager.Instance.ShowDamageText(target, target.transform.position, damage, kind);
            }

            int observedMaximum = Mathf.Max(beforeHealth, afterHealth);
            EnemyHealthBar enemyView = target.GetComponent<EnemyHealthBar>();
            BossHealthBar bossView = target.GetComponent<BossHealthBar>();
            if (enemyView != null)
            {
                observedMaximum = Mathf.Max(observedMaximum, enemyView.MaxHealth);
            }

            if (bossView != null)
            {
                observedMaximum = Mathf.Max(observedMaximum, bossView.MaxHealth);
            }

            if (observedMaximum <= 0 || observedMaximum > Plugin.BossMaxHealth.Value)
            {
                RemoveView(enemyView);
                RemoveView(bossView);
                return;
            }

            bool bossStyle = observedMaximum > Plugin.BossHealthThreshold.Value;
            bool enabled = bossStyle ? Plugin.ShowBossHealthBar.Value : Plugin.ShowEnemyHealthBar.Value;
            if (!enabled)
            {
                RemoveView(enemyView);
                RemoveView(bossView);
                return;
            }

            HealthBarView view;
            if (bossStyle)
            {
                RemoveView(enemyView);
                view = bossView != null ? bossView : target.gameObject.AddComponent<BossHealthBar>();
            }
            else
            {
                RemoveView(bossView);
                view = enemyView != null ? enemyView : target.gameObject.AddComponent<EnemyHealthBar>();
            }

            view.Initialize(target, observedMaximum);
            if (damage > 0)
            {
                view.OnDamageTaken(beforeHealth);
            }
            else
            {
                view.RefreshValues();
            }
        }

        internal static void RefreshAllViews()
        {
            EnemyHealthBar[] enemyViews = UnityEngine.Object.FindObjectsByType<EnemyHealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            BossHealthBar[] bossViews = UnityEngine.Object.FindObjectsByType<BossHealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (EnemyHealthBar view in enemyViews)
            {
                RefreshView(view);
            }

            foreach (BossHealthBar view in bossViews)
            {
                RefreshView(view);
            }

            BossHealthBarManager.RefreshLayout();
        }

        internal static void RemoveAllViews()
        {
            EnemyHealthBar[] enemyViews = UnityEngine.Object.FindObjectsByType<EnemyHealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            BossHealthBar[] bossViews = UnityEngine.Object.FindObjectsByType<BossHealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (EnemyHealthBar view in enemyViews)
            {
                RemoveView(view);
            }

            foreach (BossHealthBar view in bossViews)
            {
                RemoveView(view);
            }
        }

        private static void RefreshView(HealthBarView view)
        {
            if (view == null || view.Manager == null)
            {
                RemoveView(view);
                return;
            }

            int maximum = Mathf.Max(view.MaxHealth, view.Manager.hp);
            bool wantsBoss = maximum > Plugin.BossHealthThreshold.Value;
            bool enabled = wantsBoss ? Plugin.ShowBossHealthBar.Value : Plugin.ShowEnemyHealthBar.Value;
            if (!enabled || maximum > Plugin.BossMaxHealth.Value)
            {
                RemoveView(view);
                return;
            }

            if (view.BossStyle != wantsBoss)
            {
                HealthManager manager = view.Manager;
                bool wasVisible = view.IsDisplayed;
                RemoveView(view);
                HealthBarView replacement = wantsBoss
                    ? (HealthBarView)manager.gameObject.AddComponent<BossHealthBar>()
                    : manager.gameObject.AddComponent<EnemyHealthBar>();
                replacement.Initialize(manager, maximum);
                if (wasVisible)
                {
                    replacement.OnDamageTaken();
                }
                return;
            }

            view.RecreateHealthBar();
        }

        private static void RemoveView(HealthBarView view)
        {
            if (view == null)
            {
                return;
            }

            view.HideImmediately();
            view.enabled = false;
            UnityEngine.Object.Destroy(view);
        }
    }

    public abstract class HealthBarView : MonoBehaviour
    {
        private HealthManager healthManager;
        private int maximumHealth;
        private int lastHealth;
        private float hideAt;
        private float worldOffsetY = 1.5f;
        private bool activated;

        private GameObject uiRoot;
        private RectTransform panelRect;
        private Image backgroundImage;
        private Image fillImage;
        private Text healthText;
        private Text nameText;
        private Image trailImage;
        private float trailRatio = -1f;
        private float lastFillRatio = 1f;
        private float trailHoldUntil;

        public HealthManager Manager => healthManager;
        public int MaxHealth => maximumHealth;
        public bool BossStyle => IsBossStyle;
        public bool IsDisplayed => uiRoot != null && uiRoot.activeSelf;

        protected abstract bool IsBossStyle { get; }

        public void Initialize(HealthManager manager, int observedMaximum)
        {
            if (manager == null)
            {
                return;
            }

            healthManager = manager;
            maximumHealth = Mathf.Max(maximumHealth, observedMaximum);
            lastHealth = manager.hp;
            if (!IsBossStyle)
            {
                CacheWorldOffset();
            }

            EnsureUi();
            RefreshValues();
        }

        public void RecordMaxHealth(int health)
        {
            maximumHealth = Mathf.Max(maximumHealth, health);
            RefreshValues();
        }

        public void OnDamageTaken(int healthBeforeHit = -1)
        {
            EnsureInitialized();
            if (healthManager == null || healthManager.hp <= 0)
            {
                HideImmediately();
                return;
            }

            activated = true;
            SetVisible(true);
            hideAt = Time.unscaledTime + Plugin.HealthBarHideDelay.Value;
            RefreshValues();

            // When the bar was hidden, start the trail from the health the target had before this hit.
            if (trailImage != null && healthBeforeHit > 0 && maximumHealth > 0)
            {
                float before = Mathf.Clamp01((float)healthBeforeHit / maximumHealth);
                if (before > trailRatio)
                {
                    trailRatio = before;
                    trailImage.fillAmount = before;
                    trailHoldUntil = Time.unscaledTime + Plugin.DamageTrailDelay.Value;
                }
            }
        }

        public void RecreateHealthBar()
        {
            bool wasVisible = IsDisplayed;
            DestroyUi();
            EnsureUi();
            RefreshValues();
            SetVisible(wasVisible && IsStyleEnabled());
        }

        public void RefreshValues()
        {
            if (healthManager == null || fillImage == null)
            {
                return;
            }

            int current = healthManager.hp;
            if (current > maximumHealth && current <= Plugin.BossMaxHealth.Value)
            {
                maximumHealth = current;
            }

            float ratio = maximumHealth > 0 ? Mathf.Clamp01((float)current / maximumHealth) : 0f;
            fillImage.fillAmount = ratio;
            UpdateTrailTarget(ratio);
            if (healthText != null)
            {
                healthText.text = $"{Mathf.Max(0, current)}/{maximumHealth}";
                healthText.color = !IsBossStyle && Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value && ratio < 0.49f
                    ? Color.white
                    : ParseColor(IsBossStyle ? Plugin.BossHealthBarNumbersColor.Value : Plugin.HealthBarNumbersColor.Value, Color.white);
            }

            if (current <= 0)
            {
                HideImmediately();
            }
        }

        public void HideImmediately()
        {
            SetVisible(false);
        }

        public void ApplyManagedPosition(int visibleIndex)
        {
            if (!IsBossStyle || panelRect == null)
            {
                return;
            }

            bool bottom = Plugin.BossHealthBarBottomPosition.Value;
            panelRect.anchorMin = bottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f);
            panelRect.anchorMax = panelRect.anchorMin;
            panelRect.pivot = bottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 1f);
            float direction = bottom ? 1f : -1f;
            float spacing = Plugin.BossHealthBarHeight.Value + 54f;
            panelRect.anchoredPosition = new Vector2(0f, direction * (42f + visibleIndex * spacing));
        }

        private void Start()
        {
            EnsureInitialized();
            if (uiRoot != null && !activated)
            {
                uiRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (healthManager == null)
            {
                return;
            }

            int current = healthManager.hp;
            if (current != lastHealth)
            {
                int previous = lastHealth;
                lastHealth = current;
                if (ShouldReshowOnHealthRestored(previous, current))
                {
                    ReshowAfterHealthRestored(previous, current);
                }
                else
                {
                    RefreshValues();
                }
            }

            AnimateTrail();
            if (IsDisplayed && Time.unscaledTime >= hideAt && !IsTrailAnimating)
            {
                SetVisible(false);
            }
        }

        private bool IsTrailAnimating => trailImage != null && trailRatio > lastFillRatio;

        private void UpdateTrailTarget(float ratio)
        {
            if (trailImage != null)
            {
                if (trailRatio < 0f || !IsDisplayed || ratio >= trailRatio)
                {
                    trailRatio = ratio;
                }
                else if (ratio < lastFillRatio)
                {
                    // Every new drop restarts the wait, so a combo drains in one smooth sweep afterwards.
                    trailHoldUntil = Time.unscaledTime + Plugin.DamageTrailDelay.Value;
                }

                trailImage.fillAmount = trailRatio;
            }

            lastFillRatio = ratio;
        }

        private void AnimateTrail()
        {
            if (!IsTrailAnimating || !IsDisplayed || Time.unscaledTime < trailHoldUntil)
            {
                return;
            }

            trailRatio = Mathf.MoveTowards(trailRatio, lastFillRatio, Plugin.DamageTrailSpeed.Value * Time.unscaledDeltaTime);
            trailImage.fillAmount = trailRatio;
        }

        // Some bosses drop to 0 HP (which hides the bar) and are then refilled for the next phase,
        // or heal between phases. Without a new hit from the player the bar would stay hidden.
        private bool ShouldReshowOnHealthRestored(int previous, int current)
        {
            return IsBossStyle
                && activated
                && Plugin.BossReshowOnPhaseChange.Value
                && IsStyleEnabled()
                && current > previous
                && current > 0
                && current <= Plugin.BossMaxHealth.Value
                && healthManager.isActiveAndEnabled
                && healthManager.gameObject.activeInHierarchy;
        }

        private void ReshowAfterHealthRestored(int previous, int current)
        {
            if (previous <= 0)
            {
                // A refill from zero starts a new phase; measure the bar against the new pool.
                maximumHealth = current;
            }

            EnsureUi();
            RefreshValues();
            SetVisible(true);
            hideAt = Time.unscaledTime + Plugin.HealthBarHideDelay.Value;
        }

        private void LateUpdate()
        {
            if (!IsBossStyle && IsDisplayed && uiRoot != null && healthManager != null)
            {
                uiRoot.transform.position = healthManager.transform.position + Vector3.up * worldOffsetY;
                uiRoot.transform.rotation = Quaternion.identity;
            }
        }

        private void OnDestroy()
        {
            if (IsBossStyle)
            {
                BossHealthBarManager.Unregister(this as BossHealthBar);
            }
            DestroyUi();
        }

        private void EnsureInitialized()
        {
            if (healthManager == null)
            {
                healthManager = GetComponent<HealthManager>();
            }

            if (healthManager != null)
            {
                maximumHealth = Mathf.Max(maximumHealth, healthManager.hp);
                lastHealth = healthManager.hp;
            }

            EnsureUi();
        }

        private void EnsureUi()
        {
            if (uiRoot != null || healthManager == null)
            {
                return;
            }

            if (IsBossStyle)
            {
                CreateBossUi();
                BossHealthBarManager.Register(this as BossHealthBar);
            }
            else
            {
                CreateEnemyUi();
            }

            SetVisible(false);
        }

        private void CreateEnemyUi()
        {
            uiRoot = new GameObject("EnemyHealthBar.Canvas", typeof(RectTransform), typeof(Canvas));
            Canvas canvas = uiRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            uiRoot.transform.localScale = Vector3.one * 0.01f;
            uiRoot.transform.position = healthManager.transform.position + Vector3.up * worldOffsetY;

            panelRect = CreatePanel(uiRoot.transform, Plugin.HealthBarWidth.Value, Plugin.HealthBarHeight.Value);
            ConfigureImages(false);
            CreateHealthText(false);
        }

        private void CreateBossUi()
        {
            uiRoot = new GameObject("BossHealthBar.Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = uiRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            panelRect = CreatePanel(uiRoot.transform, Plugin.BossHealthBarWidth.Value, Plugin.BossHealthBarHeight.Value);
            ConfigureImages(true);
            CreateBossName();
            CreateHealthText(true);
        }

        private RectTransform CreatePanel(Transform parent, float width, float height)
        {
            GameObject panel = new GameObject("Panel", typeof(RectTransform));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private void ConfigureImages(bool boss)
        {
            Sprite rounded = TextureResources.GetRoundedSprite(boss);
            Sprite backgroundSprite = boss
                ? CustomTextureManager.GetBossBackgroundTexture()
                : CustomTextureManager.GetEnemyBackgroundTexture();

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.SetParent(panelRect, false);
            Stretch(backgroundRect, 0f, 0f, 0f, 0f);
            backgroundImage = background.GetComponent<Image>();
            backgroundImage.sprite = backgroundSprite != null ? backgroundSprite : rounded ?? TextureResources.SolidSprite;
            backgroundImage.color = backgroundSprite != null
                ? Color.white
                : ParseColor(boss ? Plugin.BossHealthBarBackgroundColor.Value : Plugin.HealthBarBackgroundColor.Value, new Color(0f, 0f, 0f, 0.5f));
            backgroundImage.raycastTarget = false;
            backgroundImage.preserveAspect = backgroundSprite != null && Plugin.CustomTextureScaleMode.Value == 2;

            Sprite customFill = boss ? CustomTextureManager.GetBossHealthBarTexture() : CustomTextureManager.GetEnemyHealthBarTexture();
            Sprite fillSprite = customFill != null ? customFill : rounded ?? TextureResources.SolidSprite;
            bool preserveAspect = customFill != null && Plugin.CustomTextureScaleMode.Value == 2;

            // The trail sits behind the fill, so only the part the fill has already lost shows.
            if (Plugin.DamageTrailEnabled.Value)
            {
                trailImage = CreateFillLayer("Trail", backgroundRect, boss, fillSprite, preserveAspect,
                    ParseColor(Plugin.DamageTrailColor.Value, new Color(1f, 1f, 1f, 0.7f)));
            }

            Color fillColor = customFill != null ? Color.white : ParseColor(boss ? Plugin.BossHealthBarFillColor.Value : Plugin.HealthBarFillColor.Value, Color.white);
            fillImage = CreateFillLayer("Fill", backgroundRect, boss, fillSprite, preserveAspect, fillColor);
        }

        private static Image CreateFillLayer(string name, RectTransform parent, bool boss, Sprite sprite, bool preserveAspect, Color color)
        {
            GameObject layer = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = layer.GetComponent<RectTransform>();
            rect.SetParent(parent, false);

            float top = boss ? Plugin.BossHealthBarFillMarginTop.Value : Plugin.HealthBarFillMarginTop.Value;
            float bottom = boss ? Plugin.BossHealthBarFillMarginBottom.Value : Plugin.HealthBarFillMarginBottom.Value;
            float left = boss ? Plugin.BossHealthBarFillMarginLeft.Value : 0f;
            float right = boss ? Plugin.BossHealthBarFillMarginRight.Value : 0f;
            Stretch(rect, left, right, top, bottom);

            Image image = layer.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = preserveAspect;
            return image;
        }

        private void CreateHealthText(bool boss)
        {
            bool show = boss ? Plugin.ShowBossHealthBarNumbers.Value : Plugin.ShowHealthBarNumbers.Value;
            if (!show)
            {
                return;
            }

            GameObject textObject = new GameObject("Health", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(panelRect, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 60f);
            float y = 0f;
            if (!boss && !Plugin.HealthBarNumbersInsideBar.Value)
            {
                y = panelRect.sizeDelta.y * 0.5f + Plugin.HealthBarNumbersVerticalOffset.Value * 100f;
            }
            rect.anchoredPosition = new Vector2(0f, y);

            healthText = textObject.GetComponent<Text>();
            healthText.font = DamageTextManager.SharedFont;
            healthText.fontSize = boss ? 24 : Plugin.HealthBarNumbersFontSize.Value;
            healthText.alignment = TextAnchor.MiddleCenter;
            healthText.raycastTarget = false;
            healthText.horizontalOverflow = HorizontalWrapMode.Overflow;
            healthText.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void CreateBossName()
        {
            GameObject textObject = new GameObject("Name", typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(panelRect, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(panelRect.sizeDelta.x, 50f);
            rect.anchoredPosition = new Vector2(0f, panelRect.sizeDelta.y * 0.5f + 28f);

            nameText = textObject.GetComponent<Text>();
            nameText.font = DamageTextManager.SharedFont;
            nameText.fontSize = 28;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = ParseColor(Plugin.BossHealthBarNameColor.Value, Color.white);
            nameText.raycastTarget = false;
            nameText.text = ResolveDisplayName();
        }

        private string ResolveDisplayName()
        {
            try
            {
                EnemyDeathEffects effects = GetComponent<EnemyDeathEffects>();
                if (effects == null)
                {
                    effects = GetComponentInChildren<EnemyDeathEffects>();
                }
                if (effects == null)
                {
                    effects = GetComponentInParent<EnemyDeathEffects>();
                }

                FieldInfo field = effects != null ? AccessTools.Field(effects.GetType(), "journalRecord") : null;
                object record = field?.GetValue(effects);
                PropertyInfo displayName = record?.GetType().GetProperty("DisplayName", BindingFlags.Instance | BindingFlags.Public);
                string localized = displayName?.GetValue(record, null)?.ToString();
                if (!string.IsNullOrWhiteSpace(localized))
                {
                    return localized;
                }
            }
            catch (Exception exception)
            {
                Plugin.logger?.LogDebug($"无法读取敌人本地化名称: {exception.Message}");
            }

            return gameObject.name.Replace("(Clone)", string.Empty).Replace('_', ' ').Trim();
        }

        private void CacheWorldOffset()
        {
            Renderer renderer = GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                worldOffsetY = Mathf.Clamp(renderer.bounds.extents.y + 0.5f, 1f, 6f);
            }
        }

        private bool IsStyleEnabled()
        {
            return IsBossStyle ? Plugin.ShowBossHealthBar.Value : Plugin.ShowEnemyHealthBar.Value;
        }

        private void SetVisible(bool visible)
        {
            if (uiRoot == null)
            {
                return;
            }

            bool changed = uiRoot.activeSelf != visible;
            uiRoot.SetActive(visible);
            if (!visible && trailImage != null)
            {
                trailRatio = lastFillRatio;
                trailImage.fillAmount = trailRatio;
            }
            if (changed && IsBossStyle)
            {
                BossHealthBarManager.RefreshLayout();
            }
        }

        private void DestroyUi()
        {
            if (uiRoot != null)
            {
                Destroy(uiRoot);
            }

            uiRoot = null;
            panelRect = null;
            backgroundImage = null;
            fillImage = null;
            healthText = null;
            nameText = null;
            trailImage = null;
            trailRatio = -1f;
        }

        private static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        internal static Color ParseColor(string value, Color fallback)
        {
            Color parsed;
            return ColorUtility.TryParseHtmlString(value, out parsed) ? parsed : fallback;
        }
    }

    public sealed class EnemyHealthBar : HealthBarView
    {
        protected override bool IsBossStyle => false;
    }

    public sealed class BossHealthBar : HealthBarView
    {
        protected override bool IsBossStyle => true;
    }
}
