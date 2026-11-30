using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HealthbarPlugin
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.Xiaohai.HealthbarAndDamageShow";
        public const string PluginName = "Healthbar&DamageShow";
        public const string PluginVersion = "2.1.1";

        internal const float EnemyFillMarginMaximum = 40f;
        internal const float BossFillMarginMaximum = 80f;

        // Keep the old constant names for binary/source compatibility with integrations.
        public const string PLUGIN_GUID = PluginGuid;
        public const string PLUGIN_NAME = PluginName;
        public const string PLUGIN_VERSION = PluginVersion;

        public static Plugin Instance { get; private set; }
        public static ManualLogSource logger;

        public static ConfigEntry<bool> ShowEnemyHealthBar;
        public static ConfigEntry<bool> ShowBossHealthBar;
        public static ConfigEntry<bool> ShowDamageText;
        public static ConfigEntry<KeyCode> ConfigGUI_Hotkey;
        public static ConfigEntry<string> Language;

        public static ConfigEntry<float> DamageTextDuration;
        public static ConfigEntry<int> DamageTextFontSize;
        public static ConfigEntry<string> DamageTextColor;
        public static ConfigEntry<bool> DamageTextUseSign;
        public static ConfigEntry<bool> DamageTextCombineCombo;
        public static ConfigEntry<float> DamageTextComboWindow;
        public static ConfigEntry<bool> DamageTextColorByAttackType;
        public static ConfigEntry<string> DamageTextCriticalColor;
        public static ConfigEntry<string> DamageTextToolColor;
        public static ConfigEntry<string> DamageTextSkillColor;

        public static ConfigEntry<string> HealthBarFillColor;
        public static ConfigEntry<string> HealthBarBackgroundColor;
        public static ConfigEntry<float> HealthBarWidth;
        public static ConfigEntry<float> HealthBarHeight;
        public static ConfigEntry<bool> ShowHealthBarNumbers;
        public static ConfigEntry<int> HealthBarNumbersFontSize;
        public static ConfigEntry<string> HealthBarNumbersColor;
        public static ConfigEntry<float> HealthBarHideDelay;
        public static ConfigEntry<float> HealthBarNumbersVerticalOffset;
        public static ConfigEntry<bool> HealthBarNumbersInsideBar;
        public static ConfigEntry<bool> HealthBarNumbersAutoWhiteOnLowHealth;
        public static ConfigEntry<float> HealthBarFillMarginTop;
        public static ConfigEntry<float> HealthBarFillMarginBottom;
        public static ConfigEntry<bool> DamageTrailEnabled;
        public static ConfigEntry<string> DamageTrailColor;
        public static ConfigEntry<float> DamageTrailDelay;
        public static ConfigEntry<float> DamageTrailSpeed;

        public static ConfigEntry<int> BossHealthThreshold;
        public static ConfigEntry<string> BossHealthBarFillColor;
        public static ConfigEntry<string> BossHealthBarBackgroundColor;
        public static ConfigEntry<float> BossHealthBarWidth;
        public static ConfigEntry<float> BossHealthBarHeight;
        public static ConfigEntry<bool> BossHealthBarBottomPosition;
        public static ConfigEntry<string> BossHealthBarNameColor;
        public static ConfigEntry<bool> ShowBossHealthBarNumbers;
        public static ConfigEntry<string> BossHealthBarNumbersColor;
        public static ConfigEntry<float> BossMaxHealth;
        public static ConfigEntry<float> BossHealthBarFillMarginTop;
        public static ConfigEntry<float> BossHealthBarFillMarginBottom;
        public static ConfigEntry<float> BossHealthBarFillMarginLeft;
        public static ConfigEntry<float> BossHealthBarFillMarginRight;
        public static ConfigEntry<bool> BossReshowOnPhaseChange;

        public static ConfigEntry<int> HealthBarShape;
        public static ConfigEntry<int> BossHealthBarShape;
        public static ConfigEntry<int> HealthBarCornerRadius;
        public static ConfigEntry<int> BossHealthBarCornerRadius;

        public static ConfigEntry<bool> UseCustomTextures;
        public static ConfigEntry<int> CustomTextureScaleMode;
        public static ConfigEntry<bool> TrimCustomTextureMargins;
        public static ConfigEntry<bool> UseCustomEnemyBackground;
        public static ConfigEntry<bool> UseCustomBossBackground;

        private Harmony harmony;
        private GameObject runtimeRoot;

        private void Awake()
        {
            Instance = this;
            logger = Logger;
            Config.SaveOnConfigSet = false;
            BindConfiguration();
            Config.Save();
            Localization.Load();

            try
            {
                ValidateGameApi();
                HitClassifier.Initialize();
                harmony = new Harmony(PluginGuid);
                harmony.PatchAll(typeof(Plugin).Assembly);
            }
            catch (Exception exception)
            {
                Logger.LogError($"补丁初始化失败，模组已停止工作: {exception}");
                enabled = false;
                return;
            }

            runtimeRoot = new GameObject("HealthBar.Runtime");
            DontDestroyOnLoad(runtimeRoot);
            runtimeRoot.AddComponent<DamageTextManager>();
            runtimeRoot.AddComponent<ConfigGUI>();
            CustomTextureManager.Initialize();

            Logger.LogInfo($"{PluginName} v{PluginVersion} 已加载；按 {ConfigGUI_Hotkey.Value} 打开设置。");
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
            HealthBarCoordinator.RemoveAllViews();
            CustomTextureManager.Dispose();
            RoundedSpriteCache.Dispose();

            if (runtimeRoot != null)
            {
                Destroy(runtimeRoot);
            }

            runtimeRoot = null;
            logger = null;
            Instance = null;
        }

        private static void ValidateGameApi()
        {
            MethodInfo takeDamage = AccessTools.Method(typeof(HealthManager), "TakeDamage", new[] { typeof(HitInstance) });
            PropertyInfo sendDamageTo = AccessTools.Property(typeof(HealthManager), "SendDamageTo");
            FieldInfo hp = AccessTools.Field(typeof(HealthManager), "hp");

            if (takeDamage == null || sendDamageTo == null || hp == null)
            {
                throw new MissingMemberException("当前游戏的 HealthManager API 与本模组不兼容。需要 TakeDamage(HitInstance)、SendDamageTo 和 hp。");
            }
        }

        private void BindConfiguration()
        {
            ShowEnemyHealthBar = Config.Bind("Display", "ShowEnemyHealthBar", true, "是否显示普通敌人血条 / Show normal enemy health bars");
            ShowBossHealthBar = Config.Bind("Display", "ShowBossHealthBar", true, "是否显示 BOSS 血条 / Show boss health bars");
            ShowDamageText = Config.Bind("Display", "ShowDamageText", true, "是否显示伤害数字 / Show damage numbers");
            ConfigGUI_Hotkey = Config.Bind("Display", "ConfigGUI_Hotkey", KeyCode.Home, "配置面板热键 / Configuration panel hotkey");
            Language = Config.Bind("Display", "Language", "zh", "配置面板语言（Lang 文件名，如 zh、en、th）/ Config panel language (Lang file name, e.g. zh, en, th)");

            DamageTextDuration = BindRange("DamageText", "Duration", 2f, 0.1f, 10f, "伤害数字持续时间 / Damage number duration");
            DamageTextFontSize = BindRange("DamageText", "FontSize", 55, 10, 160, "伤害数字字号 / Damage number font size");
            DamageTextColor = Config.Bind("DamageText", "DamageColor", "#DC143CFF", "伤害数字颜色 / Damage number color");
            DamageTextUseSign = Config.Bind("DamageText", "UseSign", true, "伤害数字是否显示符号 / Prefix damage numbers with a sign");
            DamageTextCombineCombo = Config.Bind("DamageText", "CombineCombo", true, "合并同一目标的连击伤害 / Add rapid hits on the same target into one number");
            DamageTextComboWindow = BindRange("DamageText", "ComboWindow", 0.6f, 0.1f, 3f, "连击合并时间窗口（秒）/ Seconds between hits that still count as one combo");
            DamageTextColorByAttackType = Config.Bind("DamageText", "ColorByAttackType", true, "按攻击类型区分颜色 / Color damage numbers by attack type");
            DamageTextCriticalColor = Config.Bind("DamageText", "CriticalColor", "#FFD700FF", "暴击伤害颜色 / Critical hit color");
            DamageTextToolColor = Config.Bind("DamageText", "ToolColor", "#4FC3F7FF", "道具伤害颜色 / Tool damage color");
            DamageTextSkillColor = Config.Bind("DamageText", "SkillColor", "#B388FFFF", "技能伤害颜色 / Skill damage color");

            HealthBarFillColor = Config.Bind("HealthBar", "FillColor", "#BEB8B8FF", "普通血条填充颜色 / Enemy bar fill color");
            HealthBarBackgroundColor = Config.Bind("HealthBar", "BackgroundColor", "#00000085", "普通血条背景颜色 / Enemy bar background color");
            HealthBarWidth = BindRange("HealthBar", "Width", 135f, 32f, 1000f, "普通血条宽度 / Enemy bar width");
            HealthBarHeight = BindRange("HealthBar", "Height", 25f, 6f, 160f, "普通血条高度 / Enemy bar height");
            ShowHealthBarNumbers = Config.Bind("HealthBar", "ShowNumbers", true, "显示当前/最大血量 / Show current/max health");
            HealthBarNumbersFontSize = BindRange("HealthBar", "NumbersFontSize", 32, 8, 120, "普通血条字号 / Enemy health text size");
            HealthBarNumbersColor = Config.Bind("HealthBar", "NumbersColor", "#0E0404FF", "普通血量文字颜色 / Enemy health text color");
            HealthBarHideDelay = BindRange("HealthBar", "HideDelay", 1.5f, 0.1f, 60f, "无变化后隐藏延迟 / Hide delay after a hit");
            HealthBarNumbersVerticalOffset = BindRange("HealthBar", "NumbersVerticalOffset", 0.3f, -3f, 3f, "血量文字垂直偏移 / Health text vertical offset");
            HealthBarNumbersInsideBar = Config.Bind("HealthBar", "NumbersInsideBar", false, "在血条内部显示数值 / Put health text inside the bar");
            HealthBarNumbersAutoWhiteOnLowHealth = Config.Bind("HealthBar", "NumbersAutoWhiteOnLowHealth", true, "低血量时使用白字 / Use white text at low health");
            HealthBarFillMarginTop = BindRange("HealthBar", "FillMarginTop", 2f, 0f, EnemyFillMarginMaximum, "填充上边距 / Fill top margin");
            HealthBarFillMarginBottom = BindRange("HealthBar", "FillMarginBottom", 2f, 0f, EnemyFillMarginMaximum, "填充下边距 / Fill bottom margin");
            DamageTrailEnabled = Config.Bind("HealthBar", "DamageTrailEnabled", false, "延迟掉血效果（普通与 BOSS 血条）/ Delayed damage trail on enemy and boss bars");
            DamageTrailColor = Config.Bind("HealthBar", "DamageTrailColor", "#FFFFFFB4", "延迟掉血颜色 / Damage trail color");
            DamageTrailDelay = BindRange("HealthBar", "DamageTrailDelay", 0.35f, 0f, 2f, "延迟掉血等待时间（秒）/ Seconds before the trail starts to drop");
            DamageTrailSpeed = BindRange("HealthBar", "DamageTrailSpeed", 0.8f, 0.1f, 5f, "延迟掉血速度（每秒血条比例）/ Trail drop speed in bar widths per second");
            HealthBarShape = BindRange("HealthBar", "Shape", 1, 1, 2, "形状：1=矩形，2=圆角 / 1=rectangle, 2=rounded");
            HealthBarCornerRadius = BindRange("HealthBar", "CornerRadius", 30, 0, 128, "普通血条圆角半径 / Enemy bar corner radius");

            BossHealthThreshold = BindRange("BossHealthBar", "HealthThreshold", 105, 1, 1000000, "初始血量大于此值时使用 BOSS 血条 / Boss threshold");
            BossHealthBarFillColor = Config.Bind("BossHealthBar", "FillColor", "#BEB8B8FF", "BOSS 血条填充颜色 / Boss bar fill color");
            BossHealthBarBackgroundColor = Config.Bind("BossHealthBar", "BackgroundColor", "#00000080", "BOSS 血条背景颜色 / Boss bar background color");
            BossHealthBarWidth = BindRange("BossHealthBar", "Width", 900f, 100f, 3000f, "BOSS 血条宽度 / Boss bar width");
            BossHealthBarHeight = BindRange("BossHealthBar", "Height", 25f, 6f, 200f, "BOSS 血条高度 / Boss bar height");
            BossHealthBarBottomPosition = Config.Bind("BossHealthBar", "BottomPosition", true, "BOSS 血条位于屏幕下方 / Put boss bars at the bottom");
            BossHealthBarNameColor = Config.Bind("BossHealthBar", "NameColor", "#0E0404FF", "BOSS 名称颜色 / Boss name color");
            ShowBossHealthBarNumbers = Config.Bind("BossHealthBar", "ShowNumbers", true, "显示 BOSS 当前/最大血量 / Show boss health numbers");
            BossHealthBarNumbersColor = Config.Bind("BossHealthBar", "NumbersColor", "#0E0404FF", "BOSS 血量文字颜色 / Boss health text color");
            BossMaxHealth = BindRange("BossHealthBar", "BossMaxHealth", 3000f, 1f, 10000000f, "血条跟踪的最大合理血量 / Maximum health accepted by the overlay");
            BossHealthBarFillMarginTop = BindRange("BossHealthBar", "FillMarginTop", 2f, 0f, BossFillMarginMaximum, "BOSS 填充上边距 / Boss fill top margin");
            BossHealthBarFillMarginBottom = BindRange("BossHealthBar", "FillMarginBottom", 2f, 0f, BossFillMarginMaximum, "BOSS 填充下边距 / Boss fill bottom margin");
            BossHealthBarFillMarginLeft = BindRange("BossHealthBar", "FillMarginLeft", 2f, 0f, BossFillMarginMaximum, "BOSS 填充左边距 / Boss fill left margin");
            BossHealthBarFillMarginRight = BindRange("BossHealthBar", "FillMarginRight", 2f, 0f, BossFillMarginMaximum, "BOSS 填充右边距 / Boss fill right margin");
            BossReshowOnPhaseChange = Config.Bind("BossHealthBar", "ReshowOnPhaseChange", true, "BOSS 血量恢复（如转阶段）时自动重新显示血条 / Show the boss bar again when its health is restored, e.g. on a phase change");
            BossHealthBarShape = BindRange("BossHealthBar", "Shape", 1, 1, 2, "形状：1=矩形，2=圆角 / 1=rectangle, 2=rounded");
            BossHealthBarCornerRadius = BindRange("BossHealthBar", "CornerRadius", 30, 0, 128, "BOSS 血条圆角半径 / Boss bar corner radius");

            UseCustomTextures = Config.Bind("CustomTexture", "Enabled", false, "使用 Texture 文件夹中的自定义材质 / Use custom textures");
            CustomTextureScaleMode = BindRange("CustomTexture", "ScaleMode", 1, 1, 2, "1=拉伸，2=保持比例 / 1=stretch, 2=preserve aspect");
            TrimCustomTextureMargins = Config.Bind("CustomTexture", "TrimTransparentMargins", true, "自动裁剪填充贴图外围透明像素 / Trim transparent outer pixels from fill textures");
            UseCustomEnemyBackground = Config.Bind("CustomTexture", "EnemyBackgroundEnabled", false, "使用 BG_Enemy.png / Use BG_Enemy.png");
            UseCustomBossBackground = Config.Bind("CustomTexture", "BossBackgroundEnabled", false, "使用 BG_Boss.png / Use BG_Boss.png");
        }

        private ConfigEntry<int> BindRange(string section, string key, int value, int min, int max, string description)
        {
            return Config.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<int>(min, max)));
        }

        private ConfigEntry<float> BindRange(string section, string key, float value, float min, float max, string description)
        {
            return Config.Bind(section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));
        }
    }

    [HarmonyPatch]
    internal static class HealthManagerTakeDamagePatch
    {
        private sealed class DamageSnapshot
        {
            internal HealthManager Target;
            internal int BeforeHealth;
            internal DamageKind Kind;
        }

        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(HealthManager), "TakeDamage", new[] { typeof(HitInstance) });
        }

        private static void Prefix(HealthManager __instance, HitInstance hitInstance, out DamageSnapshot __state)
        {
            __state = null;
            if (__instance == null || !hitInstance.IsHeroDamage)
            {
                return;
            }

            HealthManager target = __instance.SendDamageTo;
            if (target == null)
            {
                target = __instance;
            }

            if (target == null)
            {
                return;
            }

            __state = new DamageSnapshot
            {
                Target = target,
                BeforeHealth = target.hp,
                Kind = HitClassifier.Classify(hitInstance)
            };
        }

        private static void Postfix(DamageSnapshot __state)
        {
            if (__state == null || __state.Target == null)
            {
                return;
            }

            int afterHealth = __state.Target.hp;
            if (afterHealth == __state.BeforeHealth)
            {
                return;
            }

            HealthBarCoordinator.OnHeroHealthChanged(__state.Target, __state.BeforeHealth, afterHealth, __state.Kind);
        }
    }
}
