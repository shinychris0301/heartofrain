using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.M46 {
    public sealed partial class BoardModel {
        // Uses the production matcher, including 2x2 Seeker creation patterns.
        public void ValidateCampaignOpening() {
            Validate();
            if (Moves <= 0) throw new InvalidOperationException("Opening move budget must be positive.");
            // Authored covered-floor cells may start vacant so that clearing a
            // blocker opens their refill route. Every other active cell must
            // already contain a piece.
            if (OpeningRamPending && (Level.globalLevel != 17 || Level.columns != 9 || Level.rows != 10 ||
                Active.Count != 90 || Active.Count(key => !Pieces.ContainsKey(key)) != 18 ||
                Enumerable.Range(0,9).Any(x => At(x,Level.freeOpeningRamRow)?.family != "crate")))
                throw new InvalidOperationException("Level 17 opening Ram geometry differs.");
            if (OpeningAxePending) {
                bool level22=Level.globalLevel==22&&Level.columns==9&&Level.rows==11&&Active.Count==89&&
                    Level.obstacles.Count(o=>o.family=="crate")==53&&
                    Level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==4&&
                    Enumerable.Range(0,Level.rows).Count(y=>Inside(Level.freeOpeningAxeColumn,y)&&
                        At(Level.freeOpeningAxeColumn,y)?.family=="crate")==9;
                bool level23=Level.globalLevel==23&&Level.columns==9&&Level.rows==10&&Active.Count==82&&
                    Level.obstacles.Count(o=>o.family=="violet")==40&&
                    Level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==6&&
                    CoveredFloor.Count==8&&
                    Enumerable.Range(0,Level.rows).Count(y=>Inside(Level.freeOpeningAxeColumn,y)&&
                        At(Level.freeOpeningAxeColumn,y)?.family=="violet")==10;
                if(!level22&&!level23)throw new InvalidOperationException("Opening Axe geometry differs.");
            }
            var vacant = new HashSet<int>((Level.openingVacancies ?? Array.Empty<Cell>()).Select(c=>Key(c.x,c.y)));
            if (vacant.Any(key => !Level.UsesChapterFourObstacles || !Active.Contains(key) || Pieces.ContainsKey(key)) ||
                Active.Any(key => !Pieces.ContainsKey(key) && !CoveredFloor.Contains(key) && !vacant.Contains(key) && !CanClearSnow(key%Level.columns,key/Level.columns) && !OpeningRamPending && !OpeningAxePending && !Level.soilStartsBare))
                throw new InvalidOperationException("Opening contains an unfilled uncovered cell.");
            if(Level.soilStartsBare&&Level.chapterTwoReferenceVersion!=1&&(Level.globalLevel!=32||Level.columns!=9||Level.rows!=9||
                Active.Count!=81||Active.Count(key=>!Pieces.ContainsKey(key))!=36||
                Active.Any(key=>!Pieces.ContainsKey(key)&&CoveredFloor.Contains(key))))
                throw new InvalidOperationException("Level 32 bare Soil geometry differs.");
            // Introductory encounters may isolate a single obstacle family.
            bool safeCoinEncounter=Level.globalLevel==10&&Goals.Count==1&&Goals.ContainsKey("coin")&&
                Level.obstacles!=null&&Level.obstacles.Count(o=>o.family=="safe")==1;
            bool emeraldEncounter=Level.globalLevel==11&&Goals.Count==1&&Goals.ContainsKey("emerald")&&
                Level.obstacles!=null&&Level.obstacles.Count(o=>o.family=="emerald")==5;
            bool ghostEncounter=Level.globalLevel==16&&Goals.Count==1&&Goals.ContainsKey("ghost")&&
                Level.obstacles!=null&&Level.obstacles.Count(o=>o.family=="ghostbox")==23;
            bool cabinetEncounter=(Level.globalLevel==21&&Level.obstacles!=null&&Level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==4||
                Level.globalLevel==29&&Level.obstacles!=null&&Level.obstacles.Count(o=>o.family=="cabinet"&&o.hp==5)==16)&&
                Goals.Count==1&&Goals.ContainsKey("rainlight");
            bool soilEncounter=Level.globalLevel==31&&Level.soilMode&&Goals.Count==1&&
                Goals.ContainsKey("floor")&&Goals["floor"]==45;
            bool eggEncounter=Level.globalLevel==41&&Goals.Count==1&&Goals.ContainsKey("egg")&&Goals["egg"]==63&&
                Level.obstacles!=null&&Level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==63;
            bool reservoirEncounter=Level.IsChapterFive&&Level.globalLevel==201&&Goals.Count==1&&Goals.ContainsKey("riverfish")&&
                Level.obstacles.Length>0&&Level.obstacles.All(o=>o.family=="springreservoir");
            int minimumTargets=Level.chapterTwoReferenceVersion==1||Level.globalLevel>=1&&Level.globalLevel<=7||safeCoinEncounter||emeraldEncounter||ghostEncounter||cabinetEncounter||soilEncounter||eggEncounter||reservoirEncounter?1:2;
            bool hasPetalSource = DynamicPetalGoal && HasBlossomReel(Pieces.Values);
            if (Goals.Count < minimumTargets || Goals.Count > (Level.chapterTwoReferenceVersion == 1 ? 5 : 4) ||
                Goals.Any(g => g.Value < 0 || g.Value == 0 && !Level.IsRewardRound && !(hasPetalSource && g.Key == "petal")))
                throw new InvalidOperationException("Chapter 1 target count is outside its level band.");
            bool vaultNeedsVolts = Level.UsesChapterFourReferenceRules && VoltDemand() > 0;
            if (!Level.IsRewardRound && Pieces.Values.Where(p => p.IsAnchor && p.family != "gem" && p.family != "power" && p.family != "blueprint").Any(p => !Goals.ContainsKey(GoalFamily(p)) && !(vaultNeedsVolts && p.family=="coil") && !(hasPetalSource && p.family == "blossomreel") && !(Level.UsesChapterThreeObstacles && p.family=="syrupbottle" && Goals.ContainsKey("floor"))))
                throw new InvalidOperationException("Obstacle family is missing from the targets.");
            if (Level.activeColors == null || Level.activeColors.Length == 0 || Level.activeColors.Distinct().Count() != Level.activeColors.Length || Level.activeColors.Any(c => c < 0 || c > 5))
                throw new InvalidOperationException("Invalid active color palette.");
            if(Level.tilePaletteVersion==1&&(Level.activeColors.Length!=4||Level.activeColors.Any(c=>!RegularTiles402.Contains(c))))throw new InvalidOperationException("Gameplay requires the approved four tile types.");
            if (Pieces.Values.Any(p => p.family == "gem" && !Level.activeColors.Contains(p.color)))
                throw new InvalidOperationException("Opening gem is outside the level palette.");
            if (Matches(null).Count != 0) throw new InvalidOperationException("Opening contains a matching line or square.");
            if (!OpeningRamPending && !OpeningAxePending && LegalSwaps().Count == 0 && !Pieces.Values.Any(p => p.family == "power"))
                throw new InvalidOperationException("Opening has no legal action.");
        }
    }
}

namespace HeartOfTheRain.M48 {
    [Serializable] public sealed class CampaignLevelCheck {
        public int level,columns,rows,activeCells,targetTypes,legalSwaps;
        public string status="PASS",error="";
    }
    [Serializable] public sealed class CampaignReplayCheck {
        public int level,seed,actions,verifiedActions;
        public string status="PASS",error="",finalStatus="";
    }
    [Serializable] public sealed class CampaignValidationReport {
        public string status="PASS_CAMPAIGN_LOGIC",scope="Level definitions and replay logic only; no rendered playback or human difficulty approval.";
        public List<string> errors=new List<string>();
        public List<CampaignLevelCheck> levels=new List<CampaignLevelCheck>();
        public List<CampaignReplayCheck> replays=new List<CampaignReplayCheck>();
    }
    public static class CampaignValidation {
        public static readonly int[] RequiredReplays={21,28,36,49,50};
        public static void ValidateReplayContract(CampaignReplay run,LevelData level) {
            if (run==null || level==null || run.level!=level.globalLevel) throw new InvalidOperationException("Replay level does not match its definition.");
            if (run.seed<=0 || run.budget<=0 || run.budget!=level.movesProposal) throw new InvalidOperationException("Replay seed or move budget is invalid.");
            if (run.expectedStatus!="Won" || run.actions==null || run.actions.Length==0 || run.actions.Length>run.budget)
                throw new InvalidOperationException("Replay must contain a complete clear within its move budget.");
            string previous=null;
            foreach(var move in run.actions) {
                if(move==null || (move.kind!="tap" && move.kind!="swap")) throw new InvalidOperationException("Unsupported or missing replay action.");
                if(!Hash(move.before)||!Hash(move.after)) throw new InvalidOperationException("Invalid replay fingerprint.");
                if(previous!=null&&previous!=move.before) throw new InvalidOperationException("Replay fingerprint chain is broken.");
                if(!InBounds(level,move.ax,move.ay) || (move.kind=="swap" && (!InBounds(level,move.bx,move.by)||Math.Abs(move.ax-move.bx)+Math.Abs(move.ay-move.by)!=1)))
                    throw new InvalidOperationException("Replay coordinates are invalid.");
                previous=move.after;
            }
        }
        static bool Hash(string value)=>value!=null&&value.Length==16&&value.All(c=>c>='0'&&c<='9'||c>='a'&&c<='f');
        static bool InBounds(LevelData level,int x,int y)=>x>=0&&y>=0&&x<level.columns&&y<level.rows;
        public static CampaignValidationReport Run(LevelData[] levels,CampaignReplaySet set) {
            var report=new CampaignValidationReport();
            if(levels==null||levels.Length!=50) report.errors.Add("Expected exactly 50 ordered level definitions.");
            foreach(var level in levels??new LevelData[0]) {
                var row=new CampaignLevelCheck{level=level==null?0:level.globalLevel};report.levels.Add(row);
                try {
                    if(level==null||level.globalLevel!=report.levels.Count||level.id!="C01_L"+level.globalLevel.ToString("000")) throw new InvalidOperationException("Level identity or order differs.");
                    var board=new BoardModel(level);board.ValidateCampaignOpening();
                    row.columns=level.columns;row.rows=level.rows;row.activeCells=board.Active.Count;row.targetTypes=board.Goals.Count;row.legalSwaps=board.LegalSwaps().Count;
                } catch(Exception ex) {row.status="FAIL";row.error=ex.Message;report.errors.Add("Level "+row.level+": "+ex.Message);}
            }
            var runs=set==null?null:set.runs;
            if(runs==null || runs.Length!=RequiredReplays.Length || !runs.Where(r=>r!=null).Select(r=>r.level).OrderBy(n=>n).SequenceEqual(RequiredReplays))
                report.errors.Add("Expected exactly one replay each for levels 21, 28, 36, 49 and 50.");
            foreach(var run in runs??new CampaignReplay[0]) {
                var row=new CampaignReplayCheck{level=run==null?0:run.level};report.replays.Add(row);
                try {
                    var level=levels==null?null:levels.FirstOrDefault(l=>l!=null&&l.globalLevel==row.level);ValidateReplayContract(run,level);
                    row.seed=run.seed;row.actions=run.actions.Length;var board=new BoardModel(level,(uint)run.seed);
                    foreach(var move in run.actions) {
                        var before=board.Moves;TurnResult result;string error;
                        if(!CampaignReplayRules.Apply(board,move,out result,out error)) throw new InvalidOperationException(error);
                        board.Validate();if(board.Moves!=before-1) throw new InvalidOperationException("Replay move charge differs.");
                        row.verifiedActions++;
                    }
                    row.finalStatus=board.Status;
                    if(board.Status!=run.expectedStatus||!level.IsRewardRound&&board.Goals.Any(g=>g.Value!=0)) throw new InvalidOperationException("Replay did not finish with all targets cleared.");
                } catch(Exception ex) {row.status="FAIL";row.error=ex.Message;report.errors.Add("Replay "+row.level+": "+ex.Message);}
            }
            if(report.errors.Count>0)report.status="FAIL_CAMPAIGN_LOGIC";
            return report;
        }
    }
}
