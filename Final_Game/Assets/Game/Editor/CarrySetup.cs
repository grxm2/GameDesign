using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    public static class CarrySetup
    {
        [MenuItem("Tools/Puzzle Game/Apply carry and camera settings")]
        public static void Apply()
        {
            const string root="Assets/Game/Prefabs/Puzzle/";
            var player=PrefabUtility.LoadPrefabContents(root+"Player.prefab");
            try
            {
                if(!player.GetComponent<PlayerCarry>()) player.AddComponent<PlayerCarry>();
                player.GetComponentInChildren<TrailKeeper>().stepCameraDip=0.012f;
                PrefabUtility.SaveAsPrefabAsset(player,root+"Player.prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            var crate=PrefabUtility.LoadPrefabContents(root+"Crate.prefab");
            try
            {
                var item=crate.GetComponent<CarryWeight>();
                if(!item) item=crate.AddComponent<CarryWeight>();
                item.kilograms=0;
                var old=crate.transform.Find("Lift prompt");
                if(!old)
                {
                    var prompt=new GameObject("Lift prompt");
                    prompt.transform.SetParent(crate.transform,false);
                    prompt.transform.localPosition=Vector3.up*1.0f;
                    prompt.AddComponent<CameraFacing>();
                    prompt.AddComponent<WaygateSign>().caption="E lift crate";
                }
                PrefabUtility.SaveAsPrefabAsset(crate,root+"Crate.prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(crate); }
            AssetDatabase.SaveAssets();
        }
    }

}
