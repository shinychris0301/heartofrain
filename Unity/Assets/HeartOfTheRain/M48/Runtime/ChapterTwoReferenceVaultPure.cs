using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    [Serializable] public sealed class ReferenceVaultPhase
    {
        public int color, count;
    }

    [Serializable] public sealed class ReferenceVaultDefinition
    {
        public int x, y, width, height;
        public ReferenceVaultPhase[] phases;
        public ObstacleCell[] payload;
    }

    public sealed partial class BoardModel
    {
        static bool UnsupportedReferenceVaultPayload(ObstacleCell piece) => piece.horizontal || piece.reverse ||
            piece.safeWidth != 0 || piece.safeCoinCount != 0 || piece.safeRevealEmeralds ||
            piece.family == "coin" && piece.hp != 1 || piece.family == "millcart" && piece.hp != 1;

        ReferenceVaultDefinition RequireReferenceVaultDefinition(int x, int y)
        {
            var definition = Level.VaultAt(x,y);
            if (Level.chapterTwoReferenceVersion != 1 || definition == null ||
                definition.width < 1 || definition.height < 1 ||
                definition.phases == null || definition.phases.Length < 1 ||
                definition.phases.Any(phase => phase == null || phase.count < 1 || phase.count > 999 ||
                    !(Level.activeColors ?? Array.Empty<int>()).Contains(phase.color)) ||
                definition.phases.Select(phase => phase.color).Distinct().Count() != definition.phases.Length ||
                definition.payload == null || !ValidVaultPayload(definition) ||
                Level.obstacles.Count(piece => piece.family=="referencevault" && piece.x==x && piece.y==y)!=1)
                throw new ArgumentException("Invalid Reference Vault footprint, color phases or payload");
            return definition;
        }

        bool ValidVaultPayload(ReferenceVaultDefinition definition)
        {
            var covered = new HashSet<int>();
            foreach (var piece in definition.payload)
            {
                if (piece == null || piece.hp < 1 || UnsupportedReferenceVaultPayload(piece)) return false;
                bool chapterThreeSource = Level.IsChapterThree && (piece.family=="coil" || piece.family=="syrupbottle");
                if (!chapterThreeSource && (piece.family!="coin" && piece.family!="crate" && piece.family!="millcart" ||
                    !Goals.ContainsKey(piece.family)) || piece.family=="millcart" && IsBottomOfActiveColumn(piece.x,piece.y)) return false;
                for (int offset=0; offset<(piece.family=="syrupbottle"?2:1); offset++)
                {
                    int y=piece.y+offset;
                    if (piece.x<definition.x || piece.x>=definition.x+definition.width || y<definition.y ||
                        y>=definition.y+definition.height || !Inside(piece.x,y) || !covered.Add(Key(piece.x,y))) return false;
                }
            }
            return covered.Count==definition.width*definition.height;
        }

        bool TryAddReferenceVaultObstacle(ObstacleCell obstacle)
        {
            if (obstacle.family != "referencevault") return false;
            var definition = RequireReferenceVaultDefinition(obstacle.x,obstacle.y);
            var first = definition.phases[0];
            if (obstacle.x != definition.x || obstacle.y != definition.y || obstacle.hp != first.count ||
                obstacle.color != first.color || obstacle.horizontal || obstacle.reverse ||
                obstacle.safeWidth != 0 || obstacle.safeCoinCount != 0 || obstacle.safeRevealEmeralds)
                throw new ArgumentException("Reference Vault opening differs from its authored first color phase");
            var root = new Piece { x = obstacle.x, y = obstacle.y, hp = obstacle.hp, color = obstacle.color, family = "referencevault" };
            Add(root); root.ownerId = root.id;
            for (int dy = 0; dy < definition.height; dy++)
                for (int dx = 0; dx < definition.width; dx++)
                    if (dx != 0 || dy != 0)
                        Add(new Piece { x = root.x + dx, y = root.y + dy, hp = root.hp, color = root.color, family = root.family, ownerId = root.id });
            return true;
        }

        void ValidateReferenceVaultState()
        {
            var roots = Pieces.Values.Where(piece => piece.family == "referencevault" && piece.IsAnchor).ToArray();
            bool authored = (Level.obstacles ?? Array.Empty<ObstacleCell>()).Any(piece => piece.family == "referencevault");
            // JsonUtility round-trips a null serializable object as an empty
            // definition. Presence is established by the authored obstacle.
            if (!authored)
            {
                if (Pieces.Values.Any(piece => piece.family == "referencevault"))
                    throw new InvalidOperationException("Reference Vault state has no authored obstacle");
                return;
            }
            foreach (var root in roots)
            {
                var definition = RequireReferenceVaultDefinition(root.x,root.y);
                var phase = definition.phases.FirstOrDefault(value => value.color == root.color);
                var members = Pieces.Values.Where(piece => piece.ownerId == root.id).ToArray();
                if (root.x != definition.x || root.y != definition.y || root.ownerId != root.id || phase == null ||
                    root.hp < 1 || root.hp > phase.count || members.Length != definition.width * definition.height ||
                    members.Any(piece => piece.ownerId != root.id || piece.hp != root.hp || piece.color != root.color ||
                        piece.x < root.x || piece.x >= root.x + definition.width || piece.y < root.y || piece.y >= root.y + definition.height))
                    throw new InvalidOperationException("Reference Vault footprint or color phase is invalid");
            }
        }

        void AddDeferredReferenceVaultGoalCounts(Dictionary<string, int> counts)
        {
            if (!Goals.ContainsKey("coin")) return;
            foreach (var root in Pieces.Values.Where(p=>p.family=="referencevault" && p.IsAnchor))
            {
                var definition = RequireReferenceVaultDefinition(root.x,root.y);
                foreach (var authored in definition.payload)
                {
                    var piece = new Piece { family = authored.family, hp = authored.hp };
                    string family = GoalFamily(piece);
                    counts.TryGetValue(family, out int count);
                    counts[family] = count + GoalUnits(piece);
                }
            }
        }

        bool CollectReferenceVaultColor(int color, BoardStep step, float time)
        {
            if (Level.chapterTwoReferenceVersion != 1 || Level.referenceVault == null || !Goals.ContainsKey("coin")) return false;
            var roots = Pieces.Values.Where(p=>p.family=="referencevault" && p.IsAnchor).ToArray();
            foreach (var root in roots)
                if(root.color==color) AdvanceReferenceVault(root,color,step,time);
            return roots.Length>0;
        }

        void AdvanceReferenceVault(Piece root,int color, BoardStep step,float time)
        {
            var definition = RequireReferenceVaultDefinition(root.x,root.y);
            int index = Array.FindIndex(definition.phases, phase => phase.color == root.color);
            if (index < 0) throw new InvalidOperationException("Unknown Reference Vault color phase");
            var members = Pieces.Values.Where(piece => piece.ownerId == root.id).ToArray();
            int before = root.hp;
            foreach (var member in members) member.hp--;
            var damage = new Damage { id = root.id, x = root.x, y = root.y, family = root.family,
                beforeHP = before, afterHP = before - 1, beforeColor = color, afterColor = color,
                time = time, activation = "collected_color_" + color };
            step.damage.Add(damage);
            if (before > 1) return;
            if (index + 1 < definition.phases.Length)
            {
                var next = definition.phases[index + 1];
                foreach (var member in members) { member.hp = next.count; member.color = next.color; }
                damage.afterHP = next.count; damage.afterColor = next.color;
                step.duration = Math.Max(step.duration, time + .35f);
                return;
            }

            foreach (var member in members) Pieces.Remove(Key(member.x, member.y));
            var retired = root.Copy(); retired.hp = 1;
            step.removed.Add(new Removed { piece = retired, time = time, cause = "safe_open" });
            int firstId = nextId;
            foreach (var payload in definition.payload) AddObstacle(payload);
            foreach (var created in Pieces.Values.Where(piece => piece.id >= firstId).OrderBy(piece => piece.id))
                step.created.Add(created.Copy());
            step.duration = Math.Max(step.duration, time + .6f);
            return;
        }
    }

}
