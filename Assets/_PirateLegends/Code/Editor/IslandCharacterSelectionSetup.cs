using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.SceneManagement;
using PirateLegends.UI;
using PirateLegends.World;
using PirateLegends.Ships;

public static class IslandCharacterSelectionSetup
{
    const string UI="Assets/_PirateLegends/UI/IslandCharacter/";
    [MenuItem("Tools/Pirate Legends/Agregar selector de personaje a la isla")]
    public static void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ArchipelagoPrototypeBuilder.ScenePath)throw new InvalidOperationException("Open island in Edit mode.");
        if(GameObject.Find("10_Seleccion_de_personaje"))throw new InvalidOperationException("Island selector already installed.");
        string[] prefabs={"Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab","Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab","Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab"};
        foreach(var path in prefabs)if(!AssetDatabase.LoadAssetAtPath<GameObject>(path))throw new InvalidOperationException("Missing playable character: "+path);
        EditorSceneManager.SaveScene(scene,"Assets/_PirateLegends/Scenes/Ocean/_Backups/SCN_Island_BeforeCharacterSelector_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        var authored=GameObject.Find("Player_Fire_Exploracion");var camera=GameObject.Find("Main Camera").GetComponent<Camera>();
        var spawn=new GameObject("Punto_inicio_selector").transform;spawn.SetParent(authored.transform.parent);spawn.SetPositionAndRotation(authored.transform.position,authored.transform.rotation);
        var go=new GameObject("10_Seleccion_de_personaje");var document=go.AddComponent<UIDocument>();
        string settings=UI+"IslandCharacterPanel.asset";
        if(!AssetDatabase.LoadAssetAtPath<PanelSettings>(settings))AssetDatabase.CopyAsset("Assets/_PirateLegends/Settings/CharacterTestPanel.asset",settings);
        document.panelSettings=AssetDatabase.LoadAssetAtPath<PanelSettings>(settings);document.sortingOrder=20;
        document.visualTreeAsset=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UI+"IslandCharacterSelector.uxml");
        var selector=go.AddComponent<TestCharacterSelector>();var s=new SerializedObject(selector);
        s.FindProperty("testCamera").objectReferenceValue=camera;s.FindProperty("spawnPoint").objectReferenceValue=spawn;
        s.FindProperty("islandMode").boolValue=true;s.FindProperty("scenePlayer").objectReferenceValue=authored;
        s.FindProperty("islandWeather").objectReferenceValue=UnityEngine.Object.FindAnyObjectByType<OceanWeather>();
        s.FindProperty("islandShip").objectReferenceValue=UnityEngine.Object.FindAnyObjectByType<PirateShipHelm>();s.FindProperty("islandTerrain").objectReferenceValue=UnityEngine.Object.FindAnyObjectByType<Terrain>();
        var a=s.FindProperty("characters");a.arraySize=4;
        string[] names={"Fuego","Aire","Hielo","Rayo"};
        string[] descriptions={"El pirata de fuego. Explora la bahía y desata su poder ígneo.","El pirata del aire. Recorre la isla y prueba sus dos movimientos especiales.","Frostbound. Impacto glacial, tres lanzas de hielo y arco helado.","Próximamente. Este personaje todavía no está disponible."};
        string[] controls={"WASD · Mover   Shift · Correr   Espacio · Saltar\n1 · Fuego   E · Interactuar con el barco","WASD · Mover   Shift · Correr   Espacio · Saltar\n1/2 · Habilidades de aire   E · Interactuar","WASD · Mover   Shift · Correr   Espacio · Saltar\n1 · Impacto   2 · Lanzas   Mantén y suelta 3 · Arco","Próximamente"};
        var colors=new[]{new Color(1,.40f,.16f),new Color(.35f,.86f,.58f),new Color(.35f,.78f,1),new Color(.76f,.62f,1)};
        for(int i=0;i<4;i++)
        {
            var e=a.GetArrayElementAtIndex(i);e.FindPropertyRelative("displayName").stringValue=names[i];e.FindPropertyRelative("description").stringValue=descriptions[i];e.FindPropertyRelative("controls").stringValue=controls[i];e.FindPropertyRelative("accent").colorValue=colors[i];
            e.FindPropertyRelative("prefab").objectReferenceValue=i<3?AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[i]):null;
        }
        s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(go);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("ISLAND_SELECTOR_READY: Fuego, Aire, Hielo; Rayo unavailable; camera, water, ship and weather rebind to the selected character.");
    }
}
