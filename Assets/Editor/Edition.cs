using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Linq;

public static class Edition {
    static readonly string[] locations = {"Overture","Residence","Causeway","Repository","Ward","Transit"};
    static string PathOf(string s)=>"Assets/Scenes/"+s+".unity";
    [InitializeOnLoadMethod]
    static void UseOverture(){
        EditorApplication.delayCall+=()=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            var start=AssetDatabase.LoadAssetAtPath<SceneAsset>(PathOf("Overture"));
            if(start) EditorSceneManager.playModeStartScene=start;
        };
    }
    [MenuItem("Incubation/Prepare scenes")]
    public static void Prepare() {
        PlayerSettings.productName="Incubation Night";
        PlayerSettings.companyName="WindowRain";
        PlayerSettings.bundleVersion="3.1.0";
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SplashScreen.show=false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        foreach(var key in new[]{"Lit","Unlit"}) {
            string p="Assets/Resources/"+(key=="Unlit"?"Glow":key)+".mat";
            if(!File.Exists(p)) AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/"+key)),p);
        }
        int n=0;
        foreach(var label in locations) {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var obj=new GameObject(label);
            if(n==0) {
                obj.AddComponent<RainGame>();
                var p=PrefabUtility.SaveAsPrefabAsset(obj,"Assets/Resources/Director.prefab");
                Object.DestroyImmediate(obj);
                PrefabUtility.InstantiatePrefab(p);
            } else {
                var layer=obj.AddComponent<RoomLayer>(); layer.zone=(RoomLayer.Zone)(n-1);
            }
            EditorSceneManager.SaveScene(scene,PathOf(label));
            n++;
        }
        EditorBuildSettings.scenes=locations.Select(l=>new EditorBuildSettingsScene(PathOf(l),true)).ToArray();
        EditorSceneManager.OpenScene(PathOf(locations[0]));
        AssetDatabase.SaveAssets();
        Debug.Log("SCENES READY");
    }
    static void EnsureScenes(){
        if(!File.Exists(PathOf("Ward"))){Prepare();return;}
        if(!File.Exists(PathOf("Transit"))){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Transit").AddComponent<RoomLayer>().zone=RoomLayer.Zone.Transit;
            EditorSceneManager.SaveScene(scene,PathOf("Transit"));
            EditorSceneManager.OpenScene(PathOf("Overture"));
        }
        PlayerSettings.bundleVersion="3.1.0";
        EditorBuildSettings.scenes=locations.Select(l=>new EditorBuildSettingsScene(PathOf(l),true)).ToArray();
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Incubation/Windows x64")]
    public static void Windows(){
        EnsureScenes();
        string output=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-papercheck")>=0?
            "Proof/PaperPreview/Incubation":"Build/Incubation";
        // Avoid touching the installation of a playtest that is still open.
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-parallelPlayer")>=0)
            output="Build/Night-3.1/Incubation";
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-musicPlayer")>=0)
            output="Build/Piano/Incubation";
        Directory.CreateDirectory(output);
        var o=new BuildPlayerOptions{ scenes=locations.Select(PathOf).ToArray(),target=BuildTarget.StandaloneWindows64,locationPathName=output+"/Incubation.exe",options=BuildOptions.CompressWithLz4HC };
        var r=BuildPipeline.BuildPlayer(o);
        Debug.Log("WINDOWS "+r.summary.result+" / "+r.summary.totalErrors);
        if(r.summary.result!=BuildResult.Succeeded) throw new System.Exception("Build failed");
        foreach(var f in Directory.GetFiles("Notices","*",SearchOption.AllDirectories)){
            var to=output+"/"+f;
            Directory.CreateDirectory(Path.GetDirectoryName(to)); File.Copy(f,to,true);
        }
    }
    public static void Rehearse(){
        EnsureScenes();
        EditorSceneManager.OpenScene(PathOf("Overture"));
        SessionState.SetBool("IncubationRehearsal",true);
        EditorApplication.isPlaying=true;
    }
}
