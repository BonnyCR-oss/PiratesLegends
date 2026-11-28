using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Handmade Blender nature kit, normalized metres, reusable LOD prefabs.</summary>
public static class IslandNatureUpgrade
{
    const string Root="Assets/_PirateLegends/Art/Environment/IslandNature";
    static Terrain terrain;
    static Transform root,palms,rocks,undergrowth;
    static Material foliage,stone;
    static System.Random random;
    static readonly Vector2[] Harbor={new Vector2(8,-74),new Vector2(8,-58),new Vector2(12,-48),new Vector2(21,-39),new Vector2(30,-34),new Vector2(30,-30)};
    static readonly Vector2[] Trail={new Vector2(15,-45),new Vector2(5,-40),new Vector2(-4,-37),new Vector2(-14,-22),new Vector2(-25,-5),new Vector2(-13,7),new Vector2(-34,14),new Vector2(-28,23)};
    static float R(float a,float b){return Mathf.Lerp(a,b,(float)random.NextDouble());}
    static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;int i=p.LastIndexOf('/');Folder(p.Substring(0,i));AssetDatabase.CreateFolder(p.Substring(0,i),p.Substring(i+1));}
    static Transform Group(string n,Transform p){var g=new GameObject(n);g.transform.SetParent(p,false);return g.transform;}
    static float Height(Vector2 p){return terrain.SampleHeight(new Vector3(p.x,0,p.y))+terrain.transform.position.y;}
    static Vector3 Ground(Vector2 p,float offset=0){return new Vector3(p.x,Height(p)+offset,p.y);}
    static float Distance(Vector2 p,Vector2[] path)
    {
        float v=1000;for(int i=1;i<path.Length;i++){var a=path[i-1];var d=path[i]-a;v=Mathf.Min(v,Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude)));}return v;
    }
    static bool Clear(Vector2 p,float margin)
    {
        if(Distance(p,Harbor)<margin+1.8f||Distance(p,Trail)<margin+1.25f)return false;
        if(Mathf.Abs(p.x-30)<5.5f+margin&&Mathf.Abs(p.y+27)<6.8f+margin)return false;
        if(Vector2.Distance(p,new Vector2(-4,-37))<4.5f+margin)return false;
        return true;
    }
    static void Materials()
    {
        string p=Root+"/T_NatureGrain.png";var imp=(TextureImporter)AssetImporter.GetAtPath(p);imp.sRGBTexture=false;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Repeat;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=4;imp.maxTextureSize=256;imp.SaveAndReimport();
        foreach(string id in new[]{"Foliage","Stone"})
        {
            string path=Root+"/Materials/MAT_"+id+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("PirateLegends/IslandNature"));AssetDatabase.CreateAsset(m,path);}m.name="MAT_"+id;
            m.SetColor("_BaseColor",id=="Foliage"?new Color(.78f,.88f,.72f):Color.white);m.SetTexture("_DetailTex",AssetDatabase.LoadAssetAtPath<Texture2D>(p));m.SetFloat("_Wind",id=="Foliage"?.14f:0);
            m.SetFloat("_Translucency",id=="Foliage"?.16f:0);m.SetFloat("_Grain",id=="Foliage"?.15f:.48f);m.SetFloat("_Cull",id=="Foliage"?0:2);
            m.enableInstancing=true;EditorUtility.SetDirty(m);if(id=="Foliage")foliage=m;else stone=m;
        }
    }
    static Mesh BakeMesh(string id)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/"+id+".fbx");
        if(!source)throw new InvalidOperationException("Missing Blender source "+id);
        var f=source.GetComponentInChildren<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name=id;
        var matrix=f.transform.localToWorldMatrix;mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();var normals=matrix.inverse.transpose;
        mesh.normals=mesh.normals.Select(n=>normals.MultiplyVector(n).normalized).ToArray();mesh.RecalculateBounds();var b=mesh.bounds;b.Expand(.5f);mesh.bounds=b;
        string path=Root+"/Meshes/"+id+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static void Prefab(string id,int levels)
    {
        bool isRock=id.StartsWith("Rock")||id.StartsWith("Pebble");bool isPalm=id.StartsWith("Palm");var go=new GameObject(id);var lods=new List<LOD>();Mesh low=null;
        for(int l=0;l<levels;l++)
        {
            var mesh=BakeMesh(id+"_LOD"+l);low=mesh;var child=Group("LOD"+l,go.transform).gameObject;child.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=child.AddComponent<MeshRenderer>();r.sharedMaterial=isRock?stone:foliage;
            r.shadowCastingMode=(isPalm||isRock)?ShadowCastingMode.On:ShadowCastingMode.Off;r.receiveShadows=true;
            float screenHeight=l==0&&levels==2?(isPalm?.22f:isRock?.09f:.045f):(isPalm?.008f:isRock?.004f:.012f);
            lods.Add(new LOD(screenHeight,new Renderer[]{r}));
        }
        var group=go.AddComponent<LODGroup>();group.SetLODs(lods.ToArray());group.RecalculateBounds();
        if(isRock&&!id.StartsWith("Pebble"))go.AddComponent<MeshCollider>().sharedMesh=low;
        if(isPalm)
        {
            int v=int.Parse(id.Substring(id.Length-1));float h=new[]{7.6f,8.5f,6.4f}[v],lean=-new[]{1.4f,2.2f,-1.0f}[v];
            for(int i=0;i<2;i++)
            {
                float a=i*.5f,b=(i+1)*.5f;var start=new Vector3(lean*a*a,h*a,-.30f*Mathf.Sin(a*2.7f));var end=new Vector3(lean*b*b,h*b,-.30f*Mathf.Sin(b*2.7f));
                var col=Group("Tronco_colision_"+i,go.transform);col.localPosition=(start+end)*.5f;col.localRotation=Quaternion.FromToRotation(Vector3.up,end-start);
                var capsule=col.gameObject.AddComponent<CapsuleCollider>();capsule.radius=i==0?.24f:.19f;capsule.height=(end-start).magnitude+.2f;
            }
        }
        PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/"+id+".prefab");UnityEngine.Object.DestroyImmediate(go);
    }
    public static void RefreshAssets()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit mode.");
        Materials();for(int i=0;i<3;i++)Prefab("Palm_"+i,2);for(int i=0;i<4;i++)Prefab("Rock_"+i,2);for(int i=0;i<4;i++)Prefab("Plant_"+i,2);Prefab("PebbleCluster",1);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
    static GameObject Place(string id,Vector3 position,Transform parent,float yaw,float scale=1)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+id+".prefab");var go=(GameObject)PrefabUtility.InstantiatePrefab(source);
        go.transform.SetParent(parent);go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*scale;return go;
    }
    static void PlantCluster(Vector2 p,int kind,int count,float radius)
    {
        for(int j=0;j<count;j++)
        {
            float angle=R(0,Mathf.PI*2),r=R(0,radius);var q=p+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
            float height=Height(q),slope=terrain.terrainData.GetSteepness((q.x+128)/256,(q.y+128)/256);
            if(height<2.0f||height>23||slope>31||!Clear(q,.65f))continue;
            var plant=Place("Plant_"+kind,Ground(q,-.025f),undergrowth,R(0,360),R(.7f,1.4f));
            var normal=terrain.terrainData.GetInterpolatedNormal((q.x+128)/256,(q.y+128)/256);plant.transform.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),.55f)*plant.transform.rotation;
        }
    }
    static void ReplaceNature()
    {
        var old=GameObject.Find("04_Rocas_y_palmeras").transform;var set=GameObject.Find("07_Refugio_y_vida_isla").transform;
        var originals=new List<Transform>();foreach(Transform t in old)if(!t.name.StartsWith("Islote"))originals.Add(t);
        foreach(Transform t in set)if(t.name=="Palmera_de_ambiente"||t.name=="Vegetacion_baja"||t.name=="Afloramiento_de_la_cresta")originals.Add(t);
        var positions=new List<Vector2>();int pi=0,ri=0;
        foreach(var t in originals)
        {
            var p=new Vector2(t.position.x,t.position.z);
            if(t.name.StartsWith("Palmera"))
            {
                t.gameObject.SetActive(false);
                if(!Clear(p,2.5f)||positions.Any(q=>Vector2.Distance(q,p)<6))continue;
                positions.Add(p);var palm=Place("Palm_"+(pi++%3),Ground(p,-.06f),palms,R(0,360),R(.88f,1.17f));
                PlantCluster(p,pi%2,3,2.3f);PlantCluster(p,2,4,3.4f);
            }
            else if(t.name.StartsWith("Roca")||t.name.StartsWith("Afloramiento"))
            {
                var renderer=t.GetComponent<Renderer>();if(!renderer){t.gameObject.SetActive(false);continue;}var size=renderer.bounds.size;t.gameObject.SetActive(false);
                if(!Clear(p,.5f))continue;
                int variant=ri++%4;var rock=Place("Rock_"+variant,Ground(p,-size.y*.16f),rocks,t.eulerAngles.y);
                var bounds=rock.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                rock.transform.localScale=new Vector3(size.x/Mathf.Max(.1f,bounds.size.x-.5f),size.y/Mathf.Max(.1f,bounds.size.y-.5f),size.z/Mathf.Max(.1f,bounds.size.z-.5f));
                rock.transform.localRotation*=Quaternion.Euler(R(-7,7),0,R(-5,5));
                if(Height(p)>3&&Height(p)<18)PlantCluster(p,3,3,Mathf.Max(size.x,size.z)*.6f);
            }
            else t.gameObject.SetActive(false);
        }
        // Planted groups frame the arrival, refuge and camp rather than a uniform scatter.
        var groves=new[]{new Vector2(-17,-48),new Vector2(-26,-38),new Vector2(44,-30),new Vector2(48,-18),new Vector2(-40,-39),new Vector2(62,-22),new Vector2(-58,3),new Vector2(22,46),new Vector2(-15,60)};
        foreach(var p in groves)
        {
            if(Clear(p,2.5f)&&!positions.Any(q=>Vector2.Distance(p,q)<7))
            {positions.Add(p);Place("Palm_"+(pi++%3),Ground(p,-.06f),palms,R(0,360),R(.9f,1.2f));}
            PlantCluster(p,0,4,3.1f);PlantCluster(p,1,3,2.9f);PlantCluster(p,2,6,4.1f);
        }
        // Mixed understory islands, with grass along the outside of path bends.
        for(int i=0;i<64;i++)
        {
            var p=new Vector2(R(-90,90),R(-62,88));float h=Height(p);if(h<3.5f||h>18||!Clear(p,2.4f))continue;
            PlantCluster(p,i%4,3,1.8f);PlantCluster(p,2,3,2.3f);
        }
        foreach(var path in new[]{Harbor,Trail})for(int i=1;i<path.Length;i++)
        {
            var delta=path[i]-path[i-1];var side=new Vector2(-delta.y,delta.x).normalized;
            for(float t=.2f;t<1;t+=.25f)foreach(int sign in new[]{-1,1})PlantCluster(Vector2.Lerp(path[i-1],path[i],t)+side*sign*3.5f,2,3,.65f);
        }
        for(int i=0;i<26;i++)
        {
            float a=R(0,Mathf.PI*2);var p=new Vector2(Mathf.Cos(a)*R(87,101),Mathf.Sin(a)*R(75,88));float h=Height(p);
            if(h<.35f||h>4.5f||!Clear(p,1))continue;Place("PebbleCluster",Ground(p,-.02f),rocks,R(0,360),R(.8f,1.8f));
        }
        Debug.Log("NATURE_READY: palms="+pi+", rocks="+ri+", plants="+undergrowth.childCount+", shared materials=2, LOD enabled.");
    }
    [MenuItem("Tools/Pirate Legends/Mejorar vegetacion y rocas con Blender")]
    public static void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!=ArchipelagoPrototypeBuilder.ScenePath)throw new InvalidOperationException("Open island scene in Edit mode.");
        if(GameObject.Find("08_Naturaleza_Blender"))throw new InvalidOperationException("Nature already upgraded; edit existing prefabs or restore backup before rerunning.");
        foreach(var p in new[]{Root+"/Meshes",Root+"/Prefabs",Root+"/Materials"})Folder(p);
        if(!Shader.Find("PirateLegends/IslandNature"))throw new InvalidOperationException("Import nature shader first.");
        EditorSceneManager.SaveScene(scene,"Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Island_BeforeNature_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        Materials();for(int i=0;i<3;i++)Prefab("Palm_"+i,2);for(int i=0;i<4;i++)Prefab("Rock_"+i,2);for(int i=0;i<4;i++)Prefab("Plant_"+i,2);Prefab("PebbleCluster",1);
        terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();random=new System.Random(1927);
        root=new GameObject("08_Naturaleza_Blender").transform;palms=Group("Palmeral_tropical",root);rocks=Group("Rocas_y_costa",root);undergrowth=Group("Sotobosque_y_senderos",root);
        ReplaceNature();Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
}
