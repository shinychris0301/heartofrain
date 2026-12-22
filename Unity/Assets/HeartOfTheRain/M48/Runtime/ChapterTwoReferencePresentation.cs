using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        public int ReferenceVaultWidth = 5, ReferenceVaultHeight = 5;
        public Func<int,int,ReferenceVaultDefinition> ReferenceVaultAt;
        public bool ReferenceChapterTwo;
        internal bool CameraBindingPresentationEnabled;
        internal bool SyrupBottleDischargeEffects;
        internal const string SyrupStreamKey = "syrupBottleStream";
        const float SwordShelfScale = .72f;

        bool ChapterThreeBody(List<DrawSprite> list, Piece piece, BoardStep step, float age, float time)
        {
            string family=piece.family;
            if (family!="coil" && family!="launcher" && family!="sculpture" && family!="locker") return false;
            var hit=ActiveDamage(step,piece.id,age);
            float since=hit==null ? -1 : age-hit.time;
            int hp=hit==null ? piece.hp : since<.055f ? hit.beforeHP : hit.afterHP;
            bool firing=hit!=null && hit.afterHP==0 && family=="launcher";
            bool unveiled=hit!=null && hit.afterHP==0 && family=="sculpture";
            bool timedVolley = firing && StrongObstacleFeedback;
            float retireAt = .39f;
            if (timedVolley && step.emissions != null)
                foreach (var emission in step.emissions)
                    if (emission.payload == ChapterPayload.Pod && emission.sourceId == piece.id)
                        retireAt = Mathf.Max(retireAt, emission.launch - hit.time + .11f);
            if(firing && since>=retireAt || unveiled && since>=.17f)return true;
            hp=Mathf.Max(1,hp);
            float x=piece.x+(family=="launcher"?.5f:0), y=piece.y+(family=="launcher"?.5f:0);
            float kick=since<0 ? 0 : Mathf.Sin(Mathf.Clamp01(since/.23f)*2*Mathf.PI)*(1-Mathf.Clamp01(since/.23f));
            string art=family=="sculpture"?"sculpture_"+hp:family;
            var body=Draw(list,"body",art,time,x,y+.035f*kick,10);
            body.masked=true; body.pieceId=piece.id;
            body.sx=1+.09f*kick; body.sy=1-.10f*kick;
            body.angle=(family=="sculpture"?-7:3)*kick;
            if(firing)body.alpha=1-Ease((since-retireAt+.10f)/.10f);
            if(family=="locker")LockerDoor(list,x,y,since);
            if (family == "coil")
            {
                CoilCharge(list, piece, step, hit, age, body);
                return true;
            }
            if(family=="locker" && piece.color==1 && since<0)
            {
                var shine=Draw(list,"body","collectionGlint",time,x+.12f,y+.15f,12,.40f);
                shine.alpha=.65f+.3f*Mathf.Sin(4*time); shine.masked=true;
            }
            if (family == "launcher")
            {
                for (int i = 0; i < 5 - hp; i++)
                {
                    float untilLaunch = firing ? .09f + .085f * i - since : 0;
                    if (timedVolley)
                    {
                        untilLaunch = retireAt - since;
                        if (step.emissions != null)
                            foreach (var emission in step.emissions)
                                if (emission.payload == ChapterPayload.Pod && emission.sourceId == piece.id && emission.socket == i)
                                {
                                    untilLaunch = emission.launch - age;
                                    break;
                                }
                    }
                    if (!firing || untilLaunch > 0)
                    {
                        // Preload within the socket, then hand the same cap to the flight at its launch event.
                        float tension = timedVolley ? .07f * Ease(1 - untilLaunch / .10f) : 0;
                        PodHead(list, new Vector2(x, y) + PodSocket(i), i, .48f - tension, 12, sourceId: piece.id,
                            opacity: timedVolley ? body.alpha : 1);
                    }
                }
            }
            return true;
        }

        bool ReferenceObstacleBody(List<DrawSprite> list, Piece piece, BoardStep step, float age, float time)
        {
            if(ChapterThreeBody(list,piece,step,age,time))return true;
            if (piece.family != "swordrack" && piece.family != "camera" && piece.family != "syrupbottle" && piece.family != "referencevault") return false;
            var hit = ActiveDamage(step, piece.id, age);
            float since = hit == null ? -1 : age - hit.time;
            int hp = piece.hp;
            if (hit != null)
            {
                if (piece.family == "swordrack") hp = age >= hit.time + SwordRackSlots.ReleaseDelay ? hit.afterHP : hit.beforeHP;
                else if (since >= .10f) hp = hit.afterHP;
                else if (piece.family == "camera" || piece.family == "syrupbottle") hp = hit.beforeHP;
            }
            if (hit != null && hit.afterHP == 0 && since >= .24f) return true;
            int durability = hp;
            hp = Math.Max(1, hp);
            float bump = since >= 0 && since < .24f ? .03f * Mathf.Sin(Mathf.PI * since / .24f) : 0;
            if(piece.family == "referencevault")
            {
                DrawReferenceVault(list, piece, time, bump);
                return true;
            }
            float x = piece.x + (piece.family == "syrupbottle" && !piece.horizontal ? 0 : .5f);
            float y = piece.y + (piece.family == "syrupbottle" && piece.horizontal ? 0 : .5f);
            string key = piece.family == "swordrack" ? hp >= 11 ? "swordrack_closed" : "swordrack_open" : piece.family + "_" + hp;
            var body = Draw(list, "body", key, time, x, y, 10, 1 + bump);
            body.pieceId = piece.id;
            body.masked = true;
            if (piece.family == "camera" && CameraBindingPresentationEnabled && since >= 0 && since < .19f)
            {
                float rebound = Mathf.Sin(since / .19f * 2 * Mathf.PI) * (1 - since / .19f);
                body.sx += .095f * rebound;
                body.sy -= .082f * rebound;
            }
            if (piece.family == "syrupbottle" && piece.horizontal) body.angle = -90;
            if (piece.family == "syrupbottle" && SyrupBottleDamageEffects)
                DrawSyrupDurability(list, piece, body, durability, time);
            if (piece.family == "swordrack" && hp <= 10)
                for (int index = 0; index < durability; index++)
                {
                    var sword = Draw(list, "body", "sword_1", time,
                        piece.x + SwordRackSlots.OffsetX(index), piece.y + SwordRackSlots.OffsetY(index), 11, SwordShelfScale);
                    sword.pieceId = piece.id;
                    sword.masked = true;
                }
            return true;
        }

        static void CameraImpact(List<DrawSprite> list, Damage hit, float since)
        {
            bool broken = hit.afterHP == 0;
            float duration = broken ? .49f : .31f;
            if (since >= duration) return;

            float x = hit.x + .5f;
            float y = hit.y + .5f;
            float progress = since / duration;
            float fade = 1 - Ease((progress - .20f) / .80f);
            float reach = broken ? 1.07f : .66f;

            if (since < .23f)
            {
                float spread = Ease(since / .23f);
                var rim = Draw(list, "primitive", CameraBindingHaloKey, since, x, y, 23, .65f + reach * spread);
                rim.masked = true;
                rim.pieceId = hit.id;
                rim.red = .62f;
                rim.green = .86f;
                rim.blue = .95f;
                rim.alpha = (broken ? .90f : .65f) * (1 - spread);
                var spark = Draw(list, "body", "collectionGlint", since, x, y, 24, .35f + .37f * spread);
                spark.masked = true;
                spark.red = .54f;
                spark.green = .89f;
                spark.alpha = .75f * (1 - spread);
            }

            int count = broken ? 10 : 5;
            for (int i = 0; i < count; i++)
            {
                bool brass = i % 3 == 0;
                float direction = i * 2.39996f + hit.beforeHP * .43f;
                float travel = .21f + reach * Ease(progress) * (.57f + (i % 4) * .10f);
                float scatterX = x + Mathf.Cos(direction) * travel;
                float scatterY = y + Mathf.Sin(direction) * travel * .57f + .42f * progress * (1 - progress);
                string key = brass ? CameraBindingFittingKey : "soilCrumb443";
                float size = (brass ? .19f : .12f) * (.8f + (i % 3) * .17f);
                var chip = Draw(list, "primitive", key, since, scatterX, scatterY, 25, size);
                chip.masked = true;
                chip.pieceId = hit.id;
                chip.angle = direction * Mathf.Rad2Deg + since * (i % 2 == 0 ? 680 : -570);
                chip.sx *= brass ? 1 : 1.32f;
                chip.sy *= brass ? 1 : .52f;
                chip.red = brass ? 1 : .37f + .09f * (i % 3);
                chip.green = brass ? .94f : .80f + .068f * (i % 3);
                chip.blue = brass ? .73f : 1;
                chip.alpha = Mathf.Clamp01(since / .024f) * fade;
            }
        }

        void SyrupBottleImpact(List<DrawSprite> list, Damage hit, float since, BoardStep step)
        {
            bool shatter = SyrupBottleDamageEffects && hit.afterHP == 0;
            if (since >= (shatter ? .66f : .52f)) return;

            var bottle = Array.Find(step.before.pieces, piece => piece.id == hit.id);
            if (bottle == null) return;
            float x = hit.x + (bottle.horizontal ? .5f : 0);
            float y = hit.y + (bottle.horizontal ? 0 : .5f);
            if (since < .23f)
            {
                float spread = Ease(since / .23f);
                var flash = Draw(list, "body", "collectionGlint", since, x, y, 24, .46f + .19f * spread);
                TintSyrupEffect(flash, hit.id, .99f, .82f, .44f, .76f * (1 - spread));
            }
            if (hit.afterHP != 0) return;

            float corkStart = shatter ? .06f : .08f;
            float corkEnd = shatter ? .51f : .41f;
            if (since >= corkStart && since < corkEnd)
            {
                float progress = (since - corkStart) / (shatter ? .45f : .33f);
                float travel = Ease(progress);
                float reach = shatter ? 1.35f : 1f;
                float arc = Mathf.Sin(progress * Mathf.PI);
                float corkX = x + (bottle.horizontal ? .72f + .72f * reach * travel : .45f * reach * travel);
                float corkY = y + (bottle.horizontal ? .38f * reach * arc : .72f + .50f * travel + (shatter ? .38f * arc : 0));
                var cork = Draw(list, "primitive", "soilCrumb443", since, corkX, corkY, 29, (shatter ? .38f : .30f) - .07f * travel);
                cork.angle = (bottle.horizontal ? -90 : 0) + (shatter ? 465 : 285) * progress;
                TintSyrupEffect(cork, hit.id, .76f, .45f, .22f, 1 - Ease((progress - .55f) / .45f));
            }
            if (shatter) SyrupBottleShatter(list, hit.id, since, x, y, bottle.horizontal);

            float phaseAge = hit.time + since;
            string discharge = $"bottle_axis/{hit.id}";
            foreach (var contact in step.obstacleContacts)
            {
                if (contact.activation != discharge) continue;
                float wetAge = phaseAge - contact.time;
                if (wetAge < 0 || wetAge >= .28f) continue;
                float spread = Ease(wetAge / .28f);
                float opacity = (1 - spread) * Mathf.Lerp(.64f, 1f, Ease(wetAge / .035f));
                var stream = Draw(list, "primitive", SyrupStreamKey, wetAge, contact.x, contact.y, 26);
                stream.sx = 1f;
                stream.sy = (shatter ? .22f : .14f) + .17f * spread;
                stream.angle = bottle.horizontal ? 0 : 90;
                TintSyrupEffect(stream, hit.id, .15f, .68f, .79f, .77f * opacity);
                var surface = Draw(list, "primitive", SyrupStreamKey, wetAge, contact.x, contact.y, 27);
                surface.sx = stream.sx;
                surface.sy = (shatter ? .074f : .047f) + .05f * spread;
                surface.angle = stream.angle;
                TintSyrupEffect(surface, hit.id, .58f, .92f, .96f, .88f * opacity);
            }
        }

        static void SyrupBottleShatter(List<DrawSprite> list, int id, float since, float x, float y, bool horizontal)
        {
            const float start = .085f, duration = .54f;
            float age = since - start;
            if (age < 0 || age >= duration) return;
            float phase = age / duration;
            float scatter = 1 - (1 - phase) * (1 - phase);
            float fade = Mathf.Clamp01(age / .035f) * (1 - Ease((phase - .42f) / .58f));
            float axis = horizontal ? 0 : Mathf.PI * .5f;

            if (age < .34f)
            {
                float pulse = Ease(age / .34f);
                var ripple = Draw(list, "primitive", CameraBindingHaloKey, age, x, y, 30, .57f + pulse * 1.73f);
                ripple.angle = horizontal ? 0 : 90;
                ripple.sy *= .68f;
                TintSyrupEffect(ripple, id, .27f, .91f, 1f, .92f * (1 - pulse));
                var glint = Draw(list, "body", "collectionGlint", age, x, y + .10f, 30, .54f + pulse * .64f);
                TintSyrupEffect(glint, id, .75f, .98f, 1f, .80f * (1 - pulse));
            }

            for (int i = 0; i < 12; i++)
            {
                bool brass = i % 3 == 0;
                float direction = axis + i * 2.39996f;
                float reach = .19f + (.71f + .13f * (i % 4)) * scatter;
                float chipX = x + Mathf.Cos(direction) * reach;
                float chipY = y + Mathf.Sin(direction) * reach * .72f + .49f * phase - .91f * phase * phase;
                var chip = Draw(list, "primitive", brass ? CameraBindingFittingKey : "soilCrumb443", age, chipX, chipY, 31,
                    (brass ? .24f : .18f) * (.8f + .13f * (i % 3)));
                chip.angle = direction * Mathf.Rad2Deg + age * (i % 2 == 0 ? 630 : -520);
                if (!brass) { chip.sx *= 1.28f; chip.sy *= .44f; }
                TintSyrupEffect(chip, id, brass ? 1 : .32f + .10f * (i % 3), brass ? .88f : .87f, brass ? .61f : 1, fade);
            }

            for (int i = 0; i < 5; i++)
            {
                float side = i - 2;
                float along = .23f + (.51f + i * .105f) * scatter;
                float dropX = x + (horizontal ? along : side * .25f * scatter);
                float dropY = y + (horizontal ? side * .12f * scatter : along * .6f) + .48f * phase - .63f * phase * phase;
                var bead = Draw(list, "body", TileKeys[5], age, dropX, dropY, 32, .16f - .05f * phase);
                bead.angle = -side * 14 - (horizontal ? 70 : 0);
                TintSyrupEffect(bead, id, .60f, .95f, 1f, .84f * fade);
            }
        }

        static void TintSyrupEffect(DrawSprite sprite, int id, float red, float green, float blue, float alpha)
        {
            sprite.masked = true;
            sprite.pieceId = id;
            sprite.red = red;
            sprite.green = green;
            sprite.blue = blue;
            sprite.alpha = alpha;
        }
    }
}
