using UnityEngine;

namespace HeartOfTheRain.App.Home
{
    // A selective lift for existing blue enamel sprites. Their art and GUIDs stay intact.
    public static class UiToneMaterial
    {
        static Material header, dock, chapter, level;

        static Material Create(float lift)
        {
            var shader=Resources.Load<Shader>("HOTR_UiTone");
            if(!shader){Debug.LogError("Missing HOTR_UiTone shader resource.");return null;}
            var material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            material.SetFloat("_Lift",lift);
            return material;
        }

        static Material Get(ref Material cache,float lift)
        {
            if(!cache)cache=Create(lift);
            return cache;
        }

        public static Material Header=>Get(ref header,.36f);
        public static Material Dock=>Get(ref dock,.22f);
        public static Material Chapter=>Get(ref chapter,.24f);
        public static Material LevelLabel=>Get(ref level,.29f);
    }
}
