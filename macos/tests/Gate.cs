using System;
using System.IO;
using BepInEx;
using BepInEx.Unity.Mono;
using UnityEngine;
using UnityEngine.SceneManagement;

// Private launch probe. Only acts in the disposable test environment.
[BepInPlugin("local.lilysworld.cn.macgate","Lily Mac gate","0.1.0")]
public sealed class MacGate : BaseUnityPlugin
{
    static string output;
    static void Record(string line)
    {
        File.AppendAllText(Path.Combine(output,"gate.txt"),line+"\n");
    }
    void Awake()
    {
        output = Environment.GetEnvironmentVariable("LILY_TEST_OUTPUT");
        if (string.IsNullOrEmpty(output) || !Directory.Exists(output)) return;
        Application.runInBackground=true;
        Application.targetFrameRate=45;
        Logger.LogInfo("LILY_GATE loaded");
        Record("Gate loaded "+Application.version+" "+Application.unityVersion+" "+SystemInfo.processorType);
        Record("data="+Application.dataPath);
        Record("root="+Paths.GameRootPath);
        Record("saves="+Application.persistentDataPath);
        SceneManager.sceneLoaded+=OnLoad;
    }
    static void OnLoad(Scene s,LoadSceneMode m)
    {
        Record("SCENE "+s.buildIndex+" "+s.name);
        if(s.buildIndex!=1 && s.buildIndex!=5)return;
        var go=new GameObject("Lily menu exit probe");
        DontDestroyOnLoad(go);
        go.AddComponent<MenuExit>();
    }
    public sealed class MenuExit : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(4);
            Record("MENU "+SceneManager.GetActiveScene().name+" screen="+Screen.width+"x"+Screen.height);
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"gate.png"));
            yield return new WaitForSecondsRealtime(2);
            Record("QUIT");
            Application.Quit();
        }
    }
}
