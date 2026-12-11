using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;

public sealed class EnemyLocomotionVisualCheck : MonoBehaviour
{
    public static string Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Requires Play Mode");
        new GameObject("Enemy locomotion visual inspection temporary").AddComponent<EnemyLocomotionVisualCheck>();
        return "Started";
    }
    IEnumerator Start()
    {
        var names = new[] {"Idle", "Walk", "Run"};
        var objects = new List<GameObject>();
        var camObject = new GameObject("Enemy locomotion inspection camera temporary");
        objects.Add(camObject);
        var cam = camObject.AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 42;
        var texture = new RenderTexture(1440, 810, 24); var image = new Texture2D(1440, 810, TextureFormat.RGB24, false);
        cam.targetTexture = texture;
        try
        {
            var actors = new List<Animator>();
            for (int i = 0; i < 3; i++)
            {
                var root = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"), new Vector3((i-1)*2.5f,.05f,-35),Quaternion.identity);
                root.name = names[i] + " visual sample"; objects.Add(root);
                root.GetComponent<EnemyAI>().enabled = false; root.GetComponent<EnemyVisionDisplay>().enabled = false;
                root.GetComponent<EnemyLocomotionAnimation>().enabled = false;
                var a = root.GetComponentInChildren<Animator>(); a.enabled = true; a.speed = 1;
                typeof(EnemyLocomotionAnimation).GetField("frozen",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(root.GetComponent<EnemyLocomotionAnimation>(),false);
                a.SetInteger("Gait", i); a.SetFloat("WalkRate", 1.5f/root.GetComponent<EnemyLocomotionAnimation>().walkReferenceSpeed);
                a.SetFloat("RunRate", 3f/root.GetComponent<EnemyLocomotionAnimation>().runReferenceSpeed);
                a.Play(names[i], 0, 0); actors.Add(a);
            }
            cam.transform.position = new Vector3(0,2.1f,-24.5f); cam.transform.LookAt(new Vector3(0,1.1f,-35));
            for (int frame = 0; frame < 3; frame++)
            {
                yield return new WaitForSecondsRealtime(.15f);
                yield return new WaitForEndOfFrame();
                foreach (var a in actors) typeof(EnemyLocomotionAnimation).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(a.GetComponentInParent<EnemyLocomotionAnimation>(),null);
                var old = RenderTexture.active;
                cam.Render(); RenderTexture.active = texture;
                image.ReadPixels(new Rect(0,0,1440,810),0,0); image.Apply();
                System.IO.File.WriteAllBytes("Logs/EnemyLocomotion/IdleWalkRun_" + frame + ".png",image.EncodeToPNG());
                RenderTexture.active = old;
            }
        }
        finally
        {
            cam.targetTexture = null; texture.Release(); Destroy(texture); Destroy(image);
            foreach (var o in objects) Destroy(o);
        }
        // Sample animated C-sector support height separately from the original NavMesh floor gap.
        var cs = FindObjectsByType<EnemyHealth>().Where(h => h.name == "Enemy_C1" || h.name == "Enemy_C2").ToArray();
        float min = 99, max = -99, maxBase = -99, minOffset = 99, maxOffset = -99;
        int samples = 0;
        var mesh = new Mesh();
        float deadline = Time.realtimeSinceStartup + 12;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForEndOfFrame();
            foreach (var h in cs)
            {
                var r = (SkinnedMeshRenderer)h.bodyRenderer; r.BakeMesh(mesh);
                float foot = mesh.vertices.Min(v => r.transform.TransformPoint(v).y);
                float baseGap = h.transform.position.y - .05f;
                min = Mathf.Min(min, foot); max = Mathf.Max(max, foot); maxBase = Mathf.Max(maxBase, baseGap);
                minOffset = Mathf.Min(minOffset, foot-baseGap); maxOffset = Mathf.Max(maxOffset, foot-baseGap); samples++;
            }
            yield return new WaitForSecondsRealtime(.05f);
        }
        Destroy(mesh);
        System.IO.File.WriteAllText("Logs/EnemyLocomotion/CGround.json", Newtonsoft.Json.JsonConvert.SerializeObject(new {samples,minFootY=min,maxFootY=max,maxNavMeshGap=maxBase,minAnimationOffset=minOffset,maxAnimationOffset=maxOffset},Newtonsoft.Json.Formatting.Indented));
    }
}
