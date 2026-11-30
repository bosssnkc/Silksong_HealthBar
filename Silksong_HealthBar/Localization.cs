using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace HealthbarPlugin
{
    /// <summary>
    /// Loads UI text from language files.
    /// Built-in languages are embedded in the DLL (Lang/*.lang in the source tree). A file with the same
    /// name in the Lang folder next to the DLL overrides or extends a built-in language, and a new file
    /// (for example Lang/ja.lang) adds a language. Format: one "key = value" per line, "#" starts a
    /// comment, and "\n" inside a value is a line break.
    /// </summary>
    internal static class Localization
    {
        internal const string FallbackLanguage = "en";
        private const string ResourcePrefix = "HealthbarPlugin.Lang.";
        private const string FileExtension = ".lang";
        private const long MaximumFileBytes = 256 * 1024;
        private static readonly string[] PreferredOrder = { "zh", "en" };

        private static readonly Dictionary<string, Dictionary<string, string>> Languages =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> OrderedCodes = new List<string>();

        internal static IReadOnlyList<string> AvailableLanguages => OrderedCodes;

        internal static void Load()
        {
            Languages.Clear();
            OrderedCodes.Clear();
            LoadEmbeddedLanguages();
            LoadExternalLanguages();
            SortCodes();
        }

        internal static string Get(string key)
        {
            string value;
            if (TryGet(Plugin.Language?.Value, key, out value) || TryGet(FallbackLanguage, key, out value))
            {
                return value;
            }

            return key;
        }

        internal static string DisplayName(string code)
        {
            string name;
            return TryGet(code, "language_name", out name) ? name : code;
        }

        private static bool TryGet(string code, string key, out string value)
        {
            value = null;
            Dictionary<string, string> table;
            return !string.IsNullOrEmpty(code)
                && Languages.TryGetValue(code, out table)
                && table.TryGetValue(key, out value);
        }

        private static void LoadEmbeddedLanguages()
        {
            Assembly assembly = typeof(Localization).Assembly;
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                if (!resource.StartsWith(ResourcePrefix, StringComparison.Ordinal)
                    || !resource.EndsWith(FileExtension, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string code = resource.Substring(ResourcePrefix.Length, resource.Length - ResourcePrefix.Length - FileExtension.Length);
                using (Stream stream = assembly.GetManifestResourceStream(resource))
                {
                    if (stream == null)
                    {
                        continue;
                    }

                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        Merge(code, reader.ReadToEnd());
                    }
                }
            }
        }

        private static void LoadExternalLanguages()
        {
            try
            {
                string pluginDirectory = Path.GetDirectoryName(typeof(Localization).Assembly.Location);
                if (string.IsNullOrEmpty(pluginDirectory))
                {
                    return;
                }

                string languageDirectory = Path.Combine(pluginDirectory, "Lang");
                if (!Directory.Exists(languageDirectory))
                {
                    return;
                }

                foreach (string path in Directory.GetFiles(languageDirectory, "*" + FileExtension))
                {
                    if (new FileInfo(path).Length > MaximumFileBytes)
                    {
                        Plugin.logger?.LogWarning($"语言文件过大，已跳过 / Language file too large, skipped: {path}");
                        continue;
                    }

                    Merge(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path, Encoding.UTF8));
                }
            }
            catch (Exception exception)
            {
                Plugin.logger?.LogWarning($"无法读取语言文件 / Could not read language files: {exception.Message}");
            }
        }

        private static void Merge(string code, string content)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return;
            }

            Dictionary<string, string> table;
            if (!Languages.TryGetValue(code, out table))
            {
                table = new Dictionary<string, string>(StringComparer.Ordinal);
                Languages[code] = table;
                OrderedCodes.Add(code);
            }

            using (StringReader reader = new StringReader(content))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed[0] == '#')
                    {
                        continue;
                    }

                    int separator = trimmed.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string key = trimmed.Substring(0, separator).Trim();
                    string value = trimmed.Substring(separator + 1).Trim().Replace("\\n", "\n");
                    if (key.Length > 0)
                    {
                        table[key] = value;
                    }
                }
            }
        }

        private static void SortCodes()
        {
            OrderedCodes.Sort((left, right) =>
            {
                int leftRank = Array.FindIndex(PreferredOrder, code => string.Equals(code, left, StringComparison.OrdinalIgnoreCase));
                int rightRank = Array.FindIndex(PreferredOrder, code => string.Equals(code, right, StringComparison.OrdinalIgnoreCase));
                leftRank = leftRank < 0 ? PreferredOrder.Length : leftRank;
                rightRank = rightRank < 0 ? PreferredOrder.Length : rightRank;
                return leftRank != rightRank ? leftRank.CompareTo(rightRank) : string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
            });
        }
    }
}
