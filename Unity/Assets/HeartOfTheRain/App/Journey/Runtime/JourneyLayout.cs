using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Celebrations;
using System;using System.Linq;using HeartOfTheRain.App.Home;
namespace HeartOfTheRain.App.Journey
{
 [Serializable] public sealed class JourneyFrame {public float width,height,viewportY,viewportHeight;public bool reading;public HomeFrame chrome=new HomeFrame(),content=new HomeFrame();internal JourneyArchive archive;}
 internal sealed class JourneyArchive
 {
  internal JourneyChapter[] cards;
  internal int columns;
  internal float cardWidth,cardHeight,left,gap;
  internal float RowStride=>cardHeight+28;
 }
 public static class JourneyLayout
 {
  static HomeElement Add(HomeFrame f,string id,string kind,string parent,float x,float y,float w,float h){var e=new HomeElement{id=id,kind=kind,parent=parent,x=x,y=y,width=w,height=h};f.elements.Add(e);return e;}
  static void Group(HomeFrame f,string id,float x,float y,float w,float h,string parent=""){Add(f,id,"group",parent,x,y,w,h);}
  static void Art(HomeFrame f,string id,string asset,float x,float y,float w,float h,string parent="",bool slice=false,string color="#FFFFFF",string kind="sprite"){var e=Add(f,id,kind,parent,x,y,w,h);e.asset=asset;e.sliced=slice;e.color=color;e.preserveAspect=!slice&&((asset.StartsWith("R3_",StringComparison.Ordinal)&&asset!="R3_Header")||asset=="Lock"||asset=="Close");}
  static void Tint(HomeFrame f,string id,float x,float y,float w,float h,string parent,string color){var e=Add(f,id,"solid",parent,x,y,w,h);e.color=color;}
  static void Label(HomeFrame f,string id,string text,float x,float y,float w,float h,int size,string parent="",string color="#FFFFFF",bool shadow=true){var e=Add(f,id,"text",parent,x,y,w,h);e.text=GameLocale.Element(id,text);e.fontSize=size;e.color=color;e.shadow=shadow;}
  static void Hit(HomeFrame f,string id,string action,float x,float y,float w,float h,string label,string parent=""){var e=Add(f,id,"group",parent,x,y,w,h);e.action=action;e.label=GameLocale.T(label);}
  static void Button(HomeFrame f,string id,string action,string text,float x,float y,float w,float h,string parent="",bool enabled=true,int size=22)
  {Art(f,id+"-art","R4_Start",x,y,w,h,parent,false,enabled?"#FFFFFF":"#788A9D");Label(f,id+"-text",text,x+12,y+7,w-24,h-14,size,parent);Hit(f,id,enabled?action:"disabled",x,y,w,h,text,parent);}
  static void Chrome(JourneyFrame r)
  {
   var f=r.chrome;float w=r.width,h=r.height;const float head=84;
   Art(f,"backdrop","TA_Background",0,0,w,h,"",false,"#FFFFFF","cover");
   if(r.reading)
   {
    // The reader occupies the safe screen; its close control floats above the image.
    Art(f,"reader-close-art","Close",w-54,14,38,38);
    Hit(f,"reader-close","reader-close",w-60,8,50,50,"Return to Journey");
    r.viewportY=0;r.viewportHeight=h;
    return;
   }
   Label(f,"title","Journey",52,22,w-104,43,32,"","#FFFFFF",false);
   MainNavigationLayout.AddDock(f,w,h,0);
   // Content reaches the bar. The foreground dock covers its raised selected
   // plate, while the scroll range lets the final actions clear that plate.
   r.viewportY=head;r.viewportHeight=Math.Max(120,MainNavigationLayout.BarTop(w,h)-2-head);
  }
  static void Card(HomeFrame f,JourneySession s,JourneyChapter c,float x,float y,float w,float h)
  {
   string id="chapter-"+c.number;Group(f,id,x,y,w,h);string mask=id+"-mask";
   Art(f,mask,"CoverMask",6,31,w-12,h-54,id,true,"#FFFFFF","mask");
   Art(f,id+"-cover",c.art,0,0,w-12,h-54,mask,false,s.Unlocked(c.number)?"#FFFFFF":"#8C9DAF","cover");
   if(c.art=="Unrevealed")Art(f,id+"-book","R3_Journey",(w-142)/2,65,130,105,mask);
   // Keep the art readable on open chapters. Locked chapters use a uniform
   // black veil inside the existing cover mask, below the frame and lock.
   if(s.Unlocked(c.number))Art(f,id+"-shade","CardShade",0,h-184,w-12,130,mask,false,"#FFFFFF88");
   else Tint(f,id+"-locked-overlay",0,0,w-12,h-54,mask,"#0000009C");
   Art(f,id+"-frame","ChapterFrame",0,25,w,h-44,id,true);
   Art(f,id+"-plaque","R4_Chapter",4,0,w-8,66,id);
   Label(f,id+"-number","CHAPTER "+c.number,18,12,w-36,17,11,id,"#FFF1CE");
   string chapterTitle=StoryLocale.Title(c);
   int titleSize=21;string title=JourneyText.Wrap(chapterTitle,w-44,titleSize,true);if(title.Contains("\n")){titleSize=14;title=JourneyText.Wrap(chapterTitle,w-44,titleSize,true);}while(title.Count(ch=>ch=='\n')>1&&titleSize>10){titleSize--;title=JourneyText.Wrap(chapterTitle,w-44,titleSize,true);}
   var heading=Add(f,id+"-title","story-title",id,22,29,w-44,34);heading.text=title;heading.fontSize=titleSize;heading.color="#FFFDF4";heading.shadow=true;
   if(s.Unlocked(c.number))
   {
    string progress=s.Complete(c.number)?"Chapter complete":Math.Max(0,s.State.completedLevels-JourneySession.FirstLevel(c.number)+1)+" / 50 levels";
    Label(f,id+"-progress",progress,28,h-133,w-56,24,14,id,"#FFF1CF");
    Button(f,id+"-view","view:"+c.number,"View Story",(w-178)/2,h-102,178,55,id);
   }
   else
   {
    Art(f,id+"-lock","Lock",(w-88)/2,(h-100)/2,88,100,id);
    Label(f,id+"-locked","Locked",24,h-108,w-48,30,23,id);
    Label(f,id+"-unlock","Opens at Level "+JourneySession.FirstLevel(c.number),18,h-78,w-36,23,14,id,"#E8D6B6");
   }
   Art(f,id+"-range-art","R3_Header",(w-146)/2,h-41,146,30,id,true);
   Label(f,id+"-range","Levels "+JourneySession.FirstLevel(c.number)+"–"+JourneySession.LastLevel(c.number),(w-134)/2,h-37,134,20,12,id,"#FFF5D9");
  }
  static void Archive(JourneyFrame r,JourneySession s,bool includeCards)
  {
   var f=r.content;float w=r.width;int columns=w>=660?2:1;float cw=Math.Min(316,(w-(columns+1)*32)/columns);float gap=28;float total=cw*columns+gap*(columns-1);float x0=(w-total)/2;
   float ch=w/r.height>1.4f?250:Math.Max(330,Math.Min(cw*1.28f,r.viewportHeight-28));var cards=s.Cards();
   r.archive=new JourneyArchive{cards=cards,columns=columns,cardWidth=cw,cardHeight=ch,left=x0,gap=gap};
   for(int i=0;includeCards&&i<cards.Length;i++)AddArchiveCard(f,r.archive,s,i);
   f.height=Math.Max(r.viewportHeight,28+(float)Math.Ceiling(cards.Length/(float)columns)*r.archive.RowStride);f.width=w;
  }
  static void AddArchiveCard(HomeFrame content,JourneyArchive archive,JourneySession session,int index)
  {
   float x=archive.left+(index%archive.columns)*(archive.cardWidth+archive.gap);
   float y=14+(index/archive.columns)*archive.RowStride;
   Card(content,session,archive.cards[index],x,y,archive.cardWidth,archive.cardHeight);
  }
  internal static HomeFrame ArchiveCard(JourneyFrame frame,JourneySession session,int index)
  {
   var card=new HomeFrame();AddArchiveCard(card,frame.archive,session,index);return card;
  }
  static void Reader(JourneyFrame r,JourneySession s,bool animationAvailable)
  {
   var f=r.content;var c=s.Current;float w=r.width,h=r.height;
   float panelW=w,panelX=0,textW=panelW-32;
   int size=h<700?14:16,lineStep=size+8;
   string body=s.State.beat==0?StoryLocale.Opening(c):StoryLocale.Ending(c);
   string wrapped=JourneyText.Wrap(body,textW-4,size);float bodyH=(wrapped.Count(ch=>ch=='\n')+1)*lineStep+4;
   string title=JourneyText.Wrap(StoryLocale.Title(c),textW-4,22,true);float titleH=(title.Count(ch=>ch=='\n')+1)*28;
   bool watch=animationAvailable&&s.State.beat==1&&s.Complete(c.number);
   float fixedH=24+21+4+titleH+10+12+18+(watch?57:0)+54+20;
   float copyH=Math.Min(bodyH,Math.Max(86,h-140-fixedH));
   float panelH=fixedH+copyH,panelTop=h-panelH;
   Group(f,"reader",0,0,w,h);
   // The runtime presents this art beyond the safe area in a full-screen
   // backdrop; these measured nodes define its visible height for the editor.
   Art(f,"reader-art-mask","CoverMask",0,0,w,panelTop+25,"reader",true,"#FFFFFF","mask");
   Art(f,"reader-art",c.art,0,0,w,panelTop+25,"reader-art-mask",false,"#FFFFFF","cover");
   Art(f,"reader-panel","ReaderPanel",panelX,panelTop,panelW,panelH,"reader",true);
   Group(f,"reader-text",panelX,panelTop,panelW,panelH,"reader");
   const float tx=16;float ty=24;
   Label(f,"reader-chapter",GameLocale.Format("CHAPTER {0}",c.number)+"  ·  "+GameLocale.T(s.State.beat==0?"OPENING":"ENDING"),tx,ty,textW,21,12,"reader-text","#776442",false);
   var heading=Add(f,"reader-heading","story-title","reader-text",tx,ty+25,textW,titleH);heading.text=title;heading.fontSize=22;heading.color="#17354E";
   float copyY=ty+25+titleH+10;
   Group(f,"reader-copy-viewport",tx,copyY,textW,copyH,"reader-text");
   var p=Add(f,"reader-copy","paragraph","reader-copy-viewport",0,0,textW,bodyH);p.text=wrapped;p.fontSize=size;p.color="#244255";
   float by=copyY+copyH+12;
   Label(f,"reader-page",(s.State.beat+1)+" / 2",tx,by,textW,18,13,"reader-text","#6C6455",false);
   if(watch){Button(f,"reader-watch","celebration",CelebrationText.T("Watch celebration"),tx,by+24,textW,48,"reader-text",true,17);by+=57;}
   float bw=Math.Min(150,(textW-12)/2),start=tx+(textW-(bw*2+12))/2;
   Button(f,"reader-prev","previous","Back",start,by+25,bw,46,"reader-text",s.State.beat>0,18);
   Button(f,"reader-next",s.State.beat==1?"reader-close":"next",s.State.beat==1?"Done":"Next",start+bw+12,by+25,bw,46,"reader-text",size:18);
   f.width=w;f.height=h;
  }
  public static JourneyFrame Build(float width,float height,JourneySession session,bool animationAvailable=false,bool includeArchiveCards=true)
  {
   var r=new JourneyFrame{width=Math.Max(280,width),height=Math.Max(320,height),reading=session.Reading};r.chrome.width=r.width;r.chrome.height=r.height;Chrome(r);if(r.reading)Reader(r,session,animationAvailable);else Archive(r,session,includeArchiveCards);return r;
  }
 }
}
