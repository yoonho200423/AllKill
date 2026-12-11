using System;
using UnityEngine;
using UnityEditor;

public static class EnemyPistolSetup
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Requires Edit Mode.");
        const string path="Assets/Prefabs/BasicRangedEnemy.prefab";
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Weapons/Pistol/AllKill_Pistol.fbx");
        if(source==null || source.GetComponentsInChildren<Collider>(true).Length!=0) throw new InvalidOperationException("Missing FBX or unexpected weapon collider.");
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var animator=root.GetComponentInChildren<Animator>();
            var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            if(hand.Find("WeaponSocket")!=null) throw new InvalidOperationException("Weapon already attached.");
            var socket=new GameObject("WeaponSocket").transform; socket.SetParent(hand,false);
            var pistol=(GameObject)PrefabUtility.InstantiatePrefab(source,socket); pistol.name="PistolModel";
            var grip=pistol.transform.Find("Grip_Right");
            var muzzle=pistol.transform.Find("Muzzle");
            if(grip==null||muzzle==null)throw new InvalidOperationException("Required FBX markers absent.");
            var sourceGrip=source.transform.TransformPoint(source.transform.Find("Grip_Right").localPosition);
            var handRotation=Quaternion.Euler(85,180,180);
            float scale=hand.lossyScale.x;
            socket.localScale=Vector3.one/scale;
            socket.localRotation=Quaternion.Inverse(handRotation);
            socket.localPosition=Quaternion.Inverse(handRotation)*(new Vector3(0,-.035f,.065f)-sourceGrip)/scale;
            // Original imported transforms remain intact. New marker corrects Blender -Y barrel to Unity +Z.
            var visual=new GameObject("VisualMuzzle").transform;visual.SetParent(pistol.transform,false);
            visual.localPosition=muzzle.localPosition;visual.localRotation=Quaternion.Euler(90,0,0);
            var left=new GameObject("LeftHandGrip").transform;left.SetParent(socket,false);
            // Supporting wrist behind and to the left of the right-hand grip; mitten wraps the palm.
            left.localPosition=sourceGrip+new Vector3(-.065f,.035f,-.045f);
            var pose=root.AddComponent<EnemyPistolPose>();pose.animator=animator;pose.weaponSocket=socket;pose.visualMuzzle=visual;pose.leftHandGrip=left;
            PrefabUtility.SaveAsPrefabAsset(root,path);
            return "Saved pistol, socket, support grip and visual-only muzzle; gameplay Muzzle unchanged.";
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
}
