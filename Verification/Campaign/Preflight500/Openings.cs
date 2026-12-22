using HeartOfTheRain.M46;
using System.Text.Json;
using System.Text.Json.Serialization;
var root=args[0];
var output=args[1];
Directory.CreateDirectory(output);
var fmt=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true,NumberHandling=JsonNumberHandling.AllowReadingFromString};
for(int n=1;n<=500;n++){
 var path=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:00}_L{n:000}.json");
 var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(path),fmt);
 var b=new BoardModel(level);
 b.ValidateCampaignOpening();
 var s=b.Snapshot();
 if(b.Status!="Playing"||b.Moves!=level.movesProposal || b.Turn!=0||s.pieces.Any(p=>p.family=="gem"&&p.color!=1&&p.color!=2&&p.color!=4&&p.color!=5))throw new InvalidDataException("Opening "+n);
 File.WriteAllText(Path.Combine(output,$"Level{n}.json"),JsonSerializer.Serialize(s,fmt));
}
Console.WriteLine("500 opening states checked and saved.");
