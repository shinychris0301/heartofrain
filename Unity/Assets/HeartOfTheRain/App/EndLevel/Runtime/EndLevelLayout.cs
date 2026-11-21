using HeartOfTheRain.App.Localization;
using System;
using HeartOfTheRain.App.Home;
namespace HeartOfTheRain.App.EndLevel
{
    public static class EndLevelLayout
    {
        static HomeElement Add(HomeFrame f,string id,string kind,float x,float y,float w,float h,string parent="panel")
        {var e=new HomeElement{id=id,kind=kind,parent=parent,x=x,y=y,width=w,height=h};f.elements.Add(e);return e;}
        static void Art(HomeFrame f,string id,string asset,float x,float y,float w,float h,bool sliced=false)
        {var e=Add(f,id,"sprite",x,y,w,h);e.asset=asset;e.sliced=sliced;e.preserveAspect=!sliced;}
        static void Text(HomeFrame f,string id,string text,float x,float y,float w,float h,int size,string color="#17354E",bool shadow=false)
        {var e=Add(f,id,"text",x,y,w,h);e.text=GameLocale.Element(id,text);e.fontSize=size;e.color=color;e.shadow=shadow;}
        static void Hit(HomeFrame f,string id,string action,string label,float x,float y,float w,float h)
        {var e=Add(f,id,"group",x,y,w,h);e.action=action;e.label=GameLocale.T(label);}
        public static HomeFrame Build(float width,float height,EndLevelViewData state)
        {
            float w=Math.Max(320,width),h=Math.Max(300,height);bool wide=w>=640&&w/h>=1.35f;
            float pw=wide?500:Math.Min(344,w-24),ph=wide?316:370;
            var f=new HomeFrame{width=w,height=Math.Max(h,ph+24),landscape=wide,compact=!wide&&h<570};
            Add(f,"panel","group",(w-pw)/2,(f.height-ph)/2,pw,ph,"");
            Art(f,"panel-art","ModalShell_R2",0,0,pw,ph,true);
            Text(f,"title","End Level?",45,15,pw-90,40,28,"#FFFFFF",true);
            if(wide)
            {
                Art(f,"player-avatar","Avatar_Ivan_Home",31,95,108,108);
                Art(f,"life-heart","LifeLostHeart",139,78,132,132);
                if(state.lives>0){Art(f,"loss-badge","QuantityBadge_R2",230,180,34,25);Text(f,"loss-number","−1",232,181,30,21,15,"#FFFFFF",true);}
                Text(f,"warning-a",state.lives>0?"You’ll lose":"No lives",278,105,194,27,20);
                Text(f,"warning-b",state.lives==1?"your last life.":state.lives>1?"1 life.":"remaining.",278,134,194,30,24,"#9E3D43");
                Text(f,"consequence","Level progress will be lost.",272,174,206,25,12,"#526777");
            }
            else
            {
                float offset=(pw-344)/2;
                Art(f,"player-avatar","Avatar_Ivan_Home",31+offset,97,126,126);
                Art(f,"life-heart","LifeLostHeart",166+offset,81,148,148);
                if(state.lives>0){Art(f,"loss-badge","QuantityBadge_R2",271+offset,193,34,25);Text(f,"loss-number","−1",273+offset,194,30,21,15,"#FFFFFF",true);}
                string warning=state.lives==1?"You’ll lose your last life.":state.lives>1?"You’ll lose 1 life.":"No lives remaining.";
                Text(f,"warning",warning,20,237,pw-40,28,state.lives==1?18:21);
                Text(f,"consequence","Level progress will be lost.",20,268,pw-40,22,13,"#526777");
            }
            const float exitWidth=228,exitHeight=66;
            float exitX=(pw-exitWidth)/2,exitY=ph-72;
            Art(f,"exit-art","R4_Start",exitX,exitY,exitWidth,exitHeight);
            Text(f,"exit-text","Exit Level",exitX+12,exitY+10,exitWidth-24,43,22,"#FFFFFF",true);
            Hit(f,"exit","confirm","End level and lose one life",exitX,exitY,exitWidth,exitHeight);
            Art(f,"close-art","Close",pw-44,24,32,32);Hit(f,"close","cancel","Cancel exit and keep playing",pw-50,18,44,44);
            return f;
        }
    }
}
