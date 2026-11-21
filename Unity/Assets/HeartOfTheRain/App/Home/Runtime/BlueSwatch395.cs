using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.Home
{
    // Shared color endpoints for the owner's Shop/Journey surface recolor.
    public static class BlueSwatch395
    {
        public static readonly Color Top = new Color32(14,171,240,255);
        public static readonly Color Bottom = new Color32(4,97,186,255);
        static Material enamel,close,blueButton;

        static Material Get(ref Material material,bool includeRed,bool greenFace=false)
        {
            if(!material)
            {
                var shader=Resources.Load<Shader>("HOTR_BlueSwatch395");
                if(!shader){Debug.LogError("Missing HOTR_BlueSwatch395 shader resource.");return null;}
                material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                material.SetColor("_Top",Top);
                material.SetColor("_Bottom",Bottom);
                material.SetFloat("_IncludeRed",includeRed?1:0);
                material.SetFloat("_GreenFaceToBlue",greenFace?1:0);
            }
            return material;
        }

        public static void Apply(Image image,bool includeRed=false)
        {
            image.material=includeRed?Get(ref close,true):Get(ref enamel,false);
            if(!image.GetComponent<BlueSwatchGradient395>())image.gameObject.AddComponent<BlueSwatchGradient395>();
        }

        public static void ApplyGreenFaceToBlue(Image image)
        {
            image.material=Get(ref blueButton,false,true);
        }
    }
}
