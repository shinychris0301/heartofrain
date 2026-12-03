using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    internal sealed class HomeEventMotion
    {
        const double InitialDelay = 1.8;
        const double Interval = 4;
        const float Duration = 1.44f;
        static readonly Color32 Gold = new Color32(255, 233, 178, 255);
        static readonly Color32 Ivory = new Color32(255, 250, 234, 255);
        static readonly Color32 Silver = new Color32(227, 245, 255, 255);

        readonly List<Accent> accents = new List<Accent>(5);
        Sprite glint, glow;
        Accent active;
        int nextIndex;
        double nextAt = -1, started;
        bool still;

        sealed class Accent
        {
            public string id;
            public RectTransform effects;
            public Vector2 steadyPoint;
            public Image steadyCue;
            public HomeEventBodyLayer body;
            public readonly List<LightCue> cues = new List<LightCue>(4);
        }

        sealed class LightCue
        {
            public Image image, halo;
            public Vector2 from, to;
            public float start, peak, end, haloStrength;
            public Func<float, Vector2> path;

            public void Sample(Accent accent, float progress, float brightness)
            {
                if (progress <= start || progress >= end)
                {
                    Hide();
                    return;
                }
                float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, progress));
                Vector2 point = path == null ? Vector2.Lerp(from, to, t) : path(t);
                Vector2 position = accent.body.AccentPoint(accent.effects, point);
                float opacity = Beat(progress, start, peak, end) * brightness;
                SetLight(image, position, opacity);
                if (halo) SetLight(halo, position, opacity * haloStrength);
            }

            public void Hide()
            {
                if (image && image.enabled) image.enabled = false;
                if (halo && halo.enabled) halo.enabled = false;
            }
        }

        public void Bind(Dictionary<string, RectTransform> nodes)
        {
            // Reflows replace the visual nodes. Keep the existing event cadence.
            StopAccent();
            HideStill();
            accents.Clear();
            if (!glint) glint = Resources.Load<Sprite>("M68Dariya/GemstoneGlint");
            if (!glow) glow = Resources.Load<Sprite>("M68Dariya/GemstoneGlow");
            string prefix = nodes.ContainsKey("drawer-panel") ? "drawer-" : "";
            Add(nodes, prefix, "daily", new Vector2(.5f, .75f), new Vector2(.51f, .26f), Gold, Gift);
            Add(nodes, prefix, "cup", new Vector2(.5f, .76f), new Vector2(.47f, .24f), Gold, Cup);
            Add(nodes, prefix, "prize-wheel", new Vector2(.5f, .5f), new Vector2(.5f, .24f), Gold, Wheel);
            Add(nodes, prefix, "team", new Vector2(.51f, .76f), new Vector2(.5f, .61f), Gold, Team);
            Add(nodes, prefix, "video", new Vector2(.5f, .55f), new Vector2(.49f, .33f), Silver, Video);
        }

        void Gift(Accent accent)
        {
            AddCue(accent, "Ribbon glimmer", (.04f, .34f, .67f), new Vector2(.31f, .69f),
                new Vector2(.51f, .26f), new Vector2(.17f, .25f), Ivory, -12, bloom: .60f);
            AddCue(accent, "Bow reflection", (.59f, .77f, .99f), new Vector2(.39f, .18f),
                new Vector2(.67f, .16f), new Vector2(.20f, .20f), Ivory, -14, bloom: .35f);
        }

        void Cup(Accent accent)
        {
            AddCue(accent, "Trophy reflection", (.04f, .32f, .57f), new Vector2(.32f, .30f),
                new Vector2(.65f, .25f), new Vector2(.22f, .30f), Ivory, -19, bloom: .55f);
            AddCue(accent, "Left laurel", (.46f, .65f, .82f), new Vector2(.24f, .72f),
                new Vector2(.18f, .58f), new Vector2(.20f, .20f), Ivory, 12, bloom: .42f);
            AddCue(accent, "Right laurel", (.62f, .82f, .99f), new Vector2(.75f, .72f),
                new Vector2(.83f, .60f), new Vector2(.20f, .20f), Ivory, -13, bloom: .42f);
        }

        void Wheel(Accent accent)
        {
            AddCue(accent, "Wheel chase", (.035f, .46f, .785f), Vector2.zero, Vector2.zero,
                new Vector2(.23f, .23f), Ivory, 0, bloom: .70f, path: ClockwiseWheelPoint);
            var underPointer = new Vector2(.50f, .12f);
            AddCue(accent, "Pointer catch", (.745f, .87f, .99f), underPointer, underPointer,
                new Vector2(.23f, .23f), Gold, 15, bloom: .58f);
        }

        static Vector2 ClockwiseWheelPoint(float t)
        {
            float angle = Mathf.Lerp(-86, 270, t) * Mathf.Deg2Rad;
            return new Vector2(.5f + .34f * Mathf.Cos(angle), .5f + .34f * Mathf.Sin(angle));
        }

        void Team(Accent accent)
        {
            var red = new Vector2(.29f, .49f);
            var blue = new Vector2(.70f, .49f);
            AddCue(accent, "Red crest", (.035f, .22f, .395f), red, red,
                new Vector2(.27f, .25f), Ivory, 0, soft: true);
            AddCue(accent, "Blue crest", (.29f, .49f, .67f), blue, blue,
                new Vector2(.27f, .25f), Silver, 0, soft: true);
            var poles = new Vector2(.49f, .60f);
            AddCue(accent, "Pole crossing", (.57f, .80f, .99f), poles, poles,
                new Vector2(.27f, .22f), Gold, -14, soft: true);
        }

        void Video(Accent accent)
        {
            AddCue(accent, "Film glimmer", (.08f, .36f, .78f), new Vector2(.30f, .45f),
                new Vector2(.70f, .32f), new Vector2(.24f, .23f), Ivory, -15, bloom: .45f);
        }

        void Add(Dictionary<string, RectTransform> nodes, string prefix, string id, Vector2 pivot,
            Vector2 steadyPoint, Color tint, Action<Accent> configure)
        {
            if (!nodes.TryGetValue(prefix + id + "-icon", out var icon)) return;
            var effects = (RectTransform)new GameObject("Event icon accents", typeof(RectTransform)).transform;
            effects.SetParent(icon.parent, false);
            effects.SetSiblingIndex(icon.GetSiblingIndex() + 1);
            nodes.TryGetValue(prefix + id + "-dial", out var rotor);
            var body = icon.gameObject.AddComponent<HomeEventBodyLayer>();
            body.Configure(icon, rotor, pivot);
            var steady = CreateLight(effects, "Event steady cue", glint,
                Vector2.Scale(body.Size, new Vector2(.22f, .23f)), 0, tint);
            var accent = new Accent { id = id, effects = effects, steadyPoint = steadyPoint, steadyCue = steady, body = body };
            configure(accent);
            accents.Add(accent);
        }

        void AddCue(Accent accent, string name, (float start, float peak, float end) beat,
            Vector2 from, Vector2 to, Vector2 size, Color tint, float angle,
            bool soft = false, float bloom = 0, Func<float, Vector2> path = null)
        {
            Vector2 pixels = Vector2.Scale(accent.body.Size, size);
            var halo = bloom > 0 ? CreateLight(accent.effects, name + " halo", glow, pixels * 1.32f, angle, tint) : null;
            var image = CreateLight(accent.effects, name, soft ? glow : glint, pixels, angle, tint);
            accent.cues.Add(new LightCue
            {
                image = image, halo = halo, haloStrength = bloom, from = from, to = to,
                start = beat.start, peak = beat.peak, end = beat.end, path = path
            });
        }

        static Image CreateLight(RectTransform effects, string name, Sprite sprite, Vector2 size, float angle, Color tint)
        {
            var light = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            light.rectTransform.SetParent(effects, false);
            light.rectTransform.sizeDelta = size;
            light.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            light.sprite = sprite;
            light.color = tint;
            light.raycastTarget = false;
            light.enabled = false;
            return light;
        }

        public bool Tick(double now, HomeState state, bool visible, bool touched)
        {
            if (!visible || accents.Count == 0) { Suspend(); return false; }
            if (state.reduceMotion)
            {
                StopAccent();
                nextAt = -1;
                still = true;
                foreach (var accent in accents)
                    SetLight(accent.steadyCue, accent.body.AccentPoint(accent.effects, accent.steadyPoint),
                        Ready(accent.id, state) ? .52f : 0);
                return false;
            }
            HideStill();
            if (touched) { Suspend(); return false; }
            if (nextAt < 0) nextAt = now + InitialDelay;
            if (active == null)
            {
                if (now < nextAt) return false;
                active = accents[nextIndex % accents.Count];
                nextIndex = (nextIndex + 1) % accents.Count;
                started = now;
                nextAt = now + Interval;
            }
            if (now - started >= Duration) { StopAccent(); return true; }
            float progress = (float)(now - started) / Duration;
            float brightness = Ready(active.id, state) ? 1f : .83f;
            SampleBody(active, progress);
            foreach (var cue in active.cues) cue.Sample(active, progress, brightness);
            return true;
        }

        static void SampleBody(Accent accent, float progress)
        {
            float lift = Beat(progress, .06f, .40f, .94f);
            Vector2 offset;
            float angle, spin = 0;
            switch (accent.id)
            {
                case "daily":
                    offset = new Vector2(.08f, -.21f) * lift;
                    angle = 6f * lift;
                    break;
                case "cup":
                    angle = -13f * Beat(progress, .05f, .38f, .65f) + 5f * Beat(progress, .65f, .79f, .94f);
                    offset = new Vector2(-.12f, -.24f) * lift;
                    break;
                case "prize-wheel":
                    float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .83f, progress));
                    spin = 360f * travel + 4f * Beat(progress, .83f, .89f, .98f);
                    offset = new Vector2(.12f, -.20f) * lift;
                    angle = 0;
                    break;
                case "video":
                    offset = new Vector2(-.09f, -.18f) * lift;
                    angle = -8f * lift;
                    break;
                default:
                    angle = -16f * Beat(progress, .05f, .36f, .59f) + 9f * Beat(progress, .52f, .73f, .94f);
                    offset = new Vector2(-.12f, -.23f) * lift;
                    break;
            }
            accent.body.Pose(offset, angle, spin);
        }

        static float Beat(float time, float start, float peak, float end) => time < peak
            ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, peak, time))
            : Mathf.SmoothStep(1, 0, Mathf.InverseLerp(peak, end, time));

        public void Suspend()
        {
            StopAccent();
            HideStill();
            nextAt = -1;
        }

        void StopAccent()
        {
            if (active == null) return;
            active.body.Rest();
            foreach (var cue in active.cues) cue.Hide();
            active = null;
        }

        void HideStill()
        {
            if (!still) return;
            foreach (var accent in accents)
                if (accent.steadyCue) accent.steadyCue.enabled = false;
            still = false;
        }

        static void SetLight(Image image, Vector2 position, float opacity)
        {
            bool show = opacity > .005f && image.sprite;
            if (image.enabled != show) image.enabled = show;
            if (!show) return;
            if (image.rectTransform.anchoredPosition != position) image.rectTransform.anchoredPosition = position;
            if (image.canvasRenderer.GetAlpha() != opacity) image.canvasRenderer.SetAlpha(opacity);
        }

        static bool Ready(string id, HomeState state)
        {
            switch (id)
            {
                case "daily": return state.dailyStatus == "Ready";
                case "cup": return state.cupStatus == "Ready";
                case "prize-wheel": return state.prizeWheelStatus == "Ready";
                case "video": return state.rewardedEligible;
                default: return state.teamStatus == "Ready";
            }
        }
    }
}
