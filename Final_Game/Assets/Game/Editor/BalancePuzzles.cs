using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using SkyIsle.Testing;
using Object = UnityEngine.Object;

namespace SkyIsle.EditorTools
{
    public static class BalancePuzzles
    {
        const string Root = "Assets/Game";
        static Material atlas;
        static Mesh dialMesh, mirrorMesh, weightMesh, trayMesh;

        [MenuItem("Tools/Puzzle Game/Apply balanced puzzles")]
        public static void Apply()
        {
            atlas = AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/M_LowPoly_Atlas.mat");
            var dial = new MeshBuilder(901);
            dial.BevelBox(new Vector3(0,0.45f,0),new Vector3(0.28f,0.9f,0.28f),0.035f,MeshBuilder.Flat(Pal.WoodDark,4));
            dial.Box(new Vector3(0,1.0f,0),new Vector3(0.15f,0.10f,1.25f),MeshBuilder.Flat(Pal.Gold,5));
            dial.Tri(new Vector3(-0.35f,1.06f,0.3f),new Vector3(0,1.06f,0.95f),new Vector3(0.35f,1.06f,0.3f),Palette.UV(Pal.Gold,6),Vector3.up);
            dial.Tri(new Vector3(0.35f,1.055f,0.3f),new Vector3(0,1.055f,0.95f),new Vector3(-0.35f,1.055f,0.3f),Palette.UV(Pal.Gold,6),Vector3.down);
            dialMesh=AssetIO.SaveMesh(dial.ToMesh("WindVane"),Root+"/Models/Puzzle/WindVane.asset");
            var mirror=new MeshBuilder(902);
            mirror.BevelBox(new Vector3(0,0.65f,0),new Vector3(0.25f,1.3f,0.25f),0.035f,MeshBuilder.Flat(Pal.Metal,4));
            mirror.Push(Vector3.zero,Quaternion.Euler(0,45,0),Vector3.one);
            mirror.BevelBox(new Vector3(0,1.55f,0),new Vector3(1.1f,0.85f,0.16f),0.04f,MeshBuilder.Flat(Pal.Gold,5));
            mirror.Box(new Vector3(0,1.55f,0.1f),new Vector3(0.85f,0.65f,0.03f),MeshBuilder.Flat(Pal.Magic,6));
            mirror.Pop();
            mirror.Box(new Vector3(0,0.1f,0.55f),new Vector3(0.12f,0.1f,0.85f),MeshBuilder.Flat(Pal.Magic,5));
            mirrorMesh=AssetIO.SaveMesh(mirror.ToMesh("SunMirror"),Root+"/Models/Puzzle/SunMirror.asset");
            var weight=new MeshBuilder(903);
            weight.BevelBox(Vector3.zero,new Vector3(0.55f,0.55f,0.55f),0.055f,MeshBuilder.Flat(Pal.Metal,4));
            weight.Box(new Vector3(0,0.34f,0),new Vector3(0.30f,0.12f,0.12f),MeshBuilder.Flat(Pal.Gold,5));
            weightMesh=AssetIO.SaveMesh(weight.ToMesh("BrassWeight"),Root+"/Models/Puzzle/BrassWeight.asset");
            var tray=new MeshBuilder(904);
            tray.BevelBox(new Vector3(0,0.1f,0),new Vector3(2.6f,0.2f,1.8f),0.06f,MeshBuilder.Flat(Pal.Gold,4));
            trayMesh=AssetIO.SaveMesh(tray.ToMesh("BalanceTray"),Root+"/Models/Puzzle/BalanceTray.asset");
            for(int stage=1;stage<=3;stage++) BakeChapter(stage);
            // Limit the active dispenser output while preserving the course clone component.
            string path=Root+"/Prefabs/Puzzle/CrateDispenser.prefab";
            if(File.Exists(path))
            {
                var go=PrefabUtility.LoadPrefabContents(path);
                try {foreach(var c in go.GetComponentsInChildren<HitAndClone>(true)) c.maxActiveClones=1; PrefabUtility.SaveAsPrefabAsset(go,path);}
                finally {PrefabUtility.UnloadPrefabContents(go);}
            }
            AssetDatabase.SaveAssets();
        }

        static GameObject Visual(string name, Mesh mesh, Transform parent, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=position;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=atlas;
            return go;
        }

        static void Sign(Transform parent, string name, Vector3 position, string caption)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);go.transform.localPosition=position;
            go.AddComponent<CameraFacing>();
            go.AddComponent<WaygateSign>().caption=caption;
        }

        [MenuItem("Tools/Puzzle Game/Refresh chapter clues")]
        public static void RefreshClues()
        {
            for (int stage = 1; stage <= 3; stage++)
            {
                string path = Root + "/Prefabs/Waygates/Chapter" + stage + ".prefab";
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    SetChapterClues(prefab.GetComponent<WaygateChapter>(), prefab.transform.Find("Balanced mechanisms"));
                    PrefabUtility.SaveAsPrefabAsset(prefab, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
        }

        static void SetChapterClues(WaygateChapter chapter, Transform group)
        {
            if (chapter.stage == 1)
            {
                group.Find("Windmill clue").GetComponent<WaygateSign>().caption =
                    "Follow the engraved arrows\nWildrose turns both vanes\nBluebell turns alone";
                chapter.rotors[0].Find("Interaction").GetComponent<WaygateSign>().caption = "Wildrose\nE turn both vanes";
                chapter.rotors[1].Find("Interaction").GetComponent<WaygateSign>().caption = "Bluebell\nE turn this vane only";
            }
            else if (chapter.stage == 2)
            {
                group.Find("Scale clue").GetComponent<WaygateSign>().caption =
                    "5 kg and level\nThe heavy weight sits closer to the center\nStand beside a socket and press E";
                AddSocketLabel(chapter.scaleTray, "A", WaygateChapter.FarLeftSocketX);
                AddSocketLabel(chapter.scaleTray, "B", WaygateChapter.NearRightSocketX);
                AddSocketLabel(chapter.scaleTray, "C", WaygateChapter.FarRightSocketX);
            }
            else
            {
                group.Find("Light clue").GetComponent<WaygateSign>().caption =
                    "Crescent > Star > Sun\nThe lock answers to gold light\nE turn a mirror | Q reset";
                chapter.rotors[2].Find("Interaction").GetComponent<WaygateSign>().caption = "Sun\nE turn the two-faced mirror";
                var serialized = new SerializedObject(chapter);
                serialized.FindProperty("sunbeamMaterial").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_Crystal_Gold.mat");
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void AddSocketLabel(Transform tray, string label, float x)
        {
            if (!tray.Find("Socket " + label))
                Sign(tray, "Socket " + label, new Vector3(x, 0.36f, -0.75f), label);
        }

        static void BakeChapter(int stage)
        {
            string path=Root+"/Prefabs/Waygates/Chapter"+stage+".prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var chapter=root.GetComponent<WaygateChapter>();
                var old=root.transform.Find("Balanced mechanisms");
                if(old) Object.DestroyImmediate(old.gameObject);
                var group=new GameObject("Balanced mechanisms").transform;group.SetParent(root.transform,false);
                var pads=root.GetComponentsInChildren<WaygatePad>(true).Where(p=>p.station>=0).OrderBy(p=>p.station).ToArray();
                chapter.stations=pads.Select(p=>p.transform).ToArray();
                chapter.rotors=Array.Empty<Transform>();chapter.weights=Array.Empty<CarryWeight>();chapter.rays=Array.Empty<LineRenderer>();
                foreach(var pad in pads)
                {
                    var trigger=pad.GetComponent<Collider>(); if(trigger) trigger.enabled=false;
                    foreach(Transform t in pad.transform.parent)
                        if(t.name=="Inscription "+chapter.stationNames[pad.station]) t.gameObject.SetActive(false);
                    else if(t.name=="SwitchButton") t.gameObject.SetActive(false);
                }
                if(stage==2)
                {
                    var tray=Visual("Weighing tray",trayMesh,group,new Vector3(0,0,2f));
                    var col=tray.AddComponent<BoxCollider>();col.center=Vector3.up*0.1f;col.size=new Vector3(2.6f,.2f,1.8f);
                    chapter.scaleTray=tray.transform;
                    chapter.weights=new CarryWeight[3];
                    for(int i=0;i<3;i++)
                    {
                        Vector3 p=root.transform.InverseTransformPoint(pads[i].transform.position);
                        var go=Visual((1<<i)+" kg weight",weightMesh,group,p+Vector3.up*0.45f);
                        var box=go.AddComponent<BoxCollider>();box.size=Vector3.one*0.55f;
                        box.sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Root+"/Materials/Physics/PM_Crate.asset");
                        var body=go.AddComponent<Rigidbody>();body.mass=1<<i;body.constraints=RigidbodyConstraints.FreezeRotation;
                        body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                        var carry=go.AddComponent<CarryWeight>();carry.kilograms=1<<i;chapter.weights[i]=carry;
                        Sign(go.transform,"Weight label",new Vector3(0,0.65f,0),(1<<i)+" kg\nE lift");
                    }
                    Sign(group,"Scale clue",new Vector3(0,2.6f,2f),"5 kg target\nE carry / place\nQ recall all weights");
                }
                else
                {
                    chapter.rotors=new Transform[pads.Length];
                    for(int i=0;i<pads.Length;i++)
                    {
                        var rotor=Visual(stage==1?"Wind vane":"Mirror",stage==1?dialMesh:mirrorMesh,group,root.transform.InverseTransformPoint(pads[i].transform.position));
                        chapter.rotors[i]=rotor.transform;
                        Sign(rotor.transform,"Interaction",new Vector3(0,2.8f,0),chapter.stationNames[i]+"\nE turn 90 degrees");
                    }
                    if(stage==1)
                    {
                        Sign(group,"Windmill clue",new Vector3(0,3.7f,1f),"Wildrose points to Bluebell\nBluebell points to the windmill");
                        // Engraved golden arrows let the player solve this spatially.
                        for(int i=0;i<2;i++)
                        {
                            var target=Visual("Engraved direction",dialMesh,group,root.transform.InverseTransformPoint(pads[i].transform.position)+new Vector3(1.3f,-0.6f,0));
                            target.transform.localScale=Vector3.one*0.5f;target.transform.localRotation=Quaternion.Euler(0,i==0?90:270,0);
                        }
                    }
                    else
                    {
                        var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/M_Glow_Cyan.mat");
                        chapter.rays=new LineRenderer[3];
                        for(int i=0;i<3;i++)
                        {
                            var beam=new GameObject("Reflected beam "+i);beam.transform.SetParent(group,false);
                            var line=beam.AddComponent<LineRenderer>();line.sharedMaterial=material;line.positionCount=2;
                            line.startWidth=line.endWidth=0.10f;line.useWorldSpace=true;line.shadowCastingMode=ShadowCastingMode.Off;
                            chapter.rays[i]=line;
                        }
                        var source=new GameObject("Incoming starlight");source.transform.SetParent(group,false);
                        var incoming=source.AddComponent<LineRenderer>();incoming.sharedMaterial=material;
                        incoming.useWorldSpace=false;incoming.positionCount=2;incoming.startWidth=incoming.endWidth=0.10f;
                        incoming.SetPosition(0,new Vector3(0,1.55f,0));incoming.SetPosition(1,new Vector3(-15,1.55f,0));
                        var receiver=Visual("Beam receiver",mirrorMesh,group,new Vector3(0,0,12));
                        receiver.transform.localRotation=Quaternion.identity;
                        Sign(group,"Light clue",new Vector3(0,3.4f,1),"Trace the light\nCrescent > Star > Sun > receiver\nE rotate a mirror | Q reset");
                    }
                }
                var status=new GameObject("Puzzle status");status.transform.SetParent(group,false);status.transform.localPosition=new Vector3(0,1.25f,3.2f);
                status.AddComponent<CameraFacing>();
                var face=new GameObject("Readout");face.transform.SetParent(status.transform,false);
                face.transform.localRotation=Quaternion.Euler(0,180,0);
                var text=face.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize=54;text.characterSize=0.08f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
                face.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;chapter.statusLabel=text;
                status.SetActive(stage==2);
                SetChapterClues(chapter, group);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
        }
    }

}
