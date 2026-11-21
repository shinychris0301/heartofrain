using UnityEngine;

namespace HeartOfTheRain.App.Settings
{
    public static class GameplaySettingsLayout
    {
        // Stack upward from the gear in screen pixels. Compact viewports share the available height.
        public static Rect AboveGear(Rect gear, Rect safeArea, int index)
        {
            float available = Mathf.Max(0, safeArea.yMax - gear.yMax);
            float gap = Mathf.Min(gear.height * .16f, available * .075f);
            float side = Mathf.Min(gear.width, gear.height, (available - 3 * gap) / 3);
            return new Rect(gear.center.x - side * .5f, gear.yMax + gap + index * (side + gap), side, side);
        }
    }
}
