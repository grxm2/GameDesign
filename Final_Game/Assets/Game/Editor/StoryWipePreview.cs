using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    /// <summary>Debug > "Preview story transitions": every page-turn style at 30 / 55 / 80 % over a story picture.</summary>
    public static class StoryWipePreview
    {
        [MenuItem("Tools/Puzzle Game/Debug/Preview story transitions", priority = 223)]
        public static void Run()
        {
            var data = AssetDatabase.LoadAssetAtPath<StoryIntroData>(AssetIO.Root + "/Art/StoryIntro/StoryIntro_Data.asset");
            var src = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetIO.Root + "/Art/StoryIntro/Captured/soar_mid.png")
                   ?? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetIO.Root + "/Art/StoryIntro/Captured/isles_far.png");
            if (!data || !data.wipeMaterial || !src) { Debug.LogError("[WipePreview] missing data / material / picture"); return; }
            var mat = new Material(data.wipeMaterial);
            mat.SetFloat("_Aspect", 1.777f);
            int w = 480, h = 270, modes = 9;
            float[] ps = { 0.3f, 0.55f, 0.8f };
            var sheet = new Texture2D(w * ps.Length, h * modes, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 0);
            var under = new Color(0.36f, 0.3f, 0.45f);   // stands in for the next panel
            for (int m = 0; m < modes; m++)
                for (int k = 0; k < ps.Length; k++)
                {
                    mat.SetFloat("_Mode", m);
                    mat.SetFloat("_Progress", ps[k]);
                    RenderTexture.active = rt;
                    GL.Clear(true, true, under);
                    Graphics.Blit(src, rt, mat);
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                    sheet.SetPixels(k * w, (modes - 1 - m) * h, w, h, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                }
            RenderTexture.active = null; rt.Release();
            sheet.Apply();
            Directory.CreateDirectory("Reports/StoryIntro");
            File.WriteAllBytes("Reports/StoryIntro/Transitions.png", sheet.EncodeToPNG());
            Debug.Log("[WipePreview] wrote Reports/StoryIntro/Transitions.png");
        }
    }
}
