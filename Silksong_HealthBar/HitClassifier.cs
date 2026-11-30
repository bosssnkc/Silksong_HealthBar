using System;
using System.Reflection;
using HarmonyLib;

namespace HealthbarPlugin
{
    public enum DamageKind
    {
        Normal,
        Skill,
        Tool,
        Critical
    }

    /// <summary>
    /// Sorts a player hit into a damage-number color category.
    /// The HitInstance fields are read by reflection so that a game update which renames or removes them
    /// only turns the colors off; it can never break the damage hook itself.
    /// </summary>
    internal static class HitClassifier
    {
        private static FieldInfo criticalHitField;
        private static FieldInfo representingToolField;
        private static FieldInfo attackTypeField;
        private static object spellAttackType;
        private static bool available;

        internal static void Initialize()
        {
            criticalHitField = AccessTools.Field(typeof(HitInstance), "CriticalHit");
            representingToolField = AccessTools.Field(typeof(HitInstance), "RepresentingTool");
            attackTypeField = AccessTools.Field(typeof(HitInstance), "AttackType");

            if (criticalHitField != null && criticalHitField.FieldType != typeof(bool))
            {
                criticalHitField = null;
            }

            spellAttackType = null;
            if (attackTypeField != null && attackTypeField.FieldType.IsEnum)
            {
                try
                {
                    spellAttackType = Enum.Parse(attackTypeField.FieldType, "Spell");
                }
                catch (ArgumentException)
                {
                    spellAttackType = null;
                }
            }

            available = criticalHitField != null || representingToolField != null || spellAttackType != null;
            if (!available)
            {
                Plugin.logger?.LogWarning("无法识别攻击类型，伤害数字将使用统一颜色 / Attack type info not found; damage numbers use one color.");
            }
        }

        internal static DamageKind Classify(HitInstance hit)
        {
            if (!available || !Plugin.DamageTextColorByAttackType.Value)
            {
                return DamageKind.Normal;
            }

            try
            {
                object boxed = hit;
                if (criticalHitField != null && (bool)criticalHitField.GetValue(boxed))
                {
                    return DamageKind.Critical;
                }

                if (representingToolField != null && IsPresent(representingToolField.GetValue(boxed)))
                {
                    return DamageKind.Tool;
                }

                if (spellAttackType != null && Equals(attackTypeField.GetValue(boxed), spellAttackType))
                {
                    return DamageKind.Skill;
                }
            }
            catch (Exception exception)
            {
                available = false;
                Plugin.logger?.LogWarning($"读取攻击类型失败，已停用颜色区分 / Reading attack type failed, colors disabled: {exception.Message}");
            }

            return DamageKind.Normal;
        }

        private static bool IsPresent(object value)
        {
            // Unity objects that were destroyed compare equal to null only through Unity's own operator.
            if (value is UnityEngine.Object unityObject)
            {
                return unityObject != null;
            }

            return value != null;
        }
    }
}
