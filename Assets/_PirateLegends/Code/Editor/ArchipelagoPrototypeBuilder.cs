
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using PirateLegends.Player;
using PirateLegends.CameraSystem;
using PirateLegends.World;
using PirateLegends.Ships;

public static class ArchipelagoPrototypeBuilder
{
    const string Root = "Assets/_PirateLegends/Art/Environment/Archipelago";
    public const string ScenePath = "Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity";
    static System.Random rng;
    static float R(float a,float b) { return Mathf.Lerp(a,b,(float)rng.NextDouble()); }
    static float Smooth(float a,float b,float v) { return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v)); }
    static void Folder(string path) { if(AssetDatabase.IsValidFolder(path))return; int i=path.LastIndexOf('/');Folder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1)); }
    static T Save<T>(T value,string path) where T:UnityEngine.Object
    {
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old){EditorUtility.CopySerialized(value,old);UnityEngine.Object.DestroyImmediate(value);EditorUtility.SetDirty(old);return old;}
        AssetDatabase.CreateAsset(value,path);return value;
    }
    static Material Mat(string name,Color color)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.18f);
        return Save(m,Root+"/Materials/"+name+".mat");
    }
    public static float Height(float x,float z)
    {
        float r=Mathf.Sqrt(x*x/(100*100)+z*z/(89*89));
        float h=-8+18*(1-Smooth(.48f,1.22f,r));
        h+=23*Mathf.Exp(-((x+25)*(x+25)/750f+(z-22)*(z-22)/650f));
        h+=9*Mathf.Exp(-((x-37)*(x-37)/440f+(z-8)*(z-8)/550f));
        h+=1.1f*(Mathf.PerlinNoise((x+210)*.045f,(z+310)*.045f)-.5f)*(1-Smooth(.8f,1.1f,r));
        h-=4.2f*Mathf.Exp(-((x-15)*(x-15)/450f+(z+65)*(z+65)/530f));
        float dockPath=(1-Smooth(4,9,Mathf.Abs(x-8)))*Smooth(-84,-74,z)*(1-Smooth(-58,-48,z));
        float approach=Mathf.Lerp(1.8f,4.4f,Mathf.InverseLerp(-75,-53,z));
        return Mathf.Lerp(h,approach,dockPath);
    }
    static Texture2D Texture(string name,Color a,Color b)
    {
        var t=new Texture2D(128,128,TextureFormat.RGB24,false);t.name=name;
        for(int y=0;y<128;y++)for(int x=0;x<128;x++)
        {
            float n=.6f*Mathf.PerlinNoise(x*.07f,y*.07f)+.4f*Mathf.PerlinNoise(x*.3f+8,y*.3f+8);
            t.SetPixel(x,y,Color.Lerp(a,b,n));
        }
        t.Apply();string path=Root+"/Textures/"+name+".png";System.IO.File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.wrapMode=TextureWrapMode.Repeat;imp.maxTextureSize=256;imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static TerrainLayer Layer(string name,Color a,Color b,float tile)
    {
        var l=new TerrainLayer { name=name, diffuseTexture=Texture(name,a,b), tileSize=new Vector2(tile,tile),smoothness=0,metallic=0};
        return Save(l,Root+"/Terrain/"+name+".terrainlayer");
    }
    static GameObject Group(string name,Transform parent=null)
    {var g=new GameObject(name);if(parent)g.transform.SetParent(parent,false);return g;}
    static GameObject Cube(string name,Transform parent,Vector3 pos,Vector3 scale,Material material)
    {var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;return g;}
    static GameObject Cylinder(string name,Transform parent,Vector3 pos,Vector3 scale,Material material)
    {var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;return g;}
    static Mesh OceanMesh()
    {
        int n=160;var v=new Vector3[(n+1)*(n+1)];var tri=new int[n*n*6];
        for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)v[z*(n+1)+x]=new Vector3((x/(float)n-.5f)*2400,0,(z/(float)n-.5f)*2400);
        int k=0;for(int z=0;z<n;z++)for(int x=0;x<n;x++){int i=z*(n+1)+x;tri[k++]=i;tri[k++]=i+n+1;tri[k++]=i+1;tri[k++]=i+1;tri[k++]=i+n+1;tri[k++]=i+n+2;}
        var m=new Mesh{name="MSH_PrototypeOcean"};m.vertices=v;m.triangles=tri;m.RecalculateNormals();m.RecalculateBounds();var b=m.bounds;b.Expand(Vector3.up*2);m.bounds=b;
        return Save(m,Root+"/Meshes/MSH_PrototypeOcean.asset");
    }
    static Mesh Frond()
    {
        int n=10;var v=new Vector3[(n+1)*2];var tr=new int[n*6];
        for(int i=0;i<=n;i++){float t=i/(float)n;float width=.6f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.65f);float y=.85f*Mathf.Sin(t*Mathf.PI)-1.1f*t*t;v[i*2]=new Vector3(-width,y,t*3.8f);v[i*2+1]=new Vector3(width,y+.06f,t*3.8f);}
        int k=0;for(int i=0;i<n;i++){int a=i*2;int[] q={a,a+2,a+1,a+1,a+2,a+3};foreach(int j in q)tr[k++]=j;}
        var m=new Mesh{name="MSH_PalmFrond"};m.vertices=v;m.triangles=tr;m.RecalculateNormals();m.RecalculateBounds();return Save(m,Root+"/Meshes/MSH_PalmFrond.asset");
    }
    static Mesh Rock()
    {
        int n=8;var v=new Vector3[n*4+2];v[0]=new Vector3(0,-.6f,0);v[v.Length-1]=new Vector3(.1f,.85f,.07f);
        for(int row=0;row<4;row++)for(int i=0;i<n;i++){float ang=i*Mathf.PI*2/n;float rad=(row==0?.6f:row==3?.42f:1)*R(.82f,1.13f);v[1+row*n+i]=new Vector3(Mathf.Cos(ang)*rad,-.52f+row*.4f,Mathf.Sin(ang)*rad);}
        var tr=new System.Collections.Generic.List<int>();
        for(int i=0;i<n;i++){int j=(i+1)%n;tr.AddRange(new[]{0,1+j,1+i});for(int row=0;row<3;row++){int a=1+row*n+i,b=1+row*n+j;tr.AddRange(new[]{a,b,a+n,b,b+n,a+n});}tr.AddRange(new[]{1+3*n+i,1+3*n+j,v.Length-1});}
        for(int i=0;i<tr.Count;i+=3){int swap=tr[i];tr[i]=tr[i+1];tr[i+1]=swap;}
        var m=new Mesh{name="MSH_PrototypeRock"};m.vertices=v;m.triangles=tr.ToArray();m.RecalculateNormals();m.RecalculateBounds();return Save(m,Root+"/Meshes/MSH_PrototypeRock.asset");
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material mat,Vector3 pos,Vector3 scale,bool collision)
    {var g=Group(name,parent);g.transform.localPosition=pos;g.transform.localScale=scale;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;return g;}
    static readonly System.Collections.Generic.Dictionary<Material,Material> Converted=new System.Collections.Generic.Dictionary<Material,Material>();
    static void ShipMaterials(GameObject ship)
    {
        foreach(var r in ship.GetComponentsInChildren<Renderer>())
        {
            var mats=r.sharedMaterials;
            for(int j=0;j<mats.Length;j++)
            {
                var src=mats[j];if(!src)continue;
                if(!Converted.TryGetValue(src,out var dst))
                {
                    dst=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=src.name+"_URP"};
                    if(src.HasProperty("_MainTex"))dst.SetTexture("_BaseMap",src.GetTexture("_MainTex"));
                    if(src.HasProperty("_Color"))dst.SetColor("_BaseColor",src.GetColor("_Color"));
                    if(src.HasProperty("_BumpMap")&&src.GetTexture("_BumpMap")){dst.SetTexture("_BumpMap",src.GetTexture("_BumpMap"));dst.EnableKeyword("_NORMALMAP");}
                    if(src.HasProperty("_MetallicGlossMap")&&src.GetTexture("_MetallicGlossMap")){dst.SetTexture("_MetallicGlossMap",src.GetTexture("_MetallicGlossMap"));dst.EnableKeyword("_METALLICSPECGLOSSMAP");}
                    dst.SetFloat("_Smoothness",.25f);
                    if(src.name.Contains("Sails")){dst.SetFloat("_Cull",0);dst.SetFloat("_AlphaClip",1);dst.SetFloat("_Cutoff",.35f);dst.EnableKeyword("_ALPHATEST_ON");dst.renderQueue=2450;dst.doubleSidedGI=true;}
                    dst=Save(dst,Root+"/Materials/"+dst.name+".mat");Converted[src]=dst;
                }
                mats[j]=dst;
            }
            r.sharedMaterials=mats;
        }
    }
    static void Prop(string asset,string name,Transform parent,Vector3 pos,float size)
    {
        var src=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized_Pirate_Ship/"+asset+".prefab");if(!src)return;
        var g=(GameObject)PrefabUtility.InstantiatePrefab(src);g.name=name;g.transform.SetParent(parent,false);
        var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        float s=size/Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));g.transform.localScale=Vector3.one*s;
        g.transform.position=pos-new Vector3(b.center.x*s,b.min.y*s,b.center.z*s);ShipMaterials(g);
    }

    [MenuItem("Tools/Pirate Legends/Crear bahía inicial")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play antes de construir.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Guardar la escena actual antes de construir.");
        rng=new System.Random(1217);Converted.Clear();
        foreach(var p in new[]{Root+"/Materials",Root+"/Meshes",Root+"/Textures",Root+"/Terrain","Assets/_PirateLegends/Scenes/Ocean"})Folder(p);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var land=Group("01_Isla_Terrain");var sea=Group("02_Mar");var harbor=Group("03_Puerto_y_barco");var nature=Group("04_Rocas_y_palmeras");var gameplay=Group("05_Jugador_y_camaras");var lighting=Group("06_Luz_y_atmosfera");
        var sand=Layer("TL_Sand",new Color(.73f,.62f,.4f),new Color(.94f,.85f,.6f),8);
        var grass=Layer("TL_Grass",new Color(.18f,.31f,.12f),new Color(.4f,.49f,.22f),10);
        var stone=Layer("TL_Rock",new Color(.26f,.29f,.28f),new Color(.44f,.44f,.37f),12);
        var data=new TerrainData{name="TD_StarterIsland",heightmapResolution=257,alphamapResolution=256,size=new Vector3(256,64,256)};
        var h=new float[257,257];for(int z=0;z<257;z++)for(int x=0;x<257;x++)h[z,x]=(Height(x-128,z-128)+12)/64;
        data.SetHeights(0,0,h);data.terrainLayers=new[]{sand,grass,stone};
        var alpha=new float[256,256,3];
        for(int z=0;z<256;z++)for(int x=0;x<256;x++)
        {
            float wx=x/255f*256-128,wz=z/255f*256-128,y=Height(wx,wz);
            float dx=(Height(wx+1,wz)-Height(wx-1,wz))*.5f,dz=(Height(wx,wz+1)-Height(wx,wz-1))*.5f;
            float slope=Mathf.Atan(Mathf.Sqrt(dx*dx+dz*dz))*Mathf.Rad2Deg;
            float rock=Smooth(25,47,slope)*.8f+Smooth(24,34,y)*.3f;rock=Mathf.Clamp01(rock);
            float pathX=8-.32f*(wz+58)+5*Mathf.Sin((wz+58)*.045f);
            float path=(1-Smooth(1.5f,3.8f,Mathf.Abs(wx-pathX)))*Smooth(-64,-52,wz)*(1-Smooth(22,40,wz));
            float beach=1-Smooth(2.3f,5.8f,y);float sandWeight=Mathf.Max(beach,path*.9f)*(1-rock);
            alpha[z,x,0]=sandWeight;alpha[z,x,1]=1-sandWeight-rock;alpha[z,x,2]=rock;
        }
        data=Save(data,Root+"/Terrain/TD_StarterIsland.asset");data.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(data);
        var tg=Terrain.CreateTerrainGameObject(data);tg.name="Isla_Alba";tg.transform.SetParent(land.transform);tg.transform.position=new Vector3(-128,-12,-128);
        var terrain=tg.GetComponent<Terrain>();terrain.heightmapPixelError=4;terrain.basemapDistance=500;terrain.drawInstanced=true;
        var terrainMat=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));terrain.materialTemplate=Save(terrainMat,Root+"/Materials/MAT_IslandTerrain.mat");
        data.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(data);
        var water=MeshObject("Mar_animado",sea.transform,OceanMesh(),Save(new Material(Shader.Find("PirateLegends/PrototypeOcean")),Root+"/Materials/MAT_PrototypeOcean.mat"),Vector3.zero,Vector3.one,false);
        water.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        var wood=Mat("MAT_DockWood",new Color(.32f,.19f,.095f));
        var paleWood=Mat("MAT_DockBoards",new Color(.46f,.30f,.15f));
        var rockMat=Mat("MAT_CoastalRock",new Color(.34f,.37f,.32f));
        var trunkMat=Mat("MAT_PalmTrunk",new Color(.35f,.23f,.11f));
        var leafMat=Mat("MAT_PalmLeaf",new Color(.19f,.38f,.12f));
        leafMat.SetFloat("_Cull",0);EditorUtility.SetDirty(leafMat);
        var dock=Group("Muelle_modular",harbor.transform);
        for(int i=0;i<29;i++)Cube("Tablon_"+i,dock.transform,new Vector3(8,1.9f,-71-i),new Vector3(4,.22f,.92f),i%4==0?wood:paleWood);
        for(int i=0;i<8;i++)foreach(float x in new[]{6.25f,9.75f})
        {
            Cylinder("Pilote",dock.transform,new Vector3(x,-.6f,-71-i*4),new Vector3(.25f,3.5f,.25f),wood);
            if(i<7)Cube("Baranda",dock.transform,new Vector3(x,2.65f,-73-i*4),new Vector3(.13f,.13f,3.8f),wood);
        }
        var ship=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized_Pirate_Ship/StylShip_Unity.prefab"));
        ship.name="Barco_pirata_fondeado";ship.transform.SetParent(harbor.transform);ship.transform.SetPositionAndRotation(new Vector3(16,3.8f,-106),Quaternion.Euler(0,90,0));ship.transform.localScale=Vector3.one*.65f;ShipMaterials(ship);
        var plank=Cube("Pasarela_al_barco",dock.transform,new Vector3(8,1.65f,-101),new Vector3(1.5f,.16f,4.8f),paleWood);plank.transform.rotation=Quaternion.Euler(-7,0,0);
        Prop("StylShip_Barrel","Barriles_del_muelle",harbor.transform,new Vector3(6.9f,2.02f,-73),1.1f);
        Prop("StylShip_Box","Cajon_del_muelle",harbor.transform,new Vector3(9,2.02f,-77),.8f);
        Prop("StylShip_Pallet","Suministros_playa",harbor.transform,new Vector3(15,Height(15,-60),-60),1.8f);
        var frond=Frond();var rockMesh=Rock();
        int palmCount=0;
        for(int i=0;i<100&&palmCount<20;i++)
        {
            float x=R(-77,78),z=R(-65,65),y=Height(x,z);
            if(y<3.4f||y>11||Mathf.Abs(x-8)<9&&z<-35||terrain.terrainData.GetSteepness((x+128)/256,(z+128)/256)>22)continue;
            var palm=Group("Palmera_"+palmCount,nature.transform);palm.transform.position=new Vector3(x,y,z);palm.transform.rotation=Quaternion.Euler(0,R(0,360),0);
            float height=R(4.5f,6.5f);var trunk=Cylinder("Tronco",palm.transform,new Vector3(.15f,height*.5f,0),new Vector3(.27f,height*.5f,.27f),trunkMat);trunk.transform.localRotation=Quaternion.Euler(0,0,-5);
            var crown=Group("Copa",palm.transform);crown.transform.localPosition=new Vector3(.4f,height,0);
            for(int j=0;j<7;j++){var leaf=MeshObject("Hoja",crown.transform,frond,leafMat,Vector3.zero,Vector3.one*R(.8f,1.1f),false);leaf.transform.localRotation=Quaternion.Euler(R(-8,12),j*360f/7+R(-8,8),0);}
            palmCount++;
        }
        for(int i=0;i<42;i++)
        {
            float angle=R(0,Mathf.PI*2),radius=R(.63f,.96f);float x=Mathf.Cos(angle)*100*radius,z=Mathf.Sin(angle)*89*radius,y=Height(x,z);
            if(y<-.8f||Mathf.Abs(x-8)<13&&z<-45)continue;
            float s=R(1.2f,4.2f);var rock=MeshObject("Roca_costera_"+i,nature.transform,rockMesh,rockMat,new Vector3(x,y+s*.2f,z),new Vector3(s,R(.9f,2)*s,s*R(.7f,1.2f)),true);rock.transform.localRotation=Quaternion.Euler(0,R(0,360),0);
        }
        // Distant silhouettes establish a direction for future islands.
        for(int i=0;i<3;i++){float x=240+i*24,z=160+i*13;MeshObject("Islote_lejano_"+i,nature.transform,rockMesh,rockMat,new Vector3(x,2,z),new Vector3(22-i*3,22-i*4,20),false);}
        var sun=Group("Sol",lighting.transform).AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.5f;sun.color=new Color(1,.91f,.77f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(43,-35,0);RenderSettings.sun=sun;
        var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.37f,.64f,.83f));sky.SetColor("_GroundColor",new Color(.38f,.48f,.48f));sky.SetFloat("_AtmosphereThickness",.8f);sky.SetFloat("_SunSize",.035f);RenderSettings.skybox=Save(sky,Root+"/Materials/MAT_ArchipelagoSky.mat");
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.55f,.7f,.81f);RenderSettings.ambientEquatorColor=new Color(.45f,.52f,.49f);RenderSettings.ambientGroundColor=new Color(.27f,.29f,.24f);
        RenderSettings.fog=true;RenderSettings.fogColor=new Color(.58f,.73f,.79f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0017f;
        var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab"));
        player.name="Player_Fire_Exploracion";player.transform.SetParent(gameplay.transform);var spawn=new Vector3(8,Height(8,-58)+.12f,-58);player.transform.SetPositionAndRotation(spawn,Quaternion.Euler(0,180,0));
        var cameraGo=Group("Main Camera",gameplay.transform);cameraGo.tag="MainCamera";var cam=cameraGo.AddComponent<Camera>();cam.fieldOfView=60;cam.nearClipPlane=.08f;cam.farClipPlane=1800;cameraGo.AddComponent<AudioListener>();
        var cameraData=cameraGo.AddComponent<UniversalAdditionalCameraData>();cameraData.requiresDepthTexture=true;cameraData.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        var target=Group("CameraTarget_Exploracion",player.transform);target.transform.localPosition=Vector3.up*1.45f;
        var orbit=cameraGo.AddComponent<ThirdPersonOrbitCamera>();orbit.Configure(target.transform,player.GetComponent<PlayerInputReader>(),player.transform);
        var cs=new SerializedObject(orbit);cs.FindProperty("distance").floatValue=5.5f;cs.FindProperty("pitch").floatValue=14;cs.ApplyModifiedPropertiesWithoutUndo();
        cam.transform.SetPositionAndRotation(spawn+new Vector3(0,3,5.5f),Quaternion.Euler(14,180,0));
        var guide=player.AddComponent<IslandPrototypeGuide>();var gs=new SerializedObject(guide);gs.FindProperty("safePosition").vector3Value=spawn;gs.FindProperty("island").objectReferenceValue=terrain;gs.ApplyModifiedPropertiesWithoutUndo();
        var overview=Group("Camera_Vista_general",gameplay.transform).AddComponent<Camera>();overview.enabled=false;overview.fieldOfView=50;overview.farClipPlane=1800;overview.transform.position=new Vector3(155,132,-202);overview.transform.LookAt(new Vector3(0,5,-16));overview.gameObject.AddComponent<UniversalAdditionalCameraData>().requiresDepthTexture=true;
        Physics.SyncTransforms();DynamicGI.UpdateEnvironment();
        // Paint last: later asset imports can reset unsaved native terrain splat textures.
        data.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(data);
        var coastTex=new Texture2D(257,257,TextureFormat.RGBA32,false,true){name="T_IslandHeight",wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[257*257];for(int z=0;z<257;z++)for(int x=0;x<257;x++)pixels[z*257+x]=new Color(h[z,x],0,0,1);
        coastTex.SetPixels(pixels);coastTex.Apply();coastTex=Save(coastTex,Root+"/Textures/T_IslandHeight.asset");
        water.GetComponent<Renderer>().sharedMaterial.SetTexture("_IslandHeight",coastTex);EditorUtility.SetDirty(water.GetComponent<Renderer>().sharedMaterial);
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();Selection.activeGameObject=land;
        EditorApplication.delayCall += FinishTerrain;
        SceneView.lastActiveSceneView?.LookAt(new Vector3(0,0,-12),Quaternion.Euler(40,-35,0),170);
        Debug.Log("ARCHIPELAGO_READY: island=256m terrain, palms="+palmCount+", ship=35m, scene="+ScenePath);
    }
    [MenuItem("Tools/Pirate Legends/Actualizar costa y repintar isla")]
    public static void FinishTerrain()
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath) return;
        var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        if (!terrain) return;
        var d = terrain.terrainData;
        int n = d.heightmapResolution;
        var heights = d.GetHeights(0,0,n,n);
        var map = new Texture2D(n,n,TextureFormat.RGBA32,false,true) { name="T_IslandHeight",wrapMode=TextureWrapMode.Clamp };
        var pixels = new Color[n*n];
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)pixels[z*n+x]=new Color(heights[z,x],0,0,1);
        map.SetPixels(pixels);map.Apply();map=Save(map,Root+"/Textures/T_IslandHeight.asset");
        var waterMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/MAT_PrototypeOcean.mat");
        waterMat.SetTexture("_IslandHeight",map);EditorUtility.SetDirty(waterMat);
        AssetDatabase.SaveAssets();
        int size=d.alphamapResolution;var paint=new float[size,size,3];
        for(int z=0;z<size;z++)for(int x=0;x<size;x++)
        {
            float u=x/(float)(size-1),v=z/(float)(size-1),wx=u*256-128,wz=v*256-128;
            float y=d.GetInterpolatedHeight(u,v)+terrain.transform.position.y;
            float slope=d.GetSteepness(u,v);
            if(float.IsNaN(slope)||float.IsInfinity(slope))slope=0;
            float rock=Mathf.Clamp01(Smooth(25,47,slope)*.8f+Smooth(24,34,y)*.3f);
            float pathX=8-.32f*(wz+58)+5*Mathf.Sin((wz+58)*.045f);
            float path=(1-Smooth(1.5f,3.8f,Mathf.Abs(wx-pathX)))*Smooth(-64,-52,wz)*(1-Smooth(22,40,wz));
            float sand=Mathf.Max(1-Smooth(2.3f,5.8f,y),path*.9f)*(1-rock);
            paint[z,x,0]=sand;paint[z,x,1]=1-sand-rock;paint[z,x,2]=rock;
        }
        d.SetAlphamaps(0,0,paint);EditorUtility.SetDirty(d);AssetDatabase.SaveAssets();terrain.Flush();
    }

    struct IslandSpec
    {
        public string id, terrainName, dockRootName, settlementRootName, natureRootName;
        public string shopLabel, allyLabel, bossLabel;
        public Vector2 center;
        public float terrainSize, maxHeight;
        public float peakHeight, calderaDepth, ridgeBoost;
        public Color grassA, grassB, rockA, rockB;
        public int seed;
        public bool hasPalms, hasSnow, isFinalFortress;
    }

    static float ForjafuegoHeight(float lx, float lz)
    {
        // 1200x1200m GOD-TIER volcanic city-island: ~900m x 860m landmass + towering volcano mountain
        float r = Mathf.Sqrt(lx * lx / (448f * 448f) + lz * lz / (420f * 420f));
        float h = -12f + 27f * (1f - Smooth(.44f, 1.14f, r));

        // Colossal Northern Volcano Base Mountain around (-20, 265) — topped by FF_VolcanoPeak (185m+ total!)
        float vr = Mathf.Sqrt(Mathf.Pow((lx + 20f) / 178f, 2f) + Mathf.Pow((lz - 265f) / 155f, 2f));
        float volcanoMount = 94f * Mathf.Exp(-vr * vr * 1.05f);
        h += volcanoMount;

        // Grand City of Forjafuego multi-block plateau around (96, -42)
        h += 12.5f * Mathf.Exp(-((lx - 96f) * (lx - 96f) / 26000f + (lz + 42f) * (lz + 42f) / 22000f));
        // Western Citadel & Coastal Battery ridge around (-205, -34)
        h += 21.0f * Mathf.Exp(-((lx + 205f) * (lx + 205f) / 11000f + (lz + 34f) * (lz + 34f) / 11500f));
        // Eastern volcanic dramatic cliffs
        h += 38f * Mathf.Exp(-((lx - 268f) * (lx - 268f) / 9200f + (lz - 125f) * (lz - 125f) / 10500f));
        // Headland bluff for Lighthouse Forge (-62, -316)
        h += 11.0f * Mathf.Exp(-((lx + 62f) * (lx + 62f) / 2400f + (lz + 316f) * (lz + 316f) / 2400f));

        // Multi-scale volcanic topography
        h += 4.2f * (Mathf.PerlinNoise((lx + 3101f) * .014f, (lz + 3101f) * .014f) - .5f) * (1f - Smooth(.75f, 1.08f, r));
        h += 1.6f * (Mathf.PerlinNoise((lx + 917f) * .048f, (lz + 917f) * .048f) - .5f) * (1f - Smooth(.70f, 1.05f, r));

        // Sheltered southern harbor bay around (22, -372)
        h -= 12.5f * Mathf.Exp(-((lx - 22f) * (lx - 22f) / 5600f + (lz + 372f) * (lz + 372f) / 4800f));

        // Deep Magma Gorge around (18, 96) spanned by FF_VolcanicBridge
        float gorge = Mathf.Exp(-Mathf.Pow((lz - 96f) / 11f, 2f)) * (1f - Smooth(32f, 110f, Mathf.Abs(lx - 18f)));
        h -= 10.5f * gorge;

        // Flatten explorable city & landmark pads smoothly:
        // 1. Harbor Warehouse & Port Plaza terrace (68, -296)
        float whPad = Mathf.Sqrt(Mathf.Pow((lx - 68f) / 42f, 2f) + Mathf.Pow((lz + 296f) / 32f, 2f));
        h = Mathf.Lerp(h, 6.2f, 1f - Smooth(.72f, 1.45f, whPad));

        // 2. Lighthouse headland pad (-62, -316)
        float lhPad = Vector2.Distance(new Vector2(lx, lz), new Vector2(-62f, -316f));
        h = Mathf.Lerp(h, 13.0f, 1f - Smooth(12f, 28f, lhPad));

        // 3. Lower Barrio / Outpost District (-76, -214)
        float campPad = Mathf.Sqrt(Mathf.Pow((lx + 76f) / 42f, 2f) + Mathf.Pow((lz + 214f) / 34f, 2f));
        h = Mathf.Lerp(h, 9.8f, 1f - Smooth(.72f, 1.45f, campPad));

        // 4. MASSIVE City of Forjafuego plateau (96, -42) — wide flat ~240x200m city!
        float cityPad = Mathf.Sqrt(Mathf.Pow((lx - 96f) / 130f, 2f) + Mathf.Pow((lz + 42f) / 110f, 2f));
        h = Mathf.Lerp(h, 14.5f, 1f - Smooth(.68f, 1.32f, cityPad));

        // 5. West Citadel & Artillery Battery (-205, -34)
        float westPad = Mathf.Sqrt(Mathf.Pow((lx + 205f) / 56f, 2f) + Mathf.Pow((lz + 34f) / 52f, 2f));
        h = Mathf.Lerp(h, 23.0f, 1f - Smooth(.70f, 1.38f, westPad));

        // 6. Walkable Boss Caldera Arena in front of the Giant Volcano (-16, 178)
        float bossPad = Mathf.Sqrt(Mathf.Pow((lx + 16f) / 54f, 2f) + Mathf.Pow((lz - 178f) / 50f, 2f));
        h = Mathf.Lerp(h, 26.5f, 1f - Smooth(.68f, 1.36f, bossPad));

        // 7. Walkable Caldera Road from bridge (18, 110) -> (-16, 152)
        float passDist = SegDist(new Vector2(lx, lz), new[] { new Vector2(18f, 108f), new Vector2(4f, 132f), new Vector2(-16f, 154f) });
        h = Mathf.Lerp(h, 25.2f, (1f - Smooth(11f, 24f, passDist)) * .85f);

        // 8. Bridge abutment terraces at (18, 82) and (18, 110)
        float abS = Vector2.Distance(new Vector2(lx, lz), new Vector2(18f, 82f));
        h = Mathf.Lerp(h, 23.0f, 1f - Smooth(8.5f, 18f, abS));
        float abN = Vector2.Distance(new Vector2(lx, lz), new Vector2(18f, 110f));
        h = Mathf.Lerp(h, 23.4f, 1f - Smooth(8.5f, 18f, abN));

        // 9. Smooth harbor landing ramp at x = 22, z in [-382, -252]
        float dockRamp = (1f - Smooth(11f, 24f, Mathf.Abs(lx - 22f))) * Smooth(-388f, -360f, lz) * (1f - Smooth(-264f, -236f, lz));
        float rampY = Mathf.Lerp(1.8f, 9.2f, Mathf.InverseLerp(-366f, -254f, lz));
        h = Mathf.Lerp(h, rampY, dockRamp);

        return h;
    }

    static float TormentariaHeight(float lx, float lz)
    {
        // ULTRA-MONUMENTAL 1600x1600m Rocky Storm Metropolis Island (~1220m x 1160m landmass!)
        float r = Mathf.Sqrt(lx * lx / (615f * 615f) + lz * lz / (585f * 585f));
        float h = -12f + 30f * (1f - Smooth(.46f, 1.13f, r));

        // Colossal Northern Aguja del Trueno Citadel Mountain around (-20, 380)
        float sr = Mathf.Sqrt(Mathf.Pow((lx + 20f) / 210f, 2f) + Mathf.Pow((lz - 380f) / 185f, 2f));
        h += 96f * Mathf.Exp(-sr * sr * 1.05f);

        // Colossal Unified Rocky Metropolis plateau spanning (-190..+260, -350..+85)
        h += 14.5f * Mathf.Exp(-((lx - 32f) * (lx - 32f) / 96000f + (lz + 130f) * (lz + 130f) / 88000f));
        // West Cliff Bastion ridge around (-320, -40)
        h += 28.0f * Mathf.Exp(-((lx + 320f) * (lx + 320f) / 16000f + (lz + 40f) * (lz + 40f) / 16000f));
        // Dramatic Eastern coastal sea-cliffs
        h += 54f * Mathf.Exp(-((lx - 390f) * (lx - 390f) / 14000f + (lz - 140f) * (lz - 140f) / 16000f));
        // Headland bluff for Grand Storm Lighthouse (-118, -430)
        h += 19.0f * Mathf.Exp(-((lx + 118f) * (lx + 118f) / 3600f + (lz + 430f) * (lz + 430f) / 3600f));

        // Multi-scale rugged rocky cliff topography
        h += 5.2f * (Mathf.PerlinNoise((lx + 4202f) * .012f, (lz + 4202f) * .012f) - .5f) * (1f - Smooth(.75f, 1.08f, r));
        h += 2.0f * (Mathf.PerlinNoise((lx + 1419f) * .042f, (lz + 1419f) * .042f) - .5f) * (1f - Smooth(.70f, 1.05f, r));

        // Sheltered southern storm harbor bay around (22, -495)
        h -= 13.5f * Mathf.Exp(-((lx - 22f) * (lx - 22f) / 7200f + (lz + 495f) * (lz + 495f) / 6200f));

        // Deep Sea-Carved Abyss Gorge around (18, 165) spanned by TM_StormBridge
        float gorge = Mathf.Exp(-Mathf.Pow((lz - 165f) / 13f, 2f)) * (1f - Smooth(36f, 145f, Mathf.Abs(lx - 18f)));
        h -= 14.0f * gorge;

        // Flatten explorable pads smoothly:
        // 1. Harbor Warehouse & Port Plaza terrace (78, -415)
        float whPad = Mathf.Sqrt(Mathf.Pow((lx - 78f) / 56f, 2f) + Mathf.Pow((lz + 415f) / 44f, 2f));
        h = Mathf.Lerp(h, 9.2f, 1f - Smooth(.72f, 1.45f, whPad));

        // 2. Grand Lighthouse headland pad (-118, -430)
        float lhPad = Vector2.Distance(new Vector2(lx, lz), new Vector2(-118f, -430f));
        h = Mathf.Lerp(h, 20.0f, 1f - Smooth(16f, 34f, lhPad));

        // 3. COLOSSAL UNIFIED METROPOLIS PLATEAU (Gran Ciudad de Tormentaria: ~520m x 440m continuous!)
        float megaCityPad = Mathf.Sqrt(Mathf.Pow((lx - 32f) / 268f, 2f) + Mathf.Pow((lz + 130f) / 225f, 2f));
        h = Mathf.Lerp(h, 16.0f, 1f - Smooth(.68f, 1.22f, megaCityPad));

        // 4. Flat Summit Fortress Terrace for Aguja del Trueno Citadel (-20, 380)
        float spirePad = Vector2.Distance(new Vector2(lx, lz), new Vector2(-20f, 380f));
        h = Mathf.Lerp(h, 98.0f, 1f - Smooth(38f, 70f, spirePad));

        // 5. West Cliff Bastion (-320, -40)
        float westPad = Mathf.Sqrt(Mathf.Pow((lx + 320f) / 64f, 2f) + Mathf.Pow((lz + 40f) / 60f, 2f));
        h = Mathf.Lerp(h, 30.0f, 1f - Smooth(.70f, 1.38f, westPad));

        // 5B. Separated Eastern Energy Field & Research Laboratory Plateau (350, -125)
        float labPad = Mathf.Sqrt(Mathf.Pow((lx - 350f) / 96f, 2f) + Mathf.Pow((lz + 125f) / 92f, 2f));
        h = Mathf.Lerp(h, 20.0f, 1f - Smooth(.68f, 1.32f, labPad));

        // 6. Walkable Boss Summit Arena in front of Aguja del Trueno (-16, 265)
        float bossPad = Mathf.Sqrt(Mathf.Pow((lx + 16f) / 64f, 2f) + Mathf.Pow((lz - 265f) / 58f, 2f));
        h = Mathf.Lerp(h, 32.0f, 1f - Smooth(.68f, 1.36f, bossPad));

        // 7. Summit road from bridge (18, 180) -> (-16, 235)
        float passDist = SegDist(new Vector2(lx, lz), new[] { new Vector2(18f, 180f), new Vector2(4f, 208f), new Vector2(-16f, 238f) });
        h = Mathf.Lerp(h, 30.0f, (1f - Smooth(12f, 26f, passDist)) * .85f);

        // 8. Bridge abutment terraces at (18, 150) and (18, 180)
        float abS = Vector2.Distance(new Vector2(lx, lz), new Vector2(18f, 150f));
        h = Mathf.Lerp(h, 26.5f, 1f - Smooth(9.5f, 20f, abS));
        float abN = Vector2.Distance(new Vector2(lx, lz), new Vector2(18f, 180f));
        h = Mathf.Lerp(h, 27.0f, 1f - Smooth(9.5f, 20f, abN));

        // 9. Smooth harbor landing ramp at x = 22, z in [-512, -330]
        float dockRamp = (1f - Smooth(14f, 30f, Mathf.Abs(lx - 22f))) * Smooth(-512f, -482f, lz) * (1f - Smooth(-360f, -328f, lz));
        float rampY = Mathf.Lerp(1.8f, 16.0f, Mathf.InverseLerp(-486f, -345f, lz));
        h = Mathf.Lerp(h, rampY, dockRamp);

        return h;
    }

    static float EscarchaHeight(float lx, float lz)
    {
        // ULTRA-MONUMENTAL 1600x1600m ISLA ESCARCHA — Fiordo del Puerto, Ciudad Nórdica Helada y Ciudadela Glacial de 195m!
        float r = Mathf.Sqrt(lx * lx / (645f * 645f) + lz * lz / (605f * 605f));
        float h = -10f + 22f * (1f - Smooth(.48f, 1.06f, r));
        // Colossal northern glacial mountain & summit for the Glacial Citadel (-18, 320)
        h += 178f * Mathf.Exp(-((lx + 18f) * (lx + 18f) / 48000f + (lz - 320f) * (lz - 320f) / 44000f));
        // Western jagged glacier peaks (-340, 120) & eastern frost cliffs (360, 80)
        h += 76f * Mathf.Exp(-((lx + 340f) * (lx + 340f) / 26000f + (lz - 120f) * (lz - 120f) / 28000f));
        h += 68f * Mathf.Exp(-((lx - 360f) * (lx - 360f) / 24000f + (lz - 80f) * (lz - 80f) / 26000f));
        // Organic snowdrift & alpine ridge noise
        h += 9.5f * (Mathf.PerlinNoise((lx + 5303f) * .0085f, (lz + 5303f) * .0085f) - .45f) * (1f - Smooth(.72f, 1.02f, r));
        // Southern harbor fjord cove around (22, -480)
        h -= 14f * Mathf.Exp(-((lx - 22f) * (lx - 22f) / 8800f + (lz + 495f) * (lz + 495f) / 7200f));
        // Flat Nordic Frost Town plateau around (28, -145) — wide 360x280m livable arctic town!
        float townPad = Mathf.Sqrt(Mathf.Pow((lx - 28f) / 185f, 2f) + Mathf.Pow((lz + 145f) / 145f, 2f));
        h = Mathf.Lerp(h, 16.5f, 1f - Smooth(.72f, 1.15f, townPad));
        // Flatten Citadel Summit Boss Arena around (-18, 320)
        float summitPad = Vector2.Distance(new Vector2(lx, lz), new Vector2(-18f, 320f));
        h = Mathf.Lerp(h, 182f, 1f - Smooth(42f, 78f, summitPad));
        // Smooth landing ramp from southern dock (x = 22, z in [-505, -310])
        float dockRamp = (1f - Smooth(16f, 32f, Mathf.Abs(lx - 22f))) * Smooth(-510f, -478f, lz) * (1f - Smooth(-345f, -305f, lz));
        float rampY = Mathf.Lerp(2.0f, 16.5f, Mathf.InverseLerp(-482f, -325f, lz));
        h = Mathf.Lerp(h, rampY, dockRamp);
        return h;
    }

    static float CoronaNegraHeight(float lx, float lz)
    {
        // FINAL BOSS ISLAND 1800x1800m — ISLA DE LA CORONA NEGRA (Asiento de Darius Vhal)
        float r = Mathf.Sqrt(lx * lx / (720f * 720f) + lz * lz / (680f * 680f));
        float h = -12f + 24f * (1f - Smooth(.46f, 1.06f, r));
        // Colossal Northern Obsidian Citadel Peak (-16, 360) -> 205m Summit Boss Arena!
        h += 196f * Mathf.Exp(-((lx + 16f) * (lx + 16f) / 56000f + (lz - 360f) * (lz - 360f) / 52000f));
        // Jagged Twin Obsidian Horns flanking West (-390, 140) and East (400, 120)
        h += 105f * Mathf.Exp(-((lx + 390f) * (lx + 390f) / 28000f + (lz - 140f) * (lz - 140f) / 30000f));
        h += 98f  * Mathf.Exp(-((lx - 400f) * (lx - 400f) / 26000f + (lz - 120f) * (lz - 120f) / 28000f));
        // Sharp volcanic ridge noise
        h += 12f * (Mathf.PerlinNoise((lx + 6404f) * .009f, (lz + 6404f) * .009f) - .45f) * (1f - Smooth(.72f, 1.02f, r));
        // Southern Dread Harbor Cove around (22, -550)
        h -= 16f * Mathf.Exp(-((lx - 22f) * (lx - 22f) / 9600f + (lz + 560f) * (lz + 560f) / 8200f));
        // Wide Fortified Dread Garrison Fortress City Plateau around (24, -165)
        float cityPad = Mathf.Sqrt(Mathf.Pow((lx - 24f) / 210f, 2f) + Mathf.Pow((lz + 165f) / 160f, 2f));
        h = Mathf.Lerp(h, 18.5f, 1f - Smooth(.72f, 1.15f, cityPad));
        // Colossal Flat Final Boss Summit Arena around (-16, 360)
        float bossPad = Vector2.Distance(new Vector2(lx, lz), new Vector2(-16f, 360f));
        h = Mathf.Lerp(h, 204f, 1f - Smooth(52f, 92f, bossPad));
        // Smooth Dread Harbor landing ramp (x=22, z in [-575, -355])
        float dockRamp = (1f - Smooth(16f, 34f, Mathf.Abs(lx - 22f))) * Smooth(-580f, -545f, lz) * (1f - Smooth(-390f, -350f, lz));
        float rampY = Mathf.Lerp(2.0f, 18.5f, Mathf.InverseLerp(-550f, -365f, lz));
        h = Mathf.Lerp(h, rampY, dockRamp);
        return h;
    }

    static float CustomIslandHeight(IslandSpec spec, float lx, float lz)
    {
        if (spec.id == "Forjafuego") return ForjafuegoHeight(lx, lz);
        if (spec.id == "Tormentaria") return TormentariaHeight(lx, lz);
        if (spec.id == "Escarcha") return EscarchaHeight(lx, lz);
        if (spec.id == "CoronaNegra") return CoronaNegraHeight(lx, lz);
        float r = Mathf.Sqrt(lx * lx / (98f * 98f) + lz * lz / (88f * 88f));
        float h = -8f + 16.5f * (1f - Smooth(.46f, 1.20f, r));
        // Main peak / volcano / glacier / citadel mount
        h += spec.peakHeight * Mathf.Exp(-((lx + 18f) * (lx + 18f) / 820f + (lz - 24f) * (lz - 24f) / 720f));
        if (spec.calderaDepth > 0f)
            h -= spec.calderaDepth * Mathf.Exp(-((lx + 18f) * (lx + 18f) / 140f + (lz - 24f) * (lz - 24f) / 140f));
        // Secondary plateau for settlement & shop
        h += 8.5f * Mathf.Exp(-((lx - 28f) * (lx - 28f) / 520f + (lz + 22f) * (lz + 22f) / 520f));
        // Eastern ridge / cliffs
        h += spec.ridgeBoost * Mathf.Exp(-((lx - 42f) * (lx - 42f) / 420f + (lz - 12f) * (lz - 12f) / 540f));
        // Organic noise
        h += 1.4f * (Mathf.PerlinNoise((lx + spec.seed) * .048f, (lz + spec.seed) * .048f) - .5f) * (1f - Smooth(.78f, 1.08f, r));
        // Southern harbor cove
        h -= 4.0f * Mathf.Exp(-((lx - 12f) * (lx - 12f) / 460f + (lz + 65f) * (lz + 65f) / 520f));
        // Flatten settlement terrace around (26, -27)
        float pad = Mathf.Sqrt(Mathf.Pow((lx - 26f) / 9f, 2f) + Mathf.Pow((lz + 27f) / 9f, 2f));
        h = Mathf.Lerp(h, 8.8f, 1f - Smooth(.75f, 1.45f, pad));
        // Flatten camp clearing around (-8, -36)
        float campPad = Mathf.Sqrt(Mathf.Pow((lx + 8f) / 7f, 2f) + Mathf.Pow((lz + 36f) / 7f, 2f));
        h = Mathf.Lerp(h, 7.2f, 1f - Smooth(.75f, 1.4f, campPad));
        // Flatten boss arena plateau around (-16, 18)
        float arenaPad = Mathf.Sqrt(Mathf.Pow((lx + 16f) / 11f, 2f) + Mathf.Pow((lz - 18f) / 11f, 2f));
        if (spec.calderaDepth <= 0f)
            h = Mathf.Lerp(h, 13.5f, (1f - Smooth(.7f, 1.35f, arenaPad)) * .65f);
        // Smooth dock ramp at x = 8, z in [-84, -48]
        float dockPath = (1f - Smooth(4.2f, 9.5f, Mathf.Abs(lx - 8f))) * Smooth(-84f, -74f, lz) * (1f - Smooth(-56f, -46f, lz));
        float approach = Mathf.Lerp(1.8f, 4.5f, Mathf.InverseLerp(-75f, -52f, lz));
        return Mathf.Lerp(h, approach, dockPath);
    }

    static float SegDist(Vector2 p, Vector2[] pts)
    {
        float min = 1000f;
        for (int i = 1; i < pts.Length; i++)
        {
            var a = pts[i - 1]; var d = pts[i] - a;
            var q = a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            min = Mathf.Min(min, Vector2.Distance(p, q));
        }
        return min;
    }

    static void MarkStatic(GameObject go)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
    }

    static GameObject PlaceStarterKit(string id, string label, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Environment/StarterIsland/Prefabs/SI_" + id + ".prefab");
        if (!src) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = label;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        MarkStatic(go);
        return go;
    }

    static GameObject PlaceNatureKit(string id, string label, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Environment/IslandNature/Prefabs/" + id + ".prefab");
        if (!src) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = label;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        MarkStatic(go);
        return go;
    }

    static System.Collections.Generic.Dictionary<string, Material> ffPbrMats;

    static Texture2D LoadFFTexture(string fileName, bool isNormal = false)
    {
        string path = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/" + fileName;
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti)
        {
            bool dirty = false;
            if (isNormal && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                dirty = true;
            }
            if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
            if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer CreatePbrTerrainLayer(string name, string albedoPng, string normalPng, float tileSize, float smoothness = .18f)
    {
        string path = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/" + name + ".terrainlayer";
        Folder("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials");
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (!layer)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.diffuseTexture = LoadFFTexture(albedoPng, false);
        layer.normalMapTexture = LoadFFTexture(normalPng, true);
        layer.normalScale = 1.15f;
        layer.tileSize = new Vector2(tileSize, tileSize);
        layer.smoothness = smoothness;
        layer.metallic = 0f;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    static void EnsureForjafuegoPbrMaterials()
    {
        Folder("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials");
        ffPbrMats = new System.Collections.Generic.Dictionary<string, Material>();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var masAlb = LoadFFTexture("T_FF_Masonry_Albedo.png");
        var masNrm = LoadFFTexture("T_FF_Masonry_Normal.png", true);
        var woodAlb = LoadFFTexture("T_FF_WoodPlanks_Albedo.png");
        var woodNrm = LoadFFTexture("T_FF_WoodPlanks_Normal.png", true);
        var roofAlb = LoadFFTexture("T_FF_RoofTiles_Albedo.png");
        var roofNrm = LoadFFTexture("T_FF_RoofTiles_Normal.png", true);
        var lavaAlb = LoadFFTexture("T_FF_MoltenLava_Albedo.png");
        var lavaNrm = LoadFFTexture("T_FF_MoltenLava_Normal.png", true);

        Material BuildMat(string key, Color tint, Texture2D alb, Texture2D nrm, float smooth, float metal, Color emission)
        {
            string p = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", alb);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1.15f); }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.maxColorComponent > 0.01f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                if (alb) m.SetTexture("_EmissionMap", alb);
            }
            EditorUtility.SetDirty(m);
            ffPbrMats[key] = m;
            return m;
        }

        BuildMat("FF_BasaltDark",  new Color(.72f, .70f, .72f), masAlb, masNrm, .22f, .05f, Color.black);
        BuildMat("FF_BasaltMid",   new Color(.96f, .92f, .90f), masAlb, masNrm, .24f, .04f, Color.black);
        BuildMat("FF_BasaltWarm",  new Color(1.0f, .86f, .78f), masAlb, masNrm, .22f, .02f, Color.black);
        BuildMat("FF_WoodCharred", new Color(.52f, .44f, .38f), woodAlb, woodNrm, .18f, 0f, Color.black);
        BuildMat("FF_WoodTimber",  new Color(.88f, .78f, .68f), woodAlb, woodNrm, .22f, 0f, Color.black);
        BuildMat("FF_WoodPlank",   new Color(1.0f, .94f, .86f), woodAlb, woodNrm, .26f, 0f, Color.black);
        BuildMat("FF_RoofSlate",   new Color(.95f, .86f, .82f), roofAlb, roofNrm, .28f, .06f, Color.black);
        BuildMat("FF_WindowGlow",  new Color(1f, .80f, .38f), null, null, .6f, 0f, new Color(1f, .72f, .24f) * 2.4f);

        // Animated flowing HDR magma shader for all lava channels, rivers, vents, aqueduct & volcano crater
        var lavaShader = Shader.Find("PirateLegends/ForjafuegoLava") ?? shader;
        Material BuildLavaMat(string key, float emissionStr, Vector4 flow, Color coreCol, Color edgeCol)
        {
            string p = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(lavaShader); AssetDatabase.CreateAsset(m, p); }
            else if (m.shader != lavaShader) m.shader = lavaShader;
            m.SetTexture("_BaseMap", lavaAlb);
            m.SetColor("_CoreColor", coreCol);
            m.SetColor("_EdgeColor", edgeCol);
            m.SetColor("_CrustColor", new Color(.08f, .06f, .06f, 1f));
            m.SetVector("_FlowSpeed", flow);
            m.SetFloat("_EmissionStrength", emissionStr);
            m.SetFloat("_PulseSpeed", 2.2f);
            EditorUtility.SetDirty(m);
            ffPbrMats[key] = m;
            return m;
        }
        BuildLavaMat("FF_EmberGlow", 3.0f, new Vector4(.02f, .10f, -.03f, .06f), new Color(1f, .55f, .08f, 1f), new Color(.92f, .18f, .01f, 1f));
        BuildLavaMat("FF_LavaCore",  4.2f, new Vector4(.03f, .14f, -.04f, .09f), new Color(1f, .76f, .16f, 1f), new Color(.98f, .24f, .01f, 1f));
    }

    static System.Collections.Generic.Dictionary<string, Material> tmPbrMats;

    static Texture2D LoadTMTexture(string fileName, bool isNormal = false)
    {
        string path = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Textures/" + fileName;
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti)
        {
            bool dirty = false;
            if (isNormal && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                dirty = true;
            }
            if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
            if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer CreateTormentariaTerrainLayer(string name, string albedoPng, string normalPng, float tileSize, float smoothness = .28f, float metallic = 0f)
    {
        string path = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials/" + name + ".terrainlayer";
        Folder("Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials");
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (!layer)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.diffuseTexture = LoadTMTexture(albedoPng, false);
        layer.normalMapTexture = LoadTMTexture(normalPng, true);
        layer.normalScale = 1.25f;
        layer.tileSize = new Vector2(tileSize, tileSize);
        layer.smoothness = smoothness;
        layer.metallic = metallic;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    static void EnsureTormentariaPbrMaterials()
    {
        Folder("Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials");
        tmPbrMats = new System.Collections.Generic.Dictionary<string, Material>();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var stoneAlb = LoadTMTexture("T_TM_StoneMasonry_Albedo.png");
        var stoneNrm = LoadTMTexture("T_TM_StoneMasonry_Normal.png", true);
        var slateAlb = LoadTMTexture("T_TM_SlateRock_Albedo.png");
        var slateNrm = LoadTMTexture("T_TM_SlateRock_Normal.png", true);
        var woodAlb  = LoadTMTexture("T_TM_DarkTimber_Albedo.png");
        var woodNrm  = LoadTMTexture("T_TM_DarkTimber_Normal.png", true);
        var copAlb   = LoadTMTexture("T_TM_CopperRoof_Albedo.png");
        var copNrm   = LoadTMTexture("T_TM_CopperRoof_Normal.png", true);
        var energyTex = LoadTMTexture("T_TM_StormEnergy.png");

        Material BuildMat(string key, Color tint, Texture2D alb, Texture2D nrm, float smooth, float metal, Color emission)
        {
            string p = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials/MAT_" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            else if (m.shader != shader) m.shader = shader;
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", alb);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1.38f); }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission.maxColorComponent > 0.01f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                if (alb) m.SetTexture("_EmissionMap", alb);
            }
            EditorUtility.SetDirty(m);
            tmPbrMats[key] = m;
            return m;
        }

        BuildMat("TM_Stone",      new Color(.90f, .94f, .98f), stoneAlb, stoneNrm, .42f, .06f, Color.black);
        BuildMat("TM_Slate",      new Color(.86f, .91f, .98f), slateAlb, slateNrm, .48f, .10f, Color.black);
        BuildMat("TM_Timber",     new Color(.88f, .82f, .76f), woodAlb,  woodNrm,  .36f, .02f, Color.black);
        BuildMat("TM_Copper",     new Color(.95f, .99f, .97f), copAlb,   copNrm,   .64f, .68f, Color.black);
        BuildMat("TM_Brass",      new Color(.86f, .66f, .28f), null,     null,     .72f, .85f, Color.black);
        BuildMat("TM_Iron",       new Color(.18f, .22f, .27f), null,     null,     .54f, .78f, Color.black);
        BuildMat("TM_WindowGlow", new Color(1f, .86f, .52f),   null,     null,     .65f, 0f,   new Color(1f, .82f, .42f) * 2.8f);
        BuildMat("TM_SailCloth",  new Color(.76f, .80f, .84f), null,     null,     .14f, 0f,   Color.black);
        BuildMat("TM_Banner",     new Color(.14f, .34f, .58f), null,     null,     .18f, 0f,   Color.black);

        // Custom Animated Electric Plasma Shader
        var elecShader = Shader.Find("PirateLegends/TormentariaElectric") ?? shader;
        string elecPath = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials/MAT_TM_StormEnergy.mat";
        var elecMat = AssetDatabase.LoadAssetAtPath<Material>(elecPath);
        if (!elecMat) { elecMat = new Material(elecShader); AssetDatabase.CreateAsset(elecMat, elecPath); }
        else if (elecMat.shader != elecShader) elecMat.shader = elecShader;
        elecMat.SetTexture("_BaseMap", energyTex);
        elecMat.SetColor("_CoreColor", new Color(.76f, .97f, 1f, 1f));
        elecMat.SetColor("_RimColor", new Color(.14f, .58f, 1f, 1f));
        elecMat.SetFloat("_EmissionStrength", 4.6f);
        elecMat.SetVector("_ScrollSpeed", new Vector4(.18f, .55f, 0f, 0f));
        elecMat.SetFloat("_PulseSpeed", 3.8f);
        EditorUtility.SetDirty(elecMat);
        tmPbrMats["TM_StormEnergy"] = elecMat;

        // Custom Volumetric Lighthouse Beam Shader
        var beamShader = Shader.Find("PirateLegends/TormentariaBeam") ?? shader;
        string beamPath = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials/MAT_TM_BeamCone.mat";
        var beamMat = AssetDatabase.LoadAssetAtPath<Material>(beamPath);
        if (!beamMat) { beamMat = new Material(beamShader); AssetDatabase.CreateAsset(beamMat, beamPath); }
        else if (beamMat.shader != beamShader) beamMat.shader = beamShader;
        beamMat.SetColor("_Color", new Color(.74f, .94f, 1f, .34f));
        beamMat.SetFloat("_Intensity", 2.4f);
        beamMat.SetFloat("_FresnelFade", 2.2f);
        EditorUtility.SetDirty(beamMat);
        tmPbrMats["TM_BeamCone"] = beamMat;
    }

    static GameObject PlaceTormentariaKit(string id, string label, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f, bool addMeshCollider = true)
    {
        string fbxPath = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Models/TM_" + id + ".fbx";
        var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (mi && mi.bakeAxisConversion)
        {
            mi.bakeAxisConversion = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.SaveAndReimport();
        }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (!src) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = label;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                if (tmPbrMats != null)
                {
                    foreach (var kv in tmPbrMats)
                    {
                        if (mats[i].name.StartsWith(kv.Key))
                        {
                            mats[i] = kv.Value;
                            changed = true;
                            break;
                        }
                    }
                }
            }
            if (changed) r.sharedMaterials = mats;
            if (addMeshCollider && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
            {
                if (!r.GetComponent<Collider>())
                {
                    var mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }
        if (id != "LighthouseBeam" && id != "StormVortexRing" && id != "WindmillBlades" && id != "CompassRings")
            MarkStatic(go);
        return go;
    }

    static Material CreateTMParticleMat(string matName, string texFile, Color tint, bool additive)
    {
        Folder("Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials");
        string path = "Assets/_PirateLegends/Art/Environment/TormentariaIsland/Materials/" + matName + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != sh) m.shader = sh;
        var tex = LoadTMTexture(texFile);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem AddTormentariaRainVFX(string name, Transform parent, Vector3 pos, Material rainMat)
    {
        var go = Group(name, parent);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(26f, 36f);
        main.startSize = new ParticleSystem.MinMaxCurve(.18f, .34f);
        main.startColor = new Color(.78f, .92f, 1f, .62f);
        main.maxParticles = 1400;

        var em = ps.emission;
        em.rateOverTime = 720f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(82f, 4f, 82f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-9f, -6f);
        vel.y = new ParticleSystem.MinMaxCurve(-34f, -26f);
        vel.z = new ParticleSystem.MinMaxCurve(-5f, -2f);

        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = rainMat;
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.lengthScale = 5.2f;
        pr.velocityScale = 0.06f;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
        return ps;
    }

    static void AddElectricSparksVFX(string name, Transform parent, Vector3 pos, float radius, float rate, float minSize, float maxSize, Material sparkMat)
    {
        var go = Group(name, parent);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(.52f, .92f, 1f, 1f), new Color(.85f, .98f, 1f, 1f));
        main.maxParticles = 180;

        var em = ps.emission;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
        vel.y = new ParticleSystem.MinMaxCurve(0.8f, 4.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(.82f, .97f, 1f), 0f), new GradientColorKey(new Color(.18f, .64f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .18f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = sparkMat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    static void AddStormMistVFX(string name, Transform parent, Vector3 pos, float radius, float minSize, float maxSize, float riseSpeed, float rate, float life, Color tint, Material mistMat)
    {
        var go = Group(name, parent);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * .75f, life * 1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(riseSpeed * .6f, riseSpeed * 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = tint;
        main.maxParticles = 140;

        var em = ps.emission;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-4.5f, -1.5f);
        vel.y = new ParticleSystem.MinMaxCurve(riseSpeed * .3f, riseSpeed * .9f);
        vel.z = new ParticleSystem.MinMaxCurve(-2.5f, 1.5f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint * .85f, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(tint.a, .25f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mistMat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
    }

    static GameObject PlaceForjafuegoKit(string id, string label, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f, bool addMeshCollider = true)
    {
        string fbxPath = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Models/FF_" + id + ".fbx";
        var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (mi && mi.bakeAxisConversion)
        {
            mi.bakeAxisConversion = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.SaveAndReimport();
        }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (!src) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        go.name = label;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        // Apply high-res PBR materials with Albedo + Normal maps
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!mats[i]) continue;
                if (ffPbrMats != null)
                {
                    foreach (var kv in ffPbrMats)
                    {
                        if (mats[i].name.StartsWith(kv.Key))
                        {
                            mats[i] = kv.Value;
                            changed = true;
                            break;
                        }
                    }
                }
            }
            if (changed) r.sharedMaterials = mats;
            if (addMeshCollider && r is MeshRenderer)
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh && !r.GetComponent<Collider>())
                {
                    var mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }
        MarkStatic(go);
        return go;
    }

    static Material CreateParticleMat(string matName, Color tint, bool additive)
    {
        Folder("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials");
        string path = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/" + matName + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        var tex = LoadFFTexture(additive ? "T_FF_EmberSpark.png" : "T_FF_SmokePuff.png", false);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Surface", 1f); // Transparent
        m.SetFloat("_Blend", additive ? 2f : 0f); // 2=Additive, 0=Alpha
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AddSmokePlumeVFX(string label, Transform parent, Vector3 pos, float radius, float speed, float sizeMin, float sizeMax, float rate, float lifetime, Color color, Material smokeMat)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .8f, lifetime * 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .75f, speed * 1.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 240;
        var em = ps.emission;
        em.rateOverTime = rate;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 14f;
        sh.radius = radius;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .45f), new Keyframe(.5f, 1.35f), new Keyframe(1f, 2.3f)));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color * .7f, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(color.a, .18f), new GradientAlphaKey(color.a * .65f, .7f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = smokeMat;
    }

    static void AddFireEmbersVFX(string label, Transform parent, Vector3 pos, float radius, float height, float rate, float sizeMin, float sizeMax, Material emberMat)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .45f, .06f, 1f), new Color(1f, .82f, .22f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 320;
        var em = ps.emission;
        em.rateOverTime = rate;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(radius * 2f, height, radius * 2f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-.35f, .35f);
        vel.y = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
        vel.z = new ParticleSystem.MinMaxCurve(-.35f, .35f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 1.1f;
        noise.frequency = .45f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = emberMat;
    }

    static void AddVolcanoEruptionVFX(string label, Transform parent, Vector3 craterPos, Material emberMat)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, true);
        go.transform.position = craterPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(26f, 52f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
        main.gravityModifier = 0.85f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .35f, .03f, 1f), new Color(1f, .82f, .18f, 1f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 280;
        var em = ps.emission;
        em.rateOverTime = 26f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 32, 55, 0, 5.5f) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 26f;
        sh.radius = 12f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var trails = ps.trails;
        trails.enabled = true;
        trails.lifetime = new ParticleSystem.MinMaxCurve(.35f);
        trails.widthOverTrail = new ParticleSystem.MinMaxCurve(.45f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = emberMat;
        r.trailMaterial = emberMat;
    }

    static Material CreateFlameMat(string matName, Color tint)
    {
        Folder("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials");
        string path = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/" + matName + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        var tex = LoadFFTexture("T_FF_Flame.png", false);
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f); // Additive HDR fire glow
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 3010;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AddRealisticFireVFX(string label, Transform parent, Vector3 pos, float radius, float sizeMin, float sizeMax, float speed, float rate, float lifetime, Material flameMat)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .7f, lifetime * 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .75f, speed * 1.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin * .82f, sizeMax * .82f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-.18f, .18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .86f, .38f, .62f), new Color(1f, .52f, .08f, .56f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 240;
        var em = ps.emission;
        em.rateOverTime = rate;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 8f;
        sh.radius = radius * .85f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .45f), new Keyframe(.28f, 1.05f), new Keyframe(.75f, .55f), new Keyframe(1f, .10f)));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f, .96f, .62f), 0f), new GradientColorKey(new Color(1f, .56f, .08f), .38f), new GradientColorKey(new Color(.82f, .16f, .01f), .82f), new GradientColorKey(new Color(.35f, .04f, .01f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.68f, .14f), new GradientAlphaKey(.45f, .65f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = radius * .35f + .45f;
        noise.frequency = 1.65f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = flameMat;
    }

    static void AddWarmGlowLight(string label, Transform parent, Vector3 pos, Color color, float intensity, float range)
    {
        var lgo = new GameObject(label);
        lgo.transform.SetParent(parent, true);
        lgo.transform.position = pos;
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    [MenuItem("Tools/Pirate Legends/Completar mapa del archipiélago (5 islas GDD)")]
    public static void BuildFullArchipelagoMap()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath)
            throw new InvalidOperationException("Abrir SCN_Archipelago_Prototype en modo Edición antes de completar el mapa.");

        Folder("Assets/_PirateLegends/Scenes/Ocean/_Backups");
        EditorSceneManager.SaveScene(scene, "Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Archipelago_BeforeFullMap_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity", true);

        var landRoot = GameObject.Find("01_Isla_Terrain").transform;
        var seaRoot = GameObject.Find("02_Mar").transform;
        var harborRoot = GameObject.Find("03_Puerto_y_barco").transform;
        var oldNatureRoot = GameObject.Find("04_Rocas_y_palmeras")?.transform;
        var settlementRoot = GameObject.Find("07_Refugio_y_vida_isla").transform;
        var natureRoot = GameObject.Find("08_Naturaleza_Blender").transform;
        var weatherRoot = GameObject.Find("09_Clima_y_luces").transform;

        // Disable old placeholder distant islets now replaced by real playable islands
        if (oldNatureRoot)
        {
            foreach (Transform child in oldNatureRoot)
                if (child.name.StartsWith("Islote_lejano_")) child.gameObject.SetActive(false);
        }

        // Clean any previously generated additional islands so this builder is idempotent
        string[] islandIds = { "Forjafuego", "Tormentaria", "Escarcha", "CoronaNegra" };
        foreach (string id in islandIds)
        {
            foreach (Transform r in new[] { landRoot, harborRoot, settlementRoot, natureRoot })
            {
                var matches = r.Cast<Transform>().Where(t => t.name.Contains(id)).ToList();
                foreach (var m in matches) UnityEngine.Object.DestroyImmediate(m.gameObject);
            }
        }

        var sandLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(Root + "/Terrain/TL_Sand.terrainlayer");
        var terrainMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/MAT_IslandTerrain.mat");
        var woodMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/MAT_DockWood.mat");
        var paleWoodMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/MAT_DockBoards.mat");
        var darkStoneMat = Mat("MAT_FortressObsidian", new Color(.14f, .15f, .18f));
        var emberMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/StarterIsland/Materials/SI_Ember.mat");
        var iceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Frostbound/Materials/Ice.mat") ?? Mat("MAT_GlacierIce", new Color(.65f, .86f, .96f));
        var enemySwordPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Characters/Enemies/CorsarioEspadachin/PF_CorsarioEspadachin.prefab");
        var enemyBrawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Characters/Enemies/CorsarioLuchador/PF_CorsarioLuchador.prefab");

        // Ensure starter island has a descriptive alias in scene while keeping Isla_Alba intact
        var starterTerrainGo = GameObject.Find("Isla_Alba");
        var starterTerrain = starterTerrainGo.GetComponent<Terrain>();

        // Also place pirate enemies + boss spawn marker on starter island (Isla del Náufrago) if not present
        var starterGuardGroup = settlementRoot.Find("Guarnicion_Isla_Naufrago");
        if (starterGuardGroup) UnityEngine.Object.DestroyImmediate(starterGuardGroup.gameObject);
        starterGuardGroup = Group("Guarnicion_Isla_Naufrago", settlementRoot).transform;
        PlaceIslandGarrison(starterGuardGroup, starterTerrain, Vector2.zero, enemySwordPrefab, enemyBrawlerPrefab, "Capitan_Naufrago", "Tienda_Armeria", "Recluta_Espadachin");

        IslandSpec[] specs = new[]
        {
            new IslandSpec
            {
                id = "Forjafuego",
                terrainName = "Isla_Forjafuego",
                dockRootName = "Muelle_Forjafuego",
                settlementRootName = "Poblado_Forjafuego",
                natureRootName = "Naturaleza_Forjafuego",
                shopLabel = "Tienda_Taller_de_Artilleria",
                allyLabel = "Recluta_Artillero",
                bossLabel = "Capitan_Forjafuego",
                center = new Vector2(-7600f, 5200f),
                terrainSize = 1200f,
                maxHeight = 220f,
                peakHeight = 31f,
                calderaDepth = 11f,
                ridgeBoost = 11f,
                grassA = new Color(.25f, .17f, .11f),
                grassB = new Color(.42f, .24f, .14f),
                rockA = new Color(.14f, .11f, .11f),
                rockB = new Color(.29f, .18f, .14f),
                seed = 3101,
                hasPalms = true,
                hasSnow = false,
                isFinalFortress = false
            },
            new IslandSpec
            {
                id = "Tormentaria",
                terrainName = "Isla_Tormentaria",
                dockRootName = "Muelle_Tormentaria",
                settlementRootName = "Poblado_Tormentaria",
                natureRootName = "Naturaleza_Tormentaria",
                shopLabel = "Tienda_Taller_de_Navegacion",
                allyLabel = "Recluta_Tirador",
                bossLabel = "Capitan_Tormentaria",
                center = new Vector2(7800f, 5600f),
                terrainSize = 1600f,
                maxHeight = 260f,
                peakHeight = 36f,
                calderaDepth = 0f,
                ridgeBoost = 14f,
                grassA = new Color(.14f, .28f, .18f),
                grassB = new Color(.27f, .44f, .28f),
                rockA = new Color(.20f, .25f, .31f),
                rockB = new Color(.35f, .41f, .48f),
                seed = 4202,
                hasPalms = true,
                hasSnow = false,
                isFinalFortress = false
            },
            new IslandSpec
            {
                id = "Escarcha",
                terrainName = "Isla_Escarcha",
                dockRootName = "Muelle_Escarcha",
                settlementRootName = "Poblado_Escarcha",
                natureRootName = "Naturaleza_Escarcha",
                shopLabel = "Tienda_Astillero",
                allyLabel = "Recluta_Guerrero",
                bossLabel = "Capitan_Escarcha",
                center = new Vector2(-2600f, 12600f),
                terrainSize = 1600f,
                maxHeight = 260f,
                peakHeight = 185f,
                calderaDepth = 0f,
                ridgeBoost = 12f,
                grassA = new Color(.72f, .83f, .90f),
                grassB = new Color(.88f, .94f, .98f),
                rockA = new Color(.28f, .36f, .45f),
                rockB = new Color(.48f, .58f, .68f),
                seed = 5303,
                hasPalms = false,
                hasSnow = true,
                isFinalFortress = false
            },
            new IslandSpec
            {
                id = "CoronaNegra",
                terrainName = "Isla_CoronaNegra",
                dockRootName = "Muelle_CoronaNegra",
                settlementRootName = "Fortaleza_CoronaNegra",
                natureRootName = "Naturaleza_CoronaNegra",
                shopLabel = "Trono_Corona_Negra",
                allyLabel = "Estandarte_Corona_Negra",
                bossLabel = "JefeFinal_Darius_Vhal",
                center = new Vector2(2600f, 21200f),
                terrainSize = 1800f,
                maxHeight = 290f,
                peakHeight = 205f,
                calderaDepth = 0f,
                ridgeBoost = 16f,
                grassA = new Color(.16f, .17f, .15f),
                grassB = new Color(.26f, .25f, .22f),
                rockA = new Color(.10f, .11f, .13f),
                rockB = new Color(.22f, .22f, .26f),
                seed = 6404,
                hasPalms = false,
                hasSnow = false,
                isFinalFortress = true
            }
        };

        var allTerrains = new System.Collections.Generic.List<Terrain> { starterTerrain };
        var allDockPoints = new System.Collections.Generic.List<Transform>();
        var starterDockPt = GameObject.Find("Punto de embarque en el muelle")?.transform;
        if (starterDockPt) allDockPoints.Add(starterDockPt);

        Vector2[] harborPath = { new Vector2(8f, -74f), new Vector2(8f, -58f), new Vector2(12f, -48f), new Vector2(20f, -38f), new Vector2(26f, -31f), new Vector2(26f, -27f) };
        Vector2[] campPath = { new Vector2(12f, -48f), new Vector2(2f, -42f), new Vector2(-8f, -36f), new Vector2(-14f, -12f), new Vector2(-16f, 18f) };

        // Expanded explorable volcanic road network for 1200x1200m GOD-TIER Ciudad de Forjafuego
        Vector2[] ffMainRoad = { new Vector2(22f, -366f), new Vector2(22f, -280f), new Vector2(28f, -214f), new Vector2(60f, -140f), new Vector2(96f, -58f), new Vector2(148f, -24f) };
        Vector2[] ffWestRoad = { new Vector2(28f, -214f), new Vector2(-76f, -214f), new Vector2(-146f, -142f), new Vector2(-205f, -34f) };
        Vector2[] ffVolcanoRoad = { new Vector2(96f, -42f), new Vector2(62f, 18f), new Vector2(26f, 62f), new Vector2(18f, 96f), new Vector2(4f, 134f), new Vector2(-16f, 178f) };

        // Expanded explorable rocky storm road network for ULTRA-MONUMENTAL 1600x1600m Isla Tormentaria
        Vector2[] tmMainRoad  = { new Vector2(22f, -486f), new Vector2(22f, -360f), new Vector2(26f, -230f), new Vector2(32f, -120f), new Vector2(120f, -110f), new Vector2(220f, -80f) };
        Vector2[] tmWestRoad  = { new Vector2(26f, -230f), new Vector2(-120f, -190f), new Vector2(-220f, -120f), new Vector2(-320f, -40f) };
        Vector2[] tmSpireRoad = { new Vector2(32f, -40f), new Vector2(24f, 65f), new Vector2(18f, 165f), new Vector2(4f, 210f), new Vector2(-16f, 265f) };

        EnsureForjafuegoPbrMaterials();
        var ffSandLayer = CreatePbrTerrainLayer("TL_Forjafuego_PBR_Sand", "T_FF_VolcanicSand_Albedo.png", "T_FF_VolcanicSand_Normal.png", 14f, .16f);
        var ffEarthLayer = CreatePbrTerrainLayer("TL_Forjafuego_PBR_Earth", "T_FF_VolcanicEarth_Albedo.png", "T_FF_VolcanicEarth_Normal.png", 18f, .14f);
        var ffRockLayer = CreatePbrTerrainLayer("TL_Forjafuego_PBR_Rock", "T_FF_BasaltRock_Albedo.png", "T_FF_BasaltRock_Normal.png", 22f, .22f);

        EnsureTormentariaPbrMaterials();
        // 100% ROCKY island: Wet Dark Gravel, Rugged Slate Rock, Cliff Slate Rock & Carved Rock-Energy City Ground (NO grass!)
        var tmSandLayer       = CreateTormentariaTerrainLayer("TL_Tormentaria_PBR_Sand",       "T_TM_WetSand_Albedo.png",    "T_TM_WetSand_Normal.png",    16f, .36f, 0f);
        var tmGrassLayer      = CreateTormentariaTerrainLayer("TL_Tormentaria_PBR_Grass",      "T_TM_SlateRock_Albedo.png",  "T_TM_SlateRock_Normal.png",  20f, .40f, .04f);
        var tmRockLayer       = CreateTormentariaTerrainLayer("TL_Tormentaria_PBR_Rock",       "T_TM_SlateRock_Albedo.png",  "T_TM_SlateRock_Normal.png",  28f, .44f, .06f);
        var tmCityPavingLayer = CreateTormentariaTerrainLayer("TL_Tormentaria_PBR_CityPaving", "T_TM_CityPaving_Albedo.png", "T_TM_CityPaving_Normal.png", 14f, .54f, .18f);

        foreach (var spec in specs)
        {
            rng = new System.Random(spec.seed);
            var midLayer = Layer("TL_" + spec.id + "_Surface", spec.grassA, spec.grassB, 10f);
            var peakLayer = Layer("TL_" + spec.id + "_Rock", spec.rockA, spec.rockB, 12f);

            int hRes = spec.terrainSize > 300f ? 513 : 257;
            int aRes = spec.terrainSize > 300f ? 512 : 256;
            float half = spec.terrainSize * .5f;
            float maxH = spec.maxHeight;

            string tdPath = Root + "/Terrain/TD_" + spec.id + ".asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath);
            if (!td)
            {
                td = new TerrainData
                {
                    name = "TD_" + spec.id,
                    heightmapResolution = hRes,
                    alphamapResolution = aRes,
                    size = new Vector3(spec.terrainSize, maxH, spec.terrainSize)
                };
                AssetDatabase.CreateAsset(td, tdPath);
            }
            else
            {
                td.heightmapResolution = hRes;
                td.alphamapResolution = aRes;
                td.size = new Vector3(spec.terrainSize, maxH, spec.terrainSize);
            }
            var h = new float[hRes, hRes];
            for (int z = 0; z < hRes; z++)
            for (int x = 0; x < hRes; x++)
            {
                float lx = (x / (float)(hRes - 1)) * spec.terrainSize - half;
                float lz = (z / (float)(hRes - 1)) * spec.terrainSize - half;
                h[z, x] = Mathf.Clamp01((CustomIslandHeight(spec, lx, lz) + 12f) / maxH);
            }
            td.SetHeights(0, 0, h);
            var esSnowLayer   = spec.id == "Escarcha" ? CreateEsTerrainLayer("TL_Escarcha_PBR_Snow",   "T_ES_SnowDrift_Albedo.png",  "T_ES_SnowDrift_Normal.png",  22f, .24f) : null;
            var esIceLayer    = spec.id == "Escarcha" ? CreateEsTerrainLayer("TL_Escarcha_PBR_Ice",    "T_ES_GlacialIce_Albedo.png", "T_ES_GlacialIce_Normal.png", 18f, .62f) : null;
            var esRockLayer   = spec.id == "Escarcha" ? CreateEsTerrainLayer("TL_Escarcha_PBR_Rock",   "T_ES_FrostRock_Albedo.png",  "T_ES_FrostRock_Normal.png",  24f, .22f) : null;
            var esCobbleLayer = spec.id == "Escarcha" ? CreateEsTerrainLayer("TL_Escarcha_PBR_Cobble", "T_ES_IceCobble_Albedo.png",  "T_ES_IceCobble_Normal.png",  12f, .38f) : null;

            var cnAshLayer   = spec.id == "CoronaNegra" ? CreateCnTerrainLayer("TL_Corona_PBR_Ash",    "T_CN_ObsidianAsh_Albedo.png",    "T_CN_ObsidianAsh_Normal.png",    22f, .18f) : null;
            var cnVeinLayer  = spec.id == "CoronaNegra" ? CreateCnTerrainLayer("TL_Corona_PBR_Veins",  "T_CN_CrimsonVeins_Albedo.png",   "T_CN_CrimsonVeins_Normal.png",   18f, .35f) : null;
            var cnRockLayer  = spec.id == "CoronaNegra" ? CreateCnTerrainLayer("TL_Corona_PBR_Rock",   "T_CN_DarkBasalt_Albedo.png",     "T_CN_DarkBasalt_Normal.png",     24f, .24f) : null;
            var cnPaveLayer  = spec.id == "CoronaNegra" ? CreateCnTerrainLayer("TL_Corona_PBR_Paving", "T_CN_FortressPaving_Albedo.png", "T_CN_FortressPaving_Normal.png", 12f, .36f) : null;

            td.terrainLayers = spec.id == "Forjafuego"
                ? new[] { ffSandLayer, ffEarthLayer, ffRockLayer }
                : spec.id == "Tormentaria"
                    ? new[] { tmSandLayer, tmGrassLayer, tmRockLayer, tmCityPavingLayer }
                    : spec.id == "Escarcha"
                        ? new[] { esSnowLayer, esIceLayer, esRockLayer, esCobbleLayer }
                        : spec.id == "CoronaNegra"
                            ? new[] { cnAshLayer, cnVeinLayer, cnRockLayer, cnPaveLayer }
                            : new[] { sandLayer, midLayer, peakLayer };

            int layerCount = td.terrainLayers.Length;
            var alpha = new float[aRes, aRes, layerCount];
            for (int z = 0; z < aRes; z++)
            for (int x = 0; x < aRes; x++)
            {
                float lx = x / (float)(aRes - 1) * spec.terrainSize - half;
                float lz = z / (float)(aRes - 1) * spec.terrainSize - half;
                float y = CustomIslandHeight(spec, lx, lz);
                float dx = (CustomIslandHeight(spec, lx + 1f, lz) - CustomIslandHeight(spec, lx - 1f, lz)) * .5f;
                float dz = (CustomIslandHeight(spec, lx, lz + 1f) - CustomIslandHeight(spec, lx, lz - 1f)) * .5f;
                float slope = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                float rock = Mathf.Clamp01(Smooth(14f, 36f, slope) * .85f + Smooth(18f, 34f, y) * .55f);
                var p = new Vector2(lx, lz);
                float route;
                float cityPave = 0f;
                if (spec.id == "Forjafuego")
                {
                    float r1 = 1f - Smooth(2.2f, 4.8f, SegDist(p, ffMainRoad));
                    float r2 = (1f - Smooth(1.8f, 4.2f, SegDist(p, ffWestRoad))) * .9f;
                    float r3 = (1f - Smooth(2.0f, 4.4f, SegDist(p, ffVolcanoRoad))) * .9f;
                    route = Mathf.Max(r1, Mathf.Max(r2, r3));
                }
                else if (spec.id == "Tormentaria")
                {
                    float r1 = 1f - Smooth(4.0f, 8.5f, SegDist(p, tmMainRoad));
                    float r2 = (1f - Smooth(3.0f, 6.5f, SegDist(p, tmWestRoad))) * .9f;
                    float r3 = (1f - Smooth(3.5f, 7.0f, SegDist(p, tmSpireRoad))) * .95f;
                    route = Mathf.Max(r1, Mathf.Max(r2, r3));
                    float megaPad = 1f - Smooth(.72f, 1.06f, Mathf.Sqrt(Mathf.Pow((lx - 32f) / 264f, 2f) + Mathf.Pow((lz + 130f) / 222f, 2f)));
                    float portPad = 1f - Smooth(.72f, 1.15f, Mathf.Sqrt(Mathf.Pow((lx - 48f) / 72f, 2f) + Mathf.Pow((lz + 425f) / 60f, 2f)));
                    float bossArena = 1f - Smooth(.68f, 1.08f, Mathf.Sqrt(Mathf.Pow((lx + 16f) / 62f, 2f) + Mathf.Pow((lz - 265f) / 56f, 2f)));
                    float spireTerrace = 1f - Smooth(30f, 52f, Vector2.Distance(p, new Vector2(-20f, 380f)));
                    float labTerrace = 1f - Smooth(.68f, 1.12f, Mathf.Sqrt(Mathf.Pow((lx - 350f) / 94f, 2f) + Mathf.Pow((lz + 125f) / 90f, 2f)));
                    cityPave = Mathf.Clamp01(Mathf.Max(Mathf.Max(megaPad, portPad), Mathf.Max(Mathf.Max(bossArena, spireTerrace), Mathf.Max(labTerrace, route))));
                    cityPave *= (1f - Smooth(24f, 40f, slope));
                }
                else if (spec.id == "Escarcha")
                {
                    float townP = 1f - Smooth(.72f, 1.08f, Mathf.Sqrt(Mathf.Pow((lx - 28f) / 182f, 2f) + Mathf.Pow((lz + 145f) / 142f, 2f)));
                    float roadP = (1f - Smooth(6f, 14f, Mathf.Abs(lx - 22f))) * Smooth(-495f, -455f, lz) * (1f - Smooth(320f, 360f, lz));
                    route = roadP;
                    cityPave = Mathf.Clamp01(Mathf.Max(townP, roadP)) * (1f - Smooth(24f, 38f, slope));
                }
                else if (spec.id == "CoronaNegra")
                {
                    float fortP = 1f - Smooth(.72f, 1.08f, Mathf.Sqrt(Mathf.Pow((lx - 24f) / 205f, 2f) + Mathf.Pow((lz + 165f) / 155f, 2f)));
                    float roadP = (1f - Smooth(7f, 15f, Mathf.Abs(lx - 22f))) * Smooth(-565f, -525f, lz) * (1f - Smooth(365f, 405f, lz));
                    float arenaP = 1f - Smooth(46f, 74f, Vector2.Distance(p, new Vector2(-16f, 360f)));
                    route = roadP;
                    cityPave = Mathf.Clamp01(Mathf.Max(Mathf.Max(fortP, roadP), arenaP)) * (1f - Smooth(26f, 40f, slope));
                }
                else
                {
                    route = Mathf.Max(1f - Smooth(1.4f, 3.0f, SegDist(p, harborPath)), (1f - Smooth(1.0f, 2.4f, SegDist(p, campPath))) * .85f);
                }
                float beach = 1f - Smooth(2.2f, 5.2f, y);
                float sand = Mathf.Max(beach, spec.id == "Tormentaria" ? 0f : route) * (1f - rock) * (1f - cityPave);
                float rockW = rock * (1f - cityPave);
                float grassW = Mathf.Max(0f, 1f - sand - rockW - cityPave);
                alpha[z, x, 0] = sand;
                alpha[z, x, 1] = grassW;
                alpha[z, x, 2] = rockW;
                if (layerCount > 3) alpha[z, x, 3] = cityPave;
            }
            td.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(td);

            var tgo = Terrain.CreateTerrainGameObject(td);
            tgo.name = spec.terrainName;
            tgo.transform.SetParent(landRoot, false);
            tgo.transform.position = new Vector3(spec.center.x - half, -12f, spec.center.y - half);
            MarkStatic(tgo);
            var terrain = tgo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 1200f;
            terrain.drawInstanced = true;
            terrain.materialTemplate = terrainMat;
            td.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(td);
            terrain.Flush();
            allTerrains.Add(terrain);

            float GroundAt(float lx, float lz)
            {
                Vector3 wp = new Vector3(spec.center.x + lx, 0f, spec.center.y + lz);
                return terrain.SampleHeight(wp) + terrain.transform.position.y;
            }
            Vector3 WorldAt(float lx, float lz, float yOffset = 0f)
            {
                return new Vector3(spec.center.x + lx, GroundAt(lx, lz) + yOffset, spec.center.y + lz);
            }

            // 1. Modular Dock & Boarding Point under 03_Puerto_y_barco
            if (spec.id == "Forjafuego")
            {
                // GOD-TIER 1200x1200m Ciudad de Forjafuego — Towering Volcano, Monumental Forge Citadel, Magma Aqueduct & Dense City
                var ffDockGroup = Group(spec.dockRootName, harborRoot);
                ffDockGroup.transform.position = new Vector3(spec.center.x, 0f, spec.center.y);
                for (int i = 0; i < 74; i++)
                    Cube("Tablon_" + i, ffDockGroup.transform, new Vector3(22f, 1.9f, -358f - i), new Vector3(7.0f, .24f, .92f), i % 4 == 0 ? woodMat : paleWoodMat);
                for (int i = 0; i < 19; i++)
                foreach (float px in new[] { 18.7f, 25.3f })
                {
                    Cylinder("Pilote", ffDockGroup.transform, new Vector3(px, -.6f, -358f - i * 4), new Vector3(.32f, 3.6f, .32f), woodMat);
                    if (i < 18) Cube("Baranda", ffDockGroup.transform, new Vector3(px, 2.68f, -360f - i * 4), new Vector3(.16f, .16f, 3.8f), woodMat);
                }
                MarkStatic(ffDockGroup);
                var ffDockPt = Group("Punto_embarque_" + spec.id, ffDockGroup.transform);
                ffDockPt.transform.localPosition = new Vector3(22f, 2.05f, -430.5f);
                allDockPoints.Add(ffDockPt.transform);

                var ffSetGroup = Group(spec.settlementRootName, settlementRoot).transform;
                var smokeMat = CreateParticleMat("MAT_FF_VolcanicSmoke", new Color(.22f, .19f, .18f, .52f), additive: false);
                var emberPartMat = CreateParticleMat("MAT_FF_FireEmbers", new Color(1f, .62f, .16f, .92f), additive: true);
                var flameMat = CreateFlameMat("MAT_FF_RealisticFlame", new Color(1f, .88f, .55f, 1f));

                // DISTRITO 1: ENTRADA MONUMENTAL AL PUERTO, PILONES DE FUEGO, TORRES PORTUARIAS Y AVENIDA DE LAVA
                foreach (float lz in new[] { -362f, -394f, -428f })
                foreach (float lx in new[] { 18.7f, 25.3f })
                {
                    var post = Cylinder("Poste_de_amarre", ffSetGroup, new Vector3(spec.center.x + lx, 2.45f, spec.center.y + lz), new Vector3(.30f, .48f, .30f), woodMat);
                    MarkStatic(post);
                    PlaceStarterKit("Lantern", "Farol_del_puerto_Forjafuego", ffSetGroup, new Vector3(spec.center.x + lx, 2.96f, spec.center.y + lz), 0f, .9f);
                }
                // Pilones monumentales de fuego flanqueando la entrada del muelle y la fortaleza portuaria
                Vector3[] entrancePylons =
                {
                    new Vector3(spec.center.x + 12.0f, 0.2f, spec.center.y - 426f),
                    new Vector3(spec.center.x + 32.0f, 0.2f, spec.center.y - 426f),
                    WorldAt(6f, -346f, -.4f),
                    WorldAt(38f, -346f, -.4f),
                };
                for (int pi = 0; pi < entrancePylons.Length; pi++)
                {
                    var pp = entrancePylons[pi];
                    PlaceForjafuegoKit("GrandEntrancePylon", "Pilon_Fuego_Entrada_" + (pi + 1), ffSetGroup, pp, 0f, 1.15f, addMeshCollider: true);
                    AddRealisticFireVFX("VFX_Llamas_Pilon_Entrada_" + (pi + 1), ffSetGroup, pp + new Vector3(0f, 14.2f, 0f), 1.4f, 3.2f, 6.2f, 4.5f, 22f, 1.1f, flameMat);
                    AddFireEmbersVFX("VFX_Chispas_Pilon_Entrada_" + (pi + 1), ffSetGroup, pp + new Vector3(0f, 15.0f, 0f), 1.8f, 1.5f, 16f, .18f, .42f, emberPartMat);
                    AddWarmGlowLight("Luz_Pilon_Entrada_" + (pi + 1), ffSetGroup, pp + new Vector3(0f, 15.5f, 0f), new Color(1f, .46f, .08f), 28f, 46f);
                }
                // Avenida de Fuego desde la fortaleza portuaria hasta el Arco de Basalto: canales de lava + braseros con llamas reales
                foreach (float side in new[] { -1f, 1f })
                {
                    PlaceForjafuegoKit("GroundLavaChannel", "Canal_Lava_Entrada_" + (side < 0 ? "Oeste_1" : "Este_1"), ffSetGroup, WorldAt(22f + side * 6.5f, -324f, -.12f), 0f, 1.15f, addMeshCollider: true);
                    PlaceForjafuegoKit("GroundLavaChannel", "Canal_Lava_Entrada_" + (side < 0 ? "Oeste_2" : "Este_2"), ffSetGroup, WorldAt(22f + side * 6.5f, -304f, -.12f), 0f, 1.15f, addMeshCollider: true);
                    AddFireEmbersVFX("VFX_Chispas_Canal_Entrada_" + (side < 0 ? "Oeste" : "Este"), ffSetGroup, WorldAt(22f + side * 6.5f, -314f, .6f), 2.2f, 1.2f, 18f, .14f, .32f, emberPartMat);
                    foreach (float bz in new[] { -332f, -312f, -292f })
                    {
                        var ebp = WorldAt(22f + side * 9.5f, bz);
                        PlaceForjafuegoKit("BrazierPillar", "Brasero_Avenida_Entrada", ffSetGroup, ebp, 0f, 1.35f);
                        AddRealisticFireVFX("VFX_Llamas_Avenida_Entrada", ffSetGroup, ebp + new Vector3(0f, 4.3f, 0f), .45f, 1.4f, 2.8f, 2.8f, 16f, .75f, flameMat);
                    }
                }
                AddWarmGlowLight("Luz_Avenida_Entrada_1", ffSetGroup, WorldAt(22f, -322f, 4.5f), new Color(1f, .42f, .06f), 26f, 42f);
                AddWarmGlowLight("Luz_Avenida_Entrada_2", ffSetGroup, WorldAt(22f, -296f, 4.5f), new Color(1f, .42f, .06f), 26f, 42f);
                AddFireEmbersVFX("VFX_Ambiente_Fuego_Entrada", ffSetGroup, WorldAt(22f, -312f, 5f), 42f, 10f, 38f, .14f, .34f, emberPartMat);
                PlaceForjafuegoKit("LavaVent", "Grieta_Magma_Entrada_Oeste", ffSetGroup, WorldAt(2f, -304f, -.25f), 25f, 1.15f, addMeshCollider: false);
                PlaceForjafuegoKit("LavaVent", "Grieta_Magma_Entrada_Este", ffSetGroup, WorldAt(42f, -308f, -.25f), 155f, 1.15f, addMeshCollider: false);

                PlaceForjafuegoKit("HarborFortWall", "Fortaleza_Entrada_Puerto", ffSetGroup, WorldAt(22f, -342f, -.3f), 0f, 1.35f, addMeshCollider: true);
                PlaceForjafuegoKit("HarborCrane", "Grua_Muelle_1", ffSetGroup, new Vector3(spec.center.x + 26.4f, 2.02f, spec.center.y - 404f), -90f, 1.35f);
                PlaceForjafuegoKit("HarborCrane", "Grua_Muelle_2", ffSetGroup, new Vector3(spec.center.x + 17.6f, 2.02f, spec.center.y - 384f), 90f, 1.25f);
                PlaceForjafuegoKit("HarborCrane", "Grua_Muelle_3", ffSetGroup, new Vector3(spec.center.x + 26.4f, 2.02f, spec.center.y - 368f), -90f, 1.20f);
                PlaceForjafuegoKit("PowderKegStack", "Polvorin_Muelle_Forjafuego", ffSetGroup, new Vector3(spec.center.x + 19.8f, 2.02f, spec.center.y - 392f), 25f, 1.15f);
                PlaceStarterKit("RopeCoil", "Amarre_muelle_Forjafuego", ffSetGroup, new Vector3(spec.center.x + 19.8f, 2.03f, spec.center.y - 418f));

                // Faro-Brasero Volcánico Gigante en el promontorio costero
                var lhPos = WorldAt(-62f, -316f);
                PlaceForjafuegoKit("LighthouseForge", "Faro_Brasero_Forjafuego", ffSetGroup, lhPos, 0f, 1.65f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Faro_Brasero", ffSetGroup, lhPos + new Vector3(0f, 24.0f, 0f), new Color(1f, .50f, .10f), 55f, 95f);
                AddRealisticFireVFX("VFX_Llamas_Faro_Brasero", ffSetGroup, lhPos + new Vector3(0f, 23.2f, 0f), 1.8f, 4.2f, 8.0f, 5.2f, 28f, 1.1f, flameMat);
                AddFireEmbersVFX("VFX_Fuego_Faro_Brasero", ffSetGroup, lhPos + new Vector3(0f, 24.5f, 0f), 2.4f, 2.0f, 34f, .45f, 1.1f, emberPartMat);
                AddSmokePlumeVFX("VFX_Humo_Faro_Brasero", ffSetGroup, lhPos + new Vector3(0f, 28.0f, 0f), 1.6f, 4.2f, 2.8f, 5.5f, 7f, 7.5f, new Color(.24f, .21f, .19f, .42f), smokeMat);

                // Almacenes portuarios y taberna del muelle
                PlaceForjafuegoKit("HarborWarehouse", "Almacen_Portuario_1", ffSetGroup, WorldAt(58f, -298f), -25f, 1.32f, addMeshCollider: true);
                PlaceForjafuegoKit("HarborWarehouse", "Almacen_Portuario_2", ffSetGroup, WorldAt(78f, -288f), -42f, 1.28f, addMeshCollider: true);
                PlaceForjafuegoKit("HarborWarehouse", "Almacen_Portuario_3", ffSetGroup, WorldAt(68f, -316f), -12f, 1.22f, addMeshCollider: true);
                PlaceForjafuegoKit("VolcanicHouseA", "Casa_Capitania_Puerto", ffSetGroup, WorldAt(44f, -304f), -10f, 1.22f, addMeshCollider: true);
                PlaceForjafuegoKit("PowderKegStack", "Polvorin_Almacen", ffSetGroup, WorldAt(48f, -292f), 15f, 1.2f);

                // DISTRITO 2: ARCO DE BASALTO, BARRIO BAJO Y MURALLAS DE LA CIUDAD
                PlaceForjafuegoKit("BasaltArch", "Arco_Basalto_Forjafuego", ffSetGroup, WorldAt(22f, -282f, -.6f), 4f, 1.85f);
                PlaceForjafuegoKit("BrazierPillar", "Brasero_Arco_Oeste", ffSetGroup, WorldAt(10f, -290f), 0f, 1.45f);
                PlaceForjafuegoKit("BrazierPillar", "Brasero_Arco_Este", ffSetGroup, WorldAt(34f, -290f), 0f, 1.45f);
                AddFireEmbersVFX("VFX_Brasero_Arco_1", ffSetGroup, WorldAt(10f, -290f, 4.6f), .6f, .5f, 12f, .16f, .40f, emberPartMat);
                AddFireEmbersVFX("VFX_Brasero_Arco_2", ffSetGroup, WorldAt(34f, -290f, 4.6f), .6f, .5f, 12f, .16f, .40f, emberPartMat);

                // Portón Monumental + Murallas de Basalto rodeando la entrada sur de la ciudad
                PlaceForjafuegoKit("TownGate", "Porton_Ciudad_Sur", ffSetGroup, WorldAt(60f, -140f, -.2f), 32f, 1.55f, addMeshCollider: true);
                PlaceForjafuegoKit("FortressWall", "Muralla_Ciudad_1", ffSetGroup, WorldAt(42f, -128f, -.3f), 32f, 1.35f, addMeshCollider: true);
                PlaceForjafuegoKit("FortressWall", "Muralla_Ciudad_2", ffSetGroup, WorldAt(78f, -152f, -.3f), 32f, 1.35f, addMeshCollider: true);
                PlaceForjafuegoKit("FortressWall", "Muralla_Ciudad_3", ffSetGroup, WorldAt(24f, -116f, -.3f), 32f, 1.35f, addMeshCollider: true);
                PlaceForjafuegoKit("FortressWall", "Muralla_Ciudad_4", ffSetGroup, WorldAt(96f, -164f, -.3f), 32f, 1.35f, addMeshCollider: true);

                // Barrio Bajo / Puesto Avanzado al suroeste
                var ffCampPos = WorldAt(-76f, -214f);
                var ffCamp = PlaceStarterKit("Camp", "Campamento_BarrioBajo", ffSetGroup, ffCampPos);
                if (ffCamp)
                {
                    var b1 = ffCamp.AddComponent<BoxCollider>(); b1.center = new Vector3(0f, .35f, 2.3f); b1.size = new Vector3(2.6f, .65f, .6f);
                    var b2 = ffCamp.AddComponent<BoxCollider>(); b2.center = new Vector3(0f, .35f, -2.3f); b2.size = new Vector3(2.6f, .65f, .6f);
                }
                PlaceForjafuegoKit("VolcanicHouseA", "Casa_BarrioBajo_1", ffSetGroup, WorldAt(-92f, -202f), 130f, 1.25f, addMeshCollider: true);
                PlaceForjafuegoKit("VolcanicHouseB", "Casa_BarrioBajo_2", ffSetGroup, WorldAt(-66f, -230f), 20f, 1.22f, addMeshCollider: true);
                PlaceForjafuegoKit("TownhouseTall", "Casa_BarrioBajo_3", ffSetGroup, WorldAt(-96f, -222f), 85f, 1.22f, addMeshCollider: true);
                PlaceForjafuegoKit("BlacksmithForge", "Forja_BarrioBajo", ffSetGroup, WorldAt(-62f, -206f), -40f, 1.25f, addMeshCollider: true);
                PlaceForjafuegoKit("PowderKegStack", "Polvorin_Campamento", ffSetGroup, WorldAt(-84f, -218f), 40f, 1.2f);

                // =========================================================================
                // DISTRITO 3: GRAN CIUDAD DE FORJAFUEGO (Catedral de la Forja, Gran Fundición,
                // Taller de Artillería, 2 Tabernas, Monumento del Yunque, 20 Casas, 8 Puestos)
                // =========================================================================

                // 1. CATEDRAL DE LA FORJA (Colosal edificio insignia de 35m de alto!)
                var cathedralPos = WorldAt(118f, 14f);
                PlaceForjafuegoKit("GrandCathedralForge", "Catedral_de_la_Forja", ffSetGroup, cathedralPos, 175f, 1.42f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Catedral_Forja", ffSetGroup, cathedralPos + new Vector3(0f, 12f, -10f), new Color(1f, .44f, .08f), 45f, 65f);
                AddSmokePlumeVFX("VFX_Humo_Catedral_1", ffSetGroup, cathedralPos + new Vector3(-9f, 34f, 10f), 1.8f, 5.8f, 4.0f, 8.5f, 9f, 11f, new Color(.19f, .17f, .16f, .50f), smokeMat);
                AddSmokePlumeVFX("VFX_Humo_Catedral_2", ffSetGroup, cathedralPos + new Vector3(9f, 34f, 10f), 1.8f, 5.8f, 4.0f, 8.5f, 9f, 11f, new Color(.19f, .17f, .16f, .50f), smokeMat);

                // 2. GRAN FUNDICIÓN DE FORJAFUEGO (Complejo industrial con 3 chimeneas humeantes)
                var foundryPos = WorldAt(162f, -18f);
                PlaceForjafuegoKit("GreatFoundry", "Gran_Fundicion_Forjafuego", ffSetGroup, foundryPos, -115f, 1.50f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Gran_Fundicion", ffSetGroup, foundryPos + new Vector3(-8f, 7f, -4f), new Color(1f, .40f, .06f), 42f, 58f);
                AddSmokePlumeVFX("VFX_Humo_Fundicion_1", ffSetGroup, foundryPos + new Vector3(6f, 28f, -6f), 1.8f, 5.5f, 3.8f, 7.8f, 10f, 10.5f, new Color(.18f, .16f, .16f, .52f), smokeMat);
                AddSmokePlumeVFX("VFX_Humo_Fundicion_2", ffSetGroup, foundryPos + new Vector3(8f, 28f, 2f), 1.8f, 6.0f, 4.0f, 8.2f, 11f, 11f, new Color(.16f, .15f, .15f, .54f), smokeMat);
                AddSmokePlumeVFX("VFX_Humo_Fundicion_3", ffSetGroup, foundryPos + new Vector3(10f, 28f, 10f), 1.8f, 5.4f, 3.6f, 7.6f, 10f, 10.5f, new Color(.20f, .17f, .16f, .50f), smokeMat);

                // 3. ACUEDUCTO DE MAGMA conectando la ladera del volcán directo a la Gran Fundición!
                for (int aq = 0; aq < 3; aq++)
                {
                    float ax = Mathf.Lerp(158f, 112f, aq / 2f);
                    float az = Mathf.Lerp(26f, 104f, aq / 2f);
                    PlaceForjafuegoKit("StoneAqueduct", "Acueducto_Magma_" + (aq + 1), ffSetGroup, WorldAt(ax, az, -.4f), -30f, 1.35f, addMeshCollider: true);
                }

                // 4. MONUMENTO DEL YUNQUE DE FUEGO + RED DE CANALES DE LAVA POR EL SUELO DEL PUEBLO
                var monPos = WorldAt(98f, -48f);
                PlaceForjafuegoKit("CitySquareMonument", "Monumento_Yunque_de_Fuego", ffSetGroup, monPos, 15f, 1.35f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Monumento_Yunque", ffSetGroup, monPos + new Vector3(0f, 7.0f, 0f), new Color(1f, .46f, .08f), 38f, 48f);
                AddRealisticFireVFX("VFX_Llamas_Monumento_Yunque", ffSetGroup, monPos + new Vector3(0f, 6.2f, 0f), 2.0f, 3.0f, 5.8f, 4.2f, 26f, 1.0f, flameMat);
                AddFireEmbersVFX("VFX_Fuego_Monumento_Yunque", ffSetGroup, monPos + new Vector3(0f, 6.8f, 0f), 3.0f, 2.0f, 30f, .22f, .52f, emberPartMat);

                // Canales de lava brillante recorriendo las calles y la Plaza Mayor de la Ciudad de Forjafuego!
                (float cx, float cz, float cyaw, float csc)[] cityLavaChannels =
                {
                    // Avenida principal desde el portón sur hasta la Plaza del Yunque
                    (84f, -86f,  26f, 1.20f),
                    (92f, -68f,  22f, 1.20f),
                    // Ramal hacia la Catedral de la Forja (norte)
                    (104f, -24f, 18f, 1.20f),
                    (112f,  -6f, 18f, 1.20f),
                    // Ramal hacia la Gran Fundición (este)
                    (122f, -38f, 72f, 1.25f),
                    (140f, -30f, 72f, 1.25f),
                    // Ramal hacia el Taller de Artillería (sureste)
                    (116f, -56f, 118f, 1.15f),
                    // Ramal hacia la Taberna y Barrio Oeste
                    (78f,  -38f, -62f, 1.18f),
                    (62f,  -28f, -62f, 1.15f),
                    // Canal transversal sur de la plaza
                    (80f,  -58f,  90f, 1.15f),
                };
                for (int ci = 0; ci < cityLavaChannels.Length; ci++)
                {
                    var ch = cityLavaChannels[ci];
                    var cp = WorldAt(ch.cx, ch.cz, -.08f);
                    PlaceForjafuegoKit("GroundLavaChannel", "Canal_Lava_Ciudad_" + (ci + 1), ffSetGroup, cp, ch.cyaw, ch.csc, addMeshCollider: true);
                    if (ci % 2 == 0)
                    {
                        AddWarmGlowLight("Luz_Canal_Lava_" + (ci + 1), ffSetGroup, cp + new Vector3(0f, 2.2f, 0f), new Color(1f, .38f, .05f), 14f, 22f);
                        AddFireEmbersVFX("VFX_Chispas_Canal_Lava_" + (ci + 1), ffSetGroup, cp + new Vector3(0f, .5f, 0f), 2.5f, .8f, 14f, .12f, .28f, emberPartMat);
                    }
                }

                // 5. TALLER DE ARTILLERÍA (Tienda GDD) — versión monumental 1.45x
                var workshopPos = WorldAt(134f, -64f);
                PlaceForjafuegoKit("ArtilleryWorkshop", spec.shopLabel, ffSetGroup, workshopPos, 125f, 1.45f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Horno_Taller_Artilleria", ffSetGroup, workshopPos + new Vector3(0f, 4.5f, 0f), new Color(1f, .45f, .10f), 26f, 34f);
                AddSmokePlumeVFX("VFX_Humo_Taller_Artilleria", ffSetGroup, workshopPos + new Vector3(4f, 15f, 3f), 1.1f, 3.8f, 2.2f, 4.5f, 8f, 7.5f, new Color(.25f, .21f, .19f, .44f), smokeMat);

                // 6. DOS TABERNAS DE 2 PISOS (Taberna del Volcán & Posada del Yunque)
                var tavern1Pos = WorldAt(54f, -20f);
                PlaceForjafuegoKit("ForgeTavern", "Taberna_del_Volcan", ffSetGroup, tavern1Pos, -145f, 1.38f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Taberna_1", ffSetGroup, tavern1Pos + new Vector3(2f, 4.5f, -6f), new Color(1f, .68f, .24f), 20f, 32f);

                var tavern2Pos = WorldAt(148f, -92f);
                PlaceForjafuegoKit("ForgeTavern", "Posada_del_Yunque", ffSetGroup, tavern2Pos, -55f, 1.32f, addMeshCollider: true);
                AddWarmGlowLight("Luz_Taberna_2", ffSetGroup, tavern2Pos + new Vector3(-4f, 4.5f, 4f), new Color(1f, .68f, .24f), 18f, 30f);

                // 7. 3 FORJAS VOLCÁNICAS EN LA CIUDAD CON LLAMAS REALES
                Vector2[] cityForges = { new Vector2(82f, -72f), new Vector2(124f, -32f), new Vector2(68f, -44f) };
                for (int fi = 0; fi < cityForges.Length; fi++)
                {
                    var fp = WorldAt(cityForges[fi].x, cityForges[fi].y);
                    PlaceForjafuegoKit("BlacksmithForge", "Forja_Ciudad_" + (fi + 1), ffSetGroup, fp, fi * 110f + 20f, 1.32f, addMeshCollider: true);
                    AddWarmGlowLight("Luz_Forja_" + (fi + 1), ffSetGroup, fp + new Vector3(0f, 2.5f, 0f), new Color(1f, .40f, .08f), 18f, 26f);
                    AddRealisticFireVFX("VFX_Llamas_Forja_" + (fi + 1), ffSetGroup, fp + new Vector3(0f, 1.6f, 0f), .8f, 1.5f, 3.0f, 2.6f, 16f, .8f, flameMat);
                    AddFireEmbersVFX("VFX_Chispas_Forja_" + (fi + 1), ffSetGroup, fp + new Vector3(0f, 2.2f, 0f), 1.3f, 1.0f, 18f, .14f, .34f, emberPartMat);
                }

                // 8. 20 CASAS URBANAS Y TORRES RESIDENCIALES FORMANDO CALLES Y MANZANAS REALES
                (string kind, float x, float z, float yaw, float sc)[] cityHouses =
                {
                    // Manzana Norte (frente a la Catedral)
                    ("TownhouseTall",  82f,   6f, 180f, 1.32f),
                    ("TownhouseTall",  94f,   8f, 175f, 1.28f),
                    ("VolcanicHouseA", 66f,   2f, 160f, 1.26f),
                    ("VolcanicHouseB", 146f, 14f, 195f, 1.28f),
                    // Manzana Este (Barrio de los Herreros)
                    ("TownhouseTall",  172f, -46f, -100f, 1.32f),
                    ("VolcanicHouseB", 168f, -66f, -90f,  1.28f),
                    ("TownhouseTall",  160f, -80f, -75f,  1.28f),
                    ("VolcanicHouseA", 142f, -110f, -40f, 1.25f),
                    // Manzana Sur (Avenida del Portón)
                    ("VolcanicHouseB", 120f, -116f, -25f, 1.26f),
                    ("TownhouseTall",  102f, -114f, -10f, 1.30f),
                    ("VolcanicHouseA", 86f,  -108f,  12f, 1.25f),
                    ("VolcanicHouseB", 68f,  -98f,   25f, 1.25f),
                    // Manzana Oeste (Barrio de la Taberna)
                    ("TownhouseTall",  38f,  -46f,   85f, 1.32f),
                    ("VolcanicHouseB", 34f,  -66f,   75f, 1.26f),
                    ("TownhouseTall",  38f,  -84f,   65f, 1.28f),
                    ("VolcanicHouseA", 28f,  -28f,  100f, 1.26f),
                    ("VolcanicHouseB", 36f,   -6f,  125f, 1.26f),
                    ("TownhouseTall",  48f,   12f,  145f, 1.28f),
                    // Casas interiores de calles secundarias
                    ("VolcanicHouseA", 114f, -90f,  -15f, 1.22f),
                    ("VolcanicHouseA", 54f,  -78f,   45f, 1.22f),
                };
                for (int hi = 0; hi < cityHouses.Length; hi++)
                {
                    var ch = cityHouses[hi];
                    PlaceForjafuegoKit(ch.kind, "Casa_Ciudad_" + (hi + 1), ffSetGroup, WorldAt(ch.x, ch.z), ch.yaw, ch.sc, addMeshCollider: true);
                }

                // 9. 8 PUESTOS DE MERCADO (GDD: puestos del pueblo) rodeando la Plaza del Yunque
                Vector3[] stalls =
                {
                    new Vector3(82f, -34f, 140f), new Vector3(112f, -36f, -145f),
                    new Vector3(76f, -56f, 65f),  new Vector3(116f, -60f, -55f),
                    new Vector3(92f, -26f, 180f), new Vector3(106f, -26f, 175f),
                    new Vector3(88f, -68f, 10f),  new Vector3(108f, -72f, -15f)
                };
                for (int si = 0; si < stalls.Length; si++)
                    PlaceForjafuegoKit("MarketStall", "Puesto_Mercado_" + (si + 1), ffSetGroup, WorldAt(stalls[si].x, stalls[si].y), stalls[si].z, 1.25f, addMeshCollider: true);

                // 10. 10 BRASEROS CALLEJEROS + CHISPAS AMBIENTALES POR TODA LA CIUDAD
                Vector2[] cityBraziers =
                {
                    new Vector2(68f, -118f), new Vector2(84f, -92f), new Vector2(74f, -46f),
                    new Vector2(118f, -46f), new Vector2(138f, -34f), new Vector2(80f, -18f),
                    new Vector2(114f, -12f), new Vector2(54f, -60f), new Vector2(126f, -84f), new Vector2(96f, -84f)
                };
                for (int b = 0; b < cityBraziers.Length; b++)
                {
                    var bp = WorldAt(cityBraziers[b].x, cityBraziers[b].y);
                    PlaceForjafuegoKit("BrazierPillar", "Brasero_Ciudad_" + (b + 1), ffSetGroup, bp, b * 36f, 1.35f);
                    if (b % 2 == 0)
                        AddWarmGlowLight("Luz_Brasero_Ciudad_" + (b + 1), ffSetGroup, bp + new Vector3(0f, 4.8f, 0f), new Color(1f, .48f, .12f), 14f, 24f);
                    AddRealisticFireVFX("VFX_Llamas_Brasero_Ciudad_" + (b + 1), ffSetGroup, bp + new Vector3(0f, 4.3f, 0f), .45f, 1.3f, 2.6f, 2.6f, 14f, .75f, flameMat);
                    AddFireEmbersVFX("VFX_Brasero_Ciudad_" + (b + 1), ffSetGroup, bp + new Vector3(0f, 4.6f, 0f), .5f, .5f, 10f, .14f, .32f, emberPartMat);
                }
                AddFireEmbersVFX("VFX_Chispas_Volcanicas_Ciudad", ffSetGroup, WorldAt(96f, -42f, 10f), 115f, 18f, 55f, .14f, .34f, emberPartMat);

                PlaceForjafuegoKit("PirateFlagpole", "Bandera_Ciudad_Forjafuego", ffSetGroup, WorldAt(98f, -32f), 20f, 1.75f);
                PlaceForjafuegoKit("PowderKegStack", "Polvorin_Taller_1", ffSetGroup, WorldAt(124f, -62f), -20f, 1.25f);
                PlaceForjafuegoKit("PowderKegStack", "Polvorin_Taller_2", ffSetGroup, WorldAt(144f, -58f), 65f, 1.25f);
                Prop("StylShip_Cannon", "Canon_Taller_1", ffSetGroup, WorldAt(122f, -54f), 2.8f);
                Prop("StylShip_Cannon", "Canon_Taller_2", ffSetGroup, WorldAt(140f, -74f), 2.8f);
                var ffChest = PlaceStarterKit("Chest", "Cofre_recompensa_Forjafuego", ffSetGroup, WorldAt(126f, -68f), 125f, 1.35f);
                if (ffChest) { var cCol = ffChest.AddComponent<BoxCollider>(); cCol.center = Vector3.up * .5f; cCol.size = new Vector3(1.3f, 1f, .85f); }
                var allyPoint = Group("Punto_Recluta_" + spec.allyLabel, ffSetGroup);
                allyPoint.transform.position = WorldAt(124f, -58f);

                // DISTRITO 4: CIUDADELA Y BATERÍA COSTERA OESTE
                PlaceForjafuegoKit("WatchtowerBastion", "Torreon_Oeste_1", ffSetGroup, WorldAt(-205f, -34f), 20f, 1.55f, addMeshCollider: true);
                PlaceForjafuegoKit("WatchtowerBastion", "Torreon_Oeste_2", ffSetGroup, WorldAt(-182f, -2f), 45f, 1.42f, addMeshCollider: true);
                PlaceForjafuegoKit("WatchtowerBastion", "Torreon_Oeste_3", ffSetGroup, WorldAt(-222f, -68f), -15f, 1.38f, addMeshCollider: true);
                PlaceForjafuegoKit("FortressWall", "Muralla_Bateria_1", ffSetGroup, WorldAt(-194f, -18f, -.2f), 32f, 1.35f, addMeshCollider: true);
                PlaceForjafuegoKit("FortressWall", "Muralla_Bateria_2", ffSetGroup, WorldAt(-214f, -52f, -.2f), -18f, 1.35f, addMeshCollider: true);
                PlaceForjafuegoKit("VolcanicHouseB", "Cuartel_Oeste_1", ffSetGroup, WorldAt(-176f, -30f), -135f, 1.28f, addMeshCollider: true);
                PlaceForjafuegoKit("VolcanicHouseA", "Cuartel_Oeste_2", ffSetGroup, WorldAt(-184f, -52f), -105f, 1.24f, addMeshCollider: true);
                Prop("StylShip_Cannon", "Bateria_Oeste_1", ffSetGroup, WorldAt(-222f, -52f), 3.0f);
                Prop("StylShip_Cannon", "Bateria_Oeste_2", ffSetGroup, WorldAt(-206f, -62f), 3.0f);
                Prop("StylShip_Cannon", "Bateria_Oeste_3", ffSetGroup, WorldAt(-188f, -62f), 3.0f);
                Prop("StylShip_Cannon", "Bateria_Oeste_4", ffSetGroup, WorldAt(-172f, -54f), 3.0f);
                PlaceForjafuegoKit("PowderKegStack", "Polvorin_Bateria_Oeste", ffSetGroup, WorldAt(-196f, -44f), 110f, 1.25f);
                PlaceForjafuegoKit("BrazierPillar", "Brasero_Bateria_Oeste", ffSetGroup, WorldAt(-198f, -50f), 0f, 1.35f);

                // =========================================================================
                // DISTRITO 5: GARGANTA DE MAGMA, PUENTE, CALDERA DEL JEFE Y GRAN VOLCÁN DE FORJAFUEGO
                // =========================================================================
                float bridgeY = Mathf.Min(GroundAt(18f, 82f), GroundAt(18f, 110f)) - 1.55f;
                PlaceForjafuegoKit("VolcanicBridge", "Puente_Volcanico_Forjafuego", ffSetGroup, new Vector3(spec.center.x + 18f, bridgeY, spec.center.y + 96f), 0f, 1.65f, addMeshCollider: true);
                PlaceForjafuegoKit("LavaCascade", "Rio_Lava_Garganta_Oeste", ffSetGroup, WorldAt(-18f, 96f, -.4f), 90f, 1.65f, addMeshCollider: false);
                PlaceForjafuegoKit("LavaCascade", "Rio_Lava_Garganta_Este", ffSetGroup, WorldAt(54f, 96f, -.4f), 90f, 1.65f, addMeshCollider: false);
                PlaceForjafuegoKit("LavaVent", "Grieta_Lava_Puente_1", ffSetGroup, WorldAt(-6f, 96f, -.2f), 15f, 2.2f, addMeshCollider: false);
                PlaceForjafuegoKit("LavaVent", "Grieta_Lava_Puente_2", ffSetGroup, WorldAt(42f, 96f, -.2f), 140f, 2.2f, addMeshCollider: false);
                AddWarmGlowLight("Luz_Grieta_Puente", ffSetGroup, WorldAt(18f, 96f, 4.5f), new Color(1f, .32f, .04f), 36f, 56f);
                AddFireEmbersVFX("VFX_Chispas_Puente", ffSetGroup, WorldAt(18f, 96f, 3f), 26f, 5f, 30f, .20f, .50f, emberPartMat);

                // COLOSAL VOLCÁN DE FORJAFUEGO CON LLAMAS RUGIENTES, ERUPCIÓN Y HUMO ILUMINADO
                var volcanoBasePos = WorldAt(-20f, 285f, -44f);
                var volGo = PlaceForjafuegoKit("VolcanoPeak", "Volcan_Forjafuego_Gigante", ffSetGroup, volcanoBasePos, 15f, 1.95f, addMeshCollider: true);
                var craterTopPos = volcanoBasePos + new Vector3(0f, 146f, 0f);
                AddWarmGlowLight("Luz_Crater_Volcan", ffSetGroup, craterTopPos + new Vector3(0f, 14f, 0f), new Color(1f, .42f, .06f), 160f, 240f);
                AddRealisticFireVFX("VFX_Llamas_Crater_Volcan", ffSetGroup, craterTopPos - new Vector3(0f, 3f, 0f), 16f, 16f, 34f, 15f, 34f, 2.0f, flameMat);
                AddSmokePlumeVFX("VFX_Columna_Humo_Volcan", ffSetGroup, craterTopPos + new Vector3(0f, 12f, 0f), 26f, 16f, 26f, 54f, 18f, 24f, new Color(.14f, .12f, .12f, .60f), smokeMat);
                AddSmokePlumeVFX("VFX_Resplandor_Humo_Crater", ffSetGroup, craterTopPos - new Vector3(0f, 1f, 0f), 18f, 10f, 16f, 30f, 12f, 6.5f, new Color(1f, .44f, .06f, .34f), flameMat);
                AddVolcanoEruptionVFX("VFX_Erupcion_Bombas_Magma", ffSetGroup, craterTopPos + new Vector3(0f, 4f, 0f), emberPartMat);

                // Arena de la Caldera del Jefe frente al Volcán
                Vector2[] ventOffsets =
                {
                    new Vector2(-56f, 162f), new Vector2(28f, 166f), new Vector2(-50f, 204f),
                    new Vector2(24f, 202f), new Vector2(-16f, 214f), new Vector2(-38f, 182f), new Vector2(12f, 186f)
                };
                for (int v = 0; v < ventOffsets.Length; v++)
                {
                    var vp = WorldAt(ventOffsets[v].x, ventOffsets[v].y, -.15f);
                    PlaceForjafuegoKit("LavaVent", "Crater_Lava_" + (v + 1), ffSetGroup, vp, v * 52f, 2.2f + (v % 2) * .5f, addMeshCollider: false);
                }
                var calderaCenter = WorldAt(-16f, 178f);
                AddWarmGlowLight("Luz_Caldera_Jefe", ffSetGroup, calderaCenter + new Vector3(0f, 9f, 0f), new Color(1f, .34f, .04f), 55f, 88f);
                AddFireEmbersVFX("VFX_Chispas_Caldera_Jefe", ffSetGroup, calderaCenter + new Vector3(0f, 6f, 0f), 42f, 16f, 55f, .24f, .60f, emberPartMat);
                PlaceForjafuegoKit("PirateFlagpole", "Estandarte_Caldera_Jefe", ffSetGroup, WorldAt(-16f, 206f), 180f, 2.0f);
                var bossPoint = Group("Aparicion_Jefe_" + spec.bossLabel, ffSetGroup);
                bossPoint.transform.position = calderaCenter;

                // EXACTAMENTE 4 enemigos (uno de cada uno) justo en la entrada de Isla Forjafuego (Avenida de Fuego)
                // para verlos de inmediato con sus animaciones y VFX al llegar a la isla!
                var ffMinion = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Characters/Enemies/Normal/ForjafuegoMinion/PF_ForjafuegoMinion.prefab");
                var ffShaco  = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Characters/Enemies/Bosses/ForjafuegoShaco/PF_ForjafuegoShaco.prefab");
                var ffShen   = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Characters/Enemies/Bosses/ForjafuegoShen/PF_ForjafuegoShen.prefab");
                var ffAatrox = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Characters/Enemies/Bosses/ForjafuegoAatrox/PF_ForjafuegoAatrox.prefab");

                (GameObject prefab, string label, float x, float z, float yaw)[] showcaseFour =
                {
                    (ffMinion, "Enemigo_1_MinionChaos",      15.5f, -314f, 165f),
                    (ffShaco,  "Enemigo_2_ShacoPandemonium", 19.8f, -311f, 175f),
                    (ffShen,   "Enemigo_3_ShenInfernal",     24.2f, -311f, 185f),
                    (ffAatrox, "Enemigo_4_AatroxForjafuego", 28.8f, -314f, 195f),
                };
                foreach (var item in showcaseFour)
                {
                    if (!item.prefab) continue;
                    var enemy = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab);
                    enemy.name = item.label;
                    enemy.transform.SetParent(ffSetGroup, true);
                    enemy.transform.SetPositionAndRotation(WorldAt(item.x, item.z), Quaternion.Euler(0f, item.yaw, 0f));
                }

                // Naturaleza volcánica densa (rocas gigantes de basalto, palmeras costeras, vegetación)
                var ffNatGroup = Group(spec.natureRootName, natureRoot).transform;
                for (int i = 0; i < 200; i++)
                {
                    float ang = R(0f, Mathf.PI * 2f), rad = R(.44f, .96f);
                    float lx = Mathf.Cos(ang) * 440f * rad, lz = Mathf.Sin(ang) * 412f * rad;
                    var p = new Vector2(lx, lz);
                    if (SegDist(p, ffMainRoad) < 14f || SegDist(p, ffWestRoad) < 12f || SegDist(p, ffVolcanoRoad) < 12f) continue;
                    if (Vector2.Distance(p, new Vector2(96f, -42f)) < 122f || Vector2.Distance(p, new Vector2(-16f, 178f)) < 58f || Vector2.Distance(p, new Vector2(-20f, 285f)) < 95f) continue;
                    if (Vector2.Distance(p, new Vector2(-205f, -34f)) < 54f || Vector2.Distance(p, new Vector2(68f, -296f)) < 38f || Vector2.Distance(p, new Vector2(-62f, -316f)) < 26f) continue;
                    if (Mathf.Abs(lx - 22f) < 34f && lz < -290f) continue;
                    float y = GroundAt(lx, lz);
                    if (y < -.5f) continue;
                    PlaceNatureKit("Rock_" + (i % 4), "Roca_Volcanica_FF_" + i, ffNatGroup, new Vector3(spec.center.x + lx, y - .65f, spec.center.y + lz), R(0f, 360f), R(2.8f, 7.5f));
                }
                int ffPalms = 0;
                for (int i = 0; i < 320 && ffPalms < 88; i++)
                {
                    float lx = R(-390f, 390f), lz = R(-360f, 160f);
                    float y = GroundAt(lx, lz);
                    var p = new Vector2(lx, lz);
                    if (y < 2.6f || y > 14.5f || SegDist(p, ffMainRoad) < 12f || SegDist(p, ffWestRoad) < 10f) continue;
                    if (Vector2.Distance(p, new Vector2(96f, -42f)) < 118f || Vector2.Distance(p, new Vector2(-76f, -214f)) < 36f || Vector2.Distance(p, new Vector2(68f, -296f)) < 34f) continue;
                    PlaceNatureKit("Palm_" + (ffPalms % 3), "Palmera_Forjafuego_" + ffPalms, ffNatGroup, new Vector3(spec.center.x + lx, y - .06f, spec.center.y + lz), R(0f, 360f), R(1.1f, 1.65f));
                    ffPalms++;
                }
                for (int i = 0; i < 240; i++)
                {
                    float lx = R(-370f, 370f), lz = R(-340f, 190f);
                    float y = GroundAt(lx, lz);
                    var p = new Vector2(lx, lz);
                    if (y < 2.6f || y > 20f || SegDist(p, ffMainRoad) < 8f || SegDist(p, ffWestRoad) < 7f || SegDist(p, ffVolcanoRoad) < 7f) continue;
                    if (Vector2.Distance(p, new Vector2(96f, -42f)) < 108f) continue;
                    PlaceNatureKit("Plant_" + (i % 4), "Planta_Forjafuego_" + i, ffNatGroup, new Vector3(spec.center.x + lx, y - .025f, spec.center.y + lz), R(0f, 360f), R(.9f, 1.75f));
                }
                continue;
            }
            else if (spec.id == "Tormentaria")
            {
                // ULTRA-MONUMENTAL 1600x1600m ISLA TORMENTARIA ROCOSA — Metrópolis Gigante de ~520x440m, Red de Energía y Ciudadela del Trueno
                var tmDockGroup = Group(spec.dockRootName, harborRoot);
                tmDockGroup.transform.position = new Vector3(spec.center.x, 0f, spec.center.y);
                for (int i = 0; i < 86; i++)
                    Cube("Tablon_" + i, tmDockGroup.transform, new Vector3(22f, 1.9f, -478f - i), new Vector3(7.6f, .24f, .92f), i % 4 == 0 ? woodMat : paleWoodMat);
                for (int i = 0; i < 22; i++)
                foreach (float px in new[] { 18.4f, 25.6f })
                {
                    Cylinder("Pilote", tmDockGroup.transform, new Vector3(px, -.6f, -478f - i * 4), new Vector3(.34f, 3.6f, .34f), woodMat);
                    if (i < 21) Cube("Baranda", tmDockGroup.transform, new Vector3(px, 2.68f, -480f - i * 4), new Vector3(.16f, .16f, 3.8f), woodMat);
                }
                MarkStatic(tmDockGroup);
                var tmDockPt = Group("Punto_embarque_" + spec.id, tmDockGroup.transform);
                tmDockPt.transform.localPosition = new Vector3(22f, 2.05f, -562.5f);
                allDockPoints.Add(tmDockPt.transform);

                var tmSetGroup = Group(spec.settlementRootName, settlementRoot).transform;
                var tmMistMat  = CreateTMParticleMat("MAT_TM_StormMist",     "T_TM_StormMist.png",     new Color(.56f, .68f, .80f, .36f), additive: false);
                var tmSparkMat = CreateTMParticleMat("MAT_TM_ElectricSpark", "T_TM_ElectricSpark.png", new Color(.62f, .94f, 1f, .96f),   additive: true);
                var tmRainMat  = CreateTMParticleMat("MAT_TM_RainStreak",    "T_TM_RainStreak.png",    new Color(.74f, .90f, 1f, .62f),   additive: true);
                var tmEnergyMat = tmPbrMats != null && tmPbrMats.ContainsKey("TM_StormEnergy") ? tmPbrMats["TM_StormEnergy"] : tmSparkMat;
                var lightningTargets = new System.Collections.Generic.List<Vector3>();
                var windmillRotors = new System.Collections.Generic.List<Transform>();
                var powerGridRoot = Group("Red_Lineas_Energia_Tormentaria", tmSetGroup).transform;

                void AddPowerGridLine(string lineName, Vector3 a, Vector3 b, float width = 0.28f, float sag = 1.8f)
                {
                    var lgo = Group(lineName, powerGridRoot);
                    var lr = lgo.AddComponent<LineRenderer>();
                    lr.sharedMaterial = tmEnergyMat;
                    lr.useWorldSpace = true;
                    lr.shadowCastingMode = ShadowCastingMode.Off;
                    lr.receiveShadows = false;
                    lr.startWidth = width;
                    lr.endWidth = width;
                    const int segs = 12;
                    lr.positionCount = segs + 1;
                    for (int s = 0; s <= segs; s++)
                    {
                        float t = s / (float)segs;
                        Vector3 p = Vector3.Lerp(a, b, t);
                        p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                        lr.SetPosition(s, p);
                    }
                }

                void PlaceAnimatedWindmill(string label, Vector3 pos, float yaw, float scale)
                {
                    var mill = PlaceTormentariaKit("StormWindmill", label, tmSetGroup, pos, yaw, scale);
                    if (!mill) return;
                    var blades = PlaceTormentariaKit("WindmillBlades", label + "_Aspas", mill.transform, Vector3.zero, 0f, 1f, addMeshCollider: false);
                    if (blades)
                    {
                        blades.transform.localPosition = new Vector3(0f, 14.6f, -4.35f);
                        blades.transform.localRotation = Quaternion.identity;
                        blades.transform.localScale = Vector3.one;
                        windmillRotors.Add(blades.transform);
                    }
                }

                // DISTRITO 1: GRAN PUERTO DE LA BORRASCA, PILONES DE RAYO, AVENIDA ELÉCTRICA Y GRAN FARO
                foreach (float lz in new[] { -484f, -520f, -558f })
                foreach (float lx in new[] { 18.4f, 25.6f })
                {
                    var post = Cylinder("Poste_de_amarre", tmSetGroup, new Vector3(spec.center.x + lx, 2.45f, spec.center.y + lz), new Vector3(.30f, .48f, .30f), woodMat);
                    MarkStatic(post);
                    PlaceStarterKit("Lantern", "Farol_del_puerto_Tormentaria", tmSetGroup, new Vector3(spec.center.x + lx, 2.96f, spec.center.y + lz), 0f, .9f);
                }

                // 4 Pilones Monumentales de Rayo flanqueando el muelle y la entrada portuaria
                Vector3[] stormPylons =
                {
                    new Vector3(spec.center.x + 11.0f, 0.2f, spec.center.y - 556f),
                    new Vector3(spec.center.x + 33.0f, 0.2f, spec.center.y - 556f),
                    WorldAt(4f, -462f, -.4f),
                    WorldAt(40f, -462f, -.4f),
                };
                for (int pi = 0; pi < stormPylons.Length; pi++)
                {
                    var pp = stormPylons[pi];
                    PlaceTormentariaKit("StormPylon", "Pilon_Rayo_Entrada_" + (pi + 1), tmSetGroup, pp, 0f, 1.22f);
                    Vector3 orbPos = pp + new Vector3(0f, 23.0f, 0f);
                    AddElectricSparksVFX("VFX_Chispas_Pilon_" + (pi + 1), tmSetGroup, orbPos, 2.6f, 26f, .35f, .95f, tmSparkMat);
                    AddWarmGlowLight("Luz_Pilon_Tormenta_" + (pi + 1), tmSetGroup, orbPos, new Color(.35f, .82f, 1f), 34f, 56f);
                    lightningTargets.Add(orbPos);
                }

                // Puerta Portuaria + 7 Arcos Conductores continuos hasta la Plaza Central
                PlaceTormentariaKit("HarborGate", "Puerta_Puerto_Tormentaria", tmSetGroup, WorldAt(22f, -456f, -.3f), 0f, 1.38f);
                float[] archZs = { -424f, -388f, -348f, -304f, -260f, -216f, -172f };
                for (int ai = 0; ai < archZs.Length; ai++)
                    PlaceTormentariaKit("ConduitArch", "Arco_Avenida_" + (ai + 1), tmSetGroup, WorldAt(22f, archZs[ai], -.2f), 0f, 1.30f);

                foreach (float side in new[] { -1f, 1f })
                foreach (float bz in new[] { -442f, -406f, -368f, -326f })
                {
                    var bp = WorldAt(22f + side * 10.0f, bz);
                    PlaceTormentariaKit("StormBeacon", "Baliza_Avenida_Rayo", tmSetGroup, bp, 0f, 1.28f);
                    AddElectricSparksVFX("VFX_Baliza_Rayo", tmSetGroup, bp + new Vector3(0f, 7.2f, 0f), .9f, 10f, .22f, .52f, tmSparkMat);
                }
                AddWarmGlowLight("Luz_Avenida_Rayo_1", tmSetGroup, WorldAt(22f, -424f, 13f), new Color(.36f, .84f, 1f), 30f, 52f);
                AddWarmGlowLight("Luz_Avenida_Rayo_2", tmSetGroup, WorldAt(22f, -368f, 13f), new Color(.36f, .84f, 1f), 30f, 52f);
                AddStormMistVFX("VFX_Bruma_Puerto_Tormentaria", tmSetGroup, WorldAt(22f, -475f, 3.5f), 58f, 12f, 26f, 1.4f, 16f, 6.5f, new Color(.62f, .76f, .88f, .26f), tmMistMat);

                // Grúas, almacenes portuarios y rompeolas
                PlaceTormentariaKit("HarborCrane", "Grua_Tormentaria_1", tmSetGroup, new Vector3(spec.center.x + 26.8f, 2.02f, spec.center.y - 534f), -90f, 1.40f);
                PlaceTormentariaKit("HarborCrane", "Grua_Tormentaria_2", tmSetGroup, new Vector3(spec.center.x + 17.2f, 2.02f, spec.center.y - 510f), 90f, 1.30f);
                PlaceTormentariaKit("HarborCrane", "Grua_Tormentaria_3", tmSetGroup, new Vector3(spec.center.x + 26.8f, 2.02f, spec.center.y - 488f), -90f, 1.26f);
                PlaceStarterKit("RopeCoil", "Amarre_muelle_Tormentaria", tmSetGroup, new Vector3(spec.center.x + 19.6f, 2.03f, spec.center.y - 548f));
                PlaceTormentariaKit("HarborWarehouse", "Almacen_Tormentaria_1", tmSetGroup, WorldAt(68f, -418f), -25f, 1.38f);
                PlaceTormentariaKit("HarborWarehouse", "Almacen_Tormentaria_2", tmSetGroup, WorldAt(94f, -404f), -42f, 1.34f);
                PlaceTormentariaKit("HarborWarehouse", "Almacen_Tormentaria_3", tmSetGroup, WorldAt(80f, -438f), -12f, 1.28f);
                PlaceTormentariaKit("HarborWarehouse", "Almacen_Tormentaria_4", tmSetGroup, WorldAt(-32f, -418f), 25f, 1.32f);
                PlaceTormentariaKit("StormHouseA", "Capitania_Puerto_Tormentaria", tmSetGroup, WorldAt(48f, -420f), -10f, 1.26f);
                PlaceTormentariaKit("SeaWall", "Rompeolas_Puerto_Oeste", tmSetGroup, WorldAt(-24f, -454f, -.4f), 14f, 1.45f);
                PlaceTormentariaKit("SeaWall", "Rompeolas_Puerto_Este", tmSetGroup, WorldAt(70f, -454f, -.4f), -14f, 1.45f);

                // GRAN FARO DE LA TORMENTA con haz volumétrico rotatorio en el promontorio oeste (-118, -430)
                var lhPos = WorldAt(-118f, -430f, -.4f);
                PlaceTormentariaKit("GrandLighthouse", "Gran_Faro_Tormentaria", tmSetGroup, lhPos, 28f, 1.62f);
                var beamPivot = Group("Pivote_Haz_Faro", tmSetGroup).transform;
                beamPivot.position = lhPos + new Vector3(0f, 59.5f, 0f);
                var beamGo1 = PlaceTormentariaKit("LighthouseBeam", "Haz_Luz_Faro_A", beamPivot, beamPivot.position, 0f, 1.15f, addMeshCollider: false);
                var beamGo2 = PlaceTormentariaKit("LighthouseBeam", "Haz_Luz_Faro_B", beamPivot, beamPivot.position, 180f, 1.15f, addMeshCollider: false);
                if (beamGo1) beamGo1.transform.localPosition = Vector3.zero;
                if (beamGo2) beamGo2.transform.localPosition = Vector3.zero;
                AddWarmGlowLight("Luz_Gran_Faro", tmSetGroup, beamPivot.position, new Color(.65f, .92f, 1f), 78f, 145f);
                Vector3 lhTip = lhPos + new Vector3(0f, 81.5f, 0f);
                AddElectricSparksVFX("VFX_Pararrayos_Faro", tmSetGroup, lhTip, 3.0f, 32f, .45f, 1.2f, tmSparkMat);
                lightningTargets.Add(lhTip);

                // 7 MOLINOS DE VIENTO ANIMADOS coronando los bordes de la Gran Metrópolis
                PlaceAnimatedWindmill("Molino_Metropolis_Oeste_1", WorldAt(-148f, -268f), 22f, 1.40f);
                PlaceAnimatedWindmill("Molino_Metropolis_Oeste_2", WorldAt(-166f, -206f), 38f, 1.36f);
                PlaceAnimatedWindmill("Molino_Metropolis_Oeste_3", WorldAt(-158f, -138f), 15f, 1.38f);
                PlaceAnimatedWindmill("Molino_Metropolis_Oeste_4", WorldAt(-136f,  -64f), 50f, 1.34f);
                PlaceAnimatedWindmill("Molino_Risco_Puerto",       WorldAt(-64f,  -362f), 10f, 1.30f);
                PlaceAnimatedWindmill("Molino_Colina_Este_1",      WorldAt(232f,  -192f), -32f, 1.42f);
                PlaceAnimatedWindmill("Molino_Colina_Este_2",      WorldAt(238f,   -98f), -48f, 1.38f);

                // GRAN METRÓPOLIS UNIFICADA (~520x440 m): Plaza Central con FUENTE DE PODER (32, -128) + Taller de Navegación + Observatorio
                var plazaPos = WorldAt(32f, -128f, -.15f);
                var fountainBase = PlaceTormentariaKit("PowerFountain", "Fuente_de_Poder_Central", tmSetGroup, plazaPos, 0f, 1.48f);
                Transform compassRingsTf = null;
                if (fountainBase)
                {
                    var ringsGo = PlaceTormentariaKit("CompassRings", "Anillos_Fuente_Poder", fountainBase.transform, Vector3.zero, 0f, 1.15f, addMeshCollider: false);
                    if (ringsGo)
                    {
                        ringsGo.transform.localPosition = new Vector3(0f, 11.4f, 0f);
                        ringsGo.transform.localRotation = Quaternion.identity;
                        ringsGo.transform.localScale = Vector3.one * 1.15f;
                        compassRingsTf = ringsGo.transform;
                    }
                }
                Vector3 plazaHub = plazaPos + new Vector3(0f, 17.5f, 0f);
                AddElectricSparksVFX("VFX_Fuente_Poder_Chispas", tmSetGroup, plazaHub, 4.5f, 52f, .40f, 1.25f, tmSparkMat);
                AddStormMistVFX("VFX_Fuente_Poder_Vapor", tmSetGroup, plazaPos + new Vector3(0f, 3.5f, 0f), 14f, 6f, 14f, 2.2f, 22f, 4.5f, new Color(.45f, .86f, 1f, .34f), tmMistMat);
                AddStormMistVFX("VFX_Niebla_Plaza_Ciudad", tmSetGroup, plazaPos + new Vector3(0f, 2.5f, 0f), 95f, 14f, 30f, 1.0f, 20f, 7.5f, new Color(.54f, .68f, .82f, .22f), tmMistMat);
                AddWarmGlowLight("Luz_Fuente_Poder_Central", tmSetGroup, plazaHub, new Color(.35f, .88f, 1f), 68f, 110f);
                lightningTargets.Add(plazaHub);

                // Tienda oficial GDD: Taller de Navegación (este de la Plaza Central)
                var navShopPos = WorldAt(118f, -118f);
                PlaceTormentariaKit("NavigationWorkshop", "Tienda_Taller_de_Navegacion", tmSetGroup, navShopPos, -95f, 1.48f);
                Vector3 navHub = navShopPos + new Vector3(0f, 30.5f, 0f);
                AddWarmGlowLight("Luz_Taller_Navegacion", tmSetGroup, navHub, new Color(.48f, .92f, 1f), 52f, 90f);
                AddElectricSparksVFX("VFX_Astrolabio_Taller", tmSetGroup, navHub, 2.6f, 28f, .38f, 1.0f, tmSparkMat);
                lightningTargets.Add(navHub);
                AddPowerGridLine("Linea_Energia_Plaza_Taller", plazaHub, navHub, 0.46f, 2.8f);

                // Monumental Observatorio del Ciclón presidiendo el norte de la Gran Metrópolis (32, -14)
                var obsPos = WorldAt(32f, -14f);
                PlaceTormentariaKit("StormObservatory", "Observatorio_Ciclon_Tormentaria", tmSetGroup, obsPos, 180f, 1.62f);
                Vector3 obsTip = obsPos + new Vector3(0f, 61.5f, 0f);
                AddElectricSparksVFX("VFX_Espira_Observatorio", tmSetGroup, obsTip, 4.2f, 40f, .52f, 1.45f, tmSparkMat);
                AddWarmGlowLight("Luz_Observatorio_Ciclon", tmSetGroup, obsTip, new Color(.32f, .80f, 1f), 68f, 125f);
                lightningTargets.Add(obsTip);
                AddPowerGridLine("Linea_Energia_Plaza_Observatorio", plazaHub, obsTip, 0.58f, 3.2f);
                AddPowerGridLine("Linea_Energia_Taller_Observatorio", navHub, obsTip, 0.48f, 3.5f);

                // 4 Tabernas del Trueno repartidas en los bulevares de la metrópolis
                PlaceTormentariaKit("StormTavern", "Taberna_del_Trueno_1", tmSetGroup, WorldAt(-24f, -182f), 45f, 1.32f);
                PlaceTormentariaKit("StormTavern", "Taberna_del_Trueno_2", tmSetGroup, WorldAt(92f, -186f), -40f, 1.30f);
                PlaceTormentariaKit("StormTavern", "Taberna_del_Trueno_3", tmSetGroup, WorldAt(-34f, -64f), 125f, 1.28f);
                PlaceTormentariaKit("StormTavern", "Taberna_del_Trueno_4", tmSetGroup, WorldAt(156f, -64f), -130f, 1.28f);
                AddWarmGlowLight("Luz_Calida_Taberna_1", tmSetGroup, WorldAt(-18f, -176f, 4.8f), new Color(1f, .72f, .32f), 30f, 48f);
                AddWarmGlowLight("Luz_Calida_Taberna_2", tmSetGroup, WorldAt(86f, -180f, 4.8f),  new Color(1f, .72f, .32f), 30f, 48f);
                AddWarmGlowLight("Luz_Calida_Taberna_3", tmSetGroup, WorldAt(-28f, -68f, 4.8f),  new Color(1f, .72f, .32f), 28f, 46f);
                AddWarmGlowLight("Luz_Calida_Taberna_4", tmSetGroup, WorldAt(150f, -68f, 4.8f),  new Color(1f, .72f, .32f), 28f, 46f);

                // METRÓPOLIS CON CUADRAS DENSAS Y CALLEJONES URBANOS (casas juntas pared-con-pared formando manzanas reales!)
                (string kit, float lx, float lz, float yaw, float sc, float roofH)[] tmCityBuildings =
                {
                    // CUADRA SUR-OESTE (fachada continua sobre Avenida del Rayo + callejón trasero a -22m)
                    ("TownhouseTall",   -2f, -338f,  90f, 1.24f, 19.6f),
                    ("TownhouseTall",   -2f, -325f,  90f, 1.26f, 19.8f),
                    ("StormHouseA",     -2f, -312f,  90f, 1.22f, 13.0f),
                    ("TownhouseTall",   -2f, -299f,  90f, 1.26f, 19.8f),
                    // Callejón transversal en z = -286 -> siguiente cuadra
                    ("TownhouseTall",   -2f, -272f,  90f, 1.28f, 20.2f),
                    ("StormHouseB",     -4f, -258f,  90f, 1.22f, 14.0f),
                    ("TownhouseTall",   -2f, -244f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",   -2f, -231f,  90f, 1.28f, 20.2f),
                    // Fila paralela formando callejón estrecho (x = -24, frente opuesto)
                    ("TownhouseTall",  -24f, -336f, -90f, 1.22f, 19.4f),
                    ("StormHouseA",    -24f, -323f, -90f, 1.20f, 12.8f),
                    ("TownhouseTall",  -24f, -310f, -90f, 1.24f, 19.6f),
                    ("TownhouseTall",  -24f, -270f, -90f, 1.26f, 19.8f),
                    ("StormHouseA",    -24f, -256f, -90f, 1.22f, 13.0f),
                    ("TownhouseTall",  -24f, -242f, -90f, 1.24f, 19.6f),

                    // CUADRA SUR-ESTE (fachada continua lado este de Avenida del Rayo + callejón interior a +68m)
                    ("TownhouseTall",   46f, -338f, -90f, 1.26f, 19.8f),
                    ("StormHouseA",     46f, -325f, -90f, 1.22f, 13.0f),
                    ("TownhouseTall",   46f, -312f, -90f, 1.28f, 20.2f),
                    ("TownhouseTall",   46f, -299f, -90f, 1.24f, 19.6f),
                    ("TownhouseTall",   46f, -272f, -90f, 1.26f, 19.8f),
                    ("StormHouseB",     48f, -258f, -90f, 1.22f, 14.0f),
                    ("TownhouseTall",   46f, -244f, -90f, 1.28f, 20.2f),
                    ("TownhouseTall",   46f, -231f, -90f, 1.26f, 19.8f),
                    // Fila paralela este formando callejón urbano (x = 70)
                    ("TownhouseTall",   70f, -336f,  90f, 1.24f, 19.6f),
                    ("StormHouseA",     70f, -323f,  90f, 1.22f, 13.0f),
                    ("TownhouseTall",   70f, -310f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",   70f, -270f,  90f, 1.24f, 19.6f),
                    ("StormHouseA",     70f, -256f,  90f, 1.20f, 12.8f),
                    ("TownhouseTall",   70f, -242f,  90f, 1.26f, 19.8f),

                    // CUADRA OESTE CENTRAL (manzana densa entre -52 y -118 con callejón central en x = -86)
                    ("TownhouseTall",  -54f, -214f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",  -54f, -200f,  90f, 1.28f, 20.2f),
                    ("StormHouseA",    -54f, -186f,  90f, 1.22f, 13.0f),
                    ("TownhouseTall",  -54f, -158f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",  -54f, -144f,  90f, 1.28f, 20.2f),
                    ("TownhouseTall",  -54f,  -94f,  90f, 1.28f, 20.2f),
                    ("StormHouseA",    -54f,  -80f,  90f, 1.22f, 13.0f),
                    ("TownhouseTall",  -54f,  -66f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",  -76f, -212f, -90f, 1.24f, 19.6f),
                    ("StormHouseA",    -76f, -198f, -90f, 1.20f, 12.8f),
                    ("TownhouseTall",  -76f, -156f, -90f, 1.26f, 19.8f),
                    ("TownhouseTall",  -76f,  -92f, -90f, 1.24f, 19.6f),
                    ("StormHouseB",   -112f, -180f,  90f, 1.24f, 14.2f),
                    ("TownhouseTall", -112f, -165f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall", -112f,  -86f,  90f, 1.28f, 20.2f),
                    ("StormHouseA",   -112f,  -72f,  90f, 1.22f, 13.0f),

                    // CUADRA ESTE COMERCIAL (manzanas densas entre +116 y +200 con callejones hacia el Taller de Navegación)
                    ("TownhouseTall",  118f, -272f, -90f, 1.26f, 19.8f),
                    ("TownhouseTall",  118f, -258f, -90f, 1.28f, 20.2f),
                    ("StormHouseA",    118f, -244f, -90f, 1.22f, 13.0f),
                    ("TownhouseTall",  142f, -270f,  90f, 1.24f, 19.6f),
                    ("StormHouseA",    142f, -256f,  90f, 1.22f, 13.0f),
                    ("TownhouseTall",  142f, -242f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",  166f, -206f, -90f, 1.28f, 20.2f),
                    ("TownhouseTall",  166f, -192f, -90f, 1.26f, 19.8f),
                    ("StormHouseA",    166f, -178f, -90f, 1.22f, 13.0f),
                    ("TownhouseTall",  190f, -204f,  90f, 1.24f, 19.6f),
                    ("TownhouseTall",  190f, -190f,  90f, 1.26f, 19.8f),
                    ("TownhouseTall",  168f,  -92f, -90f, 1.28f, 20.2f),
                    ("TownhouseTall",  168f,  -78f, -90f, 1.26f, 19.8f),
                    ("StormHouseA",    192f,  -90f,  90f, 1.22f, 13.0f),
                    ("TownhouseTall",  192f,  -76f,  90f, 1.26f, 19.8f),

                    // CUADRA NORTE (flanqueando el Observatorio del Ciclón con callejones hacia la Puerta Norte)
                    ("TownhouseTall",  -28f,  -16f, 180f, 1.26f, 19.8f),
                    ("TownhouseTall",  -42f,  -16f, 180f, 1.28f, 20.2f),
                    ("StormHouseA",    -56f,  -16f, 180f, 1.22f, 13.0f),
                    ("TownhouseTall",  -28f,   10f,   0f, 1.24f, 19.6f),
                    ("TownhouseTall",  -42f,   10f,   0f, 1.26f, 19.8f),
                    ("TownhouseTall",   92f,  -16f, 180f, 1.26f, 19.8f),
                    ("TownhouseTall",  106f,  -16f, 180f, 1.28f, 20.2f),
                    ("StormHouseA",    120f,  -16f, 180f, 1.22f, 13.0f),
                    ("TownhouseTall",   92f,   10f,   0f, 1.24f, 19.6f),
                    ("TownhouseTall",  106f,   10f,   0f, 1.26f, 19.8f),
                };
                var cityNodes = new System.Collections.Generic.List<Vector3>();
                for (int bi = 0; bi < tmCityBuildings.Length; bi++)
                {
                    var b = tmCityBuildings[bi];
                    var bPos = WorldAt(b.lx, b.lz, -.18f);
                    PlaceTormentariaKit(b.kit, "Edificio_Tormentaria_" + (bi + 1), tmSetGroup, bPos, b.yaw, b.sc);
                    cityNodes.Add(bPos + new Vector3(0f, b.roofH, 0f));
                }

                // MURALLAS PERIMETRALES 100% CERRADAS SIN HUECOS (solape de 3.6m por tramo + 4 puertas monumentales + 4 bastiones de esquina)
                var wallGroup = Group("Murallas_Metropolis_Tormentaria", tmSetGroup).transform;
                void PlaceWallSegment(string wName, float lx, float lz, float yaw)
                {
                    PlaceTormentariaKit("SeaWall", wName, wallGroup, WorldAt(lx, lz, -.35f), yaw, 1.16f);
                }
                // Muralla Sur cerrada (z = -362, paso 24m; entrada exacta en x=22 con Puerta + LETRERO CIUDAD TORMENTARIA)
                for (float wx = -178f; wx <= 246f; wx += 24f)
                {
                    if (Mathf.Abs(wx - 22f) < 17f) continue;
                    PlaceWallSegment("Muralla_Sur_" + Mathf.RoundToInt(wx), wx, -362f, 0f);
                }
                // LETRERO MONUMENTAL DE ENTRADA A LA CIUDAD ("CIUDAD TORMENTARIA") sobre la entrada sur!
                var signPos = WorldAt(22f, -362f, -.25f);
                PlaceTormentariaKit("CitySignArch", "Arco_Letrero_Ciudad_Tormentaria", wallGroup, signPos, 0f, 1.38f);
                var signTextGo = Group("Letrero_Ciudad_Tormentaria", wallGroup);
                signTextGo.transform.position = signPos + new Vector3(0f, 15.8f, -1.05f);
                signTextGo.transform.rotation = Quaternion.identity;
                var signTm = signTextGo.AddComponent<TextMesh>();
                signTm.text = "CIUDAD TORMENTARIA";
                signTm.fontSize = 68;
                signTm.characterSize = 0.24f;
                signTm.anchor = TextAnchor.MiddleCenter;
                signTm.alignment = TextAlignment.Center;
                signTm.fontStyle = FontStyle.Bold;
                signTm.color = new Color(.72f, .96f, 1f, 1f);
                AddWarmGlowLight("Luz_Letrero_Entrada", wallGroup, signPos + new Vector3(0f, 16.0f, -4.5f), new Color(.45f, .90f, 1f), 32f, 44f);

                // Muralla Norte cerrada (z = +76, paso 24m; salida exacta en x=22 con Puerta Norte)
                for (float wx = -178f; wx <= 246f; wx += 24f)
                {
                    if (Mathf.Abs(wx - 22f) < 17f) continue;
                    PlaceWallSegment("Muralla_Norte_" + Mathf.RoundToInt(wx), wx, 76f, 180f);
                }
                PlaceTormentariaKit("HarborGate", "Puerta_Norte_Metropolis", wallGroup, WorldAt(22f, 76f, -.35f), 180f, 1.38f);

                // Muralla Oeste cerrada (x = -190, paso 24m; salida exacta en z=-130 hacia el Bastión Oeste)
                for (float wz = -350f; wz <= 68f; wz += 24f)
                {
                    if (Mathf.Abs(wz + 130f) < 17f) continue;
                    PlaceWallSegment("Muralla_Oeste_" + Mathf.RoundToInt(wz), -190f, wz, 90f);
                }
                PlaceTormentariaKit("HarborGate", "Puerta_Oeste_Metropolis", wallGroup, WorldAt(-190f, -130f, -.35f), 90f, 1.36f);

                // Muralla Este cerrada (x = +252, paso 24m; salida exacta en z=-128 hacia el Distrito Científico y Campo de Energía!)
                for (float wz = -350f; wz <= 68f; wz += 24f)
                {
                    if (Mathf.Abs(wz + 128f) < 17f) continue;
                    PlaceWallSegment("Muralla_Este_" + Mathf.RoundToInt(wz), 252f, wz, -90f);
                }
                PlaceTormentariaKit("HarborGate", "Puerta_Este_Laboratorio", wallGroup, WorldAt(252f, -128f, -.35f), -90f, 1.36f);

                // 4 Bastiones masivos cerrando herméticamente las 4 esquinas de la muralla
                foreach (var corner in new[] { new Vector2(-190f, -362f), new Vector2(252f, -362f), new Vector2(-190f, 76f), new Vector2(252f, 76f) })
                    PlaceTormentariaKit("StormWatchtower", "Bastion_Muralla_" + Mathf.RoundToInt(corner.x) + "_" + Mathf.RoundToInt(corner.y), wallGroup, WorldAt(corner.x, corner.y, -.45f), 0f, 1.65f);

                // DISTRITO CIENTÍFICO Y CAMPO DE ENERGÍA (SEPARADO FUERA DE LA MURALLA ESTE EN 350, -125)
                var energyDist = Group("Distrito_Energia_y_Laboratorio", tmSetGroup).transform;
                // 2 Laboratorios de Investigación Tormentaria
                var lab1Pos = WorldAt(316f, -86f, -.25f);
                var lab2Pos = WorldAt(316f, -166f, -.25f);
                PlaceTormentariaKit("StormLaboratory", "Laboratorio_Tormenta_Norte", energyDist, lab1Pos, -90f, 1.32f);
                PlaceTormentariaKit("StormLaboratory", "Laboratorio_Tormenta_Sur",   energyDist, lab2Pos, -90f, 1.32f);
                Vector3 lab1Tip = lab1Pos + new Vector3(0f, 41f, 0f);
                Vector3 lab2Tip = lab2Pos + new Vector3(0f, 41f, 0f);
                AddElectricSparksVFX("VFX_Laboratorio_Norte", energyDist, lab1Tip, 3.0f, 28f, .40f, 1.1f, tmSparkMat);
                AddElectricSparksVFX("VFX_Laboratorio_Sur",   energyDist, lab2Tip, 3.0f, 28f, .40f, 1.1f, tmSparkMat);
                AddWarmGlowLight("Luz_Laboratorio_Norte", energyDist, lab1Pos + new Vector3(-8f, 16f, 0f), new Color(.36f, .88f, 1f), 42f, 75f);
                AddWarmGlowLight("Luz_Laboratorio_Sur",   energyDist, lab2Pos + new Vector3(-8f, 16f, 0f), new Color(.36f, .88f, 1f), 42f, 75f);
                lightningTargets.Add(lab1Tip);
                lightningTargets.Add(lab2Tip);

                // 2 Reactores Gigantes de Energía en el centro del Campo de Energía
                var reac1Pos = WorldAt(374f, -104f, -.25f);
                var reac2Pos = WorldAt(374f, -148f, -.25f);
                PlaceTormentariaKit("EnergyReactor", "Reactor_Energia_1", energyDist, reac1Pos, 0f, 1.30f);
                PlaceTormentariaKit("EnergyReactor", "Reactor_Energia_2", energyDist, reac2Pos, 45f, 1.30f);
                Vector3 r1Tip = reac1Pos + new Vector3(0f, 38.5f, 0f);
                Vector3 r2Tip = reac2Pos + new Vector3(0f, 38.5f, 0f);
                AddElectricSparksVFX("VFX_Reactor_1", energyDist, r1Tip, 4.2f, 42f, .50f, 1.35f, tmSparkMat);
                AddElectricSparksVFX("VFX_Reactor_2", energyDist, r2Tip, 4.2f, 42f, .50f, 1.35f, tmSparkMat);
                AddWarmGlowLight("Luz_Reactor_1", energyDist, r1Tip, new Color(.28f, .86f, 1f), 62f, 110f);
                AddWarmGlowLight("Luz_Reactor_2", energyDist, r2Tip, new Color(.28f, .86f, 1f), 62f, 110f);
                AddPowerGridLine("Linea_Reactores_Central", r1Tip, r2Tip, 0.55f, 1.8f);
                lightningTargets.Add(r1Tip);
                lightningTargets.Add(r2Tip);

                // Campo de Energía Hexagonal: 6 Pilones Emisores conectados por haces de energía alrededor de los Reactores!
                var fieldTips = new System.Collections.Generic.List<Vector3>();
                for (int fi = 0; fi < 6; fi++)
                {
                    float a = fi * Mathf.PI * 2f / 6f;
                    var fp = WorldAt(374f + Mathf.Cos(a) * 52f, -126f + Mathf.Sin(a) * 52f, -.25f);
                    PlaceTormentariaKit("EnergyFieldPylon", "Pilon_Campo_Energia_" + (fi + 1), energyDist, fp, -a * Mathf.Rad2Deg, 1.25f);
                    Vector3 fTip = fp + new Vector3(0f, 25.6f, 0f);
                    AddElectricSparksVFX("VFX_Campo_Pilon_" + (fi + 1), energyDist, fTip, 2.2f, 22f, .35f, .95f, tmSparkMat);
                    fieldTips.Add(fTip);
                    lightningTargets.Add(fTip);
                }
                for (int fi = 0; fi < fieldTips.Count; fi++)
                {
                    AddPowerGridLine("Barrera_Campo_Energia_" + (fi + 1), fieldTips[fi], fieldTips[(fi + 1) % fieldTips.Count], 0.44f, 1.2f);
                    AddPowerGridLine("Haz_Campo_Reactor_" + (fi + 1), fieldTips[fi], fi < 3 ? r1Tip : r2Tip, 0.34f, 1.5f);
                }
                // Conectar líneas de alta tensión desde el Campo de Energía y Laboratorios hacia la Fuente de Poder y el Taller!
                AddPowerGridLine("Linea_AltaTension_Lab1_Ciudad", lab1Tip, navHub, 0.52f, 5.5f);
                AddPowerGridLine("Linea_AltaTension_Lab2_Ciudad", lab2Tip, navHub, 0.52f, 5.5f);
                AddPowerGridLine("Linea_AltaTension_Reactor_Plaza", r1Tip, plazaHub, 0.62f, 8.5f);

                // POSTES DE LUZ NOCTURNOS (TM_StreetLamp + Point Lights cálidas) por todas las avenidas, bulevares y plaza!
                var lampGroup = Group("Postes_Luz_Nocturna_Tormentaria", tmSetGroup).transform;
                void PlaceStreetLamp(string lName, float lx, float lz, float yaw, bool withLight = true)
                {
                    var lp = WorldAt(lx, lz, -.10f);
                    PlaceTormentariaKit("StreetLamp", lName, lampGroup, lp, yaw, 1.15f);
                    if (withLight)
                        AddWarmGlowLight("Luz_" + lName, lampGroup, lp + new Vector3(0f, 7.2f, 0f), new Color(1f, .82f, .48f), 20f, 34f);
                }
                // Avenida del Rayo (ambos lados desde el puerto hasta la Plaza Central)
                for (float lz = -435f; lz <= -180f; lz += 32f)
                {
                    PlaceStreetLamp("Poste_Avenida_Oeste_" + Mathf.RoundToInt(lz), 11f, lz, 90f, true);
                    PlaceStreetLamp("Poste_Avenida_Este_"  + Mathf.RoundToInt(lz), 33f, lz, -90f, true);
                }
                // Anillo luminoso alrededor de la Plaza de la Brújula
                for (int li = 0; li < 8; li++)
                {
                    float a = li * Mathf.PI * 2f / 8f;
                    PlaceStreetLamp("Poste_Plaza_" + (li + 1), 32f + Mathf.Cos(a) * 40f, -128f + Mathf.Sin(a) * 40f, -a * Mathf.Rad2Deg, true);
                }
                // Bulevar transversal Este-Oeste (de Puerta Oeste -> Plaza -> Taller de Navegación -> Zona Este)
                for (float lx = -165f; lx <= 215f; lx += 38f)
                {
                    if (Mathf.Abs(lx - 32f) < 42f) continue;
                    PlaceStreetLamp("Poste_Bulevar_N_" + Mathf.RoundToInt(lx), lx, -112f, 0f, true);
                    PlaceStreetLamp("Poste_Bulevar_S_" + Mathf.RoundToInt(lx), lx, -144f, 180f, false);
                }
                // Paseo Norte hacia el Observatorio y Puerta Norte
                for (float lz = -72f; lz <= 64f; lz += 34f)
                {
                    PlaceStreetLamp("Poste_Norte_Oeste_" + Mathf.RoundToInt(lz), 6f, lz, 90f, true);
                    PlaceStreetLamp("Poste_Norte_Este_"  + Mathf.RoundToInt(lz), 58f, lz, -90f, true);
                }

                // Red Aérea de Líneas de Energía conectando los 58 edificios entre sí y con la Plaza Central!
                for (int i = 0; i < cityNodes.Count; i++)
                {
                    Vector3 a = cityNodes[i];
                    int bestIdx = -1;
                    float bestD = 54f;
                    for (int j = i + 1; j < cityNodes.Count; j++)
                    {
                        float d = Vector3.Distance(a, cityNodes[j]);
                        if (d > 12f && d < bestD) { bestD = d; bestIdx = j; }
                    }
                    if (bestIdx >= 0)
                        AddPowerGridLine("Linea_Edificio_" + i + "_" + bestIdx, a, cityNodes[bestIdx], 0.24f, 1.8f);
                    if (Vector3.Distance(a, plazaHub) < 76f)
                        AddPowerGridLine("Linea_Plaza_Edificio_" + i, a, plazaHub, 0.26f, 2.2f);
                }
                // Conectar toda la Avenida del Rayo en cadena desde la Puerta Portuaria hasta la Plaza Central
                var aveNodes = new System.Collections.Generic.List<Vector3> { WorldAt(22f, -456f, 19.0f) };
                for (int ai = 0; ai < archZs.Length; ai++) aveNodes.Add(WorldAt(22f, archZs[ai], 14.0f));
                aveNodes.Add(plazaHub);
                for (int k = 0; k < aveNodes.Count - 1; k++)
                    AddPowerGridLine("Linea_Avenida_Central_" + k, aveNodes[k], aveNodes[k + 1], 0.38f, 1.9f);

                // Conectar Gran Faro y los 7 Molinos a la red eléctrica urbana
                AddPowerGridLine("Linea_Faro_Ciudad", lhTip, WorldAt(-64f, -362f, 30.0f), 0.38f, 5.0f);
                AddPowerGridLine("Linea_Molinos_1", WorldAt(-64f, -362f, 30.0f), WorldAt(-148f, -268f, 32.0f), 0.32f, 4.0f);
                AddPowerGridLine("Linea_Molinos_2", WorldAt(-148f, -268f, 32.0f), WorldAt(-166f, -206f, 32.0f), 0.32f, 3.0f);
                AddPowerGridLine("Linea_Molinos_3", WorldAt(-166f, -206f, 32.0f), WorldAt(-158f, -138f, 32.0f), 0.32f, 3.0f);
                AddPowerGridLine("Linea_Molinos_4", WorldAt(-158f, -138f, 32.0f), WorldAt(-136f,  -64f, 32.0f), 0.32f, 3.0f);
                AddPowerGridLine("Linea_Molinos_Plaza", WorldAt(-158f, -138f, 32.0f), plazaHub, 0.34f, 4.5f);
                AddPowerGridLine("Linea_Molinos_Este", WorldAt(232f, -192f, 33.0f), WorldAt(238f, -98f, 33.0f), 0.32f, 3.5f);
                AddPowerGridLine("Linea_Molinos_Este_Taller", WorldAt(238f, -98f, 33.0f), navHub, 0.34f, 4.0f);

                // 12 Puestos de mercado alrededor de la Plaza Central + 4 Bobinas + Cofre + Punto de Recluta (Tirador)
                for (int mi = 0; mi < 12; mi++)
                {
                    float a = mi * Mathf.PI * 2f / 12f + .15f;
                    float mx = 32f + Mathf.Cos(a) * 32f, mz = -128f + Mathf.Sin(a) * 32f;
                    PlaceTormentariaKit("MarketStall", "Puesto_Mercado_Tormentaria_" + (mi + 1), tmSetGroup, WorldAt(mx, mz), -a * Mathf.Rad2Deg + 90f, 1.24f);
                }
                for (int ci = 0; ci < 4; ci++)
                {
                    float a = ci * Mathf.PI * .5f + Mathf.PI * .25f;
                    var cp = WorldAt(32f + Mathf.Cos(a) * 44f, -128f + Mathf.Sin(a) * 44f);
                    PlaceTormentariaKit("LightningCoil", "Bobina_Plaza_" + (ci + 1), tmSetGroup, cp, 0f, 1.25f);
                    Vector3 cTip = cp + new Vector3(0f, 18.5f, 0f);
                    AddElectricSparksVFX("VFX_Bobina_Plaza_" + (ci + 1), tmSetGroup, cTip, 1.8f, 20f, .32f, .82f, tmSparkMat);
                    AddPowerGridLine("Linea_Bobina_Plaza_" + (ci + 1), cTip, plazaHub, 0.36f, 1.8f);
                }
                PlaceTormentariaKit("PirateFlagpole", "Estandarte_Ciudad_Tormentaria", tmSetGroup, WorldAt(14f, -148f), 20f, 1.50f);
                var tmChest = PlaceStarterKit("Chest", "Cofre_recompensa_Tormentaria", tmSetGroup, WorldAt(98f, -132f), 120f, 1.38f);
                if (tmChest) { var cCol = tmChest.AddComponent<BoxCollider>(); cCol.center = Vector3.up * .5f; cCol.size = new Vector3(1.3f, 1f, .85f); }
                var tmAllyPoint = Group("Punto_Recluta_" + spec.allyLabel, tmSetGroup);
                tmAllyPoint.transform.position = WorldAt(94f, -112f);
                Prop("StylShip_Barrel", "Barriles_Muelle_Tormentaria_1", tmSetGroup, new Vector3(spec.center.x + 19.6f, 2.02f, spec.center.y - 498f), 1.25f);
                Prop("StylShip_Box",    "Cajas_Muelle_Tormentaria_1",    tmSetGroup, new Vector3(spec.center.x + 24.4f, 2.02f, spec.center.y - 516f), 1.05f);
                Prop("StylShip_Barrel", "Barriles_Plaza_Tormentaria",    tmSetGroup, WorldAt(12f, -108f), 1.3f);

                // DISTRITO 4: ACANTILADO DE LOS VIGÍAS (BASTIÓN OESTE EN -320, -40)
                PlaceTormentariaKit("StormWatchtower", "Torre_Vigia_Oeste_1", tmSetGroup, WorldAt(-320f, -40f), 20f, 1.55f);
                PlaceTormentariaKit("StormWatchtower", "Torre_Vigia_Oeste_2", tmSetGroup, WorldAt(-292f, -4f), 45f, 1.44f);
                PlaceTormentariaKit("StormWatchtower", "Torre_Vigia_Oeste_3", tmSetGroup, WorldAt(-338f, -76f), -15f, 1.40f);
                PlaceTormentariaKit("SeaWall", "Muralla_Acantilado_1", tmSetGroup, WorldAt(-306f, -20f, -.3f), 32f, 1.45f);
                PlaceTormentariaKit("SeaWall", "Muralla_Acantilado_2", tmSetGroup, WorldAt(-328f, -60f, -.3f), -18f, 1.45f);
                PlaceTormentariaKit("StormHouseB", "Cuartel_Vigias_1", tmSetGroup, WorldAt(-286f, -38f), -135f, 1.28f);
                PlaceTormentariaKit("StormHouseA", "Cuartel_Vigias_2", tmSetGroup, WorldAt(-296f, -64f), -105f, 1.24f);
                PlaceTormentariaKit("LightningCoil", "Bobina_Acantilado_Oeste", tmSetGroup, WorldAt(-312f, -54f), 0f, 1.42f);
                Vector3 westCoilTip = WorldAt(-312f, -54f, 21.0f);
                AddElectricSparksVFX("VFX_Bobina_Acantilado_Oeste", tmSetGroup, westCoilTip, 2.4f, 24f, .40f, 1.0f, tmSparkMat);
                AddPowerGridLine("Linea_Bastion_Oeste_Ciudad", westCoilTip, WorldAt(-136f, -64f, 32.0f), 0.36f, 6.0f);
                lightningTargets.Add(westCoilTip);

                // DISTRITO 5: PUENTE DEL ABISMO (18, 165), ARENA DEL CAPITÁN TORMENTARIA (-16, 265) Y TORRE-CIUDADELA AGUJA DEL TRUENO (-20, 380)
                float tmBridgeY = Mathf.Max(GroundAt(18f, 150f), GroundAt(18f, 180f)) + .35f;
                PlaceTormentariaKit("StormBridge", "Puente_Abismo_Tormentaria", tmSetGroup, new Vector3(spec.center.x + 18f, tmBridgeY, spec.center.y + 165f), 0f, 1.80f);
                AddStormMistVFX("VFX_Niebla_Abismo_Oeste", tmSetGroup, WorldAt(-14f, 165f, 3.0f), 36f, 11f, 24f, 2.2f, 18f, 6.0f, new Color(.58f, .74f, .88f, .34f), tmMistMat);
                AddStormMistVFX("VFX_Niebla_Abismo_Este",  tmSetGroup, WorldAt(50f,  165f, 3.0f), 36f, 11f, 24f, 2.2f, 18f, 6.0f, new Color(.58f, .74f, .88f, .34f), tmMistMat);

                // 6 Bobinas Gigantes rodeando la Arena del Jefe Capitán Tormentaria
                var arenaCoilTips = new System.Collections.Generic.List<Vector3>();
                for (int ac = 0; ac < 6; ac++)
                {
                    float a = ac * Mathf.PI * 2f / 6f;
                    var ap = WorldAt(-16f + Mathf.Cos(a) * 40f, 265f + Mathf.Sin(a) * 40f);
                    PlaceTormentariaKit("LightningCoil", "Bobina_Arena_Jefe_" + (ac + 1), tmSetGroup, ap, -a * Mathf.Rad2Deg, 1.48f);
                    Vector3 tip = ap + new Vector3(0f, 22.0f, 0f);
                    AddElectricSparksVFX("VFX_Bobina_Arena_" + (ac + 1), tmSetGroup, tip, 2.6f, 28f, .44f, 1.15f, tmSparkMat);
                    lightningTargets.Add(tip);
                    arenaCoilTips.Add(tip);
                }
                PlaceTormentariaKit("PirateFlagpole", "Estandarte_Arena_Tormentaria", tmSetGroup, WorldAt(-16f, 298f), 180f, 2.1f);
                var tmBossPoint = Group("Aparicion_Jefe_" + spec.bossLabel, tmSetGroup);
                tmBossPoint.transform.position = WorldAt(-16f, 265f);

                // COLOSAL TORRE-CIUDADELA AGUJA DEL TRUENO (anclada limpiamente en la terraza rocosa plana a y=98m!)
                var spireBasePos = new Vector3(spec.center.x - 20f, GroundAt(-20f, 380f) - 2.5f, spec.center.y + 380f);
                PlaceTormentariaKit("StormSpirePeak", "Aguja_del_Trueno_Gigante", tmSetGroup, spireBasePos, 15f, 1.48f);
                Vector3 spireSummit = spireBasePos + new Vector3(0f, 176f, 0f);
                var vortexGo = PlaceTormentariaKit("StormVortexRing", "Vortice_Tormenta_Cima", tmSetGroup, spireSummit + new Vector3(0f, 11f, 0f), 0f, 1.75f, addMeshCollider: false);
                AddStormMistVFX("VFX_Nubes_Vortice_Cima", tmSetGroup, spireSummit + new Vector3(0f, 16f, 0f), 68f, 28f, 60f, 2.5f, 24f, 9.0f, new Color(.22f, .30f, .42f, .48f), tmMistMat);
                AddElectricSparksVFX("VFX_Rayos_Cima_Aguja", tmSetGroup, spireSummit, 26f, 50f, 1.3f, 3.5f, tmSparkMat);
                AddWarmGlowLight("Luz_Cima_Aguja_Trueno", tmSetGroup, spireSummit, new Color(.45f, .88f, 1f), 98f, 260f);
                lightningTargets.Add(spireSummit);
                AddPowerGridLine("Linea_Observatorio_Aguja", obsTip, spireBasePos + new Vector3(0f, 76f, 0f), 0.78f, 14.0f);
                for (int ac = 0; ac < arenaCoilTips.Count; ac++)
                    AddPowerGridLine("Linea_Arena_Aguja_" + (ac + 1), arenaCoilTips[ac], spireBasePos + new Vector3(0f, 76f, 0f), 0.45f, 6.0f);

                // Controlador dinámico de Tormenta (Haz del Faro + Vórtice + 7 Molinos + Anillos + Rayos + Lluvia + Niebla)
                var flashLightGo = Group("Luz_Relampago_Tormentaria", tmSetGroup);
                flashLightGo.transform.position = spireSummit;
                var flashLight = flashLightGo.AddComponent<Light>();
                flashLight.type = LightType.Point;
                flashLight.color = new Color(.72f, .92f, 1f);
                flashLight.intensity = 0f;
                flashLight.range = 480f;
                flashLight.shadows = LightShadows.None;
                flashLight.enabled = false;

                var localRainPs = AddTormentariaRainVFX("VFX_Lluvia_Tormentaria", tmSetGroup, WorldAt(22f, -420f, 35f), tmRainMat);
                var stormCtrl = tmSetGroup.gameObject.AddComponent<TormentariaStormController>();
                stormCtrl.Configure(
                    new Vector3(spec.center.x, 0f, spec.center.y),
                    beamPivot,
                    vortexGo ? vortexGo.transform : null,
                    windmillRotors.ToArray(),
                    compassRingsTf,
                    flashLight,
                    lightningTargets.ToArray(),
                    localRainPs
                );

                // Naturaleza 100% rocosa costera: formaciones de pizarra oscura en acantilados y costas (SIN pasto ni palmeras!)
                var tmNatGroup = Group(spec.natureRootName, natureRoot).transform;
                for (int i = 0; i < 240; i++)
                {
                    float ang = R(0f, Mathf.PI * 2f), rad = R(.44f, .96f);
                    float lx = Mathf.Cos(ang) * 605f * rad, lz = Mathf.Sin(ang) * 575f * rad;
                    var p = new Vector2(lx, lz);
                    if (SegDist(p, tmMainRoad) < 18f || SegDist(p, tmWestRoad) < 16f || SegDist(p, tmSpireRoad) < 16f) continue;
                    if (Vector2.Distance(p, new Vector2(32f, -130f)) < 268f || Vector2.Distance(p, new Vector2(350f, -125f)) < 98f || Vector2.Distance(p, new Vector2(-16f, 265f)) < 68f || Vector2.Distance(p, new Vector2(-20f, 380f)) < 98f) continue;
                    if (Vector2.Distance(p, new Vector2(-320f, -40f)) < 64f || Vector2.Distance(p, new Vector2(78f, -415f)) < 54f || Vector2.Distance(p, new Vector2(-118f, -430f)) < 38f) continue;
                    if (Mathf.Abs(lx - 22f) < 42f && lz < -360f) continue;
                    float y = GroundAt(lx, lz);
                    if (y < -.5f) continue;
                    PlaceTormentariaKit(i % 2 == 0 ? "StormRockA" : "StormRockB", "Roca_Pizarra_TM_" + i, tmNatGroup, new Vector3(spec.center.x + lx, y - .85f, spec.center.y + lz), R(0f, 360f), R(1.8f, 4.6f));
                }
                continue;
            }
            else if (spec.id == "Escarcha")
            {
                // ULTRA-MONUMENTAL 1600x1600m ISLA ESCARCHA — Ciudad Nórdica Helada, Barco Congelado, Ciudadela Glacial, Ventisca y Aurora Boreal!
                var esMats = EnsureEscarchaPbrMaterials();
                var esDockGroup = Group(spec.dockRootName, harborRoot);
                esDockGroup.transform.position = new Vector3(spec.center.x, 0f, spec.center.y);
                for (int i = 0; i < 82; i++)
                    Cube("Tablon_" + i, esDockGroup.transform, new Vector3(22f, 1.9f, -476f - i), new Vector3(7.4f, .24f, .92f), i % 4 == 0 ? woodMat : paleWoodMat);
                for (int i = 0; i < 21; i++)
                foreach (float px in new[] { 18.4f, 25.6f })
                {
                    Cylinder("Pilote", esDockGroup.transform, new Vector3(px, -.6f, -476f - i * 4), new Vector3(.34f, 3.6f, .34f), woodMat);
                    if (i < 20) Cube("Baranda", esDockGroup.transform, new Vector3(px, 2.68f, -478f - i * 4), new Vector3(.16f, .16f, 3.8f), woodMat);
                }
                MarkStatic(esDockGroup);
                var esDockPt = Group("Punto_embarque_" + spec.id, esDockGroup.transform);
                esDockPt.transform.localPosition = new Vector3(22f, 2.05f, -556.5f);
                allDockPoints.Add(esDockPt.transform);

                var esSetGroup = Group(spec.settlementRootName, settlementRoot).transform;
                // Monumental Nordic Harbor Arch Gate + Watchtowers flanking the entrance
                PlaceEscarchaKit("NordicArchGate", "Arco_Puerto_Escarcha", esSetGroup, WorldAt(22f, -342f), 0f, 1.35f, esMats);
                PlaceEscarchaKit("FrostWatchtower", "Torre_Puerto_Oeste", esSetGroup, WorldAt(-6f, -345f), 15f, 1.15f, esMats);
                PlaceEscarchaKit("FrostWatchtower", "Torre_Puerto_Este",  esSetGroup, WorldAt(50f, -345f), -15f, 1.15f, esMats);

                // Frozen Pirate Shipwreck trapped in the western glacier bay!
                PlaceEscarchaKit("FrozenShipwreck", "Barco_Congelado_Escarcha", esSetGroup, WorldAt(-92f, -360f, -0.4f), 32f, 1.65f, esMats);
                PlaceEscarchaKit("CrystalCluster",  "Cristales_Barco_1", esSetGroup, WorldAt(-78f, -352f), 18f, 1.8f, esMats);

                // Walled Nordic Frost Town around (28, -145)
                for (int w = -6; w <= 6; w++)
                {
                    if (Mathf.Abs(w) <= 1) continue; // South gate opening
                    PlaceEscarchaKit("IceWallSegment", "Muralla_Sur_" + w,   esSetGroup, WorldAt(28f + w * 18f, -268f), 0f, 1.12f, esMats);
                    PlaceEscarchaKit("IceWallSegment", "Muralla_Norte_" + w, esSetGroup, WorldAt(28f + w * 18f, -24f),  180f, 1.12f, esMats);
                }
                for (int w = -5; w <= 5; w++)
                {
                    PlaceEscarchaKit("IceWallSegment", "Muralla_Oeste_" + w, esSetGroup, WorldAt(-98f, -145f + w * 20f), 90f, 1.12f, esMats);
                    PlaceEscarchaKit("IceWallSegment", "Muralla_Este_" + w,  esSetGroup, WorldAt(154f, -145f + w * 20f), -90f, 1.12f, esMats);
                }
                foreach (var corner in new[] { (-98f, -268f), (154f, -268f), (-98f, -24f), (154f, -24f) })
                    PlaceEscarchaKit("IceBastion", "Bastion_Escarcha", esSetGroup, WorldAt(corner.Item1, corner.Item2), 0f, 1.25f, esMats);

                // Grand Central Plaza: Nordic Longhouse (Astillero), Ice Tavern, Crystal Obelisk & Market Stalls
                PlaceEscarchaKit("NordicLonghouse", "Astillero_Escarcha", esSetGroup, WorldAt(28f, -84f), 0f, 1.32f, esMats);
                PlaceEscarchaKit("IceTavern", "Taberna_Helada_Escarcha", esSetGroup, WorldAt(-32f, -148f), 90f, 1.28f, esMats);
                PlaceEscarchaKit("IceTavern", "Gremio_Hielo_Escarcha",   esSetGroup, WorldAt(88f, -148f), -90f, 1.22f, esMats);
                PlaceEscarchaKit("FrozenCrystalObelisk", "Obelisco_Plaza_Escarcha", esSetGroup, WorldAt(28f, -152f), 0f, 1.55f, esMats);
                for (int c = 0; c < 6; c++)
                {
                    float ca = (c / 6f) * Mathf.PI * 2f;
                    PlaceEscarchaKit("CrystalCluster", "Cristal_Plaza_" + c, esSetGroup, WorldAt(28f + Mathf.Cos(ca) * 16f, -152f + Mathf.Sin(ca) * 16f), ca * Mathf.Rad2Deg, 1.15f, esMats);
                }
                for (int m = 0; m < 8; m++)
                {
                    float mx = (m < 4 ? -4f : 60f) + (m % 2) * 13f;
                    float mz = -182f + ((m % 4) / 2) * 18f;
                    PlaceEscarchaKit("NordicMarketStall", "Puesto_Nordico_" + m, esSetGroup, WorldAt(mx, mz), (m % 2 == 0) ? 0f : 180f, 1.15f, esMats);
                }

                // DENSE MULTI-BLOCK NORDIC CITY ("CIUDAD DE ESCARCHA") — 26 Detailed 2-Story Townhouses + Streets, Alleys & Warm Street Lamps!
                Vector2[] cityBlocks = {
                    // SW Quarter
                    new Vector2(-78f, -238f), new Vector2(-54f, -238f), new Vector2(-28f, -238f),
                    new Vector2(-78f, -206f), new Vector2(-54f, -206f), new Vector2(-24f, -206f),
                    new Vector2(-78f, -172f),
                    // SE Quarter
                    new Vector2(68f, -238f),  new Vector2(96f, -238f),  new Vector2(124f, -238f),
                    new Vector2(72f, -206f),  new Vector2(100f, -206f), new Vector2(126f, -206f),
                    new Vector2(126f, -172f),
                    // NW Quarter
                    new Vector2(-78f, -114f), new Vector2(-54f, -114f), new Vector2(-78f, -82f),
                    new Vector2(-50f, -82f),  new Vector2(-22f, -82f),  new Vector2(-76f, -52f),
                    new Vector2(-46f, -52f),
                    // NE Quarter
                    new Vector2(124f, -114f), new Vector2(92f, -82f),   new Vector2(122f, -82f),
                    new Vector2(88f, -52f),   new Vector2(120f, -52f)
                };
                var mistMat = CreateEsParticleMat("MAT_ES_FrostMist", "T_ES_FrostMist.png", new Color(0.75f, 0.92f, 1.0f, 0.35f), false);
                for (int i = 0; i < cityBlocks.Length; i++)
                {
                    Vector3 hp = WorldAt(cityBlocks[i].x, cityBlocks[i].y);
                    float yaw = cityBlocks[i].x < 28f ? 90f : -90f;
                    if (cityBlocks[i].y < -225f) yaw = 0f;
                    else if (cityBlocks[i].y > -65f) yaw = 180f;
                    PlaceEscarchaKit(i % 2 == 0 ? "FrostHouseA" : "FrostHouseB", "Casa_Ciudad_Escarcha_" + i, esSetGroup, hp, yaw, 1.18f, esMats);

                    // Warm glowing Nordic street lamp + cozy golden point light on alternating blocks!
                    if (i % 2 == 0)
                    {
                        Vector3 lp = WorldAt(cityBlocks[i].x + (cityBlocks[i].x < 28f ? 9.5f : -9.5f), cityBlocks[i].y - 6.0f);
                        PlaceEscarchaKit("FrostLampPost", "Farol_Ciudad_Escarcha_" + i, esSetGroup, lp, yaw, 1.15f, esMats, addCollider: false);
                        var lgo = new GameObject("Luz_Farol_Escarcha_" + i);
                        lgo.transform.SetParent(esSetGroup, true);
                        lgo.transform.position = lp + Vector3.up * 6.0f;
                        var pl = lgo.AddComponent<Light>();
                        pl.type = LightType.Point;
                        pl.color = new Color(1.0f, 0.72f, 0.32f);
                        pl.intensity = 10f;
                        pl.range = 24f;
                        pl.shadows = LightShadows.None;
                    }
                    // Cozy rising hearth chimney smoke on every 3rd house!
                    if (i % 3 == 0)
                    {
                        var smGo = new GameObject("Humo_Chimenea_Escarcha_" + i);
                        smGo.transform.SetParent(esSetGroup, true);
                        smGo.transform.position = hp + Vector3.up * 12.5f;
                        var sps = smGo.AddComponent<ParticleSystem>();
                        var sm = sps.main; sm.loop = true; sm.prewarm = true; sm.simulationSpace = ParticleSystemSimulationSpace.World;
                        sm.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
                        sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                        sm.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
                        sm.startColor = new Color(0.82f, 0.88f, 0.94f, 0.30f);
                        sm.maxParticles = 30;
                        var sem = sps.emission; sem.rateOverTime = 5f;
                        var svel = sps.velocityOverLifetime; svel.enabled = true;
                        svel.x = new ParticleSystem.MinMaxCurve(-1.4f, -0.4f);
                        svel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                        svel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                        var sren = smGo.GetComponent<ParticleSystemRenderer>();
                        sren.sharedMaterial = mistMat; sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                // Interior Watchtowers overlooking the city quarters
                foreach (var wt in new[] { (-42f, -150f), (96f, -150f), (-10f, -264f), (66f, -264f) })
                    PlaceEscarchaKit("FrostWatchtower", "Torre_Ciudad_Escarcha", esSetGroup, WorldAt(wt.Item1, wt.Item2), 0f, 1.15f, esMats);

                // Glacial Archway & Crystal Obelisk Avenue ascending to the Frozen Summit
                PlaceEscarchaKit("GlacierArch", "Arco_Glaciar_Cumbre", esSetGroup, WorldAt(10f, 88f), 12f, 1.55f, esMats);
                for (int ob = 0; ob < 5; ob++)
                {
                    float oz = 18f + ob * 52f;
                    PlaceEscarchaKit("FrozenCrystalObelisk", "Obelisco_Ruta_O_" + ob, esSetGroup, WorldAt(-18f - 18f, oz), 15f, 1.15f, esMats);
                    PlaceEscarchaKit("FrozenCrystalObelisk", "Obelisco_Ruta_E_" + ob, esSetGroup, WorldAt(-18f + 18f, oz), -15f, 1.15f, esMats);
                }

                // COLOSSAL SUMMIT GLACIAL CITADEL (Boss Arena at -18, 320, Y=182m!)
                Vector3 citadelPos = WorldAt(-18f, 320f);
                PlaceEscarchaKit("GlacialCitadel", "Ciudadela_Glacial_Escarcha", esSetGroup, citadelPos, 0f, 1.45f, esMats);
                var beaconGo = new GameObject("Luz_Faro_Ciudadela_Escarcha");
                beaconGo.transform.SetParent(esSetGroup, true);
                beaconGo.transform.position = citadelPos + Vector3.up * 44f;
                var beaconLight = beaconGo.AddComponent<Light>();
                beaconLight.type = LightType.Point;
                beaconLight.color = new Color(0.28f, 0.92f, 1.0f);
                beaconLight.intensity = 28f;
                beaconLight.range = 160f;
                beaconLight.shadows = LightShadows.None;
                var esBossPt = Group("Aparicion_Jefe_" + spec.bossLabel, esSetGroup);
                esBossPt.transform.position = citadelPos + Vector3.back * 32f;

                // REAL CURVED 3D AURORA BOREALIS SKY RIBBONS powered by PirateLegends/EscarchaAurora shader!
                var auroraShader = Shader.Find("PirateLegends/EscarchaAurora") ?? Shader.Find("Universal Render Pipeline/Unlit");
                var auroraMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials/MAT_ES_AuroraShader.mat");
                if (!auroraMat) { auroraMat = new Material(auroraShader); AssetDatabase.CreateAsset(auroraMat, "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials/MAT_ES_AuroraShader.mat"); }
                else if (auroraMat.shader != auroraShader) auroraMat.shader = auroraShader;
                EditorUtility.SetDirty(auroraMat);

                var snowMat = CreateEsParticleMat("MAT_ES_Snowflake", "T_ES_Snowflake.png", new Color(0.90f, 0.97f, 1.0f, 0.90f), true);
                var auroraAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Environment/EscarchaIsland/Models/ES_AuroraSkyCurtain.fbx");
                var auroraList = new List<Transform>();
                for (int a = 0; a < 4; a++)
                {
                    GameObject q = auroraAsset ? (GameObject)PrefabUtility.InstantiatePrefab(auroraAsset) : GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = "Aurora_Boreal_3D_" + a;
                    foreach (var c in q.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                    q.transform.SetParent(esSetGroup, true);
                    q.transform.position = new Vector3(spec.center.x + (a - 1.5f) * 210f, 245f + (a % 2) * 32f, spec.center.y + 80f + (a % 2) * 190f);
                    q.transform.rotation = Quaternion.Euler(0f, a * 28f - 35f, 0f);
                    q.transform.localScale = auroraAsset ? new Vector3(1.45f, 1.35f, 1.45f) : new Vector3(460f, 95f, 1f);
                    foreach (var mr in q.GetComponentsInChildren<MeshRenderer>())
                    {
                        mr.sharedMaterial = auroraMat;
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    auroraList.Add(q.transform);
                }

                // Runtime Blizzard Snow, Frost Mist, Arctic Fog & Aurora Controller!
                var frostCtrl = esSetGroup.gameObject.AddComponent<EscarchaFrostController>();
                frostCtrl.Configure(new Vector3(spec.center.x, 0f, spec.center.y), 1120f, snowMat, mistMat, auroraMat, auroraList.ToArray(), beaconLight);

                // Dense Snow-Laden Nordic Pine Forest + Crystal Clusters + Coastal Icebergs!
                var esNatGroup = Group(spec.natureRootName, natureRoot).transform;
                int pines = 0;
                for (int i = 0; i < 420 && pines < 145; i++)
                {
                    float lx = R(-540f, 540f), lz = R(-420f, 440f);
                    float y = GroundAt(lx, lz);
                    if (y < 4.5f || y > 92f) continue;
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(28f, -145f)) < 175f) continue;
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(-18f, 320f)) < 95f) continue;
                    if (Mathf.Abs(lx - 22f) < 30f && lz < -260f) continue;
                    PlaceEscarchaKit(pines % 2 == 0 ? "FrostPineTreeA" : "FrostPineTreeB", "Pino_Nevado_" + pines, esNatGroup, new Vector3(spec.center.x + lx, y - .3f, spec.center.y + lz), R(0f, 360f), R(1.1f, 1.95f), esMats, addCollider: false);
                    pines++;
                }
                for (int i = 0; i < 75; i++)
                {
                    float ang = R(0f, Mathf.PI * 2f), rad = R(.72f, 1.08f);
                    float lx = Mathf.Cos(ang) * 635f * rad, lz = Mathf.Sin(ang) * 595f * rad;
                    if (Mathf.Abs(lx - 22f) < 48f && lz < -380f) continue;
                    float y = GroundAt(lx, lz);
                    PlaceEscarchaKit(i % 3 == 0 ? "CrystalCluster" : "IcebergRockA", "Iceberg_Escarcha_" + i, esNatGroup, new Vector3(spec.center.x + lx, Mathf.Max(-1.2f, y - 0.8f), spec.center.y + lz), R(0f, 360f), R(1.6f, 4.4f), esMats, addCollider: true);
                }
                continue;
            }
            else if (spec.id == "CoronaNegra")
            {
                // APOCALYPTIC FINAL BOSS ISLAND 1800x1800m — ISLA DE LA CORONA NEGRA (Darius Vhal)
                var cnMats = EnsureCoronaNegraPbrMaterials();
                var cnDockGroup = Group(spec.dockRootName, harborRoot);
                cnDockGroup.transform.position = new Vector3(spec.center.x, 0f, spec.center.y);
                for (int i = 0; i < 88; i++)
                    Cube("Tablon_" + i, cnDockGroup.transform, new Vector3(22f, 1.9f, -545f - i), new Vector3(8.0f, .24f, .92f), darkStoneMat);
                for (int i = 0; i < 22; i++)
                foreach (float px in new[] { 18.2f, 25.8f })
                {
                    Cylinder("Pilote", cnDockGroup.transform, new Vector3(px, -.6f, -545f - i * 4), new Vector3(.36f, 3.6f, .36f), darkStoneMat);
                    if (i < 21) Cube("Baranda", cnDockGroup.transform, new Vector3(px, 2.68f, -547f - i * 4), new Vector3(.18f, .18f, 3.8f), darkStoneMat);
                }
                MarkStatic(cnDockGroup);
                var cnDockPt = Group("Punto_embarque_" + spec.id, cnDockGroup.transform);
                cnDockPt.transform.localPosition = new Vector3(22f, 2.05f, -631.5f);
                allDockPoints.Add(cnDockPt.transform);

                var cnSetGroup = Group(spec.settlementRootName, settlementRoot).transform;
                var lightningTargets = new List<Vector3>();

                // Colossal 36m Black Crown Harbor Gate + Twin Dread Watchtowers + Shattered Warships!
                PlaceCoronaKit("BlackCrownGate", "Puerta_Corona_Negra", cnSetGroup, WorldAt(22f, -385f), 0f, 1.45f, cnMats);
                PlaceCoronaKit("DreadWatchtower", "Torre_Puerto_CN_O", cnSetGroup, WorldAt(-14f, -388f), 15f, 1.25f, cnMats);
                PlaceCoronaKit("DreadWatchtower", "Torre_Puerto_CN_E", cnSetGroup, WorldAt(58f, -388f), -15f, 1.25f, cnMats);
                PlaceCoronaKit("WarshipWreck", "Galeon_Destruido_CN_O", cnSetGroup, WorldAt(-105f, -430f, -0.5f), 38f, 1.75f, cnMats);
                PlaceCoronaKit("WarshipWreck", "Galeon_Destruido_CN_E", cnSetGroup, WorldAt(148f, -420f, -0.5f), -42f, 1.65f, cnMats);

                // Fortified Dread Garrison City Perimeter Walls & Spiked Corner Bastions around (24, -165)
                for (int w = -7; w <= 7; w++)
                {
                    if (Mathf.Abs(w) <= 1) continue;
                    PlaceCoronaKit("FortressWall", "Muralla_CN_Sur_" + w,   cnSetGroup, WorldAt(24f + w * 20f, -305f), 0f, 1.15f, cnMats);
                    PlaceCoronaKit("FortressWall", "Muralla_CN_Norte_" + w, cnSetGroup, WorldAt(24f + w * 20f, -25f),  180f, 1.15f, cnMats);
                }
                for (int w = -6; w <= 6; w++)
                {
                    PlaceCoronaKit("FortressWall", "Muralla_CN_Oeste_" + w, cnSetGroup, WorldAt(-118f, -165f + w * 22f), 90f, 1.15f, cnMats);
                    PlaceCoronaKit("FortressWall", "Muralla_CN_Este_" + w,  cnSetGroup, WorldAt(166f,  -165f + w * 22f), -90f, 1.15f, cnMats);
                }
                foreach (var c in new[] { (-118f, -305f), (166f, -305f), (-118f, -25f), (166f, -25f) })
                {
                    Vector3 bp = WorldAt(c.Item1, c.Item2);
                    PlaceCoronaKit("SpikedBastion", "Bastion_CN", cnSetGroup, bp, 0f, 1.35f, cnMats);
                    lightningTargets.Add(bp + Vector3.up * 32f);
                }

                // APOCALYPTIC DARK-LORD RUINS — NO NORMAL HOUSES!
                // War-torn Gothic Cathedral Naves, Chained Floating Obsidian Monoliths, Bone Sacrificial Altars & Iron Gibbet Cages!
                PlaceCoronaKit("ShatteredFortressKeep", "Bastion_Guerra_CN_O", cnSetGroup, WorldAt(-54f, -165f), 90f, 1.38f, cnMats);
                PlaceCoronaKit("ShatteredFortressKeep", "Bastion_Guerra_CN_E", cnSetGroup, WorldAt(102f, -165f), -90f, 1.38f, cnMats);
                PlaceCoronaKit("SacrificialAltar",      "Altar_Sacrificio_Central", cnSetGroup, WorldAt(24f, -165f), 0f, 1.45f, cnMats);

                // 6 Shattered Gothic Cathedrals open to the black apocalyptic sky!
                Vector2[] cathedralCoords = {
                    new Vector2(-86f, -248f), new Vector2(130f, -248f),
                    new Vector2(-86f, -84f),  new Vector2(130f, -84f),
                    new Vector2(-68f, 38f),   new Vector2(96f, 38f)
                };
                for (int i = 0; i < cathedralCoords.Length; i++)
                {
                    float yaw = cathedralCoords[i].x < 24f ? 85f : -85f;
                    PlaceCoronaKit("RuinedGothicCathedral", "Catedral_Ruina_CN_" + i, cnSetGroup, WorldAt(cathedralCoords[i].x, cathedralCoords[i].y), yaw, 1.28f, cnMats);
                }

                // 4 Chained Floating Obsidian Monoliths (also lightning rod targets!)
                Vector2[] monolithCoords = {
                    new Vector2(-42f, -252f), new Vector2(88f, -252f),
                    new Vector2(-42f, -72f),  new Vector2(88f, -72f)
                };
                for (int i = 0; i < monolithCoords.Length; i++)
                {
                    Vector3 mp = WorldAt(monolithCoords[i].x, monolithCoords[i].y);
                    PlaceCoronaKit("ChainedObsidianMonolith", "Monolito_Encadenado_" + i, cnSetGroup, mp, i * 45f, 1.35f, cnMats);
                    lightningTargets.Add(mp + Vector3.up * 26f);
                }

                // 2 Outer Bone-Ribbed Sacrificial Altars + 8 Sinister Hanging Iron Torture Cages!
                PlaceCoronaKit("SacrificialAltar", "Altar_Oeste_CN", cnSetGroup, WorldAt(-92f, -165f), 25f, 1.15f, cnMats);
                PlaceCoronaKit("SacrificialAltar", "Altar_Este_CN",  cnSetGroup, WorldAt(136f, -165f), -25f, 1.15f, cnMats);
                Vector2[] cageCoords = {
                    new Vector2(-2f, -352f), new Vector2(46f, -352f),
                    new Vector2(-12f, -268f), new Vector2(58f, -268f),
                    new Vector2(-18f, -110f), new Vector2(64f, -110f),
                    new Vector2(-24f, 65f),   new Vector2(42f, 65f)
                };
                for (int i = 0; i < cageCoords.Length; i++)
                    PlaceCoronaKit("IronTortureCage", "Jaula_Hierro_CN_" + i, cnSetGroup, WorldAt(cageCoords[i].x, cageCoords[i].y), i * 37f, 1.25f, cnMats);

                // Road of the Damned: Crimson Braziers + Skull Obelisks ascending to Darius Vhal!
                for (int b = 0; b < 10; b++)
                {
                    float bz = -345f + b * 66f;
                    float bxCenter = Mathf.Lerp(22f, -16f, Mathf.InverseLerp(-345f, 300f, bz));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 bp = WorldAt(bxCenter + side * 18f, bz);
                        PlaceCoronaKit(b % 2 == 0 ? "CrimsonBrazier" : "SkullObelisk", "Hito_Avenida_CN_" + b + "_" + side, cnSetGroup, bp, side < 0 ? 15f : -15f, b % 2 == 0 ? 1.38f : 1.20f, cnMats);
                        if (b % 2 == 0)
                        {
                            var lgo = new GameObject("Luz_Brasero_CN_" + b + "_" + side);
                            lgo.transform.SetParent(cnSetGroup, true);
                            lgo.transform.position = bp + Vector3.up * 9.0f;
                            var pl = lgo.AddComponent<Light>();
                            pl.type = LightType.Point; pl.color = new Color(1.0f, 0.14f, 0.08f); pl.intensity = 22f; pl.range = 40f; pl.shadows = LightShadows.None;
                        }
                    }
                }
                PlaceCoronaKit("ObsidianBridgeArch", "Arco_Ascenso_Darius", cnSetGroup, WorldAt(4f, 115f), 10f, 1.85f, cnMats);

                // COLOSSAL 96m FINAL BOSS CITADEL OF DARIUS VHAL + FLOATING BLACK CROWN + BOSS THRONE ALTAR!
                Vector3 summitPos = WorldAt(-16f, 360f);
                PlaceCoronaKit("ThroneCitadel_DariusVhal", "Ciudadela_Darius_Vhal", cnSetGroup, summitPos, 0f, 1.60f, cnMats);
                PlaceCoronaKit("BossThroneAltar", "Trono_Darius_Vhal", cnSetGroup, summitPos + Vector3.back * 50f, 0f, 1.50f, cnMats);
                var crownObj = PlaceCoronaKit("FloatingBlackCrown", "Corona_Negra_Flotante", cnSetGroup, summitPos + Vector3.up * 150f, 0f, 1.70f, cnMats, addCollider: false);
                lightningTargets.Add(summitPos + Vector3.up * 150f);

                var cnBeaconGo = new GameObject("Luz_Faro_CoronaNegra");
                cnBeaconGo.transform.SetParent(cnSetGroup, true);
                cnBeaconGo.transform.position = summitPos + Vector3.up * 76f;
                var cnBeacon = cnBeaconGo.AddComponent<Light>();
                cnBeacon.type = LightType.Point; cnBeacon.color = new Color(1.0f, 0.10f, 0.12f); cnBeacon.intensity = 38f; cnBeacon.range = 220f; cnBeacon.shadows = LightShadows.None;

                var cnFlashGo = new GameObject("Luz_Relampago_CoronaNegra");
                cnFlashGo.transform.SetParent(cnSetGroup, true);
                cnFlashGo.transform.position = summitPos + Vector3.up * 130f;
                var cnFlash = cnFlashGo.AddComponent<Light>();
                cnFlash.type = LightType.Point; cnFlash.color = new Color(1.0f, 0.10f, 0.12f); cnFlash.intensity = 0f; cnFlash.range = 420f; cnFlash.shadows = LightShadows.None;

                var cnBossPt = Group("Aparicion_Jefe_" + spec.bossLabel, cnSetGroup);
                cnBossPt.transform.position = summitPos + Vector3.back * 44f;

                // LOCALIZED PITCH-BLACK APOCALYPTIC STORM SKY DOME — ONLY OVER ISLA DE LA CORONA NEGRA!
                var skyShader = Shader.Find("PirateLegends/CoronaBlackSky") ?? Shader.Find("Universal Render Pipeline/Unlit");
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_BlackSky.mat");
                if (!skyMat) { skyMat = new Material(skyShader); AssetDatabase.CreateAsset(skyMat, "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_BlackSky.mat"); }
                else if (skyMat.shader != skyShader) skyMat.shader = skyShader;
                EditorUtility.SetDirty(skyMat);

                Renderer skyDomeRenderer = null;
                var skyDomeAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Models/CN_ApocalypticSkyDome.fbx");
                if (skyDomeAsset)
                {
                    var domeGo = (GameObject)PrefabUtility.InstantiatePrefab(skyDomeAsset);
                    domeGo.name = "Cielo_Apocaliptico_CoronaNegra";
                    domeGo.transform.SetParent(cnSetGroup, true);
                    domeGo.transform.SetPositionAndRotation(new Vector3(spec.center.x, -22f, spec.center.y), Quaternion.identity);
                    domeGo.transform.localScale = Vector3.one;
                    skyDomeRenderer = domeGo.GetComponentInChildren<Renderer>();
                    if (skyDomeRenderer)
                    {
                        skyDomeRenderer.sharedMaterial = skyMat;
                        skyDomeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        skyDomeRenderer.receiveShadows = false;
                    }
                }

                // GIANT SWIRLING BLOOD-ECLIPSE SKY VORTEX HIGH ABOVE DARIUS VHAL!
                var vortexShader = Shader.Find("PirateLegends/CoronaEclipseVortex") ?? Shader.Find("Universal Render Pipeline/Unlit");
                var vortexMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_EclipseVortex.mat");
                if (!vortexMat) { vortexMat = new Material(vortexShader); AssetDatabase.CreateAsset(vortexMat, "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_EclipseVortex.mat"); }
                else if (vortexMat.shader != vortexShader) vortexMat.shader = vortexShader;
                EditorUtility.SetDirty(vortexMat);

                var vortexGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                vortexGo.name = "Vortice_Eclipse_Sangre";
                UnityEngine.Object.DestroyImmediate(vortexGo.GetComponent<Collider>());
                vortexGo.transform.SetParent(cnSetGroup, true);
                vortexGo.transform.position = summitPos + Vector3.up * 235f;
                vortexGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                vortexGo.transform.localScale = new Vector3(480f, 480f, 1f);
                var vmr = vortexGo.GetComponent<MeshRenderer>();
                vmr.sharedMaterial = vortexMat;
                vmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Runtime Localized Black Sky, Sun Darkening, Ash/Embers, Blood Eclipse & Frequent Red Lightning Controller!
                var cnEmberMat = CreateCnParticleMat("MAT_CN_AshEmber",    "T_CN_AshEmber.png",    new Color(1.0f, 0.16f, 0.08f, 0.96f), true);
                var cnMistMat  = CreateCnParticleMat("MAT_CN_CrimsonMist", "T_CN_CrimsonMist.png", new Color(0.32f, 0.04f, 0.06f, 0.36f), false);
                var cnCtrl = cnSetGroup.gameObject.AddComponent<CoronaNegraController>();
                cnCtrl.Configure(new Vector3(spec.center.x, 0f, spec.center.y), 1350f, crownObj ? crownObj.transform : null, vortexGo.transform, skyDomeRenderer, cnFlash, cnBeacon, lightningTargets.ToArray(), cnEmberMat, cnMistMat);

                // Apocalyptic Obsidian Spire Monoliths & Charred Deadwood Forest!
                var cnNatGroup = Group(spec.natureRootName, natureRoot).transform;
                for (int i = 0; i < 120; i++)
                {
                    float ang = R(0f, Mathf.PI * 2f), rad = R(.46f, 1.02f);
                    float lx = Mathf.Cos(ang) * 700f * rad, lz = Mathf.Sin(ang) * 660f * rad;
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(24f, -165f)) < 215f) continue;
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(-16f, 360f)) < 110f) continue;
                    if (Mathf.Abs(lx - 22f) < 42f && lz < -350f) continue;
                    float y = GroundAt(lx, lz);
                    if (y < -1.5f) continue;
                    Vector3 sp = new Vector3(spec.center.x + lx, y - 1.2f, spec.center.y + lz);
                    PlaceCoronaKit(i % 2 == 0 ? "ObsidianSpireRockA" : "ObsidianSpireRockB", "Aguja_Obsidiana_" + i, cnNatGroup, sp, R(0f, 360f), R(1.8f, 5.2f), cnMats);
                    if (i < 12) lightningTargets.Add(sp + Vector3.up * 28f);
                }
                for (int i = 0; i < 95; i++)
                {
                    float lx = R(-580f, 580f), lz = R(-460f, 440f);
                    float y = GroundAt(lx, lz);
                    if (y < 5f || y > 110f) continue;
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(24f, -165f)) < 205f) continue;
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(-16f, 360f)) < 105f) continue;
                    PlaceCoronaKit("DeadTwistedTree", "Arbol_Calcinado_" + i, cnNatGroup, new Vector3(spec.center.x + lx, y - 0.3f, spec.center.y + lz), R(0f, 360f), R(1.1f, 2.2f), cnMats, addCollider: false);
                }
                continue;
            }

            var dockGroup = Group(spec.dockRootName, harborRoot);
            dockGroup.transform.position = new Vector3(spec.center.x, 0f, spec.center.y);
            for (int i = 0; i < 29; i++)
                Cube("Tablon_" + i, dockGroup.transform, new Vector3(8f, 1.9f, -71f - i), new Vector3(4f, .22f, .92f), i % 4 == 0 ? woodMat : paleWoodMat);
            for (int i = 0; i < 8; i++)
            foreach (float px in new[] { 6.25f, 9.75f })
            {
                Cylinder("Pilote", dockGroup.transform, new Vector3(px, -.6f, -71f - i * 4), new Vector3(.25f, 3.5f, .25f), woodMat);
                if (i < 7) Cube("Baranda", dockGroup.transform, new Vector3(px, 2.65f, -73f - i * 4), new Vector3(.13f, .13f, 3.8f), woodMat);
            }
            MarkStatic(dockGroup);
            var dockPt = Group("Punto_embarque_" + spec.id, dockGroup.transform);
            dockPt.transform.localPosition = new Vector3(8f, 2.045f, -98.85f);
            allDockPoints.Add(dockPt.transform);

            // 2. Settlement, Shop, Camp, Harbor Lanterns & Garrison under 07_Refugio_y_vida_isla
            var setGroup = Group(spec.settlementRootName, settlementRoot).transform;
            // Harbor mooring posts & lanterns
            foreach (float lz in new[] { -72f, -84f, -96f })
            foreach (float lx in new[] { 6.25f, 9.75f })
            {
                var post = Cylinder("Poste_de_amarre", setGroup, new Vector3(spec.center.x + lx, 2.45f, spec.center.y + lz), new Vector3(.25f, .48f, .25f), woodMat);
                MarkStatic(post);
                PlaceStarterKit("Lantern", "Farol_del_puerto_" + spec.id, setGroup, new Vector3(spec.center.x + lx, 2.94f, spec.center.y + lz), 0f, .75f);
            }
            PlaceStarterKit("RopeCoil", "Amarre_muelle_" + spec.id, setGroup, new Vector3(spec.center.x + 6.55f, 2.03f, spec.center.y - 82f));
            var dockBarrel = PlaceStarterKit("Barrel", "Barril_muelle_" + spec.id, setGroup, new Vector3(spec.center.x + 6.75f, 2.03f, spec.center.y - 78f), 20f, .85f);
            if (dockBarrel) { var cc = dockBarrel.AddComponent<CapsuleCollider>(); cc.radius = .48f; cc.height = 1.2f; cc.center = Vector3.up * .6f; }
            var dockCrate = PlaceStarterKit("Crate", "Caja_muelle_" + spec.id, setGroup, new Vector3(spec.center.x + 9.0f, 2.03f, spec.center.y - 81f), -8f, .75f);
            if (dockCrate) { var bc = dockCrate.AddComponent<BoxCollider>(); bc.center = Vector3.up * .52f; bc.size = Vector3.one * 1.1f; }

            // Wayfinding signposts
            PlaceStarterKit("Signpost", "Senal_muelle_" + spec.id, setGroup, WorldAt(11f, -64f), 90f);
            PlaceStarterKit("Signpost", "Cruce_central_" + spec.id, setGroup, WorldAt(13f, -43f), 90f);

            // Arrival camp
            var campPos = WorldAt(-8f, -36f);
            var camp = PlaceStarterKit("Camp", "Campamento_" + spec.id, setGroup, campPos);
            if (camp)
            {
                var b1 = camp.AddComponent<BoxCollider>(); b1.center = new Vector3(0f, .35f, 2.3f); b1.size = new Vector3(2.6f, .65f, .6f);
                var b2 = camp.AddComponent<BoxCollider>(); b2.center = new Vector3(0f, .35f, -2.3f); b2.size = new Vector3(2.6f, .65f, .6f);
            }
            PlaceStarterKit("Lantern", "Farol_campamento_" + spec.id, setGroup, WorldAt(-10.5f, -33.5f, .9f));
            PlaceStarterKit("Crate", "Provisiones_campamento_" + spec.id, setGroup, WorldAt(-10.7f, -33.5f), -15f, .85f);

            // Main Building / Specialized Shop (or Citadel Hall on Corona Negra)
            var cabinPos = WorldAt(26f, -27f);
            var cabin = PlaceStarterKit("CaptainsRefuge", spec.shopLabel, setGroup, cabinPos, 180f, spec.isFinalFortress ? 1.25f : 1f);
            if (cabin)
            {
                var floorCol = cabin.AddComponent<BoxCollider>(); floorCol.center = new Vector3(0f, .65f, .8f); floorCol.size = new Vector3(8f, .18f, 8.2f);
                var wL = cabin.AddComponent<BoxCollider>(); wL.center = new Vector3(-3.9f, 2.3f, -.25f); wL.size = new Vector3(.16f, 3.2f, 5.4f);
                var wR = cabin.AddComponent<BoxCollider>(); wR.center = new Vector3(3.9f, 2.3f, -.25f); wR.size = new Vector3(.16f, 3.2f, 5.4f);
                var wB = cabin.AddComponent<BoxCollider>(); wB.center = new Vector3(0f, 2.3f, -2.9f); wB.size = new Vector3(8f, 3.2f, .16f);
            }
            PlaceStarterKit("Lantern", "Farol_porche_" + spec.id, setGroup, cabinPos + new Vector3(-3.25f, 2.55f, -4.1f));
            var chest = PlaceStarterKit("Chest", "Cofre_recompensa_" + spec.id, setGroup, cabinPos + new Vector3(2.2f, .75f, 1.75f), 180f);
            if (chest) { var cCol = chest.AddComponent<BoxCollider>(); cCol.center = Vector3.up * .5f; cCol.size = new Vector3(1.3f, 1f, .85f); }

            // Theme landmarks per island
            if (spec.id == "Forjafuego")
            {
                // Artillery Workshop cannons & volcanic crater glow
                Prop("StylShip_Cannon", "Canon_Artilleria_1", setGroup, WorldAt(21f, -32f), 2.2f);
                Prop("StylShip_Cannon", "Canon_Artilleria_2", setGroup, WorldAt(31f, -32f), 2.2f);
                if (emberMat)
                {
                    var lava = Cylinder("Crater_Volcan_Forjafuego", setGroup, WorldAt(-18f, 24f, 1.2f), new Vector3(14f, .4f, 14f), emberMat);
                    MarkStatic(lava);
                }
            }
            else if (spec.id == "Tormentaria")
            {
                // Navigation workshop lookout tower & storm beacon
                var tower = Cylinder("Faro_Tormentaria", setGroup, WorldAt(40f, 12f, 4.5f), new Vector3(2.6f, 5.5f, 2.6f), darkStoneMat);
                MarkStatic(tower);
                PlaceStarterKit("Lantern", "Farol_faro_Tormentaria", setGroup, WorldAt(40f, 12f, 10.2f), 0f, 1.5f);
            }
            else if (spec.id == "Escarcha")
            {
                // Shipyard hull frame & glacial monoliths
                for (int k = 0; k < 5; k++)
                {
                    var spire = PlaceNatureKit("Rock_" + (k % 4), "Glaciar_Escarcha_" + k, setGroup, WorldAt(-24f + k * 11f, 18f + (k % 2) * 8f, -.5f), k * 55f, 3.2f);
                    if (spire && iceMat)
                        foreach (var r in spire.GetComponentsInChildren<Renderer>()) r.sharedMaterial = iceMat;
                }
            }
            else if (spec.isFinalFortress)
            {
                // Corona Negra bastions, cannons & obsidian gate
                for (int side = -1; side <= 1; side += 2)
                {
                    var bastion = Cylinder("Torreon_CoronaNegra_" + (side < 0 ? "Oeste" : "Este"), setGroup, WorldAt(8f + side * 14f, -48f, 4f), new Vector3(4.5f, 5.5f, 4.5f), darkStoneMat);
                    MarkStatic(bastion);
                    Prop("StylShip_Cannon", "Bateria_CoronaNegra_" + (side < 0 ? "Oeste" : "Este"), setGroup, WorldAt(8f + side * 9f, -52f), 2.5f);
                }
                var citadel = Cylinder("Ciudadela_Darius_Vhal", setGroup, WorldAt(-16f, 22f, 6f), new Vector3(11f, 7f, 11f), darkStoneMat);
                MarkStatic(citadel);
                PlaceStarterKit("Lantern", "Farol_ciudadela_CoronaNegra", setGroup, WorldAt(-16f, 10f, 2.2f), 0f, 1.35f);
            }

            // Place Enemies, Boss Marker & Ally Recruit Point according to GDD section 2 & 3
            PlaceIslandGarrison(setGroup, terrain, spec.center, enemySwordPrefab, enemyBrawlerPrefab, spec.bossLabel, spec.shopLabel, spec.allyLabel);

            // 3. Nature (Palms, Rocks, Undergrowth) under 08_Naturaleza_Blender
            var natGroup = Group(spec.natureRootName, natureRoot).transform;
            for (int i = 0; i < 36; i++)
            {
                float ang = R(0f, Mathf.PI * 2f), rad = R(.58f, .95f);
                float lx = Mathf.Cos(ang) * 96f * rad, lz = Mathf.Sin(ang) * 86f * rad;
                if (Mathf.Abs(lx - 8f) < 15f && lz < -42f) continue;
                float y = GroundAt(lx, lz);
                if (y < -.6f) continue;
                var rock = PlaceNatureKit("Rock_" + (i % 4), "Roca_" + spec.id + "_" + i, natGroup, new Vector3(spec.center.x + lx, y - .4f, spec.center.y + lz), R(0f, 360f), R(1.2f, 2.8f));
                if (spec.hasSnow && rock && iceMat && i % 3 == 0)
                    foreach (var r in rock.GetComponentsInChildren<Renderer>()) r.sharedMaterial = iceMat;
            }

            if (spec.hasPalms)
            {
                int placedPalms = 0;
                for (int i = 0; i < 90 && placedPalms < 22; i++)
                {
                    float lx = R(-78f, 78f), lz = R(-60f, 68f);
                    float y = GroundAt(lx, lz);
                    var p = new Vector2(lx, lz);
                    if (y < 3.2f || y > 15f || SegDist(p, harborPath) < 6f || SegDist(p, campPath) < 5f) continue;
                    if (Vector2.Distance(p, new Vector2(26f, -27f)) < 13f || Vector2.Distance(p, new Vector2(-8f, -36f)) < 9f) continue;
                    PlaceNatureKit("Palm_" + (placedPalms % 3), "Palmera_" + spec.id + "_" + placedPalms, natGroup, new Vector3(spec.center.x + lx, y - .06f, spec.center.y + lz), R(0f, 360f), R(.88f, 1.18f));
                    placedPalms++;
                }
            }

            if (!spec.isFinalFortress)
            {
                for (int i = 0; i < 85; i++)
                {
                    float lx = R(-82f, 82f), lz = R(-58f, 72f);
                    float y = GroundAt(lx, lz);
                    var p = new Vector2(lx, lz);
                    if (y < 2.8f || y > 17f || SegDist(p, harborPath) < 3.5f || SegDist(p, campPath) < 3f) continue;
                    if (Vector2.Distance(p, new Vector2(26f, -27f)) < 10f) continue;
                    PlaceNatureKit("Plant_" + (i % 4), "Planta_" + spec.id + "_" + i, natGroup, new Vector3(spec.center.x + lx, y - .025f, spec.center.y + lz), R(0f, 360f), R(.75f, 1.35f));
                }
            }
        }

        // Expand the ocean mesh to cover a MASSIVE 30000x30000m open-sea archipelago (-15000..15000 X, -4000..26000 Z)
        int oceanGrid = 320;
        var oceanVerts = new Vector3[(oceanGrid + 1) * (oceanGrid + 1)];
        var oceanTris = new int[oceanGrid * oceanGrid * 6];
        Vector4 bounds = new Vector4(-15000f, -4000f, 30000f, 30000f);
        for (int z = 0; z <= oceanGrid; z++)
        for (int x = 0; x <= oceanGrid; x++)
        {
            float wx = bounds.x + (x / (float)oceanGrid) * bounds.z;
            float wz = bounds.y + (z / (float)oceanGrid) * bounds.w;
            oceanVerts[z * (oceanGrid + 1) + x] = new Vector3(wx, 0f, wz);
        }
        int ok = 0;
        for (int z = 0; z < oceanGrid; z++)
        for (int x = 0; x < oceanGrid; x++)
        {
            int i = z * (oceanGrid + 1) + x;
            oceanTris[ok++] = i; oceanTris[ok++] = i + oceanGrid + 1; oceanTris[ok++] = i + 1;
            oceanTris[ok++] = i + 1; oceanTris[ok++] = i + oceanGrid + 1; oceanTris[ok++] = i + oceanGrid + 2;
        }
        var oceanMeshAsset = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/MSH_PrototypeOcean.asset");
        if (oceanMeshAsset)
        {
            oceanMeshAsset.Clear();
            oceanMeshAsset.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            oceanMeshAsset.vertices = oceanVerts;
            oceanMeshAsset.triangles = oceanTris;
            oceanMeshAsset.RecalculateNormals();
            oceanMeshAsset.RecalculateBounds();
            var ob = oceanMeshAsset.bounds; ob.Expand(Vector3.up * 4f); oceanMeshAsset.bounds = ob;
            EditorUtility.SetDirty(oceanMeshAsset);
        }

        // Bake composite archipelago heightmap (2048x2048 over 12000x12000m) for crisp coastal foam on every island
        int mapRes = 2048;
        var archMap = new Texture2D(mapRes, mapRes, TextureFormat.RGBA32, false, true)
        {
            name = "T_Archipelago_CompositeHeight",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var archPixels = new Color[mapRes * mapRes];
        for (int z = 0; z < mapRes; z++)
        for (int x = 0; x < mapRes; x++)
        {
            float wx = bounds.x + (x / (float)(mapRes - 1)) * bounds.z;
            float wz = bounds.y + (z / (float)(mapRes - 1)) * bounds.w;
            float y = -12f;
            for (int i = 0; i < allTerrains.Count; i++)
            {
                var t = allTerrains[i];
                Vector3 tp = t.transform.position;
                Vector3 ts = t.terrainData.size;
                if (wx >= tp.x && wx <= tp.x + ts.x && wz >= tp.z && wz <= tp.z + ts.z)
                {
                    y = t.SampleHeight(new Vector3(wx, 0f, wz)) + tp.y;
                    break;
                }
            }
            float encoded = Mathf.Clamp01((y + 12f) / 64f);
            archPixels[z * mapRes + x] = new Color(encoded, 0f, 0f, 1f);
        }
        archMap.SetPixels(archPixels);
        archMap.Apply();
        archMap = Save(archMap, "Assets/_PirateLegends/Art/Environment/StarterIsland/Terrain/T_Archipelago_CompositeHeight.asset");

        var oceanRenderer = GameObject.Find("Mar_animado").GetComponent<Renderer>();
        oceanRenderer.sharedMaterial.SetTexture("_IslandHeight", archMap);
        EditorUtility.SetDirty(oceanRenderer.sharedMaterial);

        // Wire OceanWeather with all 5 terrains and archipelago bounds
        var weather = UnityEngine.Object.FindAnyObjectByType<OceanWeather>();
        if (weather)
        {
            var wso = new SerializedObject(weather);
            wso.FindProperty("archipelagoBounds").vector4Value = bounds;
            var islandsProp = wso.FindProperty("islands");
            islandsProp.arraySize = allTerrains.Count;
            for (int i = 0; i < allTerrains.Count; i++)
                islandsProp.GetArrayElementAtIndex(i).objectReferenceValue = allTerrains[i];
            wso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(weather);
        }

        // Wire PirateShipHelm with all 5 terrains and all 5 dock boarding points
        var shipHelm = UnityEngine.Object.FindAnyObjectByType<PirateShipHelm>();
        if (shipHelm)
        {
            var sso = new SerializedObject(shipHelm);
            var shipIslandsProp = sso.FindProperty("islands");
            shipIslandsProp.arraySize = allTerrains.Count;
            for (int i = 0; i < allTerrains.Count; i++)
                shipIslandsProp.GetArrayElementAtIndex(i).objectReferenceValue = allTerrains[i];
            var docksProp = sso.FindProperty("dockBoardingPoints");
            docksProp.arraySize = allDockPoints.Count;
            for (int i = 0; i < allDockPoints.Count; i++)
                docksProp.GetArrayElementAtIndex(i).objectReferenceValue = allDockPoints[i];
            sso.FindProperty("forwardSpeed").floatValue = 28f;
            sso.FindProperty("reverseSpeed").floatValue = 10f;
            sso.FindProperty("turnSpeed").floatValue = 38f;
            sso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shipHelm);
        }

        // Update scene player locomotion speeds to match the faster adventure tuning
        var scenePlayerMotor = GameObject.Find("Player_Fire_Exploracion")?.GetComponent<PlayerLocomotion>();
        if (scenePlayerMotor)
        {
            var pso = new SerializedObject(scenePlayerMotor);
            pso.FindProperty("walkSpeed").floatValue = 4.2f;
            pso.FindProperty("runSpeed").floatValue = 8.5f;
            pso.FindProperty("acceleration").floatValue = 26f;
            pso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(scenePlayerMotor);
        }

        // Wire Player's IslandPrototypeGuide with all 5 terrains
        var guide = UnityEngine.Object.FindAnyObjectByType<IslandPrototypeGuide>();
        if (guide)
        {
            var gso = new SerializedObject(guide);
            var gIslands = gso.FindProperty("islands");
            gIslands.arraySize = allTerrains.Count;
            for (int i = 0; i < allTerrains.Count; i++)
                gIslands.GetArrayElementAtIndex(i).objectReferenceValue = allTerrains[i];
            gso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(guide);
        }

        // Register all lanterns across all 5 islands into IslandLightRig so every harbor/settlement glows at night
        var lightRig = UnityEngine.Object.FindAnyObjectByType<IslandLightRig>();
        if (lightRig)
        {
            var lampsList = new System.Collections.Generic.List<IslandLightRig.Lamp>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                if (!r.name.StartsWith("Farol_")) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                var light = r.GetComponentInChildren<Light>();
                bool indoor = r.name.Contains("mesa"), porch = r.name.Contains("porche") || r.name.Contains("faro") || r.name.Contains("ciudadela");
                float intensity = indoor ? 8f : porch ? 12f : 3.5f;
                float range = indoor ? 6f : porch ? 9.5f : 6.5f;
                if (!light)
                {
                    var lgo = new GameObject("Luz_" + r.name);
                    lgo.transform.SetParent(r.transform, false);
                    var world = r.bounds.center - Vector3.up * (r.bounds.size.y * .16f);
                    lgo.transform.localPosition = r.transform.InverseTransformPoint(world);
                    light = lgo.AddComponent<Light>();
                    light.type = (porch && !indoor) ? LightType.Spot : LightType.Point;
                    light.color = new Color(1f, .68f, .34f);
                    light.intensity = intensity;
                    light.range = range;
                    light.renderMode = LightRenderMode.ForcePixel;
                    light.shadows = LightShadows.None;
                    if (light.type == LightType.Spot) { light.spotAngle = 145f; light.innerSpotAngle = 100f; lgo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); }
                }
                var item = new IslandLightRig.Lamp { light = light, intensity = intensity, shadows = indoor || porch, bulb = r };
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++) if (mats[m] && mats[m].name == "SI_Ember") item.emissionSlot = m;
                lampsList.Add(item);
            }
            var lso = new SerializedObject(lightRig);
            var lampsProp = lso.FindProperty("lamps");
            lampsProp.arraySize = lampsList.Count;
            for (int i = 0; i < lampsList.Count; i++)
            {
                var entry = lampsProp.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("light").objectReferenceValue = lampsList[i].light;
                entry.FindPropertyRelative("bulb").objectReferenceValue = lampsList[i].bulb;
                entry.FindPropertyRelative("emissionSlot").intValue = lampsList[i].emissionSlot;
                entry.FindPropertyRelative("intensity").floatValue = lampsList[i].intensity;
                entry.FindPropertyRelative("shadows").boolValue = lampsList[i].shadows;
            }
            lso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lightRig);
        }

        // Update overview camera for the vast 12km archipelago and set clear daytime for clear visual inspection in Edit Mode
        var overviewCam = GameObject.Find("Camera_Vista_general")?.GetComponent<Camera>();
        if (overviewCam)
        {
            overviewCam.farClipPlane = 15000f;
            overviewCam.transform.position = new Vector3(0f, 3200f, -1600f);
            overviewCam.transform.LookAt(new Vector3(0f, 15f, 3600f));
            EditorUtility.SetDirty(overviewCam);
        }
        var mainCam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
        if (mainCam)
        {
            mainCam.farClipPlane = 9500f;
            EditorUtility.SetDirty(mainCam);
        }
        if (weather)
        {
            weather.SetPreset(IslandWeatherPreset.DayClear, true);
            EditorUtility.SetDirty(weather);
        }
        var rainPs = GameObject.Find("Lluvia_local")?.GetComponent<ParticleSystem>();
        if (rainPs)
        {
            var rm = rainPs.main;
            rm.maxParticles = 3200;
            rm.startLifetime = new ParticleSystem.MinMaxCurve(.75f, 1.15f);
            rm.startSize = new ParticleSystem.MinMaxCurve(.042f, .085f);
            var rs = rainPs.shape;
            rs.scale = new Vector3(34f, .5f, 34f);
            var rr = rainPs.GetComponent<ParticleSystemRenderer>();
            if (rr)
            {
                rr.lengthScale = 7.8f;
                rr.velocityScale = .072f;
                if (rr.sharedMaterial)
                {
                    rr.sharedMaterial.SetColor("_BaseColor", new Color(.72f, .86f, 1f, .78f));
                    EditorUtility.SetDirty(rr.sharedMaterial);
                }
            }
            EditorUtility.SetDirty(rainPs);
        }
        // Regenerate T_RainDrop.png with a crisp teardrop head + tapered streak tail so individual raindrops read clearly
        string rainTexPath = "Assets/_PirateLegends/Art/Environment/IslandWeather/T_RainDrop.png";
        var dropTex = new Texture2D(64, 256, TextureFormat.RGBA32, true);
        for (int y = 0; y < 256; y++)
        for (int x = 0; x < 64; x++)
        {
            float u = (x - 31.5f) / 31.5f; // -1..1
            float v = y / 255f;            // 0 (bottom head) .. 1 (top tail)
            // Teardrop profile: wider bright head near v=0.18, tapering smoothly to a fine tail at v=1
            float width = v < .18f ? Mathf.SmoothStep(.05f, .72f, v / .18f) : Mathf.Lerp(.72f, .10f, Mathf.Pow((v - .18f) / .82f, .75f));
            float radial = Mathf.Clamp01(1f - Mathf.Abs(u) / Mathf.Max(.05f, width));
            float core = Mathf.Pow(radial, 1.6f);
            float longitudinal = v < .18f ? Mathf.SmoothStep(0f, 1f, v / .15f) : Mathf.Pow(1f - (v - .18f) / .82f, 1.15f);
            float headHighlight = Mathf.Exp(-Mathf.Pow((v - .20f) / .10f, 2f)) * Mathf.Pow(radial, 2.2f) * .45f;
            float alpha = Mathf.Clamp01(core * longitudinal + headHighlight);
            dropTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        dropTex.Apply();
        System.IO.File.WriteAllBytes(rainTexPath, dropTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(dropTex);
        AssetDatabase.ImportAsset(rainTexPath);

        Physics.SyncTransforms();
        // Repaint alphamaps at the very end after all texture/prefab imports so Unity does not reset splat textures to layer 0
        for (int idx = 0; idx < specs.Length; idx++)
        {
            var spec = specs[idx];
            var t = allTerrains[idx + 1];
            var td = t.terrainData;
            int aRes = spec.terrainSize > 300f ? 512 : 256;
            float half = spec.terrainSize * .5f;
            int layerCount = td.terrainLayers != null ? td.terrainLayers.Length : 3;
            var alpha = new float[aRes, aRes, layerCount];
            for (int z = 0; z < aRes; z++)
            for (int x = 0; x < aRes; x++)
            {
                float lx = x / (float)(aRes - 1) * spec.terrainSize - half;
                float lz = z / (float)(aRes - 1) * spec.terrainSize - half;
                float y = CustomIslandHeight(spec, lx, lz);
                float dx = (CustomIslandHeight(spec, lx + 1f, lz) - CustomIslandHeight(spec, lx - 1f, lz)) * .5f;
                float dz = (CustomIslandHeight(spec, lx, lz + 1f) - CustomIslandHeight(spec, lx, lz - 1f)) * .5f;
                float slope = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                float rock = Mathf.Clamp01(Smooth(14f, 36f, slope) * .85f + Smooth(18f, 34f, y) * .55f);
                var p = new Vector2(lx, lz);
                float route;
                float cityPave = 0f;
                if (spec.id == "Forjafuego")
                {
                    float r1 = 1f - Smooth(2.2f, 4.8f, SegDist(p, ffMainRoad));
                    float r2 = (1f - Smooth(1.8f, 4.2f, SegDist(p, ffWestRoad))) * .9f;
                    float r3 = (1f - Smooth(2.0f, 4.4f, SegDist(p, ffVolcanoRoad))) * .9f;
                    route = Mathf.Max(r1, Mathf.Max(r2, r3));
                }
                else if (spec.id == "Tormentaria")
                {
                    float r1 = 1f - Smooth(4.0f, 8.5f, SegDist(p, tmMainRoad));
                    float r2 = (1f - Smooth(3.0f, 6.5f, SegDist(p, tmWestRoad))) * .9f;
                    float r3 = (1f - Smooth(3.5f, 7.0f, SegDist(p, tmSpireRoad))) * .95f;
                    route = Mathf.Max(r1, Mathf.Max(r2, r3));
                    float megaPad = 1f - Smooth(.72f, 1.06f, Mathf.Sqrt(Mathf.Pow((lx - 32f) / 264f, 2f) + Mathf.Pow((lz + 130f) / 222f, 2f)));
                    float portPad = 1f - Smooth(.72f, 1.15f, Mathf.Sqrt(Mathf.Pow((lx - 48f) / 72f, 2f) + Mathf.Pow((lz + 425f) / 60f, 2f)));
                    float bossArena = 1f - Smooth(.68f, 1.08f, Mathf.Sqrt(Mathf.Pow((lx + 16f) / 62f, 2f) + Mathf.Pow((lz - 265f) / 56f, 2f)));
                    float spireTerrace = 1f - Smooth(30f, 52f, Vector2.Distance(p, new Vector2(-20f, 380f)));
                    float labTerrace = 1f - Smooth(.68f, 1.12f, Mathf.Sqrt(Mathf.Pow((lx - 350f) / 94f, 2f) + Mathf.Pow((lz + 125f) / 90f, 2f)));
                    cityPave = Mathf.Clamp01(Mathf.Max(Mathf.Max(megaPad, portPad), Mathf.Max(Mathf.Max(bossArena, spireTerrace), Mathf.Max(labTerrace, route))));
                    cityPave *= (1f - Smooth(24f, 40f, slope));
                }
                else if (spec.id == "Escarcha")
                {
                    float townP = 1f - Smooth(.72f, 1.08f, Mathf.Sqrt(Mathf.Pow((lx - 28f) / 182f, 2f) + Mathf.Pow((lz + 145f) / 142f, 2f)));
                    float roadP = (1f - Smooth(6f, 14f, Mathf.Abs(lx - 22f))) * Smooth(-495f, -455f, lz) * (1f - Smooth(320f, 360f, lz));
                    route = roadP;
                    cityPave = Mathf.Clamp01(Mathf.Max(townP, roadP)) * (1f - Smooth(24f, 38f, slope));
                }
                else if (spec.id == "CoronaNegra")
                {
                    float fortP = 1f - Smooth(.72f, 1.08f, Mathf.Sqrt(Mathf.Pow((lx - 24f) / 205f, 2f) + Mathf.Pow((lz + 165f) / 155f, 2f)));
                    float roadP = (1f - Smooth(7f, 15f, Mathf.Abs(lx - 22f))) * Smooth(-565f, -525f, lz) * (1f - Smooth(365f, 405f, lz));
                    float arenaP = 1f - Smooth(46f, 74f, Vector2.Distance(p, new Vector2(-16f, 360f)));
                    route = roadP;
                    cityPave = Mathf.Clamp01(Mathf.Max(Mathf.Max(fortP, roadP), arenaP)) * (1f - Smooth(26f, 40f, slope));
                }
                else
                {
                    route = Mathf.Max(1f - Smooth(1.4f, 3.0f, SegDist(p, harborPath)), (1f - Smooth(1.0f, 2.4f, SegDist(p, campPath))) * .85f);
                }
                float beach = 1f - Smooth(2.2f, 5.2f, y);
                float sand = Mathf.Max(beach, spec.id == "Tormentaria" ? 0f : route) * (1f - rock) * (1f - cityPave);
                float rockW = rock * (1f - cityPave);
                float grassW = Mathf.Max(0f, 1f - sand - rockW - cityPave);
                alpha[z, x, 0] = sand;
                alpha[z, x, 1] = grassW;
                alpha[z, x, 2] = rockW;
                if (layerCount > 3) alpha[z, x, 3] = cityPave;
            }
            td.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(td);
            t.Flush();
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("FULL_ARCHIPELAGO_READY: 5 GDD islands (Isla del Náufrago, Isla Forjafuego, Isla Tormentaria, Isla Escarcha, Isla de la Corona Negra), docks=" + allDockPoints.Count + ", composite ocean map baked.");
    }

    static void PlaceIslandGarrison(Transform parent, Terrain terrain, Vector2 center, GameObject swordPrefab, GameObject brawlerPrefab, string bossName, string shopName, string allyName)
    {
        float Ground(float lx, float lz)
        {
            Vector3 wp = new Vector3(center.x + lx, 0f, center.y + lz);
            return terrain.SampleHeight(wp) + terrain.transform.position.y;
        }
        Vector2[] patrolSpots =
        {
            new Vector2(-9f, -31f),
            new Vector2(14f, -38f),
            new Vector2(-14f, -12f),
            new Vector2(20f, -24f)
        };
        for (int i = 0; i < patrolSpots.Length; i++)
        {
            var prefab = (i % 2 == 0) ? swordPrefab : brawlerPrefab;
            if (!prefab) continue;
            var p = patrolSpots[i];
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            enemy.name = (i % 2 == 0 ? "Pirata_Espadachin_" : "Pirata_Luchador_") + (i + 1);
            enemy.transform.SetParent(parent, true);
            enemy.transform.SetPositionAndRotation(new Vector3(center.x + p.x, Ground(p.x, p.y), center.y + p.y), Quaternion.Euler(0f, 180f + i * 35f, 0f));
        }
        var bossPoint = Group("Aparicion_Jefe_" + bossName, parent);
        bossPoint.transform.position = new Vector3(center.x - 16f, Ground(-16f, 18f), center.y + 18f);
        var allyPoint = Group("Punto_Recluta_" + allyName, parent);
        allyPoint.transform.position = new Vector3(center.x + 22f, Ground(22f, -31f), center.y - 31f);
    }

    static Texture2D LoadEsTex(string file, bool normal = false)
    {
        string p = "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Textures/" + file;
        var ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti && normal && ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    static TerrainLayer CreateEsTerrainLayer(string name, string albedoFile, string normalFile, float tileSize, float smooth)
    {
        Folder("Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials");
        string p = "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials/" + name + ".terrainlayer";
        var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
        if (!tl) { tl = new TerrainLayer(); AssetDatabase.CreateAsset(tl, p); }
        tl.diffuseTexture = LoadEsTex(albedoFile, false);
        tl.normalMapTexture = LoadEsTex(normalFile, true);
        tl.tileSize = new Vector2(tileSize, tileSize);
        tl.smoothness = smooth;
        EditorUtility.SetDirty(tl);
        return tl;
    }

    static Dictionary<string, Material> EnsureEscarchaPbrMaterials()
    {
        Folder("Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var map = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

        Material BuildMat(string key, string alb, string nrm, Color col, float smooth, Color emission)
        {
            string p = "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials/MAT_" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
            else if (m.shader != lit) m.shader = lit;
            var ta = string.IsNullOrEmpty(alb) ? null : LoadEsTex(alb, false);
            var tn = string.IsNullOrEmpty(nrm) ? null : LoadEsTex(nrm, true);
            if (ta) m.SetTexture("_BaseMap", ta);
            if (tn) { m.SetTexture("_BumpMap", tn); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0.01f)
            {
                m.SetColor("_EmissionColor", emission);
                m.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            map[key] = m;
            return m;
        }

        BuildMat("ES_FrostMasonry", "T_ES_FrostMasonry_Albedo.png", "T_ES_FrostMasonry_Normal.png", Color.white, 0.34f, Color.black);
        BuildMat("ES_NordicTimber", "T_ES_NordicTimber_Albedo.png", "T_ES_NordicTimber_Normal.png", Color.white, 0.25f, Color.black);
        BuildMat("ES_SnowRoof",     "T_ES_SnowDrift_Albedo.png",    "T_ES_SnowDrift_Normal.png",    Color.white, 0.28f, Color.black);

        // Realistic Fresnel Subsurface Glacial Ice Shader for icebergs, crystal spires & citadel!
        var iceShader = Shader.Find("PirateLegends/EscarchaIce") ?? lit;
        string icePath = "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials/MAT_ES_GlacialIce.mat";
        var iceMatEs = AssetDatabase.LoadAssetAtPath<Material>(icePath);
        if (!iceMatEs) { iceMatEs = new Material(iceShader); AssetDatabase.CreateAsset(iceMatEs, icePath); }
        else if (iceMatEs.shader != iceShader) iceMatEs.shader = iceShader;
        var iceTex = LoadEsTex("T_ES_GlacialIce_Albedo.png", false);
        if (iceTex && iceMatEs.HasProperty("_BaseMap")) iceMatEs.SetTexture("_BaseMap", iceTex);
        EditorUtility.SetDirty(iceMatEs);
        map["ES_GlacialIce"] = iceMatEs;

        BuildMat("ES_AuroraGlow",   "T_ES_AuroraCrystal.png",       null,                           new Color(.55f, .98f, 1f), 0.85f, new Color(.25f, .92f, 1f) * 3.0f);
        BuildMat("ES_WarmWindow",   null,                           null,                           new Color(1f, .78f, .30f), 0.50f, new Color(1f, .68f, .18f) * 2.8f);
        BuildMat("ES_FrostRock",    "T_ES_FrostRock_Albedo.png",    "T_ES_FrostRock_Normal.png",    Color.white, 0.22f, Color.black);
        BuildMat("ES_PineFoliage",  null,                           null,                           new Color(.12f, .28f, .22f), 0.18f, Color.black);
        return map;
    }

    static GameObject PlaceEscarchaKit(string id, string label, Transform parent, Vector3 pos, float yaw, float scale, Dictionary<string, Material> mats, bool addCollider = true)
    {
        string fbx = "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Models/ES_" + id + ".fbx";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!asset) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = label;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string key = src[i] ? src[i].name.Split(' ')[0] : "";
                dst[i] = (mats != null && mats.TryGetValue(key, out var found)) ? found : src[i];
            }
            r.sharedMaterials = dst;
            if (addCollider && !r.GetComponent<Collider>()) r.gameObject.AddComponent<MeshCollider>();
        }
        MarkStatic(go);
        return go;
    }

    static Material CreateEsParticleMat(string matName, string texFile, Color tint, bool additive)
    {
        Folder("Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials");
        string p = "Assets/_PirateLegends/Art/Environment/EscarchaIsland/Materials/" + matName + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        else if (m.shader != sh) m.shader = sh;
        var tex = LoadEsTex(texFile, false);
        if (tex && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend"))   m.SetFloat("_Blend", additive ? 2f : 0f);
        if (m.HasProperty("_ZWrite"))  m.SetFloat("_ZWrite", 0f);
        m.renderQueue = 3000;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D LoadCnTex(string file, bool normal = false)
    {
        string p = "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Textures/" + file;
        var ti = AssetImporter.GetAtPath(p) as TextureImporter;
        if (ti && normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    static TerrainLayer CreateCnTerrainLayer(string name, string albedoFile, string normalFile, float tileSize, float smooth)
    {
        Folder("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials");
        string p = "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/" + name + ".terrainlayer";
        var tl = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
        if (!tl) { tl = new TerrainLayer(); AssetDatabase.CreateAsset(tl, p); }
        tl.diffuseTexture = LoadCnTex(albedoFile, false);
        tl.normalMapTexture = LoadCnTex(normalFile, true);
        tl.tileSize = new Vector2(tileSize, tileSize);
        tl.smoothness = smooth;
        EditorUtility.SetDirty(tl);
        return tl;
    }

    static Dictionary<string, Material> EnsureCoronaNegraPbrMaterials()
    {
        Folder("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var map = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

        Material BuildMat(string key, string alb, string nrm, Color col, float smooth, float metal)
        {
            string p = "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, p); }
            else if (m.shader != lit) m.shader = lit;
            var ta = string.IsNullOrEmpty(alb) ? null : LoadCnTex(alb, false);
            var tn = string.IsNullOrEmpty(nrm) ? null : LoadCnTex(nrm, true);
            if (ta) m.SetTexture("_BaseMap", ta);
            if (tn) { m.SetTexture("_BumpMap", tn); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            map[key] = m;
            return m;
        }

        BuildMat("CN_CursedStone", "T_CN_CursedStone_Albedo.png", "T_CN_CursedStone_Normal.png", Color.white, 0.28f, 0.08f);
        BuildMat("CN_BlackIron",   "T_CN_BlackIron_Albedo.png",   "T_CN_BlackIron_Normal.png",   Color.white, 0.56f, 0.74f);
        BuildMat("CN_DarkBasalt",  "T_CN_DarkBasalt_Albedo.png",  "T_CN_DarkBasalt_Normal.png",  Color.white, 0.22f, 0.06f);
        BuildMat("CN_CharredBone", "T_CN_CharredBone_Albedo.png", "T_CN_CharredBone_Normal.png", Color.white, 0.24f, 0.02f);
        BuildMat("CN_GoldTrim",    null,                          null,                          new Color(.82f, .62f, .22f), 0.75f, 0.85f);

        var glowShader = Shader.Find("PirateLegends/CoronaCrimsonEnergy") ?? lit;
        string gp = "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_CrimsonGlow.mat";
        var gm = AssetDatabase.LoadAssetAtPath<Material>(gp);
        if (!gm) { gm = new Material(glowShader); AssetDatabase.CreateAsset(gm, gp); }
        else if (gm.shader != glowShader) gm.shader = glowShader;
        var coreTex = LoadCnTex("T_CN_CrimsonCore.png", false);
        if (coreTex && gm.HasProperty("_BaseMap")) gm.SetTexture("_BaseMap", coreTex);
        EditorUtility.SetDirty(gm);
        map["CN_CrimsonGlow"] = gm;
        return map;
    }

    static GameObject PlaceCoronaKit(string id, string label, Transform parent, Vector3 pos, float yaw, float scale, Dictionary<string, Material> mats, bool addCollider = true)
    {
        string fbx = "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Models/CN_" + id + ".fbx";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!asset) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        go.name = label;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * scale;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string key = src[i] ? src[i].name.Split(' ')[0] : "";
                dst[i] = (mats != null && mats.TryGetValue(key, out var found)) ? found : src[i];
            }
            r.sharedMaterials = dst;
            if (addCollider && !r.GetComponent<Collider>()) r.gameObject.AddComponent<MeshCollider>();
        }
        MarkStatic(go);
        return go;
    }

    static Material CreateCnParticleMat(string matName, string texFile, Color tint, bool additive)
    {
        Folder("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials");
        string p = "Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/" + matName + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        else if (m.shader != sh) m.shader = sh;
        var tex = LoadCnTex(texFile, false);
        if (tex && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend"))   m.SetFloat("_Blend", additive ? 2f : 0f);
        if (m.HasProperty("_ZWrite"))  m.SetFloat("_ZWrite", 0f);
        m.renderQueue = 3000;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        EditorUtility.SetDirty(m);
        return m;
    }
}