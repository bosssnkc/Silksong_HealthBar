using UnityEngine;
using BepInEx.Configuration;
using System.Collections.Generic;

namespace HealthbarPlugin
{
    public class ConfigGUI : MonoBehaviour
    {
        private bool showGUI = false;
        private Rect windowRect = new Rect(20, 20, 400, 600);
        private Vector2 scrollPosition = Vector2.zero;
        private CursorLockMode previousCursorLockMode;
        private bool previousCursorVisible;
        
        private static string GetText(string key)
        {
            return Localization.Get(key);
        }
        
        void Update()
        {
            // 使用用户配置的热键切换 GUI 显示
            if (Input.GetKeyDown(Plugin.ConfigGUI_Hotkey.Value))
            {
                showGUI = !showGUI;
                if (showGUI)
                {
                    previousCursorLockMode = Cursor.lockState;
                    previousCursorVisible = Cursor.visible;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    RestoreCursor();
                }
            }

            if (showGUI)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnDestroy()
        {
            if (showGUI)
            {
                RestoreCursor();
            }
        }

        private void RestoreCursor()
        {
            Cursor.lockState = previousCursorLockMode;
            Cursor.visible = previousCursorVisible;
        }
        
        void OnGUI()
        {
            if (!showGUI) return;
            
            windowRect = GUI.Window(0, windowRect, ConfigWindow, GetText("window_title"));
        }
        
        void ConfigWindow(int windowID)
        {
            // 语言切换按钮：每个 Lang 文件一个
            GUILayout.BeginHorizontal();
            GUILayout.Label(GetText("language_label"), GUILayout.ExpandWidth(false));
            foreach (string code in Localization.AvailableLanguages)
            {
                bool selected = string.Equals(code, Plugin.Language.Value, System.StringComparison.OrdinalIgnoreCase);
                if (GUILayout.Button(Localization.DisplayName(code), selected ? GUI.skin.box : GUI.skin.button))
                {
                    Plugin.Language.Value = code;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(GetText("display_tips"));

            GUILayout.Space(5);
            
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            
            GUILayout.Label(GetText("display_settings"), GUI.skin.box);
            
            Plugin.ShowEnemyHealthBar.Value = GUILayout.Toggle(Plugin.ShowEnemyHealthBar.Value, GetText("show_enemy_healthbar"));
            Plugin.ShowBossHealthBar.Value = GUILayout.Toggle(Plugin.ShowBossHealthBar.Value, GetText("show_boss_healthbar"));
            Plugin.ShowDamageText.Value = GUILayout.Toggle(Plugin.ShowDamageText.Value, GetText("show_damage_text"));
            
            GUILayout.Label(GetText("damage_text_use_sign_label"));
            Plugin.DamageTextUseSign.Value = GUILayout.Toggle(Plugin.DamageTextUseSign.Value, GetText("damage_text_use_sign"));
            
            GUILayout.Space(10);
            GUILayout.Label(GetText("damage_text_settings"), GUI.skin.box);
            
            GUILayout.Label($"{GetText("damage_text_duration")}: {Plugin.DamageTextDuration.Value:F1}{GetText("seconds")}");
            Plugin.DamageTextDuration.Value = GUILayout.HorizontalSlider(Plugin.DamageTextDuration.Value, 0.5f, 5.0f);
            
            GUILayout.Label($"{GetText("damage_text_fontsize")}: {Plugin.DamageTextFontSize.Value}");
            Plugin.DamageTextFontSize.Value = (int)GUILayout.HorizontalSlider(Plugin.DamageTextFontSize.Value, 10, 100);
            
            GUILayout.Label(GetText("damage_text_color"));
            Plugin.DamageTextColor.Value = GUILayout.TextField(Plugin.DamageTextColor.Value);

            Plugin.DamageTextCombineCombo.Value = GUILayout.Toggle(Plugin.DamageTextCombineCombo.Value, GetText("damage_text_combine_combo"));
            if (Plugin.DamageTextCombineCombo.Value)
            {
                GUILayout.Label($"{GetText("damage_text_combo_window")}: {Plugin.DamageTextComboWindow.Value:F1}{GetText("seconds")}");
                Plugin.DamageTextComboWindow.Value = GUILayout.HorizontalSlider(Plugin.DamageTextComboWindow.Value, 0.1f, 3f);
            }

            Plugin.DamageTextColorByAttackType.Value = GUILayout.Toggle(Plugin.DamageTextColorByAttackType.Value, GetText("damage_text_color_by_attack"));
            if (Plugin.DamageTextColorByAttackType.Value)
            {
                GUILayout.Label(GetText("damage_text_critical_color"));
                Plugin.DamageTextCriticalColor.Value = GUILayout.TextField(Plugin.DamageTextCriticalColor.Value);
                GUILayout.Label(GetText("damage_text_tool_color"));
                Plugin.DamageTextToolColor.Value = GUILayout.TextField(Plugin.DamageTextToolColor.Value);
                GUILayout.Label(GetText("damage_text_skill_color"));
                Plugin.DamageTextSkillColor.Value = GUILayout.TextField(Plugin.DamageTextSkillColor.Value);
            }
            
            GUILayout.Space(10);
            GUILayout.Label(GetText("healthbar_settings"), GUI.skin.box);
            
            GUILayout.Label(GetText("healthbar_fill_color"));
            Plugin.HealthBarFillColor.Value = GUILayout.TextField(Plugin.HealthBarFillColor.Value);
            
            GUILayout.Label(GetText("healthbar_background_color"));
            Plugin.HealthBarBackgroundColor.Value = GUILayout.TextField(Plugin.HealthBarBackgroundColor.Value);
            

            
            GUILayout.Label($"{GetText("healthbar_width")}: {Plugin.HealthBarWidth.Value:F0}");
            Plugin.HealthBarWidth.Value = GUILayout.HorizontalSlider(Plugin.HealthBarWidth.Value, 50f, 500f);
            
            GUILayout.Label($"{GetText("healthbar_height")}: {Plugin.HealthBarHeight.Value:F0}");
            Plugin.HealthBarHeight.Value = GUILayout.HorizontalSlider(Plugin.HealthBarHeight.Value, 10f, 100f);
            
            Plugin.ShowHealthBarNumbers.Value = GUILayout.Toggle(Plugin.ShowHealthBarNumbers.Value, GetText("show_healthbar_numbers"));
            
            GUILayout.Label($"{GetText("healthbar_numbers_fontsize")}: {Plugin.HealthBarNumbersFontSize.Value}");
            Plugin.HealthBarNumbersFontSize.Value = (int)GUILayout.HorizontalSlider(Plugin.HealthBarNumbersFontSize.Value, 1, 100);
            
            GUILayout.Label(GetText("healthbar_numbers_color"));
            Plugin.HealthBarNumbersColor.Value = GUILayout.TextField(Plugin.HealthBarNumbersColor.Value);
            
            GUILayout.Label($"{GetText("healthbar_hide_delay")}: {Plugin.HealthBarHideDelay.Value:F1}{GetText("seconds")}");
            Plugin.HealthBarHideDelay.Value = GUILayout.HorizontalSlider(Plugin.HealthBarHideDelay.Value, 0.5f, 5.0f);

            Plugin.DamageTrailEnabled.Value = GUILayout.Toggle(Plugin.DamageTrailEnabled.Value, GetText("damage_trail_enabled"));
            if (Plugin.DamageTrailEnabled.Value)
            {
                GUILayout.Label(GetText("damage_trail_color"));
                Plugin.DamageTrailColor.Value = GUILayout.TextField(Plugin.DamageTrailColor.Value);
                GUILayout.Label($"{GetText("damage_trail_delay")}: {Plugin.DamageTrailDelay.Value:F2}{GetText("seconds")}");
                Plugin.DamageTrailDelay.Value = GUILayout.HorizontalSlider(Plugin.DamageTrailDelay.Value, 0f, 2f);
                GUILayout.Label($"{GetText("damage_trail_speed")}: {Plugin.DamageTrailSpeed.Value:F1}");
                Plugin.DamageTrailSpeed.Value = GUILayout.HorizontalSlider(Plugin.DamageTrailSpeed.Value, 0.1f, 5f);
            }
            
            GUILayout.Label($"{GetText("healthbar_numbers_vertical_offset")}: {Plugin.HealthBarNumbersVerticalOffset.Value:F2}");
            Plugin.HealthBarNumbersVerticalOffset.Value = GUILayout.HorizontalSlider(Plugin.HealthBarNumbersVerticalOffset.Value, -5.00f, 5.00f);
            
            Plugin.HealthBarNumbersInsideBar.Value = GUILayout.Toggle(Plugin.HealthBarNumbersInsideBar.Value, GetText("healthbar_numbers_inside_bar"));
            
            Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value = GUILayout.Toggle(Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value, GetText("healthbar_numbers_auto_white"));
            
            // 血条填充物边距配置
            GUILayout.Label($"{GetText("healthbar_fill_margin_top")}: {Plugin.HealthBarFillMarginTop.Value:F1}");
            Plugin.HealthBarFillMarginTop.Value = GUILayout.HorizontalSlider(Plugin.HealthBarFillMarginTop.Value, 0f, Plugin.EnemyFillMarginMaximum);
            
            GUILayout.Label($"{GetText("healthbar_fill_margin_bottom")}: {Plugin.HealthBarFillMarginBottom.Value:F1}");
            Plugin.HealthBarFillMarginBottom.Value = GUILayout.HorizontalSlider(Plugin.HealthBarFillMarginBottom.Value, 0f, Plugin.EnemyFillMarginMaximum);
            
            // 敌人血条形状选择
            GUILayout.Label(GetText("healthbar_shape"));
            
            // 检查是否使用自定义材质
            bool hasCustomTexture = CustomTextureManager.GetEnemyHealthBarTexture() != null;
            
            if (!hasCustomTexture)
            {
                // 原始材质时显示提示并禁用圆角选项
                GUILayout.Label(GetText("shape_requires_texture"), GUI.skin.box);
                GUILayout.BeginHorizontal();
                GUILayout.Toggle(true, GetText("shape_rectangle")); // 强制选中长方形
                GUI.enabled = false; // 禁用圆角选项
                GUILayout.Toggle(false, GetText("shape_rounded"));
                GUI.enabled = true; // 恢复GUI状态
                GUILayout.EndHorizontal();
                Plugin.HealthBarShape.Value = 1; // 强制设为长方形
            }
            else
            {
                // 有自定义材质时正常显示选项
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(Plugin.HealthBarShape.Value == 1, GetText("shape_rectangle")))
                    Plugin.HealthBarShape.Value = 1;
                if (GUILayout.Toggle(Plugin.HealthBarShape.Value == 2, GetText("shape_rounded")))
                    Plugin.HealthBarShape.Value = 2;
                GUILayout.EndHorizontal();
                
                // 敌人血条圆角半径（仅在圆角模式下显示）
                if (Plugin.HealthBarShape.Value == 2)
                {
                    GUILayout.Label($"{GetText("corner_radius")}: {Plugin.HealthBarCornerRadius.Value}");
                    Plugin.HealthBarCornerRadius.Value = (int)GUILayout.HorizontalSlider(Plugin.HealthBarCornerRadius.Value, 5, 50);
                }
            }
            
            GUILayout.Space(10);
            GUILayout.Label(GetText("boss_settings"), GUI.skin.box);
            
            GUILayout.Label($"{GetText("boss_health_threshold")}: {Plugin.BossHealthThreshold.Value}");
            Plugin.BossHealthThreshold.Value = (int)GUILayout.HorizontalSlider(Plugin.BossHealthThreshold.Value, 50, 1000);
            
            GUILayout.Label(GetText("boss_healthbar_fill_color"));
            Plugin.BossHealthBarFillColor.Value = GUILayout.TextField(Plugin.BossHealthBarFillColor.Value);
            
            GUILayout.Label(GetText("boss_healthbar_background_color"));
            Plugin.BossHealthBarBackgroundColor.Value = GUILayout.TextField(Plugin.BossHealthBarBackgroundColor.Value);
            
            GUILayout.Label($"{GetText("boss_healthbar_width")}: {Plugin.BossHealthBarWidth.Value:F0}");
            Plugin.BossHealthBarWidth.Value = GUILayout.HorizontalSlider(Plugin.BossHealthBarWidth.Value, 500f, 1200f);
            
            GUILayout.Label($"{GetText("boss_healthbar_height")}: {Plugin.BossHealthBarHeight.Value:F0}");
            Plugin.BossHealthBarHeight.Value = GUILayout.HorizontalSlider(Plugin.BossHealthBarHeight.Value, 10f, 50f);
            
            Plugin.BossHealthBarBottomPosition.Value = GUILayout.Toggle(Plugin.BossHealthBarBottomPosition.Value, GetText("boss_healthbar_bottom_position"));
            Plugin.BossReshowOnPhaseChange.Value = GUILayout.Toggle(Plugin.BossReshowOnPhaseChange.Value, GetText("boss_reshow_on_phase_change"));
            
            GUILayout.Label(GetText("boss_healthbar_name_color"));
            Plugin.BossHealthBarNameColor.Value = GUILayout.TextField(Plugin.BossHealthBarNameColor.Value);
            
            Plugin.ShowBossHealthBarNumbers.Value = GUILayout.Toggle(Plugin.ShowBossHealthBarNumbers.Value, GetText("show_boss_healthbar_numbers"));
            
            GUILayout.Label(GetText("boss_healthbar_numbers_color"));
            Plugin.BossHealthBarNumbersColor.Value = GUILayout.TextField(Plugin.BossHealthBarNumbersColor.Value);
            
            // BOSS血条填充物边距配置
            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_top")}: {Plugin.BossHealthBarFillMarginTop.Value:F1}");
            Plugin.BossHealthBarFillMarginTop.Value = GUILayout.HorizontalSlider(Plugin.BossHealthBarFillMarginTop.Value, 0f, Plugin.BossFillMarginMaximum);
            
            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_bottom")}: {Plugin.BossHealthBarFillMarginBottom.Value:F1}");
            Plugin.BossHealthBarFillMarginBottom.Value = GUILayout.HorizontalSlider(Plugin.BossHealthBarFillMarginBottom.Value, 0f, Plugin.BossFillMarginMaximum);
            
            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_left")}: {Plugin.BossHealthBarFillMarginLeft.Value:F1}");
            Plugin.BossHealthBarFillMarginLeft.Value = GUILayout.HorizontalSlider(Plugin.BossHealthBarFillMarginLeft.Value, 0f, Plugin.BossFillMarginMaximum);
            
            GUILayout.Label($"{GetText("boss_healthbar_fill_margin_right")}: {Plugin.BossHealthBarFillMarginRight.Value:F1}");
            Plugin.BossHealthBarFillMarginRight.Value = GUILayout.HorizontalSlider(Plugin.BossHealthBarFillMarginRight.Value, 0f, Plugin.BossFillMarginMaximum);
            
            // BOSS血条形状选择
            GUILayout.Label(GetText("boss_healthbar_shape"));
            
            // 检查是否使用自定义材质
            bool hasBossCustomTexture = CustomTextureManager.GetBossHealthBarTexture() != null;
            
            if (!hasBossCustomTexture)
            {
                // 原始材质时显示提示并禁用圆角选项
                GUILayout.Label(GetText("shape_requires_texture"), GUI.skin.box);
                GUILayout.BeginHorizontal();
                GUILayout.Toggle(true, GetText("shape_rectangle")); // 强制选中长方形
                GUI.enabled = false; // 禁用圆角选项
                GUILayout.Toggle(false, GetText("shape_rounded"));
                GUI.enabled = true; // 恢复GUI状态
                GUILayout.EndHorizontal();
                Plugin.BossHealthBarShape.Value = 1; // 强制设为长方形
            }
            else
            {
                // 有自定义材质时正常显示选项
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(Plugin.BossHealthBarShape.Value == 1, GetText("shape_rectangle")))
                    Plugin.BossHealthBarShape.Value = 1;
                if (GUILayout.Toggle(Plugin.BossHealthBarShape.Value == 2, GetText("shape_rounded")))
                    Plugin.BossHealthBarShape.Value = 2;
                GUILayout.EndHorizontal();
                
                // BOSS血条圆角半径（仅在圆角模式下显示）
                if (Plugin.BossHealthBarShape.Value == 2)
                {
                    GUILayout.Label($"{GetText("boss_corner_radius")}: {Plugin.BossHealthBarCornerRadius.Value}");
                    Plugin.BossHealthBarCornerRadius.Value = (int)GUILayout.HorizontalSlider(Plugin.BossHealthBarCornerRadius.Value, 5, 50);
                }
            }
            

            
            GUILayout.Space(10);
            GUILayout.Label(GetText("custom_texture_settings"), GUI.skin.box);
            
            Plugin.UseCustomTextures.Value = GUILayout.Toggle(Plugin.UseCustomTextures.Value, GetText("use_custom_textures"));
            Plugin.UseCustomEnemyBackground.Value = GUILayout.Toggle(Plugin.UseCustomEnemyBackground.Value, GetText("use_custom_enemy_background"));
            Plugin.UseCustomBossBackground.Value = GUILayout.Toggle(Plugin.UseCustomBossBackground.Value, GetText("use_custom_boss_background"));
            
            if (Plugin.UseCustomTextures.Value)
            {
                // 材质缩放模式选择
                GUILayout.Label(GetText("custom_texture_scale_mode"));
                GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(Plugin.CustomTextureScaleMode.Value == 1, GetText("scale_mode_stretch")))
                    Plugin.CustomTextureScaleMode.Value = 1;
                if (GUILayout.Toggle(Plugin.CustomTextureScaleMode.Value == 2, GetText("scale_mode_aspect")))
                    Plugin.CustomTextureScaleMode.Value = 2;
                GUILayout.EndHorizontal();

                Plugin.TrimCustomTextureMargins.Value = GUILayout.Toggle(Plugin.TrimCustomTextureMargins.Value, GetText("trim_transparent_margins"));
            }

            if (Plugin.UseCustomTextures.Value || Plugin.UseCustomEnemyBackground.Value || Plugin.UseCustomBossBackground.Value)
            {
                if (GUILayout.Button(GetText("reload_textures")))
                {
                    CustomTextureManager.ReloadTextures();
                    RecreateAllHealthBars();
                }

                GUILayout.Label(GetText("texture_path_info"), GUI.skin.textArea);
            }
            
            GUILayout.EndScrollView();
            
            GUILayout.Space(10);
            
            // 按钮布局
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(GetText("save_config")))
            {
                Plugin.Instance.Config.Save();
                RecreateAllHealthBars();
            }
            
            if (GUILayout.Button(GetText("reset_defaults")))
            {
                ResetToDefaults();
            }
            GUILayout.EndHorizontal();
            
            if (GUILayout.Button(GetText("close_panel")))
            {
                showGUI = false;
                RestoreCursor();
            }
            
            GUI.DragWindow();
        }
        
        /// <summary>
        /// 重新创建所有血条以应用新配置
        /// </summary>
        private void RecreateAllHealthBars()
        {
            try
            {
                // 清理所有当前显示的伤害文本
                if (DamageTextManager.Instance != null)
                {
                    DamageTextManager.Instance.ClearAllDamageTexts();
                }
                
                HealthBarCoordinator.RefreshAllViews();
            }
            catch (System.Exception e)
            {
                Plugin.logger.LogError($"重新创建血条时发生错误: {e.Message}");
            }
        }
        
        /// <summary>
        /// 恢复所有配置项为默认值
        /// </summary>
        private void ResetToDefaults()
        {
            try
            {
                // 显示开关配置
                Plugin.ShowEnemyHealthBar.Value = true;
                Plugin.ShowBossHealthBar.Value = true;
                Plugin.ShowDamageText.Value = true;
                Plugin.ConfigGUI_Hotkey.Value = KeyCode.Home;
                
                // 伤害文本配置
                Plugin.DamageTextDuration.Value = 2.0f;
                Plugin.DamageTextFontSize.Value = 55;
                Plugin.DamageTextColor.Value = "#DC143CFF";
                Plugin.DamageTextUseSign.Value = true;
                Plugin.DamageTextCombineCombo.Value = true;
                Plugin.DamageTextComboWindow.Value = 0.6f;
                Plugin.DamageTextColorByAttackType.Value = true;
                Plugin.DamageTextCriticalColor.Value = "#FFD700FF";
                Plugin.DamageTextToolColor.Value = "#4FC3F7FF";
                Plugin.DamageTextSkillColor.Value = "#B388FFFF";
                
                // 血条配置
                Plugin.HealthBarFillColor.Value = "#beb8b8ff";
                Plugin.HealthBarWidth.Value = 135f;
                Plugin.HealthBarHeight.Value = 25f;
                Plugin.ShowHealthBarNumbers.Value = true;
                Plugin.HealthBarNumbersFontSize.Value = 32;
                Plugin.HealthBarNumbersColor.Value = "#0e0404ff";
                Plugin.HealthBarHideDelay.Value = 1.5f;
                Plugin.HealthBarNumbersVerticalOffset.Value = 0.3f;
                Plugin.HealthBarNumbersInsideBar.Value = false;
                Plugin.HealthBarNumbersAutoWhiteOnLowHealth.Value = true;
                Plugin.HealthBarFillMarginTop.Value = 2f;
                Plugin.HealthBarFillMarginBottom.Value = 2f;
                Plugin.HealthBarBackgroundColor.Value = "#00000085";
                Plugin.DamageTrailEnabled.Value = false;
                Plugin.DamageTrailColor.Value = "#FFFFFFB4";
                Plugin.DamageTrailDelay.Value = 0.35f;
                Plugin.DamageTrailSpeed.Value = 0.8f;

                // BOSS血条配置
                Plugin.BossHealthThreshold.Value = 105;
                Plugin.BossHealthBarFillColor.Value = "#beb8b8ff";
                Plugin.BossHealthBarBackgroundColor.Value = "#00000080";
                Plugin.BossHealthBarWidth.Value = 900f;
                Plugin.BossHealthBarHeight.Value = 25f;
                Plugin.BossHealthBarBottomPosition.Value = true;
                Plugin.BossHealthBarNameColor.Value = "#0e0404ff";
                Plugin.ShowBossHealthBarNumbers.Value = true;
                Plugin.BossMaxHealth.Value = 3000f;
                Plugin.BossHealthBarNumbersColor.Value = "#0e0404ff";
                Plugin.BossHealthBarFillMarginTop.Value = 2f;
                Plugin.BossHealthBarFillMarginBottom.Value = 2f;
                Plugin.BossHealthBarFillMarginLeft.Value = 2f;
                Plugin.BossHealthBarFillMarginRight.Value = 2f;
                Plugin.BossReshowOnPhaseChange.Value = true;

                // 血条形状配置
                Plugin.HealthBarShape.Value = 1;
                Plugin.BossHealthBarShape.Value = 1;
                
                // 圆角半径配置
                Plugin.HealthBarCornerRadius.Value = 30;
                Plugin.BossHealthBarCornerRadius.Value = 30;
                
                // 自定义材质配置
                Plugin.UseCustomTextures.Value = false;
                Plugin.TrimCustomTextureMargins.Value = true;
                Plugin.UseCustomEnemyBackground.Value = false;
                Plugin.UseCustomBossBackground.Value = false;
                Plugin.CustomTextureScaleMode.Value = 1;
                

                
                // 保存配置
                Plugin.Instance.Config.Save();
                
                // 重新创建所有血条以应用新配置
                RecreateAllHealthBars();
                

            }
            catch (System.Exception e)
            {
                Plugin.logger.LogError($"恢复默认配置时发生错误: {e.Message}");
            }
        }
    }
}
