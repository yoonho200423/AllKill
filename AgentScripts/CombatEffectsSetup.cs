using UnityEngine;
using UnityEditor;
public static class CombatEffectsSetup
{
    public static string Run()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Edit Mode required");
        System.IO.Directory.CreateDirectory("Assets/Prefabs/CombatEffects");
        System.IO.Directory.CreateDirectory("Assets/Materials/CombatEffects");
        var texture = new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++)
        { float r=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31.5f; texture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),1.5f))); }
        texture.Apply();
        System.IO.File.WriteAllBytes("Assets/Materials/CombatEffects/SoftBurst.png",texture.EncodeToPNG());
        Object.DestroyImmediate(texture); AssetDatabase.Refresh();
        var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CombatEffects/Burst.mat") ?? new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/CombatEffects/SoftBurst.png"));
        material.SetColor("_BaseColor",Color.white);
        material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);
        material.SetFloat("_SrcBlend",5); material.SetFloat("_DstBlend",10);material.SetFloat("_ZWrite",0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue=3000;
        if(!AssetDatabase.Contains(material)) AssetDatabase.CreateAsset(material,"Assets/Materials/CombatEffects/Burst.mat"); else EditorUtility.SetDirty(material);
        var rifle=Make("RifleMuzzle",.08f,12,.20f,2.2f,new Color(1,.72f,.12f),12,material);
        var pistol=Make("PistolMuzzle",.10f,9,.14f,1.7f,new Color(1,.8f,.22f),15,material);
        var hit=Make("CharacterHit",.15f,12,.22f,2.3f,new Color(1,.15f,.12f),65,material);
        var surface=Make("SurfaceImpact",.25f,16,.16f,2.8f,new Color(.55f,.85f,1),70,material);
        foreach(var path in new[]{"Assets/Prefabs/Player.prefab","Assets/Prefabs/BasicRangedEnemy.prefab"})
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try {var fx=root.GetComponent<WeaponCombatEffects>() ?? root.AddComponent<WeaponCombatEffects>();
                fx.muzzlePrefab=path.Contains("Player")?rifle:pistol;fx.characterHitPrefab=hit;fx.surfaceHitPrefab=surface;
                PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        AssetDatabase.SaveAssets();
        return "Created four particle prefabs, procedural soft texture/material, bound both character prefabs.";
    }
    static CombatParticleEffect Make(string name,float duration,int count,float size,float speed,Color color,float angle,Material material)
    {
        var go=new GameObject(name);var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.duration=duration;main.loop=false;main.playOnAwake=false;main.startLifetime=duration;
        main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.3f,speed);main.startSize=new ParticleSystem.MinMaxCurve(size*.5f,size);
        main.startColor=color;main.maxParticles=32;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.useUnscaledTime=true;
        var emission=ps.emission;emission.enabled=false;
        var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=angle;shape.radius=.012f;
        var col=ps.colorOverLifetime;col.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(color,0),new GradientColorKey(color,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.45f),new GradientAlphaKey(0,1)});col.color=gradient;
        var sz=ps.sizeOverLifetime;sz.enabled=true;sz.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,.2f));
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.renderMode=ParticleSystemRenderMode.Billboard;
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        var effect=go.AddComponent<CombatParticleEffect>();effect.lifetime=duration;effect.particleCount=count;
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,"Assets/Prefabs/CombatEffects/"+name+".prefab");Object.DestroyImmediate(go);
        return prefab.GetComponent<CombatParticleEffect>();
    }
}



