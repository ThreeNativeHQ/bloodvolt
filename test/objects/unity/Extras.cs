using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Collections;
using Object=UnityEngine.Object;
public static class Extras {
    static object Try(Func<object> action){try{return action();}catch(Exception ex){return ex.GetType().Name;}}
    static bool Empty<T>(T value) => value.Equals(default(T));
    static int[] Codes<T>() => Enum.GetValues(typeof(T)).Cast<object>().Select(Convert.ToInt32).ToArray();
    public static IEnumerator Run(Oracle o){
        o.Write("enums",Codes<FindObjectsInactive>(),Codes<HideFlags>(),Codes<PrimitiveType>(),Codes<LoadSceneMode>(),Codes<LocalPhysicsMode>(),Codes<UnloadSceneOptions>(),Codes<SendMessageOptions>(),Codes<Space>());
        o.Write("enumNames",Enum.GetNames(typeof(FindObjectsInactive)),Enum.GetNames(typeof(HideFlags)),Enum.GetNames(typeof(PrimitiveType)),Enum.GetNames(typeof(LoadSceneMode)),Enum.GetNames(typeof(LocalPhysicsMode)),Enum.GetNames(typeof(UnloadSceneOptions)),Enum.GetNames(typeof(SendMessageOptions)),Enum.GetNames(typeof(Space)));
        var plain=new Object();
        o.Write("plain",plain==null,(bool)plain);
        o.Write("missingLoad",Try(()=>{SceneManager.LoadScene("MissingScene");return true;}),Try(()=>SceneManager.LoadSceneAsync("MissingScene")==null));
        var g=new GameObject("batch");
        g.hideFlags=HideFlags.HideInHierarchy;
        o.Write("flags",(int)g.hideFlags,(bool)g,g.sceneCullingMask.ToString());
        var s=SceneManager.GetActiveScene();
        o.Write("lookup",SceneManager.sceneCountInBuildSettings,Try(()=>SceneManager.GetSceneByBuildIndex(222).IsValid()),
            SceneManager.GetSceneByPath("Assets/Missing.unity").IsValid(),SceneUtility.GetBuildIndexByScenePath("Assets/Missing.unity"),
            Try(()=>SceneUtility.GetScenePathByBuildIndex(222)),SceneManagerAPI.overrideAPI==null,
            SceneHandle.FromRawData(1234).ToString(),SceneHandle.FromRawData(1234).ToString("X"));
        int changes=0,loads=0,unloads=0;
        void Change(Scene a,Scene b){changes++;}
        void Load(Scene scene,LoadSceneMode mode){loads++;}
        void Unload(Scene scene){unloads++;}
        SceneManager.activeSceneChanged+=Change;
        SceneManager.sceneLoaded+=Load;
        SceneManager.sceneUnloaded+=Unload;
        var temp=SceneManager.CreateScene("Temp");
        o.Write("loadable",Empty(temp.loadableSceneId),Try(()=>SceneManager.GetSceneByLoadableSceneId(temp.loadableSceneId).IsValid()));
        SceneManager.SetActiveScene(temp);
        SceneManager.SetActiveScene(s);
        using(var ids=new NativeArray<EntityId>(2,Allocator.Temp))
        using(var transforms=new NativeArray<EntityId>(2,Allocator.Temp)){
            GameObject.InstantiateGameObjects(g.GetEntityId(),2,ids,transforms,s);
            GameObject.SetGameObjectsActive(ids,false);
            SceneManager.MoveGameObjectsToScene(ids,temp);
            o.Write("batch",temp.rootCount,temp.GetRootGameObjects()[0].activeSelf,GameObject.GetScene(ids[1])==temp,ids[0]!=ids[1],transforms[0]!=transforms[1]);
        }
        yield return SceneManager.UnloadSceneAsync(temp);
        o.Write("events",changes,loads,unloads,temp.IsValid());
        SceneManager.activeSceneChanged-=Change;
        SceneManager.sceneLoaded-=Load;
        SceneManager.sceneUnloaded-=Unload;
        var operation=Object.InstantiateAsync(g,2);
        yield return operation;
        o.Write("async",operation.isDone,operation.Result.Length,operation.Result[0].name,operation.Result[0]!=g);
    }
}
