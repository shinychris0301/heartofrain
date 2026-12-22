using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        const string CameraBindingFamily = "cameraBinding";
        const int CameraUnmarked = 0, CameraCaged = 1, CameraAimed = 2;

        bool CameraBindingEnabled => Level.cameraBindingVersion == 1;

        // These are the three observed first-encounter inputs. Only suggest an
        // action while the current terrain and powers can still demonstrate it.
        public Cell[] CameraLessonHint()
        {
            if(!CameraBindingEnabled||Level.globalLevel!=70||Turn>2)return null;
            var bomb=At(3,7);
            if(Turn==1&&(bomb==null||bomb.power!=21||!bomb.CameraTargeted))return null;
            if(Turn==2)
            {
                var seeker=At(4,7);
                return bomb!=null&&bomb.power==21&&bomb.CameraBound&&seeker!=null&&seeker.power==11&&seeker.CameraTargeted
                    ?new[]{new Cell(seeker.x,seeker.y)}:null;
            }
            var first=Turn==0?new Cell(2,7):new Cell(4,9);
            var second=Turn==0?new Cell(3,7):new Cell(4,8);
            var a=At(first.x,first.y);
            var b=At(second.x,second.y);
            if(a?.family!="gem"||b?.family!="gem")return null;
            Exchange(a,b);
            try
            {
                int wanted=Turn==0?21:11;
                return Matches(new HashSet<int>{a.id,b.id}).Any(match=>CreatedKind(match)==wanted)?new[]{first,second}:null;
            }
            finally { Exchange(a,b); }
        }

        void AdvanceCameraBinding(TurnResult result)
        {
            if (!CameraBindingEnabled) return;
            BoardStep step = null;
            // Stable owner order resolves two Cameras competing for the same power.
            foreach (var camera in Pieces.Values.Where(piece => piece.family == "camera" && piece.IsAnchor && !UnderBlueprint(piece)).OrderBy(piece => piece.id))
            {
                var aimed = Pieces.Values.SingleOrDefault(piece => piece.CameraTargeted && piece.CameraBindingOwnerId == camera.id);
                var next = FindCameraTarget(camera, result);
                if (aimed == null && next == null) continue;

                if (step == null) step = Start(CameraBindingFamily, .58f, "Camera targets power-ups");
                string activation = $"camera_bind/{camera.id}";
                if (aimed != null)
                {
                    aimed.ownerId = camera.id;
                    RecordCameraBinding(aimed, step, .12f, activation, CameraAimed, CameraCaged);
                }
                if (next != null)
                {
                    next.ownerId = -camera.id;
                    RecordCameraBinding(next, step, .34f, activation, CameraUnmarked, CameraAimed);
                }
            }
            if (step != null) Finish(step, result);
        }

        Piece FindCameraTarget(Piece camera, TurnResult result)
        {
            var candidates = Pieces.Values.Where(IsUnmarkedPower)
                .OrderBy(piece => DistanceFromCamera(camera, piece)).ThenBy(piece => piece.y).ThenBy(piece => piece.x).ThenBy(piece => piece.id)
                .ToArray();
            if (candidates.Length < 2 || result.steps.Count == 0) return candidates.FirstOrDefault();

            // Scan the turn in order, keeping only powers that survived settlement.
            // A later cascade birth cannot replace an already eligible choice.
            Piece InSnapshot(BoardSnapshot snapshot) => candidates.FirstOrDefault(candidate =>
                snapshot.pieces.Any(piece => piece.id == candidate.id && IsUnmarkedPower(piece)));

            var target = InSnapshot(result.steps[0].before);
            if (target != null) return target;
            foreach (var phase in result.steps)
            {
                target = InSnapshot(phase.after);
                if (target != null) return target;
            }
            return candidates[0];
        }

        static bool IsUnmarkedPower(Piece piece) => piece.family == "power" && piece.ownerId == 0;

        static int DistanceFromCamera(Piece camera, Piece target)
        {
            int left = camera.reverse ? camera.x - 1 : camera.x;
            int bottom = camera.reverse && !camera.horizontal ? camera.y - 1 : camera.y;
            return Math.Max(0, Math.Max(left - target.x, target.x - left - 1)) +
                   Math.Max(0, Math.Max(bottom - target.y, target.y - bottom - 1));
        }

        void ReleaseCameraPower(Piece piece, BoardStep step, float time, string activation)
        {
            int before = piece.CameraBound ? CameraCaged : CameraAimed;
            // Breaking the cage consumes this exact contact, even if a blast
            // lists the tile again. A warning alone never stops a power hit.
            if (before == CameraCaged && !acceptedDamage.Add(activation + "/" + piece.id)) return;
            piece.ownerId = 0;
            RecordCameraBinding(piece, step, time, activation, before, CameraUnmarked);
        }

        static void RecordCameraBinding(Piece piece, BoardStep step, float time, string activation, int before, int after)
        {
            step.damage.Add(new Damage
            {
                id = piece.id, x = piece.x, y = piece.y, family = CameraBindingFamily,
                beforeHP = piece.hp, afterHP = piece.hp, beforeCoverHP = before, afterCoverHP = after,
                time = time, activation = activation
            });
        }
    }
}
