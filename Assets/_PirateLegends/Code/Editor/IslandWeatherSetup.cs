using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using PirateLegends.World;

public static class IslandWeatherSetup
{
    const string Root="Assets/_PirateLegends/Art/Environment/IslandWeather";
    static readonly List<IslandLightRig.Lamp> lamps=new List<IslandLightRig.Lamp>();
    static Transform rig;
    static Material rainMaterial,fireMaterial;
    static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;int i=p.LastIndexOf('/');Folder(p.Substring(0,i));AssetDatabase.CreateFolder(p.Substring(0,i),p.Substring(i+1));}
    static Material Material(string name,string shader)
    {
        string path=Root+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}m.name=name;return m;
    }
    static Light Lamp(Transform parent,Vector3 localPosition,string name,float range,float intensity,bool shadows,Renderer bulb=null)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=localPosition;
        var l=go.AddComponent<Light>();l.type=shadows?LightType.Spot:LightType.Point;
        l.color=new Color(1,.68f,.34f);l.intensity=intensity;l.range=range;l.renderMode=LightRenderMode.ForcePixel;
        l.shadows=LightShadows.None;l.shadowBias=.04f;l.shadowNormalBias=.2f;
        if(shadows){l.spotAngle=145;l.innerSpotAngle=100;go.transform.localRotation=Quaternion.Euler(90,0,0);}
        var item=new IslandLightRig.Lamp{light=l,intensity=intensity,shadows=shadows,bulb=bulb};
        if(bulb)for(int i=0;i<bulb.sharedMaterials.Length;i++)if(bulb.sharedMaterials[i].name=="SI_Ember")item.emissionSlot=i;
        lamps.Add(item);return l;
    }
    static ParticleSystem Fire(Transform parent,Vector3 localPosition,float scale)
    {
        var go=new GameObject("Llama_calida");go.transform.SetParent(parent,false);go.transform.localPosition=localPosition;
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.playOnAwake=true;main.maxParticles=32;main.startLifetime=new ParticleSystem.MinMaxCurve(.30f,.65f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.35f,.8f);main.startSize=new ParticleSystem.MinMaxCurve(.12f*scale,.30f*scale);
        main.startColor=new Color(1,.7f,.25f,.8f);main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=10;shape.radius=.07f*scale;shape.rotation=new Vector3(-90,0,0);
        var emission=ps.emission;emission.rateOverTime=22;
        var color=ps.colorOverLifetime;color.enabled=true;
        var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.85f,.3f),0),new GradientColorKey(new Color(1,.2f,.015f),.8f)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.12f),new GradientAlphaKey(0,1)});color.color=gradient;
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        var r=go.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=fireMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        return ps;
    }
    static void ParticleMaterials()
    {
        foreach(string name in new[]{"T_RainDrop.png","T_Flame.png"})
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(Root+"/"+name);imp.alphaIsTransparency=true;imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=true;imp.SaveAndReimport();
        }
        foreach(string name in new[]{"MAT_Rain","MAT_Flame"})
        {
            var m=Material(name,"Universal Render Pipeline/Particles/Unlit");
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+(name=="MAT_Rain"?"/T_RainDrop.png":"/T_Flame.png")));
            m.SetColor("_BaseColor",name=="MAT_Rain"?new Color(.48f,.65f,.8f,.40f):new Color(2.5f,1.35f,.35f,1));
            EditorUtility.SetDirty(m);if(name=="MAT_Rain")rainMaterial=m;else fireMaterial=m;
        }
    }
    static ParticleSystem Rain(Transform player)
    {
        var go=new GameObject("Lluvia_local");go.transform.SetParent(rig);go.transform.position=player.position+Vector3.up*16;
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.playOnAwake=true;main.maxParticles=500;main.startLifetime=1.3f;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.025f,.045f);
        main.startColor=Color.white;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(28,.2f,28);
        var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=-1.1f;velocity.y=-18;velocity.z=.6f;
        var emission=ps.emission;emission.rateOverTime=0;
        var collision=ps.collision;collision.enabled=true;collision.type=ParticleSystemCollisionType.World;collision.quality=ParticleSystemCollisionQuality.Low;collision.enableDynamicColliders=false;collision.maxCollisionShapes=64;collision.lifetimeLoss=1;
        var color=ps.colorOverLifetime;color.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.12f),new GradientAlphaKey(.6f,.85f),new GradientAlphaKey(0,1)});color.color=g;
        var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=rainMaterial;renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=4;renderer.velocityScale=.04f;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        return ps;
    }
    static void Roof()
    {
        var cabin=GameObject.Find("Refugio_del_capitan").transform;
        foreach(int side in new[]{-1,1})
        {
            var go=new GameObject("Techo_colision_lluvia");go.transform.SetParent(cabin,false);go.transform.localPosition=new Vector3(side*2.23f,4.78f,-.25f);go.transform.localRotation=Quaternion.Euler(0,0,-side*21.3f);
            go.AddComponent<BoxCollider>().size=new Vector3(4.95f,.16f,7.4f);
        }
    }
    [MenuItem("Tools/Pirate Legends/Preparar noche y climas")]
    public static void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ArchipelagoPrototypeBuilder.ScenePath)throw new InvalidOperationException("Open island in Edit mode.");
        if(GameObject.Find("09_Clima_y_luces"))throw new InvalidOperationException("Weather rig already exists.");
        EditorSceneManager.SaveScene(scene,"Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Island_BeforeWeather_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        lamps.Clear();rig=new GameObject("09_Clima_y_luces").transform;
        ParticleMaterials();
        var sky=Material("MAT_IslandSky","PirateLegends/IslandSky");
        foreach(string n in new[]{"T_CloudNoise.png","T_Stars.png"})
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(Root+"/"+n);imp.sRGBTexture=false;imp.wrapMode=TextureWrapMode.Repeat;imp.mipmapEnabled=true;imp.filterMode=FilterMode.Trilinear;imp.maxTextureSize=n.Contains("Stars")?2048:512;imp.SaveAndReimport();
        }
        sky.SetTexture("_CloudMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/T_CloudNoise.png"));sky.SetTexture("_Stars",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/T_Stars.png"));RenderSettings.skybox=sky;
        var weather=UnityEngine.Object.FindAnyObjectByType<OceanWeather>();var player=GameObject.Find("Player_Fire_Exploracion").transform;
        var sources=new List<Renderer>();
        foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>())if(r.name.StartsWith("Farol_"))sources.Add(r);
        foreach(var r in sources)
        {
            bool indoor=r.name.Contains("mesa"),porch=r.name.Contains("porche");
            if(porch)r.transform.position+=Vector3.up*1.8f;
            r.shadowCastingMode=ShadowCastingMode.Off;
            var world=r.bounds.center-Vector3.up*r.bounds.size.y*.16f;
            var light=Lamp(r.transform,r.transform.InverseTransformPoint(world),"Luz_"+r.name,indoor?6:porch?8:6.3f,indoor?8:porch?12:3.3f,indoor||porch,r);
            if(indoor)light.type=LightType.Point;
        }
        // Keep the camp as a recognizable warm landmark at night.
        var camp=GameObject.Find("Campamento_de_llegada").transform;
        Fire(camp,new Vector3(0,.30f,0),1.2f);Lamp(camp,new Vector3(0,.8f,0),"Luz_fogata",7,5,false);
        var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/Archipelago/Materials/MAT_DockWood.mat");
        var terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();
        foreach(var p in new[]{new Vector2(5,-61),new Vector2(18,-43)})
        {
            var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);post.name="Antorcha_del_sendero";post.transform.SetParent(rig);float y=terrain.SampleHeight(new Vector3(p.x,0,p.y))+terrain.transform.position.y;
            post.transform.position=new Vector3(p.x,y+.9f,p.y);post.transform.localScale=new Vector3(.13f,.9f,.13f);post.GetComponent<Renderer>().sharedMaterial=wood;
            var flameRoot=new GameObject("Cabeza_antorcha").transform;flameRoot.SetParent(rig);flameRoot.position=new Vector3(p.x,y+1.85f,p.y);
            Fire(flameRoot,Vector3.zero,.75f);Lamp(flameRoot,Vector3.up*.15f,"Luz_antorcha",6.5f,4.2f,false);
        }
        // Add visible deck lanterns to the existing ship; keep its gameplay hierarchy.
        var ship=GameObject.Find("Barco_pirata_fondeado").transform;
        var lanternPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Environment/StarterIsland/Prefabs/SI_Lantern.prefab");
        foreach(var p in new[]{new Vector3(15.4f,7.15f,-105.2f),new Vector3(23.3f,7.15f,-105.2f)})
        {
            var floor=p;float highest=-100;
            foreach(var hit in Physics.RaycastAll(new Vector3(p.x,30,p.z),Vector3.down,35))if(hit.collider.transform.IsChildOf(ship)&&hit.normal.y>.75f)highest=Mathf.Max(highest,hit.point.y);
            if(highest> -50)floor.y=highest+.03f;
            var lamp=(GameObject)PrefabUtility.InstantiatePrefab(lanternPrefab);lamp.name="Farol_de_cubierta";lamp.transform.position=floor;lamp.transform.SetParent(ship,true);lamp.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            var renderer=lamp.GetComponent<Renderer>();Lamp(lamp.transform,new Vector3(0,.3f,0),"Luz_cubierta",6,3.7f,false,renderer);
        }
        var lightRig=rig.gameObject.AddComponent<IslandLightRig>();var so=new SerializedObject(lightRig);so.FindProperty("weather").objectReferenceValue=weather;
        var a=so.FindProperty("lamps");a.arraySize=lamps.Count;
        for(int i=0;i<lamps.Count;i++)
        {
            var entry=a.GetArrayElementAtIndex(i);entry.FindPropertyRelative("light").objectReferenceValue=lamps[i].light;entry.FindPropertyRelative("bulb").objectReferenceValue=lamps[i].bulb;
            entry.FindPropertyRelative("emissionSlot").intValue=lamps[i].emissionSlot;entry.FindPropertyRelative("intensity").floatValue=lamps[i].intensity;entry.FindPropertyRelative("shadows").boolValue=lamps[i].shadows;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        var rain=Rain(player);var ws=new SerializedObject(weather);ws.FindProperty("localLighting").objectReferenceValue=lightRig;ws.FindProperty("rain").objectReferenceValue=rain;ws.FindProperty("player").objectReferenceValue=player;
        ws.FindProperty("rainChance").floatValue=.06f;ws.FindProperty("dayLengthSeconds").floatValue=1800;ws.FindProperty("advanceClock").boolValue=true;ws.ApplyModifiedPropertiesWithoutUndo();
        Roof();
        var volumeGo=new GameObject("Resplandor_faroles");volumeGo.transform.SetParent(rig);var volume=volumeGo.AddComponent<Volume>();volume.isGlobal=true;volume.priority=10;
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/VP_IslandNight.asset");
        if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,Root+"/VP_IslandNight.asset");}
        Bloom bloom;if(!profile.TryGet(out bloom)){bloom=profile.Add<Bloom>();AssetDatabase.AddObjectToAsset(bloom,profile);}
        bloom.intensity.Override(.25f);bloom.threshold.Override(1.1f);bloom.scatter.Override(.55f);volume.sharedProfile=profile;EditorUtility.SetDirty(profile);
        foreach(var camera in UnityEngine.Object.FindObjectsByType<Camera>())
        {
            var data=camera.GetComponent<UniversalAdditionalCameraData>();if(data)data.renderPostProcessing=true;
        }
        weather.SetPreset(IslandWeatherPreset.NightClear,true);EditorUtility.SetDirty(weather);EditorUtility.SetDirty(sky);
        DynamicGI.UpdateEnvironment();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("WEATHER_READY: six presets, 30-minute day cycle, 6% rain rolls, lamps="+lamps.Count+", max active local lights=8, max local shadow lights=2.");
    }
}
