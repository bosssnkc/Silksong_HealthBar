using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace HealthbarPlugin
{
    internal static class TextureResources
    {
        private static Sprite solidSprite;

        internal static Sprite SolidSprite
        {
            get
            {
                if (solidSprite == null)
                {
                    Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    texture.name = "HealthBar.Solid";
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply(false, true);
                    solidSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
                }

                return solidSprite;
            }
        }

        internal static Sprite GetRoundedSprite(bool boss)
        {
            int shape = boss ? Plugin.BossHealthBarShape.Value : Plugin.HealthBarShape.Value;
            if (shape != 2)
            {
                return null;
            }

            float width = boss ? Plugin.BossHealthBarWidth.Value : Plugin.HealthBarWidth.Value;
            float height = boss ? Plugin.BossHealthBarHeight.Value : Plugin.HealthBarHeight.Value;
            int radius = boss ? Plugin.BossHealthBarCornerRadius.Value : Plugin.HealthBarCornerRadius.Value;
            return RoundedSpriteCache.Get(width, height, radius);
        }

        internal static void Dispose()
        {
            if (solidSprite != null)
            {
                Texture2D texture = solidSprite.texture;
                UnityEngine.Object.Destroy(solidSprite);
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                solidSprite = null;
            }
        }
    }

    internal static class RoundedSpriteCache
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        internal static Sprite Get(float requestedWidth, float requestedHeight, int requestedRadius)
        {
            int textureWidth = 128;
            int textureHeight = Mathf.Clamp(Mathf.RoundToInt(textureWidth * requestedHeight / Mathf.Max(1f, requestedWidth)), 8, 64);
            int radius = Mathf.Clamp(Mathf.RoundToInt(requestedRadius * textureWidth / Mathf.Max(1f, requestedWidth)), 0, textureHeight / 2);
            string key = textureWidth + "x" + textureHeight + ":" + radius;
            Sprite cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Texture2D texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
            texture.name = "HealthBar.Rounded." + key;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[textureWidth * textureHeight];
            Color32 opaque = new Color32(255, 255, 255, 255);
            Color32 transparent = new Color32(255, 255, 255, 0);
            for (int y = 0; y < textureHeight; y++)
            {
                for (int x = 0; x < textureWidth; x++)
                {
                    bool inside = IsInsideRoundedRectangle(x, y, textureWidth, textureHeight, radius);
                    pixels[y * textureWidth + x] = inside ? opaque : transparent;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, textureWidth, textureHeight), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            Cache[key] = sprite;
            return sprite;
        }

        internal static void Dispose()
        {
            foreach (Sprite sprite in Cache.Values)
            {
                if (sprite == null)
                {
                    continue;
                }

                Texture2D texture = sprite.texture;
                UnityEngine.Object.Destroy(sprite);
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
            }

            Cache.Clear();
            TextureResources.Dispose();
        }

        private static bool IsInsideRoundedRectangle(int x, int y, int width, int height, int radius)
        {
            if (radius <= 0 || (x >= radius && x < width - radius) || (y >= radius && y < height - radius))
            {
                return true;
            }

            float centerX = x < radius ? radius - 0.5f : width - radius - 0.5f;
            float centerY = y < radius ? radius - 0.5f : height - radius - 0.5f;
            float dx = x - centerX;
            float dy = y - centerY;
            return dx * dx + dy * dy <= radius * radius;
        }
    }

    public static class CustomTextureManager
    {
        private const int MaximumFileBytes = 8 * 1024 * 1024;
        private const int MaximumDimension = 4096;
        private const byte MinimumVisibleAlpha = 4;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private static string textureFolderPath;

        public static void Initialize()
        {
            string assemblyDirectory = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            textureFolderPath = Path.Combine(assemblyDirectory ?? string.Empty, "Texture");
        }

        public static Sprite GetEnemyHealthBarTexture()
        {
            return Plugin.UseCustomTextures.Value ? Load("HpBar.png", Plugin.TrimCustomTextureMargins.Value) : null;
        }

        public static Sprite GetBossHealthBarTexture()
        {
            return Plugin.UseCustomTextures.Value ? Load("HpBar_Boss.png", Plugin.TrimCustomTextureMargins.Value) : null;
        }

        public static Sprite GetEnemyBackgroundTexture()
        {
            return Plugin.UseCustomEnemyBackground.Value ? Load("BG_Enemy.png", false) : null;
        }

        public static Sprite GetBossBackgroundTexture()
        {
            return Plugin.UseCustomBossBackground.Value ? Load("BG_Boss.png", false) : null;
        }

        public static void ApplyCustomTexture(Image image, Sprite sprite, Vector2 size)
        {
            if (image == null || sprite == null)
            {
                return;
            }

            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = Plugin.CustomTextureScaleMode.Value == 2;
        }

        public static void ReloadTextures()
        {
            Dispose();
            Initialize();
            Plugin.logger?.LogInfo("自定义血条材质缓存已重新加载。");
        }

        public static void Dispose()
        {
            foreach (Sprite sprite in Cache.Values)
            {
                if (sprite == null)
                {
                    continue;
                }

                Texture2D texture = sprite.texture;
                UnityEngine.Object.Destroy(sprite);
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
            }
            Cache.Clear();
        }

        private static Sprite Load(string fileName, bool trimTransparentMargins)
        {
            string cacheKey = fileName + (trimTransparentMargins ? "|trim" : "|full");
            Texture2D texture = null;
            Sprite cached;
            if (Cache.TryGetValue(cacheKey, out cached))
            {
                return cached;
            }

            if (string.IsNullOrEmpty(textureFolderPath))
            {
                Initialize();
            }

            string path = Path.Combine(textureFolderPath, fileName);
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists)
                {
                    Cache[cacheKey] = null;
                    return null;
                }
                if (info.Length <= 0 || info.Length > MaximumFileBytes)
                {
                    Plugin.logger?.LogWarning($"忽略尺寸异常的材质文件: {path}");
                    Cache[cacheKey] = null;
                    return null;
                }

                byte[] data = File.ReadAllBytes(path);
                int width;
                int height;
                if (!TryReadPngDimensions(data, out width, out height) || width > MaximumDimension || height > MaximumDimension)
                {
                    Plugin.logger?.LogWarning($"忽略无效或分辨率过大的 PNG: {path}");
                    Cache[cacheKey] = null;
                    return null;
                }

                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.name = "HealthBar.Custom." + fileName;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                if (!ImageConversion.LoadImage(texture, data, false))
                {
                    UnityEngine.Object.Destroy(texture);
                    Cache[cacheKey] = null;
                    return null;
                }

                Rect spriteRect = new Rect(0f, 0f, texture.width, texture.height);
                if (trimTransparentMargins)
                {
                    bool trimmed;
                    if (!TryGetVisibleRect(texture, out spriteRect, out trimmed))
                    {
                        Plugin.logger?.LogWarning($"忽略完全透明的填充材质: {path}");
                        UnityEngine.Object.Destroy(texture);
                        Cache[cacheKey] = null;
                        return null;
                    }

                    if (trimmed)
                    {
                        Plugin.logger?.LogInfo($"已裁剪填充材质透明边距: {fileName} -> {spriteRect.width:F0}x{spriteRect.height:F0}");
                    }
                }

                Sprite sprite = Sprite.Create(texture, spriteRect, new Vector2(0.5f, 0.5f), 100f);
                sprite.name = texture.name;
                Cache[cacheKey] = sprite;
                return sprite;
            }
            catch (Exception exception)
            {
                if (texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                Plugin.logger?.LogWarning($"读取材质失败 {path}: {exception.Message}");
                Cache[cacheKey] = null;
                return null;
            }
        }

        private static bool TryGetVisibleRect(Texture2D texture, out Rect rect, out bool trimmed)
        {
            rect = default;
            trimmed = false;
            if (texture == null || texture.width <= 0 || texture.height <= 0)
            {
                return false;
            }

            Color32[] pixels = texture.GetPixels32();
            int minX = texture.width;
            int minY = texture.height;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < texture.height; y++)
            {
                int row = y * texture.width;
                for (int x = 0; x < texture.width; x++)
                {
                    if (pixels[row + x].a < MinimumVisibleAlpha)
                    {
                        continue;
                    }

                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (maxX < minX || maxY < minY)
            {
                return false;
            }

            rect = new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
            trimmed = minX != 0 || minY != 0 || maxX != texture.width - 1 || maxY != texture.height - 1;
            return true;
        }

        private static bool TryReadPngDimensions(byte[] data, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (data == null || data.Length < 24 || data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47)
            {
                return false;
            }

            width = ReadBigEndianInt32(data, 16);
            height = ReadBigEndianInt32(data, 20);
            return width > 0 && height > 0;
        }

        private static int ReadBigEndianInt32(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        }
    }
}
