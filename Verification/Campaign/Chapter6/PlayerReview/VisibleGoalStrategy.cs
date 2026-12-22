#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using Gesture = HeartOfTheRain.Verification.ChapterFourPlayerProbe.Action;

namespace HeartOfTheRain.Verification
{
    // Scores one settled, visible board. Contains no executor, board copy or reference to refill state.
    public sealed class VisibleGoalStrategy
    {
        static readonly int[] dx = {1,-1,0,0}, dy = {0,0,1,-1};
        readonly BoardModel board;
        readonly Dictionary<int,Piece> anchors;
        readonly Piece[] powers, vaults;
        readonly int[] colorCounts = new int[7];
        readonly int width, height, style;
        readonly bool floorGoal, soil;
        readonly bool buildCombinations;

        VisibleGoalStrategy(BoardModel current,int playerStyle,bool buildCombinations)
        {
            board=current; style=playerStyle;
            this.buildCombinations=buildCombinations;
            width=board.Level.columns; height=board.Level.rows;
            anchors=board.Pieces.Values.Where(p=>p.IsAnchor).ToDictionary(p=>p.id);
            powers=anchors.Values.Where(p=>p.family=="power" && !p.CameraBound).ToArray();
            vaults=anchors.Values.Where(p=>p.family=="referencevault").ToArray();
            foreach(var p in board.Pieces.Values)
                if(p.IsMatchPiece && p.color>=0 && p.color<colorCounts.Length) colorCounts[p.color]++;
            floorGoal=Needed("floor"); soil=board.Level.soilMode;
        }

        public static Gesture Pick(BoardModel board,List<Gesture> moves,int style,System.Random tieBreaks,bool buildCombinations=false)
        {
            var view=new VisibleGoalStrategy(board,style,buildCombinations);
            Gesture choice=null;
            double best=double.NegativeInfinity;
            foreach(var move in moves)
            {
                var a=board.At(move.ax,move.ay); var b=board.At(move.bx,move.by);
                double score=(a.family=="power" || b.family=="power") ?
                    view.Power(move,a,b) : view.Match(move);
                score+=tieBreaks.NextDouble()*2.2;
                if(score>best) { best=score; choice=move; }
            }
            return choice;
        }

        bool Needed(string key) => board.Goals.TryGetValue(key,out int left) && left>0;
        int Key(int x,int y) => y*width+x;
        static int Owner(Piece p) => p.FootprintOwnerId==0?p.id:p.FootprintOwnerId;
        double GoalWeight(string key) => Needed(key) ? (style==2?7:5.5) : .6;
        double Layer(int k,bool carryFloor)
        {
            double value=board.Petals.Contains(k)?GoalWeight("petal"):0;
            if(floorGoal && (soil || carryFloor) && !board.CoveredFloor.Contains(k)) value+=3.8;
            return value;
        }

        double Target(Piece piece,bool blast,int color)
        {
            if(piece==null)return 0;
            var p=anchors[Owner(piece)];
            string goal=p.family;
            if(goal=="gem" || goal=="referencevault" || goal=="diamondcase")return 0;
            if(goal=="stormbell" || goal=="crownlion" && p.hp==2)return blast?GoalWeight(goal)+2.5:0;
            if(goal=="power")return p.CameraBound?4:blast?3:0;
            if(goal=="volt")return blast?GoalWeight("volt"):0;
            if(goal=="springreservoir" || goal=="fishcapsule")goal="riverfish";
            if(goal=="swordrack")goal="sword";
            if(goal=="ghostbox")goal="ghost";
            if(goal=="cabinet")
            {
                if(p.hp<5 && !blast && !Enumerable.Range(0,4).Any(i=>(p.color&(1<<i))!=0 &&
                    BoardModel.CabinetSlotColor(p.color,i)==color))return 0;
                goal="rainlight";
            }
            if(goal=="coil")goal="volt";
            if(goal=="blossomreel")goal=Needed("blossomreel")?"blossomreel":"petal";
            if(goal=="locker")goal="lockergem";
            if(goal=="syrupbottle")goal=Needed("syrupbottle")?"syrupbottle":"floor";
            if(goal=="spiketrap" || goal=="ironseal" || goal=="sculpture" || goal=="laser" || goal=="camera" || p.family=="locker")
                if(!blast)return 0;
            if(goal=="bloom" && p.hp==0)return 0;
            double value=GoalWeight(goal);
            if(p.family=="mummy" || p.family=="fishcapsule" || p.family=="riverfish" ||
               p.family=="springreservoir" || p.family=="frosttrellis" || p.family=="coil")
                value+=p.hp==1?2.6:p.hp==2?1.5:.6;
            // Clearing a violet or an egg provides visible working room even before the next tile is known.
            if(p.family=="violet" || p.family=="egg" || p.family=="crate") value+=1;
            return value;
        }

        double Match(Gesture move)
        {
            var cells=ChapterFourPlayerProbe.Matched(board,move);
            if(cells.Count==0)return 0;
            var contacts=new Dictionary<int,double>();
            bool carry=board.CoveredFloor.Contains(Key(move.ax,move.ay)) || board.CoveredFloor.Contains(Key(move.bx,move.by)) ||
                cells.Any(board.CoveredFloor.Contains);
            double progress=0;
            int maxLine=0; bool elbow=false,square=false;
            foreach(int k in cells)
            {
                int x=k%width,y=k/width;
                var gem=ChapterFourPlayerProbe.After(board,move,x,y);
                bool Same(int xx,int yy) => xx>=0 && xx<width && yy>=0 && yy<height &&
                    cells.Contains(Key(xx,yy)) && ChapterFourPlayerProbe.After(board,move,xx,yy)?.color==gem.color;
                int horizontal=1,vertical=1;
                for(int d=0;d<4;d++)
                {
                    for(int i=1;Same(x+i*dx[d],y+i*dy[d]);i++)
                        if(d<2)horizontal++;else vertical++;
                    var target=board.At(x+dx[d],y+dy[d]);
                    if(target==null)continue;
                    int root=Owner(target);
                    contacts.TryGetValue(root,out double former);
                    contacts[root]=Math.Max(former,Target(target,false,gem.color));
                }
                if(gem.family!="volt")
                {
                    maxLine=Math.Max(maxLine,Math.Max(horizontal,vertical));
                    elbow|=horizontal>=3 && vertical>=3;
                    square|=Same(x+1,y) && Same(x,y+1) && Same(x+1,y+1);
                }
                else progress+=GoalWeight("volt");
                progress+=Layer(k,carry)+vaults.Count(p=>p.color==gem.color)*3;
                // Removing visible support advances delivery pieces. A shorter fall is easier to finish.
                var above=board.At(x,y+1);
                if(above?.family=="millcart" || above?.family=="watchlantern")
                    progress+=5.5;
            }
            double creation=maxLine>=5?26:elbow?14:maxLine>=4?8:square?8.5:0;
            double alignment=0;
            if(buildCombinations && board.Moves>1 && powers.Length>=2)
            {
                // A match directly under a power removes visible support. Count only
                // the continuous matched cells immediately below it on this board.
                for(int i=0;i<powers.Length;i++)
                {
                    var a=powers[i];
                    int ay=a.y;
                    while(ay>0 && cells.Contains(Key(a.x,ay-1))) ay--;
                    for(int j=i+1;j<powers.Length;j++)
                    {
                        var b=powers[j];
                        if(Math.Abs(a.x-b.x)>1 || BoardModel.Combo(a.power,b.power)<0)continue;
                        int by=b.y;
                        while(by>0 && cells.Contains(Key(b.x,by-1))) by--;
                        if((ay!=a.y || by!=b.y) && Math.Abs(a.x-b.x)+Math.Abs(ay-by)==1)
                            alignment=38;
                    }
                }
            }
            if(creation>0)
            {
                int born=cells.Contains(Key(move.bx,move.by))?Key(move.bx,move.by):Key(move.ax,move.ay);
                int nearest=powers.Select(p=>Math.Abs(p.x-born%width)+Math.Abs(p.y-born/width)).DefaultIfEmpty(99).Min();
                if(nearest==1)creation+=18;
                else if(nearest==2)creation+=4;
                if(buildCombinations && board.Moves>1)creation+=nearest==1?42:nearest==2?18:8;
                if(style==1)creation*=1.3;
                if(board.Moves<=2 && nearest!=1)creation*=.4;
            }
            return alignment+creation+Math.Min(45,progress+contacts.Values.Sum())+cells.Count*.4;
        }

        double Power(Gesture move,Piece first,Piece second)
        {
            bool swap=move.kind=="swap";
            bool combo=swap && first.family=="power" && second.family=="power";
            var p=first.family=="power"?first:second;
            var other=p==first?second:first;
            // Most combinations center on the power that defines the effect.
            if(combo && (second.power==7 || second.power==21 && first.power!=7 ||
                         second.power==16 && first.power!=7 && first.power!=21)) {p=second;other=first;}
            int x=swap?(p==first?move.bx:move.ax):p.x;
            int y=swap?(p==first?move.by:move.ay):p.y;
            int kind=combo?BoardModel.Combo(p.power,other.power):p.power;
            int color=swap && other.IsMatchPiece?other.color:Array.IndexOf(colorCounts,colorCounts.Take(6).Max());
            bool carry=board.CoveredFloor.Contains(Key(move.ax,move.ay)) || board.CoveredFloor.Contains(Key(move.bx,move.by));
            double cells=0, seek=0;
            var hit=new HashSet<int>();
            foreach(int k in board.Active)
            {
                int xx=k%width,yy=k/width,ax=Math.Abs(x-xx),ay=Math.Abs(y-yy);
                var target=ChapterFourPlayerProbe.After(board,move,xx,yy);
                // Freely aimed seekers are evaluated as one exposed objective; the destination is unknown.
                bool seeker=kind==11 || kind==16 || kind>=12 && kind<=19;
                if(seeker && ax+ay>1)seek=Math.Max(seek,Target(target,true,-1)+Layer(k,carry));
                bool covered;
                switch(kind)
                {
                    case 4: covered=ay==0; break;
                    case 5: covered=ax==0; break;
                    case 21: covered=ax<=2 && ay<=2; break;
                    case 6: covered=ax==0 || ay==0; break;
                    case 2: covered=ax<=1 || ay<=1; break;
                    case 3: covered=ax<=3 && ay<=3; break;
                    case 7: covered=target?.IsMatchPiece==true && target.color==color; break;
                    case 10: covered=true; break;
                    case 11: case 16: covered=ax+ay<=1; break;
                    default: covered=ax+ay<=1; break;
                }
                if(!covered)continue;
                cells+=Layer(k,carry);
                if(target==null)continue;
                if(target.IsMatchPiece)
                {
                    cells+=.23+vaults.Count(v=>v.color==target.color)*2.5;
                    if(target.family=="volt")cells+=GoalWeight("volt");
                }
                else if(target.id!=p.id && (!combo || target.id!=other.id) && hit.Add(Owner(target)))
                    cells+=Target(target,true,color);
            }
            double score=Math.Min(cells,62)+Math.Min(seek,10)+.9;
            if(combo)
            {
                if(buildCombinations)score+=250;
                // Converts a visible color to other powers, or dispatches multiple distant strikes.
                if(kind==8 || kind==9 || kind==10 || kind==15 || kind==20)score+=55;
                else score+=13;
            }
            else if(board.Moves>2)
            {
                int nearest=powers.Where(q=>q.id!=p.id).Select(q=>Math.Abs(q.x-p.x)+Math.Abs(q.y-p.y)).DefaultIfEmpty(99).Min();
                if(nearest<=2)score-=style==1?11:7;
                if(p.power==7)score-=style==1?7:4;
            }
            return score;
        }
    }
}
#endif
