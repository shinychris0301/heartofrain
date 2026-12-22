using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayScreen
    {
        Cell lessonFrom, lessonTo;
        int hammerStage;
        public bool EarlyMatchActive => lessonFrom != null;
        public static bool HasMatchLesson(int level) => level==1 || level==4 || level==5 || level==10 ||
            IsChapterFourMatchLesson(level) || IsGardenLesson(level);

        public void BeginMatchLesson()
        {
            if(board==null || board.Turn!=0 || !HasMatchLesson(CurrentLevel))return;
            if(IsGardenLesson(CurrentLevel))
            {
                BeginGardenLesson();
                return;
            }
            if(IsChapterFourMatchLesson(CurrentLevel))
            {
                BeginChapterFourMatchLesson();
                return;
            }
            Cell from, to;
            switch(CurrentLevel)
            {
                case 1: from=new Cell(5,6); to=new Cell(5,5); break;
                case 4: from=new Cell(4,4); to=new Cell(4,3); break;
                case 5: from=new Cell(4,6); to=new Cell(4,5); break;
                default: from=new Cell(2,7); to=new Cell(3,7); break;
            }
            // A retained configuration or a chosen starting power can change the opening.
            // Teach the authored gesture only when it still demonstrates the lesson.
            if(board.At(from.x,from.y)?.family!="gem" || board.At(to.x,to.y)?.family!="gem")return;
            var trial=BoardModel.FromCheckpoint(board.Level,board.Checkpoint());
            var step=trial.Swap(from.x,from.y,to.x,to.y);
            if(!step.accepted)return;
            if(CurrentLevel==5 && CreatedSeeker(trial,step)==null)return;
            if(CurrentLevel==4 && trial.CoveredFloor.Count<=board.CoveredFloor.Count)return;
            if(CurrentLevel==1 && !step.steps.SelectMany(s=>s.damage).Any(d=>d.family=="crate"))return;
            if(CurrentLevel==10 && !step.steps.SelectMany(s=>s.damage).Any(d=>d.family=="safe"))return;
            lessonFrom=from;
            lessonTo=to;
            ResetHint();
        }

        bool LessonSwipe(int x,int y,int tx,int ty) => lessonTo!=null &&
            (lessonFrom.x==x && lessonFrom.y==y && lessonTo.x==tx && lessonTo.y==ty ||
             (!IsChapterFourMatchLesson(CurrentLevel) && !IsGardenLesson(CurrentLevel) && lessonTo.x==x && lessonTo.y==y && lessonFrom.x==tx && lessonFrom.y==ty));

        void AdvanceMatchLesson(TurnResult result)
        {
            lessonFrom=lessonTo=null;
            if(IsGardenLesson(CurrentLevel))
            {
                if((CurrentLevel==231 || CurrentLevel==305) && board.Turn==1) BeginGardenLesson();
                return;
            }
            if(IsChapterFourMatchLesson(CurrentLevel))
            {
                if(board.Turn==1 && (CurrentLevel==161 || CurrentLevel==185)) BeginChapterFourMatchLesson();
                return;
            }
            if(CurrentLevel!=5)return;
            var seeker=CreatedSeeker(board,result);
            if(seeker!=null)lessonFrom=new Cell(seeker.x,seeker.y);
        }

        static Piece CreatedSeeker(BoardModel model,TurnResult result)
        {
            foreach(var made in result.steps.SelectMany(s=>s.created).Where(p=>p.family=="power" && p.power==11))
            {
                var live=model.Pieces.Values.FirstOrDefault(p=>p.id==made.id && p.family=="power" && p.power==11);
                if(live!=null)return live;
            }
            return null;
        }

        static readonly string[][] MatchInstructions={
            new[]{"Match beside the crates to break them.","Combina junto a las cajas para romperlas.","Alignez des pièces près des caisses pour les briser.","Bilde eine Reihe neben den Kisten, um sie zu öffnen.","Соберите ряд рядом с ящиками, чтобы разбить их."},
            new[]{"Match on the water to spread it.","Combina sobre el agua para extenderla.","Alignez des pièces sur l’eau pour la répandre.","Bilde eine Reihe auf dem Wasser, damit es sich ausbreitet.","Соберите ряд на воде, чтобы она разлилась дальше."},
            new[]{"Make a square to create a Rain Seeker.","Forma un cuadrado para crear un Buscador de Lluvia.","Formez un carré pour créer un chercheur de pluie.","Bilde ein Quadrat für einen Regensucher.","Соберите квадрат, чтобы создать Искатель дождя."},
            new[]{"Tap the Rain Seeker to send it to a target.","Toca el Buscador de Lluvia para enviarlo a un objetivo.","Touchez le chercheur de pluie pour l’envoyer sur une cible.","Tippe auf den Regensucher, um ihn zu einem Ziel zu schicken.","Коснитесь Искателя дождя, чтобы отправить его к цели."},
            new[]{"Match Hearts to open the Safe’s red lock.","Combina corazones para abrir el cierre rojo de la caja fuerte.","Alignez des cœurs pour ouvrir le verrou rouge du coffre.","Bilde eine Reihe aus Herzen, um das rote Tresorschloss zu öffnen.","Соберите сердца, чтобы открыть красный замок сейфа."}
        };
        string MatchLessonCaption()
        {
            if(IsGardenLesson(CurrentLevel)) return GardenLessonCaption();
            if(IsChapterFourMatchLesson(CurrentLevel)) return ChapterFourMatchLessonCaption();
            int index=CurrentLevel==1?0:CurrentLevel==4?1:CurrentLevel==10?4:lessonTo==null?3:2;
            return MatchInstructions[index][Mathf.Clamp(GameLocale.Current,0,4)];
        }
    }

    public sealed partial class GameplayHUD
    {
        static readonly string[] DiscoverHammer={"Free Hammer! Tap the Hammer below.","¡Martillo gratis! Toca el martillo de abajo.","Marteau gratuit ! Touchez le marteau en bas.","Gratis-Hammer! Tippe unten auf den Hammer.","Бесплатный молоток! Коснитесь молотка внизу."};
        static readonly string[] ArmHammer={"The Hammer hits one tile. Tap it again to aim.","El martillo golpea una casilla. Tócalo otra vez para apuntar.","Le marteau frappe une case. Touchez-le encore pour viser.","Der Hammer trifft ein Feld. Tippe zum Zielen erneut darauf.","Молоток бьёт по одной клетке. Коснитесь его ещё раз, чтобы выбрать цель."};
        static readonly string[] FreeHammerBadge={"Free","Gratis","Gratuit","Gratis","Бесплатно"};
        RectTransform hammerFreeTag;
        Text hammerFreeLabel;
        public void SetFreeHammerBadge(bool visible)
        {
            if(!safe || !visible && !hammerFreeTag)return;
            if(!hammerFreeTag)
            {
                hammerFreeTag=RamNode425("Free Hammer charge",boosterButtons[0].transform);
                hammerFreeTag.anchoredPosition=new Vector2(0,-42);
                hammerFreeTag.sizeDelta=new Vector2(145,40);
                var plate=hammerFreeTag.gameObject.AddComponent<RamTutorialCard425>();
                plate.isFreeBadge=true;plate.raycastTarget=false;
                hammerFreeLabel=RamText425("Free charge label",hammerFreeTag,25,new Color32(255,252,232,255));
                var label=hammerFreeLabel.rectTransform;
                label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;
                label.offsetMin=new Vector2(5,2);label.offsetMax=new Vector2(-5,-2);
            }
            if(hammerFreeTag.gameObject.activeSelf!=visible)hammerFreeTag.gameObject.SetActive(visible);
            if(counts[0].gameObject.activeSelf==visible)
            {
                counts[0].gameObject.SetActive(!visible);
                var quantity=boosterButtons[0].transform.Find("Booster quantity badge");
                if(quantity)quantity.gameObject.SetActive(!visible);
            }
            if(visible)hammerFreeLabel.text=FreeHammerBadge[Mathf.Clamp(GameLocale.Current,0,4)];
        }
        public void ShowHammerButtonLesson(int stage,bool reducedMotion)
        {
            var bounds=ScreenBounds425(boosterFrames[0].rectTransform);
            var words=stage==0?DiscoverHammer:ArmHammer;
            SetBoardGesture(true,bounds.center,bounds.center,Mathf.Max(bounds.width,bounds.height),reducedMotion,words[Mathf.Clamp(GameLocale.Current,0,4)],true,stage>0);
        }
    }
}
