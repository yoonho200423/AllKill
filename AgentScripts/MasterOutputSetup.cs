using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class MasterOutputSetup
{
    public static string Run(){
        if(Application.isPlaying)throw new System.InvalidOperationException("Edit mode required");
        var listeners=Object.FindObjectsByType<AudioListener>();if(listeners.Length!=1)throw new System.InvalidOperationException("Expected one existing listener");
        var scene=listeners[0].gameObject.scene;if(scene.isDirty)throw new System.InvalidOperationException("Save unrelated scene edits first");
        string backup="MixOutputEvidence/SceneBefore.unity.txt";if(!File.Exists(backup))File.Copy(scene.path,backup);
        var output=listeners[0].GetComponent<MasterOutputLimiter>();if(output==null)output=listeners[0].gameObject.AddComponent<MasterOutputLimiter>();
        output.ceiling=.89f;output.lookaheadMs=5;output.releaseMs=80;
        EditorUtility.SetDirty(output);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Added one output stage to "+listeners[0].name+" in "+scene.path+"; individual settings untouched";
    }
}
