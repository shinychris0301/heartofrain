using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    // Nine-sliced artwork has nonuniform texture UVs. Use local UI height for the gradient instead.
    [DisallowMultipleComponent]
    public sealed class BlueSwatchGradient395 : BaseMeshEffect
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            var canvas=graphic?graphic.canvas:null;
            if(canvas)canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if(!IsActive()||!graphic)return;
            var rect=graphic.rectTransform.rect;
            if(rect.height<=0)return;
            var vertex=new UIVertex();
            for(int i=0;i<vertices.currentVertCount;i++)
            {
                vertices.PopulateUIVertex(ref vertex,i);
                vertex.uv1.y=(vertex.position.y-rect.yMin)/rect.height;
                vertices.SetUIVertex(vertex,i);
            }
        }
    }
}
