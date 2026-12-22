using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace HeartOfTheRain.M46 {
    // Deterministic cell-space choreography, sampled by Unity AND the review exporter.
    // No frame-count timers, coroutines or random particle placement.
    public static class BoosterTimeline {
        // Strike anchors are taken from the supplied transparent tool sprites.
        public static readonly Vector2 HammerGrip = new Vector2(.709f - .5f, .285f - .5f);
        public static readonly Vector2 HammerFace = new Vector2(.178f - .5f, .375f - .5f);
        static readonly Vector2 AxeBlade = new Vector2(.219f - .5f, .316f - .5f);
        static readonly Vector2 RamFace = new Vector2(.958f - .5f, .443f - .5f);
        public const float HammerSize = 2.32f, HammerContactAngle = 34f;
        internal const float AtlasLiftStart = .32f;
        internal const string AtlasPages = "refreshAtlasPageSwirl", Selection = "refreshBoosterSelection";
        const float HammerContact = .80f, HammerWindup = .42f, FirstSweepContact = .64f, SweepSecondsPerCell = .065f;
        static Vector2 Rotate(Vector2 value, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(value.x * Mathf.Cos(radians) - value.y * Mathf.Sin(radians),
                value.x * Mathf.Sin(radians) + value.y * Mathf.Cos(radians));
        }
        public static Vector2 HammerLocalToWorld(DrawSprite draw, Vector2 point) =>
            new Vector2(draw.x, draw.y) + Rotate(new Vector2(point.x * draw.sx, point.y * draw.sy), draw.angle);
        public static DrawSprite HammerPose(BoosterPlan plan, float time)
        {
            const float raisedAngle = -43f;
            float angle, lift, drift, alpha;
            if (time < HammerWindup)
            {
                float raised = E(time / HammerWindup);
                angle = Mathf.Lerp(-9f, raisedAngle, raised);
                lift = Mathf.Lerp(.42f, .56f, raised);
                drift = .19f * (1f - raised);
                alpha = E(time / .15f);
            }
            else if (time < HammerContact)
            {
                float down = (time - HammerWindup) / (HammerContact - HammerWindup);
                float swing = down * down * (.65f + .35f * down);
                angle = Mathf.Lerp(raisedAngle, HammerContactAngle, swing);
                lift = .56f * (1f - swing);
                drift = 0f;
                alpha = 1f;
            }
            else
            {
                float rebound = E((time - HammerContact) / .16f);
                angle = Mathf.Lerp(HammerContactAngle, 16f, rebound);
                lift = .32f * rebound;
                drift = .13f * rebound;
                alpha = 1f - E((time - HammerContact - .075f) / .19f);
            }
            Vector2 grip = Rotate((HammerGrip - HammerFace) * HammerSize, HammerContactAngle);
            Vector2 center = new Vector2(plan.x + drift, plan.y + lift) + grip - Rotate(HammerGrip * HammerSize, angle);
            return new DrawSprite { bank = "body", key = "boosterHammer", x = center.x, y = center.y,
                sx = HammerSize, sy = HammerSize, angle = angle, order = 68, alpha = alpha };
        }
        static float E(float t){return Mathf.SmoothStep(0,1,Mathf.Clamp01(t));}
        static DrawSprite Add(List<DrawSprite> a,string bank,string key,int atlas,float age,float x,float y,float sx,float sy,int order=34,float alpha=1,float angle=0){
            var d=new DrawSprite{bank=bank,key=key,atlas=atlas,age=age,x=x,y=y,sx=sx,sy=sy,order=order,alpha=alpha,angle=angle};a.Add(d);return d;
        }
        internal static void AddRefreshArt(ISet<string> paths, BoosterKind kind){
            foreach(var name in new[]{"LightBeam","LightRing","SoftLight","Spark"})
                paths.Add(GameplayRefreshArt.Root+"Effects/FX_"+name);
            if(kind==BoosterKind.Axe||kind==BoosterKind.Ram)paths.Add(GameplayRefreshArt.Root + "Board/Board_CellSelection");
            if(kind==BoosterKind.Atlas)paths.Add(GameplayRefreshArt.Root + "Boosters/FX_AtlasPageSwirl");
        }
        static DrawSprite FX(List<DrawSprite> a,string key,float age,float x,float y,float scale,int order,float alpha=1,float angle=0){
            return Add(a,"body",key,0,age,x,y,scale,scale,order,alpha,angle);
        }
        static void Tint(DrawSprite d,float r,float g,float b){d.red=r;d.green=g;d.blue=b;}
        // A small, damped displacement of the board, never of the HUD.
        public static Vector2 BoardKick(IEnumerable<TimedStep> history,float time,float strength=1){
            float x=0,y=0;
            foreach(var entry in history){var p=entry.step.booster;if(p==null||p.kind==BoosterKind.Atlas)continue;float t=time-entry.start;
                float first=p.kind==BoosterKind.Hammer?.8f:.64f;
                float magnitude=p.kind==BoosterKind.Hammer?.115f:p.kind==BoosterKind.Axe?.045f:.065f;
                float a=t-first;if(a>=0&&a<.24f){float decay=Mathf.Pow(1-a/.24f,2);x+=Mathf.Sin(a*83+1.2f)*magnitude*decay;y-=Mathf.Cos(a*71)*magnitude*decay;}
            }
            return new Vector2(Mathf.Clamp(x,-.12f,.12f)*strength,Mathf.Clamp(y,-.12f,.12f)*strength);
        }
        static void Shockwave(List<DrawSprite> a,float age,float x,float y,float radius,float alpha=1){
            if(age<0||age>.38f)return;float u=Mathf.Clamp01(age/.38f),scale=.24f+radius*(1-Mathf.Pow(1-u,3));
            var flash=FX(a,GameplayRefreshArt.LightRing,age,x,y,scale,55,alpha*(1-u)*(1-u));
            Tint(flash,1,.79f,.38f);
        }
        static void Link(List<DrawSprite> a,float x0,float y0,float x1,float y1,float age,float width,float alpha=1){
            float dx=x1-x0,dy=y1-y0,length=Mathf.Sqrt(dx*dx+dy*dy);if(length<.01f)return;
            var light=Add(a,"body",GameplayRefreshArt.LightBeam,0,age,(x0+x1)*.5f,(y0+y1)*.5f,length,width,31,alpha,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
            Tint(light,1,.84f,.48f);
        }
        static void SweepWake(List<DrawSprite> draws, Vector2 leadingEdge, float length, float time, float alpha, bool ram)
        {
            if (length <= 0f || alpha <= .001f) return;
            Vector2 direction = ram ? Vector2.right : Vector2.down;
            Vector2 across = ram ? Vector2.up : Vector2.right;
            Vector2 center = leadingEdge - direction * (.5f * length + (ram ? .08f : 0f));
            float angle = ram ? 0f : 90f;
            float pulse = .9f + .1f * Mathf.Sin(time * (ram ? 67f : 61f));
            var glow = Add(draws, "body", GameplayRefreshArt.LightBeam, 0, time, center.x, center.y,
                length, ram ? 1f : .94f, 46, alpha * (ram ? .78f : .72f), angle);
            if (ram) Tint(glow, 1f, .61f, .23f); else Tint(glow, .23f, .88f, .83f);
            var core = Add(draws, "body", GameplayRefreshArt.LightBeam, 0, time, center.x, center.y,
                length, .36f * pulse, 48, alpha * .95f, angle);
            Tint(core, 1f, .98f, .84f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 edge = center - direction * (ram ? .14f : .08f) + across * ((ram ? .23f : .18f) * side);
                var light = Add(draws, "body", GameplayRefreshArt.LightBeam, 0, time, edge.x, edge.y,
                    .92f * length, .19f, 47, alpha * .48f, angle);
                if (ram) Tint(light, 1f, .85f, .51f); else Tint(light, .54f, .99f, .88f);
            }
            if (ram)
            {
                var shine = FX(draws, GameplayRefreshArt.Spark, time, leadingEdge.x - .035f, leadingEdge.y + .08f,
                    .22f + .08f * pulse, 59, alpha * .79f, 14f);
                Tint(shine, 1f, .98f, .89f);
            }
        }
        static void ContactSparks(List<DrawSprite> draws,Contact contact,float age,bool hammer){
            float fade=1-E(age/.24f);
            float hitScale=hammer?1.32f:.85f;
            if(hammer&&fade>0){
                var light=FX(draws,GameplayRefreshArt.SoftLight,age,contact.x,contact.y,hitScale,54,fade*.84f);
                Tint(light,1,.72f,.28f);
                FX(draws,GameplayRefreshArt.Spark,age,contact.x,contact.y,hitScale*.65f,63,fade);
            }
            if(age<.035f||age>=.36f)return;
            float travel=(age-.035f)/.325f;
            int count=hammer?8:4;
            for(int i=0;i<count;i++){
                float angle=i*2.399963f+contact.x*.31f+contact.y*.27f;
                float radius=hitScale*travel*(.59f+.11f*(i%3));
                var spark=FX(draws,GameplayRefreshArt.Spark,age,contact.x+Mathf.Cos(angle)*radius,
                    contact.y+Mathf.Sin(angle)*radius-.26f*travel*travel,.25f*(1-.5f*travel),62,
                    (1-travel)*(1-travel),angle*Mathf.Rad2Deg);
                Tint(spark,1,.76f,.30f);
            }
        }
        public static Vector2 TilePoint(Motion m,float t){
            float u=E((t-.78f-(m.id%5)*.035f)/1.18f),s=Mathf.Sin(u*Mathf.PI);
            float dx=m.toX-m.fromX,dy=m.toY-m.fromY,len=Mathf.Max(1,Mathf.Sqrt(dx*dx+dy*dy));
            float arc=((m.id&1)==0?1:-1)*(.5f+.1f*(m.id%4));
            return new Vector2(m.fromX+dx*u-dy/len*arc*s,m.fromY+dy*u+dx/len*arc*s+.18f*s);
        }
        public static void Body(BoardStep s,Piece p,DrawSprite d,float t){
            var plan=s.booster;
            if(plan.kind==BoosterKind.Atlas){
                var m=s.motion.FirstOrDefault(q=>q.id==p.id);if(m==null)return;
                float u=Mathf.Clamp01((t-.78f-(m.id%5)*.035f)/1.18f);var point=TilePoint(m,t);d.x=point.x;d.y=point.y;
                float lift=Mathf.Sin(u*Mathf.PI);d.sx=d.sy=1+.1f*lift;d.angle=(((p.id&1)==0)?1:-1)*12*lift;
                d.glow=.24f*lift;d.order=lift>.01f?18:10;d.masked=lift<.01f;
            }else{
                var c=plan.contacts.FirstOrDefault(q=>q.x==p.x&&q.y==p.y);if(c==null||p.family=="pail")return;
                float age=t-c.time;if(age<0&&age>-.14f)d.glow=.32f*E((age+.14f)/.14f);
                if(age>=0&&age<.17f){float hit=Mathf.Sin(Mathf.Clamp01(age/.17f)*Mathf.PI);d.sx*=1+.14f*hit;d.sy*=1-.16f*hit;}
            }
        }
        static void SweepTool(List<DrawSprite> draws, string key, Vector2 contact, Vector2 rim,
            Vector2 size, float angle, float alpha, int order)
        {
            Vector2 center = contact - Rotate(Vector2.Scale(rim, size), angle);
            Add(draws, "body", key, 0, 0f, center.x, center.y, size.x, size.y, order, alpha, angle);
        }
        public static string Phase(BoosterPlan p,float t){
            if(p.kind==BoosterKind.Atlas)return t<.78f?"Lift and chart the route":t<2.1f?"Curved tile flight":"Land and settle";
            float first=p.contacts.Length>0?p.contacts[0].time:.8f,last=p.contacts.Length>0?p.contacts[p.contacts.Length-1].time:first;
            return t<.3f?"Select and arrive":t<first?"Anticipation":t<last+.16f?"Impact":"Recoil and debris";
        }
        public static void Effects(List<DrawSprite> a,BoardStep s,float t){
            var p=s.booster;if(t<0||t>p.duration+.5f)return;
            if(p.kind==BoosterKind.Atlas){Atlas(a,s,t);return;}
            bool hammer=p.kind==BoosterKind.Hammer;
            foreach(var c in p.contacts){
                // Exposed mud is a valid tool target even when no tile occupies it.
                var piece=s.before.pieces.FirstOrDefault(q=>q.x==c.x&&q.y==c.y);if(piece?.family=="pail")continue;
                float hit=t-c.time;
                if (hammer)
                {
                    if (hit >= 0f && hit < .36f) ContactSparks(a, c, hit, true);
                    Shockwave(a, hit, c.x, c.y, 2.1f);
                }
                else
                    SweepContact(a, c, t, hit, p.kind == BoosterKind.Ram);
            }
            if(hammer)Hammer(a,p,t);
            else if(p.kind==BoosterKind.Axe)Axe(a,p,t);
            else Ram(a,p,t);
        }
        static void Hammer(List<DrawSprite> draws, BoosterPlan plan, float time)
        {
            var body = HammerPose(plan, time);
            if (body.alpha <= .001f) return;
            if (time >= HammerWindup && time < HammerContact)
            {
                var far = HammerPose(plan, time - .043f);
                far.order = 50; far.alpha *= .075f; draws.Add(far);
                var near = HammerPose(plan, time - .023f);
                near.order = 51; near.alpha *= .15f; draws.Add(near);
                Vector2 from = HammerLocalToWorld(far, HammerFace), to = HammerLocalToWorld(body, HammerFace);
                Link(draws, from.x, from.y, to.x, to.y, time, .45f, .52f);
            }
            draws.Add(body);
        }
        static void SweepContact(List<DrawSprite> draws, Contact contact, float time, float age, bool ram)
        {
            if (age < 0f)
            {
                var target = FX(draws, Selection, time, contact.x, contact.y, .98f, 12, .74f * E(time / .18f));
                target.masked = true;
                if (ram) Tint(target, 1f, .87f, .44f); else Tint(target, .47f, 1f, .91f);
                return;
            }
            float pulse = 1f - Mathf.Clamp01(age / .17f);
            if (pulse > 0f)
            {
                float size = 1.17f - .28f * pulse;
                var flash = Add(draws, "body", GameplayRefreshArt.SoftLight, 0, age, contact.x, contact.y,
                    (ram ? 1.11f : .86f) * size, (ram ? .91f : 1.06f) * size, 56, .98f * pulse * pulse);
                Tint(flash, 1f, .92f, .58f);
            }
            float wave = Mathf.Clamp01(age / .28f);
            if (wave < 1f)
            {
                var ring = FX(draws, GameplayRefreshArt.LightRing, age, contact.x, contact.y, .45f + .83f * wave,
                    52, .68f * (1f - wave) * (1f - wave));
                if (ram) Tint(ring, 1f, .79f, .40f); else Tint(ring, .53f, 1f, .86f);
            }
            if (age < .36f) ContactSparks(draws, contact, age, false);
        }
        static void Axe(List<DrawSprite> draws, BoosterPlan plan, float time)
        {
            if (time >= FirstSweepContact)
            {
                AxePose(draws, plan, time - .043f, .07f, 44);
                AxePose(draws, plan, time - .023f, .15f, 45);
            }
            AxePose(draws, plan, time, 1f, 58);
        }
        static void AxePose(List<DrawSprite> draws, BoosterPlan plan, float time, float opacity, int order)
        {
            float depth, angle;
            if (time < .50f)
            {
                float raised = E((time - .08f) / .42f);
                depth = -.68f - .28f * Mathf.Sin(raised * Mathf.PI);
                angle = Mathf.Lerp(24f, 64f, raised);
            }
            else if (time < FirstSweepContact)
            {
                float drop = (time - .50f) / (FirstSweepContact - .50f);
                depth = .68f * (drop * drop - 1f);
                angle = Mathf.Lerp(64f, 40f, drop * drop);
            }
            else
            {
                depth = (time - FirstSweepContact) / SweepSecondsPerCell;
                angle = 40f + 4f * Mathf.Sin(Mathf.Clamp01((time - FirstSweepContact) / .5f) * Mathf.PI);
            }
            float alpha = E((time - .04f) / .17f) * (1f - E((depth - (plan.rows - 1) - .7f) / 1.5f));
            if (alpha <= .001f) return;
            Vector2 contact = new Vector2(plan.x, plan.rows - 1 - depth);
            Vector2 size = Vector2.one * (2.64f * Mathf.SmoothStep(.70f, 1f, (time - .45f) / .19f));
            if (opacity == 1f && time >= FirstSweepContact)
                SweepWake(draws, contact, Mathf.Clamp(depth + .28f, 0f, 4.1f), time, alpha, false);
            SweepTool(draws, "boosterAxe", contact, AxeBlade, size, angle, alpha * opacity, order);
        }
        static void Ram(List<DrawSprite> draws, BoosterPlan plan, float time)
        {
            if (time >= FirstSweepContact)
            {
                RamPose(draws, plan, time - .045f, .075f, 44);
                RamPose(draws, plan, time - .024f, .16f, 45);
            }
            RamPose(draws, plan, time, 1f, 58);
        }
        static void RamPose(List<DrawSprite> draws, BoosterPlan plan, float time, float opacity, int order)
        {
            float nose, length, height;
            if (time < .50f)
            {
                float gather = E((time - .10f) / .40f);
                nose = Mathf.Lerp(-.59f, -1.16f, gather);
                length = Mathf.Lerp(1f, .86f, gather);
                height = Mathf.Lerp(1f, 1.14f, gather);
            }
            else if (time < FirstSweepContact)
            {
                float thrust = (time - .50f) / (FirstSweepContact - .50f);
                float speed = thrust * thrust;
                nose = Mathf.Lerp(-1.16f, 0f, speed);
                length = Mathf.Lerp(.86f, 1.08f, speed);
                height = Mathf.Lerp(1.14f, 1f, speed);
            }
            else
            {
                nose = (time - FirstSweepContact) / SweepSecondsPerCell;
                length = Mathf.SmoothStep(1.08f, 1.02f, (time - FirstSweepContact) / .28f);
                height = 1f;
            }
            float alpha = E((time - .04f) / .17f) * (1f - E((nose - (plan.columns - 1) - .46f) / 1.83f));
            if (alpha <= .001f) return;
            Vector2 contact = new Vector2(nose, plan.y);
            if (opacity == 1f && time >= FirstSweepContact)
                SweepWake(draws, contact, Mathf.Clamp(nose + .22f, 0f, 4.3f), time, alpha, true);
            SweepTool(draws, "boosterRam", contact, RamFace, 2.95f * new Vector2(length, height), 0f, alpha * opacity, order);
        }
        static void Atlas(List<DrawSprite> draws, BoardStep step, float time)
        {
            var plan = step.booster;
            if (time > plan.duration) return;
            int firstDraw = draws.Count;
            float x = (plan.columns - 1) * .5f, center = (plan.rows - 1) * .5f;
            float lift = E((time - AtlasLiftStart) / .48f);
            float park = Mathf.Min(Mathf.Min(plan.rows * .40f, 3.8f),
                BoardPresentation.CameraHalfHeight(plan.columns, plan.rows, 720f/1280) * .50f);
            float y = center + park * lift + .07f * lift * Mathf.Sin(time * 7.8f);
            float alpha = E(time / .18f) * (1f - E((time - 2.35f) / .35f));
            float strength = E((time - .16f) / .40f) * (1f - E((time - 2.17f) / .43f));
            float size = 3f - .45f * lift, orbitSize = size + 1.24f + .07f * Mathf.Sin(time * 10f);
            var bookLight = FX(draws, GameplayRefreshArt.SoftLight, time, x, y, size + .52f, 45, .32f * alpha);
            Tint(bookLight, .80f, .52f, 1f);
            FX(draws, AtlasPages, time, x, y, orbitSize, 49, .87f * strength, -118f * time);
            FX(draws, "boosterAtlas", time, x, y, size, 58, alpha, Mathf.Sin(time * 6f) * 4f);
            if (time >= .59f && time < 1.01f)
            {
                float pulse = Mathf.Clamp01((time - .59f) / .42f);
                var ring = FX(draws, GameplayRefreshArt.LightRing, time, x, center, 1.1f + 3.6f * pulse,
                    31, .58f * (1f - pulse) * (1f - pulse));
                Tint(ring, .85f, .72f, 1f);
            }
            if (strength > .001f)
                for (int i = 0; i < 8; i++)
                {
                    float phase = -time * 3.27f + i * (Mathf.PI * .25f);
                    float shimmer = .57f + .43f * Mathf.Sin(time * 17f + i * 2.67f);
                    float radius = orbitSize * (.43f + .063f * (i % 3));
                    var star = FX(draws, GameplayRefreshArt.Spark, time, x + Mathf.Cos(phase) * radius,
                        y + Mathf.Sin(phase) * radius, .17f + .13f * shimmer, 60,
                        strength * .86f * shimmer, -time * 54f + i * 23f);
                    Tint(star, 1f, .88f, .58f);
                }
            // Draw the arriving book and its effects over the selection shade, including across board gaps.
            if (time < AtlasLiftStart)
                for (int i = firstDraw; i < draws.Count; i++)
                    draws[i].uiOverlay = true;

            foreach (var motion in step.motion) AtlasRoute(draws, motion, time);
        }
        static void AtlasRoute(List<DrawSprite> draws, Motion motion, float time)
        {
            float start = .78f + (motion.id % 5) * .035f, land = start + 1.18f;
            if (time < start || time >= land + .29f) return;
            float tailFade = 1f - E((time - land) / .20f);
            for (int i = 0; i < 3; i++)
            {
                float sample = time - (i + 1) * .043f;
                float alpha = E((sample - start) / .15f) * tailFade * (.68f - .16f * i);
                if (alpha <= .001f || sample >= land) continue;
                var point = TilePoint(motion, sample);
                var direction = point - TilePoint(motion, sample - .034f);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                var trail = Add(draws, "body", GameplayRefreshArt.LightBeam, 0, time, point.x, point.y,
                    .53f - .09f * i, .25f - .043f * i, 17, alpha, angle);
                if (i == 0) Tint(trail, 1f, .88f, .62f); else Tint(trail, .77f, .61f, 1f);
            }
            if (time >= land)
            {
                float amount = (time - land) / .29f;
                var spark = FX(draws, GameplayRefreshArt.Spark, time - land, motion.toX, motion.toY,
                    .29f + .40f * amount, 31, .83f * (1f - amount), motion.id * 17f + 60f * amount);
                Tint(spark, 1f, .96f, .74f);
            }
        }
    }
}
