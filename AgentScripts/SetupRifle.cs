using UnityEngine;
using UnityEditor;
using System.Linq;
public static class SetupRifle
{
    public static string Run()
    {
        const string path = "Assets/Prefabs/Player.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var animator = root.GetComponentInChildren<Animator>();
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand.Find("WeaponSocket")) return "Already configured";
            var socket = new GameObject("WeaponSocket").transform;
            socket.SetParent(hand, false);
            var rifle = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Weapons/Rifle/AllKill_Rifle.fbx"), socket);
            rifle.name = "RifleModel";
            float scale = .85f / animator.transform.localScale.x;
            rifle.transform.localScale = Vector3.one * scale;
            var right = rifle.transform.Find("Grip_Right");
            var sourceLeft = rifle.transform.Find("Grip_Left");
            var grip = new GameObject("LeftHandGrip").transform;
            grip.SetParent(rifle.transform, false);
            grip.localPosition = sourceLeft.localPosition + new Vector3(-.10f, .06f, -.035f);
            var muzzle = new GameObject("VisualMuzzle").transform;
            muzzle.SetParent(rifle.transform, false);
            muzzle.localPosition = rifle.transform.Find("Muzzle").localPosition;
            muzzle.localRotation = Quaternion.Euler(90, 0, 0);
            var handRotation = Quaternion.Euler(0,180,180);
            socket.localRotation = Quaternion.Inverse(handRotation);
            var gripInSocket = socket.InverseTransformPoint(right.position);
            socket.localPosition = Quaternion.Inverse(handRotation) * (new Vector3(0,-.045f,.02f) / animator.transform.localScale.x - gripInSocket);
            var pose = root.AddComponent<PlayerRiflePose>();
            pose.animator=animator; pose.weapon=root.GetComponent<PlayerWeapon>();
            pose.weaponSocket=socket;pose.leftHandGrip=grip;pose.visualMuzzle=muzzle;
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)) if(r.name=="PrototypeRifle_Visual") r.enabled=false;
            PrefabUtility.SaveAsPrefabAsset(root,path);
            return "Saved rifle and pose; source FBX unchanged; gameplay muzzle unchanged";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
