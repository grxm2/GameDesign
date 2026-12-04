using UnityEditor;
using UnityEngine;

namespace SkyIsle.EditorTools
{
    public static class TrailKeeperArt
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static void Ellipse(MeshBuilder mesh, Vector3 centre, Vector3 radii, Pal colour, int shade)
        {
            mesh.Push(centre, Quaternion.identity, radii);
            mesh.IcoSphere(Vector3.zero, 1f, 1, MeshBuilder.Flat(colour, shade));
            mesh.Pop();
        }
        static Transform Part(Transform parent, MeshBuilder mesh, Material material, string name, Vector3 joint)
        {
            var asset = AssetIO.SaveMesh(mesh.ToMesh(name), $"Assets/Game/Models/Traveler/{name}.asset");
            var part = LibraryBuilder.Visual(name, asset, material);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = joint;
            return part.transform;
        }
        public static void Dress(GameObject player, Material atlas)
        {
            player.GetComponent<MeshRenderer>().enabled = false;
            var skeleton = new GameObject("The Trail Keeper").transform;
            skeleton.SetParent(player.transform, false);
            skeleton.localPosition = Vector3.down * 0.49f;
            skeleton.localRotation = Quaternion.Euler(0, 155, 0);
            var pose = skeleton.gameObject.AddComponent<TrailKeeper>();
            var trail = skeleton.gameObject.AddComponent<GrassStepTrail>();
            trail.cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            trail.atlas = atlas;
            var body = new MeshBuilder(73);
            // Teal traveling coat, brass clasp, cross-body bag and a saffron neckerchief.
            Ellipse(body,V(0,.87f,0),V(.29f,.39f,.22f),Pal.LeafTeal,4);
            Ellipse(body,V(0,1.13f,0),V(.30f,.16f,.23f),Pal.LeafTeal,5);
            Ellipse(body,V(0,.73f,0),V(.29f,.08f,.22f),Pal.WoodDark,3);
            Ellipse(body,V(.21f,.75f,.10f),V(.15f,.14f,.10f),Pal.Wood,5);
            body.Tube(new[]{V(-.19f,1.16f,.13f),V(.21f,.76f,.17f)},new[]{.037f,.037f},6,(i,j)=>Palette.UV(Pal.WoodDark,3));
            Ellipse(body,V(0,1.21f,0),V(.22f,.10f,.19f),Pal.Gold,6);
            body.DoubleTri(V(-.16f,1.22f,.19f),V(.11f,1.2f,.20f),V(-.08f,.96f,.22f),Palette.UV(Pal.LeafAutumn,6));
            // Rounded face, ears, fringe, low ponytail and expressive dark eyes.
            Ellipse(body,V(0,1.50f,.015f),V(.26f,.30f,.235f),Pal.StoneWarm,6);
            Ellipse(body,V(0,1.66f,-.025f),V(.28f,.20f,.255f),Pal.Bark,2);
            Ellipse(body,V(-.16f,1.59f,.17f),V(.135f,.12f,.08f),Pal.Bark,2);
            Ellipse(body,V(.20f,1.52f,-.09f),V(.10f,.21f,.13f),Pal.Bark,2);
            Ellipse(body,V(0,1.38f,-.24f),V(.14f,.20f,.14f),Pal.Bark,3);
            Ellipse(body,V(0,1.50f,.232f),V(.05f,.056f,.052f),Pal.StoneWarm,5);
            foreach(float side in new[]{-1f,1f})
            {
                Ellipse(body,V(side*.25f,1.49f,0),V(.055f,.083f,.05f),Pal.StoneWarm,5);
                Ellipse(body,V(side*.099f,1.53f,.221f),V(.032f,.044f,.018f),Pal.WoodDark,0);
                Ellipse(body,V(side*.098f-.007f,1.545f,.238f),V(.009f,.011f,.008f),Pal.Stone,7);
            }
            Part(skeleton,body,atlas,"Traveler_Coat_Head",Vector3.zero);
            foreach(int side in new[]{-1,1})
            {
                var arm=new MeshBuilder(75);
                Ellipse(arm,V(0,-.12f,0),V(.095f,.165f,.105f),Pal.LeafTeal,4);
                Ellipse(arm,V(0,-.31f,.015f),V(.075f,.115f,.075f),Pal.StoneWarm,6);
                var hand=Part(skeleton,arm,atlas,side<0?"Traveler_Arm_L":"Traveler_Arm_R",V(side*.28f,1.15f,0));
                var leg=new MeshBuilder(76);
                Ellipse(leg,V(0,-.17f,0),V(.112f,.245f,.12f),Pal.RuneStone,2);
                Ellipse(leg,V(0,-.40f,.035f),V(.115f,.145f,.17f),Pal.WoodDark,3);
                var foot=Part(skeleton,leg,atlas,side<0?"Traveler_Leg_L":"Traveler_Leg_R",V(side*.137f,.54f,0));
                if(side<0){pose.leftArm=hand;pose.leftLeg=foot;}else{pose.rightArm=hand;pose.rightLeg=foot;}
            }
            GuardianArt.InstallCostumes(player);
        }
        [MenuItem("Tools/Puzzle Game/Bake human player")]
        public static void BakePlayer()
        {
            const string path = "Assets/Game/Prefabs/Puzzle/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old=root.transform.Find("The Trail Keeper");
                if(old) Object.DestroyImmediate(old.gameObject);
                Dress(root, root.GetComponent<MeshRenderer>().sharedMaterial);
                KidBuilder.InstallInto(root);   // keep the Sink & Soar kids (the traveler body is only a fallback)
                PrefabUtility.SaveAsPrefabAsset(root,path);
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
