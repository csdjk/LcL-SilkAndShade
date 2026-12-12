using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Drive the real uGUI buttons. Runs from -executeMethod AtelierViewerSmoke.Run.
[InitializeOnLoad]
public static class AtelierViewerSmoke
{
    const string Key="Silk.Atelier.Check";
    static int stage;
    static float checkAfter;
    static string error;
    static double deadline;
    static readonly string[] Tabs={"","丝袜","光照","环境","内裤","内裤"};
    static readonly string[] Pages={"","Styles","Lighting","Ambience","Briefs panel",""};

    static AtelierViewerSmoke()
    {
        if(SessionState.GetBool(Key,false))Listen();
    }

    public static void Run()
    {
        SessionState.SetBool(Key+".previous",EditorSettings.enterPlayModeOptionsEnabled);
        EditorSettings.enterPlayModeOptionsEnabled=false;
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Key,true);
        Listen();
        EditorApplication.EnterPlaymode();
    }
    static void Listen()
    {
        deadline=EditorApplication.timeSinceStartup+160;
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        Application.logMessageReceived-=Observe;
        Application.logMessageReceived+=Observe;
    }
    static void Observe(string message,string trace,LogType type)
    {
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)error=message+" "+trace;
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Stage "+stage);
            if(!EditorApplication.isPlaying||Time.frameCount<12||Time.unscaledTime<checkAfter)return;
            if(error!=null)throw new Exception(error);
            var canvas=GameObject.Find("WardrobeCanvas").GetComponent<Canvas>();
            var root=canvas.transform.Find("Wardrobe");
            var view=UnityEngine.Object.FindObjectOfType<CameraController>().GetComponent<Camera>();
            if(stage%2==0)
            {
                string tab=Tabs[stage/2];
                if(tab!="")root.Find("Navigation/"+tab).GetComponent<Button>().onClick.Invoke();
                checkAfter=Time.unscaledTime+.50f;
                stage++;
                return;
            }
            string page=Pages[stage/2];
            foreach(var id in Pages)
                if(id!=""&&root.Find(id).gameObject.activeSelf!=(id==page))throw new Exception("Wrong state "+id);
            foreach(var label in root.GetComponentsInChildren<Text>())
                foreach(char ch in label.text)
                    if(!char.IsWhiteSpace(ch)&&!label.font.HasCharacter(ch))throw new Exception("Missing character "+ch+" in "+label.text);
            if(page=="Styles")
            {
                root.Find("Styles/过膝").GetComponent<Button>().onClick.Invoke();
                var scroll=root.Find("Styles/Styles viewport").GetComponent<ScrollRect>();
                int count=0;
                foreach(Transform child in scroll.content)if(child.gameObject.activeSelf)count++;
                if(count!=6)throw new Exception("Unexpected filter count "+count);
                root.Find("Styles/全部").GetComponent<Button>().onClick.Invoke();
            }
            Debug.Log("ATELIER "+stage+" "+page+" "+Screen.width+"x"+Screen.height);
            Capture(view,canvas,stage);
            stage++;
            if(stage==Tabs.Length*2)
            {
                Debug.Log("ATELIER ALL PASS");
                Finish(0);
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    static void Capture(Camera view,Canvas canvas,int index)
    {
        var active=RenderTexture.active;
        var previous=view.targetTexture;
        var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        var result=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try
        {
            view.targetTexture=rt;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=view;
            canvas.planeDistance=view.nearClipPlane+.02f;
            Canvas.ForceUpdateCanvases();
            view.Render();
            RenderTexture.active=rt;
            result.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            result.Apply();
            File.WriteAllBytes("Logs/atelier-panel-"+index+".png",result.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera=null;
            view.targetTexture=previous;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(result);
        }
    }
    static void Finish(int code)
    {
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Application.logMessageReceived-=Observe;
        EditorSettings.enterPlayModeOptionsEnabled=SessionState.GetBool(Key+".previous",true);
        EditorApplication.Exit(code);
    }
}
