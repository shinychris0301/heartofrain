#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class FreeAtlasReview
    {
        [Serializable] sealed class Failure { public int seed,mask;public string reason; }
        [Serializable] sealed class Report { public string unity;public int tested,failed,startingPowerCases;public List<Failure> examples=new List<Failure>(); }
        public static void Run()
        {
            string root=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L029.json")));
            var report=new Report{unity=Application.unityVersion};
            void Check(int seed,int mask)
            {
                var model=new BoardModel(level,(uint)seed);
                var kinds=new[]{4,21,7,16}.Where((_,i)=>(mask&(1<<i))!=0).ToArray();
                if(!model.TryPlaceStartingPowers(kinds,out var error))throw new InvalidDataException(error);
                var before=model.Pieces.Values.ToDictionary(p=>p.id,p=>p.Copy());
                var result=model.UseFreeOpeningAtlas();
                report.tested++;
                bool unchanged=model.Pieces.Count==before.Count && model.Pieces.Values.All(p=>before.TryGetValue(p.id,out var v) &&
                    p.family==v.family && p.power==v.power && p.color==v.color && p.hp==v.hp && (v.Swappable || p.x==v.x && p.y==v.y));
                int moved=model.Pieces.Values.Count(p=>before[p.id].x!=p.x || before[p.id].y!=p.y);
                if(!result.accepted || model.OpeningAtlasPending || model.Turn!=0 || model.Moves!=level.movesProposal ||
                   !unchanged || moved<before.Values.Count(p=>p.Swappable)/2 || model.LegalSwaps().Count==0 ||
                   !model.Pieces.Values.Where(p=>p.family=="gem").All(p=>p.color==1||p.color==2||p.color==4||p.color==5) ||
                   BoardModel.FromCheckpoint(level,model.Checkpoint()).OpeningAtlasPending)
                {
                    report.failed++;
                    if(report.examples.Count<16)report.examples.Add(new Failure{seed=seed,mask=mask,reason=result.reason});
                }
                model.Validate();
            }
            for(int seed=1;seed<=256;seed++)Check(seed,0);
            for(int mask=0;mask<16;mask++)
            {
                Check(14,mask);Check(level.tileSeed,mask);report.startingPowerCases+=2;
            }
            File.WriteAllText(Path.Combine(output,"AtlasSeeds.json"),JsonUtility.ToJson(report,true));
            EditorApplication.Exit(report.failed==0?0:1);
        }
    }
}
#endif
