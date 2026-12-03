using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Editor-only, additive starter-island dressing using the Blender source kit.</summary>
public static class StarterIslandUpgrade
{
    const string Root = "Assets/_PirateLegends/Art/Environment/StarterIsland";
    static Terrain terrain;
    static Transform settlement;
    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    static readonly Vector2[] HarborPath = {new Vector2(8,-74),new Vector2(8,-58),new Vector2(12,-48),new Vector2(21,-39),new Vector2(30,-34),new Vector2(30,-30)};
    static readonly Vector2[] CampPath = {new Vector2(15,-45),new Vector2(5,-40),new Vector2(-4,-37),new Vector2(-14,-22),new Vector2(-25,-5),new Vector2(-13,7),new Vector2(-34,14),new Vector2(-28,23)};
    static float Smooth(float a,float b,float t) { return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t)); }
    static float Ground(float x,float z) { return terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y; }
    static Vector3 OnGround(float x,float z,float offset=0) { return new Vector3(x,Ground(x,z)+offset,z); }
    static void Folder(string p) { if(AssetDatabase.IsValidFolder(p))return;int i=p.LastIndexOf('/');Folder(p.Substring(0,i));AssetDatabase.CreateFolder(p.Substring(0,i),p.Substring(i+1)); }
    static float RoadDistance(Vector2 p,Vector2[] points)
    {
        float min=1000;
        for(int i=1;i<points.Length;i++) {var a=points[i-1];var d=points[i]-a;var q=a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);min=Mathf.Min(min,Vector2.Distance(p,q));}
        return min;
    }
    static float Sample(float[,] h,float x,float z)
    {
        int n=h.GetLength(0);x=Mathf.Clamp(x,0,n-1);z=Mathf.Clamp(z,0,n-1);int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);
        return Mathf.Lerp(Mathf.Lerp(h[iz,ix],h[iz,Mathf.Min(ix+1,n-1)],x-ix),Mathf.Lerp(h[Mathf.Min(iz+1,n-1),ix],h[Mathf.Min(iz+1,n-1),Mathf.Min(ix+1,n-1)],x-ix),z-iz);
    }
    static void Material(string name,Color color)
    {
        string path=Root+"/Materials/SI_"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) {m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.name="SI_"+name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.15f);m.enableInstancing=true;
        if(name=="Ember") {m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1,.34f,.045f)*1.4f);}
        EditorUtility.SetDirty(m);materials[m.name]=m;
    }
    static void Palette()
    {
        Material("WoodHoney",new Color(.39f,.23f,.105f));Material("WoodSunlit",new Color(.57f,.37f,.18f));Material("WoodDark",new Color(.19f,.105f,.047f));
        Material("RoofTeal",new Color(.075f,.245f,.23f));Material("Iron",new Color(.09f,.13f,.13f));Material("Canvas",new Color(.77f,.66f,.42f));
        Material("Stone",new Color(.29f,.33f,.28f));Material("Ember",new Color(.95f,.40f,.065f));Material("Leaf",new Color(.14f,.29f,.075f));
    }
    static void Static(GameObject go)
    {
        foreach(var t in go.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.ReflectionProbeStatic);
    }
    static void PrepareModels()
    {
        Folder(Root+"/Meshes");
        foreach(var id in new[]{"CaptainsRefuge","Barrel","Crate","Chest","Lantern","RopeCoil","Camp","Broadleaf","Signpost"})
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/SI_"+id+".fbx");var f=source.GetComponentInChildren<MeshFilter>();
            var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name="MSH_SI_"+id;var matrix=f.transform.localToWorldMatrix;
            mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();
            var normalMatrix=matrix.inverse.transpose;mesh.normals=mesh.normals.Select(v=>normalMatrix.MultiplyVector(v).normalized).ToArray();mesh.RecalculateBounds();
            string path=Root+"/Meshes/"+mesh.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(mesh,path);
            var go=new GameObject("SI_"+id);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials=f.GetComponent<Renderer>().sharedMaterials.Select(m=>materials[m.name]).ToArray();
            PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/SI_"+id+".prefab");UnityEngine.Object.DestroyImmediate(go);
        }
    }
    static GameObject Model(string id,string label,Vector3 p,float yaw=0,float scale=1)
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/SI_"+id+".prefab");
        if(!src)throw new InvalidOperationException("Missing Blender model: "+id);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(src);go.name=label;go.transform.SetParent(settlement);go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*scale;
        foreach(var r in go.GetComponentsInChildren<Renderer>()) {r.sharedMaterials=r.sharedMaterials.Select(m=>materials[m.name]).ToArray();r.receiveShadows=true;}
        Static(go);return go;
    }
    static void Box(GameObject root,Vector3 c,Vector3 size)
    {var b=root.AddComponent<BoxCollider>();b.center=c;b.size=size;}
    static void CylinderCollision(GameObject root,float radius,float height)
    {var c=root.AddComponent<CapsuleCollider>();c.radius=radius;c.height=height;c.center=Vector3.up*height*.5f;}
    static void ExpandTerrain()
    {
        terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();var original=terrain.terrainData;
        string path=Root+"/Terrain/TD_Alba_Expanded.asset";
        if(AssetDatabase.LoadAssetAtPath<TerrainData>(path))throw new InvalidOperationException("Expanded terrain already exists; inspect before rerunning.");
        var data=UnityEngine.Object.Instantiate(original);data.name="TD_Alba_Expanded";AssetDatabase.CreateAsset(data,path);
        int n=original.heightmapResolution;var h=original.GetHeights(0,0,n,n);var expanded=new float[n,n];
        float padHeight=Sample(h,30/1.12f+128,-70+43/1.12f+128);
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)
        {
            float wx=x/(float)(n-1)*256-128,wz=z/(float)(n-1)*256-128;
            float sx=wx/Mathf.Lerp(1,1.12f,Smooth(-82,-52,wz));
            float sz=wz>-70?-70+(wz+70)/1.12f:wz;
            float y=Sample(h,(sx+128)/256*(n-1),(sz+128)/256*(n-1));
            float pad=Mathf.Sqrt(Mathf.Pow((wx-30)/7.5f,2)+Mathf.Pow((wz+27)/8.5f,2));
            y=Mathf.Lerp(y,padHeight,1-Smooth(.85f,1.55f,pad));expanded[z,x]=y;
        }
        data.SetHeights(0,0,expanded);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;terrain.Flush();
        terrain.heightmapPixelError=4;terrain.drawInstanced=true;
        var nature=GameObject.Find("04_Rocas_y_palmeras").transform;
        foreach(Transform t in nature)
        {
            if(t.name.StartsWith("Islote"))continue;
            Vector3 p=t.position;float oldY=original.GetInterpolatedHeight((p.x+128)/256,(p.z+128)/256)-12;
            p.x*=Mathf.Lerp(1,1.12f,Smooth(-82,-52,p.z));if(p.z>-70)p.z=-70+(p.z+70)*1.12f;
            p.y=Ground(p.x,p.z)+(t.position.y-oldY);t.position=p;
            if(t.name.StartsWith("Palmera") && Vector2.Distance(new Vector2(p.x,p.z),new Vector2(30,-27))<10)
            {p.x+=12;p.y=Ground(p.x,p.z);t.position=p;}
        }
        // Regenerate ocean height lookup for the new coast without changing the old material.
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true){name="T_Alba_ExpandedHeight",wrapMode=TextureWrapMode.Clamp};var colors=new Color[n*n];
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)colors[z*n+x]=new Color(expanded[z,x],0,0,1);
        tex.SetPixels(colors);tex.Apply();AssetDatabase.CreateAsset(tex,Root+"/Terrain/T_Alba_ExpandedHeight.asset");
        var water=GameObject.Find("Mar_animado").GetComponent<Renderer>();var wm=new Material(water.sharedMaterial){name="MAT_Alba_ExpandedOcean"};wm.SetTexture("_IslandHeight",tex);
        AssetDatabase.CreateAsset(wm,Root+"/Materials/MAT_Alba_ExpandedOcean.mat");water.sharedMaterial=wm;
        EditorUtility.SetDirty(data);
    }
    static void Paint()
    {
        var d=terrain.terrainData;int n=d.alphamapResolution;var a=new float[n,n,d.alphamapLayers];
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)
        {
            float u=x/(float)(n-1),v=z/(float)(n-1),wx=u*256-128,wz=v*256-128;var p=new Vector2(wx,wz);float y=Ground(wx,wz),slope=d.GetSteepness(u,v);
            float rock=Mathf.Clamp01(Smooth(26,48,slope)*.85f+Smooth(26,38,y)*.25f);
            float route=Mathf.Max(1-Smooth(1.3f,2.8f,RoadDistance(p,HarborPath)),(1-Smooth(.9f,2.0f,RoadDistance(p,CampPath)))*.86f);
            float clearing=1-Smooth(3.8f,6.4f,Vector2.Distance(p,new Vector2(-4,-37)));
            float porch=1-Smooth(4,8,Vector2.Distance(p,new Vector2(30,-31)));
            float beach=1-Smooth(2.4f,5.7f,y);float sand=Mathf.Max(beach,Mathf.Max(route,Mathf.Max(clearing*.85f,porch*.9f)))*(1-rock);
            a[z,x,0]=sand;a[z,x,1]=1-sand-rock;a[z,x,2]=rock;
        }
        d.SetAlphamaps(0,0,a);EditorUtility.SetDirty(d);terrain.Flush();
    }
    static void Cabin()
    {
        var p=OnGround(30,-27);var g=Model("CaptainsRefuge","Refugio_del_capitan",p,180);
        Box(g,new Vector3(0,.65f,.8f),new Vector3(8,.18f,8.2f));
        Box(g,new Vector3(-3.9f,2.3f,-.25f),new Vector3(.16f,3.2f,5.4f));Box(g,new Vector3(3.9f,2.3f,-.25f),new Vector3(.16f,3.2f,5.4f));
        Box(g,new Vector3(0,2.3f,-2.9f),new Vector3(8,3.2f,.16f));
        Box(g,new Vector3(-2.5f,2.3f,2.4f),new Vector3(2.9f,3.2f,.16f));Box(g,new Vector3(2.5f,2.3f,2.4f),new Vector3(2.9f,3.2f,.16f));
        for(int i=0;i<3;i++)Box(g,new Vector3(0,.12f+i*.19f,5.55f-i*.38f),new Vector3(2.4f,.20f,.43f));
        Box(g,new Vector3(2.25f,1.2f,-1.6f),new Vector3(2.1f,1,1.1f));Box(g,new Vector3(-2.4f,1.15f,-1.6f),new Vector3(1.65f,.7f,2.2f));
        Model("Lantern","Farol_del_porche",p+new Vector3(-3.25f,.78f,-4.1f));
        Model("Lantern","Farol_de_la_mesa",p+new Vector3(-2.8f,1.74f,1.6f));
        var chest=Model("Chest","Cofre_del_refugio",p+new Vector3(2.2f,.75f,1.75f),180);Box(chest,new Vector3(0,.5f,0),new Vector3(1.3f,1,.85f));
        var barrel=Model("Barrel","Agua_del_refugio",OnGround(35.8f,-31),15);CylinderCollision(barrel,.48f,1.2f);
        var crate=Model("Crate","Viveres_del_refugio",OnGround(36,-29),12);Box(crate,new Vector3(0,.52f,0),new Vector3(1.1f,1.1f,1.1f));
        Model("RopeCoil","Cuerda_del_refugio",OnGround(35,-32,.02f));
        var camp=Model("Camp","Campamento_de_llegada",OnGround(-4,-37));
        // Keep seating colliders simple; hearth remains walkable and adds no particles.
        Box(camp,new Vector3(0,.35f,2.3f),new Vector3(2.6f,.65f,.6f));Box(camp,new Vector3(0,.35f,-2.3f),new Vector3(2.6f,.65f,.6f));
        Model("Crate","Provisiones_del_campamento",OnGround(-7,-34),-12,.85f);
        Model("Lantern","Farol_del_campamento",OnGround(-6.8f,-34,.9f));
        Model("Signpost","Cruce_refugio_y_mirador",OnGround(13,-43),90);
        Model("Signpost","Senal_del_muelle",OnGround(11,-64),90);
    }
    static void Harbor()
    {
        foreach(var p in new[]{new Vector3(6.55f,2.03f,-82),new Vector3(9.25f,2.03f,-90)})Model("RopeCoil","Amarre_del_muelle",p);
        var b=Model("Barrel","Barril_de_carga",new Vector3(6.75f,2.03f,-78),20,.85f);CylinderCollision(b,.48f,1.2f);
        var c=Model("Crate","Caja_de_carga",new Vector3(9.0f,2.03f,-81),-8,.75f);Box(c,new Vector3(0,.52f,0),Vector3.one*1.1f);
        Model("Crate","Caja_apilada",new Vector3(9,2.83f,-81),6,.55f);
        Model("Lantern","Farol_de_embarque",new Vector3(9.15f,2.03f,-97));
        // Posts and lanterns use existing wood; their silhouette guides the player to the ship.
        var dock=GameObject.Find("Muelle_modular");var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/Archipelago/Materials/MAT_DockWood.mat");
        foreach(float z in new[]{-72f,-84f,-96f})foreach(float x in new[]{6.25f,9.75f})
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name="Poste_de_amarre";g.transform.SetParent(settlement);g.transform.position=new Vector3(x,2.45f,z);g.transform.localScale=new Vector3(.25f,.48f,.25f);g.GetComponent<Renderer>().sharedMaterial=wood;Static(g);
            Model("Lantern","Farol_del_puerto",new Vector3(x,2.94f,z),0,.75f);
        }
    }
    static void Nature()
    {
        var rng=new System.Random(781);
        for(int i=0;i<150;i++)
        {
            float x=(float)rng.NextDouble()*190-95,z=(float)rng.NextDouble()*150-65;float h=Ground(x,z);var p=new Vector2(x,z);
            if(h<4||h>17||terrain.terrainData.GetSteepness((x+128)/256,(z+128)/256)>24||RoadDistance(p,HarborPath)<3.5f||RoadDistance(p,CampPath)<3||Vector2.Distance(p,new Vector2(30,-27))<11||Vector2.Distance(p,new Vector2(-4,-37))<6)continue;
            var g=Model("Broadleaf","Vegetacion_baja",OnGround(x,z),rng.Next(360),.8f+(float)rng.NextDouble()*.8f);
            foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
        }
        var nature=GameObject.Find("04_Rocas_y_palmeras").transform;var palms=new List<GameObject>();foreach(Transform t in nature)if(t.name.StartsWith("Palmera"))palms.Add(t.gameObject);
        var spots=new[]{new Vector2(-15,-44),new Vector2(-24,-38),new Vector2(43,-21),new Vector2(39,-40),new Vector2(20,-19),new Vector2(-46,-45),new Vector2(58,-36),new Vector2(53,13),new Vector2(-62,-5),new Vector2(64,30),new Vector2(9,53),new Vector2(-20,70)};
        for(int i=0;i<spots.Length;i++)
        {var p=spots[i];var g=UnityEngine.Object.Instantiate(palms[i%palms.Count],settlement);g.name="Palmera_de_ambiente";g.transform.position=OnGround(p.x,p.y);g.transform.rotation=Quaternion.Euler(0,i*137,0);g.transform.localScale=Vector3.one*(1.1f+i%3*.15f);Static(g);}
        foreach(Transform t in nature)Static(t.gameObject);
        // Shared low-poly rock mesh breaks the smooth hill silhouette, with no new textures.
        var rockSource=nature.GetComponentsInChildren<MeshFilter>().First(m=>m.name.StartsWith("Roca_costera"));
        var ridge=new[]{new Vector3(-37,7,29),new Vector3(-31,5,35),new Vector3(-23,4,33),new Vector3(-40,5,19),new Vector3(-42,4,26),new Vector3(-17,3,31)};
        for(int i=0;i<ridge.Length;i++)
        {
            var p=ridge[i];var g=new GameObject("Afloramiento_de_la_cresta");g.transform.SetParent(settlement);g.transform.position=OnGround(p.x,p.z,p.y*.12f);g.transform.localScale=new Vector3(p.y,p.y*.8f,p.y*.75f);g.transform.rotation=Quaternion.Euler(0,i*63,0);
            g.AddComponent<MeshFilter>().sharedMesh=rockSource.sharedMesh;g.AddComponent<MeshRenderer>().sharedMaterial=rockSource.GetComponent<Renderer>().sharedMaterial;g.AddComponent<MeshCollider>().sharedMesh=rockSource.sharedMesh;Static(g);
        }
    }
    [MenuItem("Tools/Pirate Legends/Mejorar isla inicial con kit Blender")]
    public static void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ArchipelagoPrototypeBuilder.ScenePath)throw new InvalidOperationException("Open the archipelago scene in Edit mode.");
        if(GameObject.Find("07_Refugio_y_vida_isla"))throw new InvalidOperationException("Upgrade already applied.");
        foreach(var f in new[]{Root+"/Materials",Root+"/Terrain",Root+"/Prefabs","Assets/_PirateLegends/Scenes/Ocean/_Backups"})Folder(f);
        if(!Shader.Find("Universal Render Pipeline/Lit"))throw new InvalidOperationException("URP shader unavailable.");
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/SI_CaptainsRefuge.fbx"))throw new InvalidOperationException("Import Blender kit first.");
        EditorSceneManager.SaveScene(scene,"Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Archipelago_BeforeStarterUpgrade_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        Undo.IncrementCurrentGroup();Undo.SetCurrentGroupName("Starter island upgrade");
        Palette();PrepareModels();ExpandTerrain();settlement=new GameObject("07_Refugio_y_vida_isla").transform;Undo.RegisterCreatedObjectUndo(settlement.gameObject,"Starter island dressing");
        Cabin();Harbor();Nature();Paint();
        var player=GameObject.Find("Player_Fire_Exploracion");var pp=player.transform.position;pp.y=Ground(pp.x,pp.z)+.12f;player.transform.position=pp;
        var guide=player.GetComponent("IslandPrototypeGuide");if(guide){var so=new SerializedObject(guide);so.FindProperty("safePosition").vector3Value=pp;so.ApplyModifiedPropertiesWithoutUndo();}
        foreach(var r in settlement.GetComponentsInChildren<Renderer>()) {r.lightProbeUsage=LightProbeUsage.BlendProbes;}
        Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        SceneView.lastActiveSceneView?.LookAt(new Vector3(16,6,-46),Quaternion.Euler(28,-28,0),90);
        Selection.activeGameObject=settlement.gameObject;
        var triangles=settlement.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh?m.sharedMesh.triangles.Length/3:0);
        Debug.Log("STARTER_ISLAND_READY: addedTriangles="+triangles+", renderers="+settlement.GetComponentsInChildren<Renderer>().Length+", no additional realtime lights; original ship preserved.");
    }
    public static void RefreshDressing()
    {
        if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ArchipelagoPrototypeBuilder.ScenePath)throw new InvalidOperationException("Open archipelago in Edit mode.");
        terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();Palette();PrepareModels();
        var old=GameObject.Find("07_Refugio_y_vida_isla");if(old)UnityEngine.Object.DestroyImmediate(old);
        settlement=new GameObject("07_Refugio_y_vida_isla").transform;Cabin();Harbor();Nature();Paint();Physics.SyncTransforms();
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    [InitializeOnLoadMethod]
    static void AutoRepairCorruptedExpandedTerrain()
    {
        EditorApplication.delayCall += () =>
        {
            const string targetPath = Root + "/Terrain/TD_Alba_Expanded.asset";
            if (System.IO.File.Exists(targetPath) && AssetDatabase.LoadAssetAtPath<TerrainData>(targetPath) == null)
            {
                RepairExpandedTerrain();
            }
        };
    }

    [MenuItem("Tools/Pirate Legends/Reparar TD_Alba_Expanded.asset")]
    public static void RepairExpandedTerrain()
    {
        const string sourcePath = "Assets/_PirateLegends/Art/Environment/Archipelago/Terrain/TD_StarterIsland.asset";
        const string targetPath = Root + "/Terrain/TD_Alba_Expanded.asset";
        const string tempPath = Root + "/Terrain/TD_Alba_Expanded_RepairTmp.asset";

        var original = AssetDatabase.LoadAssetAtPath<TerrainData>(sourcePath);
        if (!original)
        {
            Debug.LogError("[StarterIslandUpgrade] No se pudo cargar el terreno base: " + sourcePath);
            return;
        }

        var data = UnityEngine.Object.Instantiate(original);
        data.name = "TD_Alba_Expanded";

        int n = original.heightmapResolution;
        var h = original.GetHeights(0, 0, n, n);
        var expanded = new float[n, n];
        float padHeight = Sample(h, 30 / 1.12f + 128, -70 + 43 / 1.12f + 128);
        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            float wx = x / (float)(n - 1) * 256 - 128, wz = z / (float)(n - 1) * 256 - 128;
            float sx = wx / Mathf.Lerp(1, 1.12f, Smooth(-82, -52, wz));
            float sz = wz > -70 ? -70 + (wz + 70) / 1.12f : wz;
            float y = Sample(h, (sx + 128) / 256 * (n - 1), (sz + 128) / 256 * (n - 1));
            float pad = Mathf.Sqrt(Mathf.Pow((wx - 30) / 7.5f, 2) + Mathf.Pow((wz + 27) / 8.5f, 2));
            y = Mathf.Lerp(y, padHeight, 1 - Smooth(.85f, 1.55f, pad));
            expanded[z, x] = y;
        }
        data.SetHeights(0, 0, expanded);

        float terrainPosY = -12f;
        var albaGo = GameObject.Find("Isla_Alba");
        var activeTerrain = albaGo ? albaGo.GetComponent<Terrain>() : UnityEngine.Object.FindAnyObjectByType<Terrain>();
        if (activeTerrain) terrainPosY = activeTerrain.transform.position.y;

        int an = data.alphamapResolution;
        var a = new float[an, an, data.alphamapLayers];
        for (int z = 0; z < an; z++)
        for (int x = 0; x < an; x++)
        {
            float u = x / (float)(an - 1), v = z / (float)(an - 1), wx = u * 256 - 128, wz = v * 256 - 128;
            var p = new Vector2(wx, wz);
            float y = data.GetInterpolatedHeight(u, v) + terrainPosY;
            float slope = data.GetSteepness(u, v);
            float rock = Mathf.Clamp01(Smooth(26, 48, slope) * .85f + Smooth(26, 38, y) * .25f);
            float route = Mathf.Max(1 - Smooth(1.3f, 2.8f, RoadDistance(p, HarborPath)), (1 - Smooth(.9f, 2.0f, RoadDistance(p, CampPath))) * .86f);
            float clearing = 1 - Smooth(3.8f, 6.4f, Vector2.Distance(p, new Vector2(-4, -37)));
            float porch = 1 - Smooth(4, 8, Vector2.Distance(p, new Vector2(30, -31)));
            float beach = 1 - Smooth(2.4f, 5.7f, y);
            float sand = Mathf.Max(beach, Mathf.Max(route, Mathf.Max(clearing * .85f, porch * .9f))) * (1 - rock);
            a[z, x, 0] = sand;
            a[z, x, 1] = 1 - sand - rock;
            a[z, x, 2] = rock;
        }
        data.SetAlphamaps(0, 0, a);

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(tempPath) != null)
            AssetDatabase.DeleteAsset(tempPath);

        AssetDatabase.CreateAsset(data, tempPath);
        AssetDatabase.SaveAssets();

        // Preserve original .meta GUID by copying the valid binary asset directly over the corrupted file.
        System.IO.File.Copy(tempPath, targetPath, true);
        AssetDatabase.DeleteAsset(tempPath);
        AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceUpdate);

        var repaired = AssetDatabase.LoadAssetAtPath<TerrainData>(targetPath);
        if (repaired && activeTerrain && activeTerrain.terrainData == null)
        {
            activeTerrain.terrainData = repaired;
            var col = activeTerrain.GetComponent<TerrainCollider>();
            if (col) col.terrainData = repaired;
            activeTerrain.Flush();
        }
        Debug.Log("[StarterIslandUpgrade] TD_Alba_Expanded.asset reparado correctamente (GUID preservado).");
    }
}
