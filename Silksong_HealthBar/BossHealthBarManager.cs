using System.Collections.Generic;

namespace HealthbarPlugin
{
    public static class BossHealthBarManager
    {
        private static readonly List<BossHealthBar> Bars = new List<BossHealthBar>();
        private static bool refreshing;

        public static void Register(BossHealthBar bar)
        {
            if (bar != null && !Bars.Contains(bar))
            {
                Bars.Add(bar);
            }
            RefreshLayout();
        }

        public static void Unregister(BossHealthBar bar)
        {
            if (bar != null)
            {
                Bars.Remove(bar);
            }
            RefreshLayout();
        }

        // Compatibility aliases for older integrations.
        public static void RegisterBossHealthBar(BossHealthBar bar) => Register(bar);
        public static void UnregisterBossHealthBar(BossHealthBar bar) => Unregister(bar);

        public static void RefreshLayout()
        {
            if (refreshing)
            {
                return;
            }

            refreshing = true;
            try
            {
                for (int index = Bars.Count - 1; index >= 0; index--)
                {
                    if (Bars[index] == null)
                    {
                        Bars.RemoveAt(index);
                    }
                }

                int visibleIndex = 0;
                foreach (BossHealthBar bar in Bars)
                {
                    if (!bar.IsDisplayed)
                    {
                        continue;
                    }

                    bar.ApplyManagedPosition(visibleIndex);
                    visibleIndex++;
                }
            }
            finally
            {
                refreshing = false;
            }
        }
    }
}
