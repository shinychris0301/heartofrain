using System;
using System.Collections.Generic;
using GoldenHeart.Match3;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47
{
    // Renders the supplied 2D wings, wake and contact shaders over the live board.
    sealed class GameplayRefreshSeekerRenderer : IDisposable
    {
        readonly Transform root;
        readonly SpriteRenderer source;
        readonly Sprite rain, golden;
        readonly List<GoldenHeartRainSeekerRig> rainRigs = new List<GoldenHeartRainSeekerRig>();
        readonly List<GoldenHeartRainSeekerRig> goldenRigs = new List<GoldenHeartRainSeekerRig>();
        readonly List<GoldenHeartRainSeekerWake> wakes = new List<GoldenHeartRainSeekerWake>();
        readonly List<GoldenHeartRainSeekerImpact> impacts = new List<GoldenHeartRainSeekerImpact>();
        int rainCount, goldenCount, wakeCount, impactCount;

        public GameplayRefreshSeekerRenderer(Transform root)
        {
            this.root = root;
            rain = Resources.Load<Sprite>(GameplayRefreshArt.Root + "PowerUps/PowerUp_RainSeeker");
            golden = Resources.Load<Sprite>(GameplayRefreshArt.Root + "PowerUps/PowerUp_GoldenSeeker");
            var proxy = new GameObject("Seeker render settings", typeof(SpriteRenderer));
            proxy.layer = root.gameObject.layer;
            proxy.transform.SetParent(root, false);
            source = proxy.GetComponent<SpriteRenderer>();
            source.enabled = false;
        }

        public static bool Handles(DrawSprite draw) => draw.bank == BoardPresentation.RefreshSeekerRigBank ||
            draw.bank == BoardPresentation.RefreshSeekerWakeBank || draw.bank == BoardPresentation.RefreshSeekerImpactBank;

        public void Begin()
        {
            rainCount = goldenCount = wakeCount = impactCount = 0;
        }

        public bool Draw(DrawSprite draw, Vector3 position)
        {
            if (draw.alpha <= .001f) return true;
            var tint = new Color(draw.red, draw.green, draw.blue, draw.alpha);
            if (draw.bank == BoardPresentation.RefreshSeekerRigBank)
            {
                bool isGolden = draw.atlas == 40;
                var rigs = isGolden ? goldenRigs : rainRigs;
                int index = isGolden ? goldenCount++ : rainCount++;
                source.sprite = isGolden ? golden : rain;
                if (index >= rigs.Count)
                    rigs.Add(new GoldenHeartRainSeekerRig(root, source.sprite, isGolden));
                source.sortingOrder = draw.order - 22;
                var pose = new RainSeekerPose(0f, 0f, 1f, 1f, draw.angle, draw.alpha);
                return rigs[index].Draw(source, position, new Vector3(draw.sx, draw.sy, 1f), draw.angle,
                    tint, pose, draw.age, draw.visualDuration);
            }
            if (draw.bank == BoardPresentation.RefreshSeekerWakeBank)
            {
                if (wakeCount >= wakes.Count) wakes.Add(new GoldenHeartRainSeekerWake(root));
                source.sortingOrder = draw.order - 19;
                return wakes[wakeCount++].Draw(new GoldenHeartRainSeekerFlight(draw.sx, draw.sy), source, position, draw.age);
            }
            if (impactCount >= impacts.Count) impacts.Add(new GoldenHeartRainSeekerImpact(root));
            source.sortingOrder = draw.order - 24;
            return impacts[impactCount++].Draw(source, position, draw.age, tint, new Vector2(draw.sx, draw.sy));
        }

        public void End()
        {
            for (int i = rainCount; i < rainRigs.Count; i++) rainRigs[i].Hide();
            for (int i = goldenCount; i < goldenRigs.Count; i++) goldenRigs[i].Hide();
            for (int i = wakeCount; i < wakes.Count; i++) wakes[i].Hide();
            for (int i = impactCount; i < impacts.Count; i++) impacts[i].Hide();
        }

        public void Dispose()
        {
            foreach (var rig in rainRigs) rig.Dispose();
            foreach (var rig in goldenRigs) rig.Dispose();
            foreach (var wake in wakes) wake.Dispose();
            foreach (var impact in impacts) impact.Dispose();
            if (source) UnityEngine.Object.Destroy(source.gameObject);
        }
    }
}