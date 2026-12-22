using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    internal static partial class ChapterFiveArtwork
    {
        internal const string BloomHead = "bloomHead_";
        const string BloomRoot = "bloomRoot_";

        internal static bool IsBloomLayer(string key) =>
            key.StartsWith(BloomHead,StringComparison.Ordinal) || key.StartsWith(BloomRoot,StringComparison.Ordinal);

        // Along the underside of the painted petals, in normalized texture coordinates.
        // The two meshes share this edge so the idle pose exactly reconstructs the sprite.
        static readonly float[] openLeafyEdge = {.46f,.46f,.47f,.36f,.20f,.24f,.21f,.31f,.43f,.46f,.46f};
        static readonly float[] openBareEdge = {.42f,.40f,.38f,.25f,.19f,.22f,.19f,.26f,.37f,.40f,.42f};
        static readonly float[] closedLeafyEdge = {.49f,.49f,.46f,.37f,.27f,.23f,.27f,.37f,.46f,.49f,.49f};
        static readonly float[] closedBareEdge = {.36f,.34f,.32f,.27f,.24f,.22f,.24f,.27f,.32f,.34f,.36f};

        internal static string BloomBaseKey(string bodyKey) => BloomRoot + bodyKey;

        internal static void WarmBloomLayers()
        {
            foreach(string art in new[]{Bloom,BareBloom,ClosedBloom,BareClosedBloom})
            {
                Get(BloomHead+art);
                Get(BloomBaseKey(art));
            }
        }

        static Sprite CutBloomLayer(string key)
        {
            bool head = key.StartsWith(BloomHead,StringComparison.Ordinal);
            string art = key.Substring(head ? BloomHead.Length : BloomRoot.Length);
            var source = Get(art);
            if (!source) return null;
            float[] edge = art == Bloom ? openLeafyEdge : art == BareBloom ? openBareEdge :
                art == ClosedBloom ? closedLeafyEdge : closedBareEdge;
            var rect = source.rect;
            var sprite = Sprite.Create(source.texture,rect,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            var vertices = new Vector2[edge.Length*2];
            var indices = new ushort[(edge.Length-1)*6];
            for(int i=0;i<edge.Length;i++)
            {
                float x=rect.width*i/(edge.Length-1), y=rect.height*edge[i];
                vertices[i*2]=new Vector2(x,head ? y : 0);
                vertices[i*2+1]=new Vector2(x,head ? rect.height : y);
                if(i==edge.Length-1)continue;
                int t=i*6;
                ushort a=(ushort)(i*2);
                indices[t]=a; indices[t+1]=(ushort)(a+1); indices[t+2]=(ushort)(a+2);
                indices[t+3]=(ushort)(a+2); indices[t+4]=(ushort)(a+1); indices[t+5]=(ushort)(a+3);
            }
            sprite.OverrideGeometry(vertices,indices);
            sprite.name=key;
            return sprite;
        }
    }

    public sealed partial class BoardPresentation
    {
        static readonly string[] bloomFoliage={"blossomLeaf"};

        void DrawBloomBite(List<DrawSprite> list,Piece flower,DrawSprite body,Motion bite,float age,float duration)
        {
            bool closed=age>=bite.seconds;
            string art=flower.hp==1 ? (closed ? ChapterFiveArtwork.BareClosedBloom : ChapterFiveArtwork.BareBloom) :
                (closed ? ChapterFiveArtwork.ClosedBloom : ChapterFiveArtwork.Bloom);
            var root=new Vector2(bite.fromX,bite.fromY);
            body.key=art;
            body.x=root.x; body.y=root.y;
            if(ChapterFourReducedMotion || age>=duration) return;

            float retract=bite.seconds+.05f*duration/BoardModel.BloomBiteDuration;
            float reach=age<bite.seconds ? Ease(age/bite.seconds) : 1-Ease((age-retract)/(duration-retract));
            if(reach<=.001f)return;
            var direction=new Vector2(bite.toX-bite.fromX,bite.toY-bite.fromY);
            var head=root+direction*reach;
            head.y+=.13f*Mathf.Sin(reach*Mathf.PI);
            var plant=Draw(list,"body",ChapterFiveArtwork.BloomBaseKey(art),age,root.x,root.y,11,1);
            plant.masked=true;
            var stemStart=root+Vector2.down*.19f;
            var stemEnd=head+Vector2.down*.16f;
            var bend=Vector2.Lerp(stemStart,stemEnd,.48f)+Vector2.up*(.15f*reach);
            BloomStem(list,stemStart,bend,age);
            BloomStem(list,bend,stemEnd,age);
            body.key=ChapterFiveArtwork.BloomHead+art;
            body.x=head.x; body.y=head.y;
            body.order=19;
            body.angle=-direction.x*15*reach;
        }

        static void BloomStem(List<DrawSprite> list,Vector2 start,Vector2 end,float age)
        {
            var delta=end-start;
            var center=(start+end)*.5f;
            var stem=Draw(list,"primitive","guardianThread442",age,center.x,center.y,12,1);
            stem.angle=Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg;
            stem.sx=delta.magnitude+.015f;
            stem.sy=.085f;
            stem.masked=true;
            ColorEffect(stem,new Color(.25f,.34f,.10f),1);
            var highlight=Draw(list,"primitive","guardianThread442",age,center.x,center.y+.013f,13,1);
            highlight.angle=stem.angle; highlight.sx=stem.sx; highlight.sy=.022f;
            highlight.masked=true;
            ColorEffect(highlight,new Color(.58f,.61f,.22f),1);
        }
    }
}
