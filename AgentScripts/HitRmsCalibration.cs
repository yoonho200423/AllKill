using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class HitRmsCalibration
{
    public static double Rms(AudioClip c) { c.LoadAudioData();var d=new float[c.samples*c.channels];if(!c.GetData(d,0))throw new Exception("PCM unavailable");return Math.Sqrt(d.Sum(x=>(double)x*x)/(c.frequency*c.channels*1.5)); }
    public static string Run()
    {
        if(Application.isPlaying)throw new Exception("Edit mode required");
        var rifle=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponent<PlayerWeaponAudio>();
        double reference=Rms(rifle.shotClip)*rifle.shotVolume*rifle.mixGain;
        var lines=new System.Collections.Generic.List<string>{"Fixed 1.5-second stereo PCM RMS, short clips padded with silence; no spatial attenuation; listener gain 1; no mixer", "Rifle RMS="+reference+" target="+reference*.75};
        foreach(var path in new[]{"Assets/Prefabs/Player.prefab","Assets/Prefabs/BasicRangedEnemy.prefab"}) {
            var root=PrefabUtility.LoadPrefabContents(path);
            try {var a=root.GetComponent<DamageImpactAudio>();float old=a.gain;a.gain=(float)(reference*.75/(Rms(a.clip)*a.volume));
                var d=new float[a.clip.samples*a.clip.channels];a.clip.GetData(d,0);
                lines.Add(path+" clip="+AssetDatabase.GetAssetPath(a.clip)+" length="+a.clip.length+" volume="+a.volume+" gain="+old+" -> "+a.gain+" RMS="+Rms(a.clip)*a.volume*a.gain+" Peak="+d.Max(x=>Math.Abs(x))*a.volume*a.gain);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally {PrefabUtility.UnloadPrefabContents(root);}
        }
        AssetDatabase.SaveAssets();File.WriteAllLines("HitRmsEvidence/Calibration.txt",lines);return string.Join("\n",lines);
    }
}
