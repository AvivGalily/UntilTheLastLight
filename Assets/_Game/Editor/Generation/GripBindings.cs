using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    // ForestArt places unlinked FBX clones. A reimport alone updates their meshes
    // but leaves the previous rest pose in older scenes. Keep component references
    // and custom materials when only the arm and finger poses have changed.
    public static class GripBindings
    {
        [MenuItem("Last Light/Player/Refresh imported grip poses")]
        public static void Install()
        {
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            foreach(var name in new[]{"Player","HunterVehicle"})
            {
                string path=ProjectSetup.Root+"/Prefabs/"+name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try{Refresh(root);PrefabUtility.SaveAsPrefabAsset(root,path);}
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            foreach(var name in new[]{"MechanicsTest","ForestGame"})
            {
                var scene=EditorSceneManager.OpenScene(ProjectSetup.Root+"/Scenes/"+name+".unity");
                foreach(var root in scene.GetRootGameObjects())Refresh(root);
                if(!EditorSceneManager.SaveScene(scene))throw new BuildFailedException("Cannot save "+name);
            }
            Debug.Log("Rebound player and driver in both prefabs and scenes.");
        }
        public static void Refresh(GameObject root)
        {
            foreach(var arm in root.GetComponentsInChildren<FirstPersonArm>(true))
            {
                if(!arm.name.StartsWith("player_")||!arm.name.EndsWith("_hand_01"))continue;
                CopyRestPose(arm.transform,arm.name);
                arm.Bind();arm.Pose();
            }
            foreach(var hands in root.GetComponentsInChildren<SteeringWheelHands>(true))
            {
                if(!hands.driver)continue;
                hands.wheel.localRotation=Quaternion.Euler(18,0,0);
                CopyRestPose(hands.driver.transform,"intro_driver_01");
                hands.driver.Bind();hands.driver.Pose();
            }
        }
        static void CopyRestPose(Transform placement,string id)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Meshes/"+id+".fbx");
            var instance=placement.Find(id+"(Clone)");
            if(!source||!instance)throw new BuildFailedException("Missing grip model "+id);
            var copy=new Dictionary<Transform,Transform>();
            void Visit(Transform src,Transform dst)
            {
                copy.Add(src,dst);
                dst.SetLocalPositionAndRotation(src.localPosition,src.localRotation);
                dst.localScale=src.localScale;
                foreach(Transform child in src)
                {
                    var target=dst.Find(child.name);
                    if(!target)throw new BuildFailedException("Missing "+id+" joint "+child.name+". Run Install equipment grips only.");
                    Visit(child,target);
                }
            }
            Visit(source.transform,instance);
            foreach(var src in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var dst=copy[src.transform].GetComponent<SkinnedMeshRenderer>();
                dst.sharedMesh=src.sharedMesh;
                dst.bones=Array.ConvertAll(src.bones,b=>b?copy[b]:null);
                dst.rootBone=src.rootBone?copy[src.rootBone]:null;
                dst.updateWhenOffscreen=true;
            }
        }
    }
}
