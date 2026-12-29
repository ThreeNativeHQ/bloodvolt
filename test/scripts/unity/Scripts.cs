using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Pool;
using UnityEngine.Assertions;
using UnityEngine.LowLevel;
using UnityEngine.SceneManagement;
public static class Scripts {
    static List<int> log = new();
    static int frame, next, last;
    static Probe[] all = new Probe[14];
    public class Probe : MonoBehaviour {
        int id;
        void Mark(int op) { log.Add(frame*10000+id*100+op); }
        void Awake(){ id=next++; all[id]=this; Mark(1); }
        void OnEnable()=>Mark(2);
        void Start()=>Mark(3);
        void Update(){
            if(id==0) frame++;
            Mark(4);
            if(id!=0)return;
            if(frame==4) all[3].enabled=false;
            if(frame==6) all[3].enabled=true;
            if(frame==9) new GameObject().AddComponent<Probe>();
            if(frame==12) Instantiate(all[1].gameObject);
            if(frame==15) all[5].transform.SetParent(transform);
            if(frame==20) Destroy(all[12].gameObject);
            if(frame==25) all[5].gameObject.SetActive(false);
            if(frame==30) all[5].gameObject.SetActive(true);
            if(frame==40) Destroy(all[3]);
            if(frame==120) enabled=false;
        }
        void LateUpdate(){ Mark(5); if(frame==120) last=log.Count; }
        void OnDisable()=>Mark(6);
        void OnDestroy()=>Mark(7);
    }
    public class Timer : MonoBehaviour {
        int start;
        void Mark(int op)=>log.Add((Time.frameCount-start)*100+op);
        void Start(){}
        public void Persist(){ Mark(22); }
        void Bell()=>Mark(8);
        void Tick()=>Mark(9);
        IEnumerator Child(){Mark(6); yield return null; Mark(7);}
        IEnumerator Steps(){
            Mark(1); yield return null; Mark(2);
            yield return new WaitUntil(()=>Time.frameCount-start>=3); Mark(3);
            yield return new WaitWhile(()=>Time.frameCount-start<5); Mark(4);
            yield return new WaitForSeconds(.053f); Mark(5);
            yield return StartCoroutine(Child()); Mark(10);
            yield return new WaitForFixedUpdate(); Mark(11);
        }
        public void StartChild()=>StartCoroutine(Child());
        public void Begin(){
            start=Time.frameCount;
            Invoke("Bell",.075f); InvokeRepeating("Tick",.05f,.1f);
            StartCoroutine(Steps());
            StopCoroutine(StartCoroutine(Child()));
        }
    }
    public class Box { public int value; }
    public class Asset:ScriptableObject {}
    public static IEnumerator Run(Oracle o){
        for(int i=0;i<12;i++) new GameObject().AddComponent<Probe>();
        while(frame<120)yield return null;
        yield return null;
        o.Write("life",log.GetRange(0,last).ToArray());
        foreach(var p in all) if(p) Object.DestroyImmediate(p.gameObject);
        Time.fixedDeltaTime=1f/120;
        foreach(var scale in new[]{0f,.5f,2f}){
            Time.timeScale=scale;
            yield return null;
            log.Clear();
            var t=new GameObject().AddComponent<Timer>();
            float origin=Time.time, fixedOrigin=Time.fixedTime;
            double start=Time.timeAsDouble, fixedStart=Time.fixedTimeAsDouble;
            int frameStart=Time.frameCount;
            t.Begin();
            for(int i=0;i<25;i++)yield return null;
            o.Write("timer"+(int)(scale*10),log.ToArray());
            o.Write("clock"+(int)(scale*10),Time.timeScale,Time.deltaTime,Time.captureDeltaTime,Time.captureFramerate,Time.fixedDeltaTime,Time.maximumDeltaTime,Time.maximumParticleDeltaTime,Time.inFixedTimeStep,t.didAwake,t.IsInvoking(),t.IsInvoking("Bell"));
            o.Write("elapsed"+(int)(scale*10),Time.frameCount-frameStart,Time.time-origin,Time.timeAsDouble-start,
                Time.fixedTime-fixedOrigin,Time.fixedTimeAsDouble-fixedStart,t.didStart,t.useGUILayout,t.runInEditMode);
            t.CancelInvoke(); t.StopAllCoroutines(); o.Write("cancel"+(int)(scale*10),t.IsInvoking());
            t.StartChild();
            t.StopAllCoroutines();
            int length=log.Count;
            yield return null;
            o.Write("stop"+(int)(scale*10),log.Count==length);
            Object.DestroyImmediate(t.gameObject);
        }
        Time.timeScale=1;
        yield return null;
        float real=Time.realtimeSinceStartup, raw=Time.unscaledTime,level=Time.timeSinceLevelLoad;
        double real64=Time.realtimeSinceStartupAsDouble,raw64=Time.unscaledTimeAsDouble, level64=Time.timeSinceLevelLoadAsDouble;
        float unscaledFixed=Time.fixedUnscaledTime;
        double unscaledFixed64=Time.fixedUnscaledTimeAsDouble;
        for(int i=0;i<5;i++)yield return null;
        o.Write("clocks",Time.timeSinceLevelLoad-level,Time.timeSinceLevelLoadAsDouble-level64,
          Time.realtimeSinceStartup>real,Time.realtimeSinceStartupAsDouble>real64,
          Time.unscaledTime>raw,Time.unscaledTimeAsDouble>raw64,Time.unscaledDeltaTime>0,
          Time.fixedUnscaledTime>unscaledFixed,Time.fixedUnscaledTimeAsDouble>unscaledFixed64,Time.fixedUnscaledDeltaTime>0);
        var ex=new AssertionException("assertion","detail");
        o.Write("exception",ex.Message);
        var e=new UnityEvent(); int n=0;
        void Add()=>n++;
        e.AddListener(Add);e.Invoke();e.RemoveListener(Add);e.Invoke();
        e.AddListener(Add);e.RemoveAllListeners();e.Invoke();
#if UNITY_EDITOR
        var listener=new GameObject().AddComponent<Timer>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(e,listener.Persist);
        o.Write("listener",e.GetPersistentEventCount(),e.GetPersistentTarget(0)==listener,e.GetPersistentMethodName(0),(int)e.GetPersistentListenerState(0));
        e.SetPersistentListenerState(0,UnityEventCallState.Off);
        o.Write("off",(int)e.GetPersistentListenerState(0));
        Object.DestroyImmediate(listener.gameObject);
#endif
        var pool=new ObjectPool<Asset>(()=>ScriptableObject.CreateInstance<Asset>());
        var a=pool.Get();pool.Release(a);var b=pool.Get();pool.Release(b);
        o.Write("misc",n,e.GetPersistentEventCount(),a==b,pool.CountActive,pool.CountAll,pool.CountInactive);
        pool.Clear(); pool.Dispose();
        o.Write("clear",pool.CountAll);
        var linked=new LinkedPool<Asset>(()=>ScriptableObject.CreateInstance<Asset>());
        IObjectPool<Asset> api=linked;
        var first=api.Get();api.Release(first);var second=linked.Get();linked.Release(second);
        o.Write("linked",first==second,api.CountInactive,linked.CountInactive);
        api.Clear();var item=linked.Get();linked.Release(item);linked.Dispose();
        o.Write("disposed",item!=first,linked.CountInactive);
        var unused=pool.Get();pool.Release(unused);pool.Dispose();o.Write("disposedPool",pool.CountInactive);
        var leased=pool.Get();
        using(var handle=new PooledObject<Asset>(leased,pool)) { o.Write("borrowed",pool.CountActive); }
        o.Write("returned",pool.Get()==leased);
        var box=GenericPool<Box>.Get(); box.value=42; GenericPool<Box>.Release(box);
        var other=UnsafeGenericPool<Box>.Get(); other.value=17; UnsafeGenericPool<Box>.Release(other);
        var collection=CollectionPool<List<int>,int>.Get();
        collection.Add(7);CollectionPool<List<int>,int>.Release(collection);
        o.Write("pools",GenericPool<Box>.Get().value,UnsafeGenericPool<Box>.Get().value,CollectionPool<List<int>,int>.Get().Count);
        var messages=new List<string>();
        void Capture(string msg,string trace,LogType type)=>messages.Add(type+" "+msg);
        Application.logMessageReceived+=Capture;
        Debug.Log("one");Debug.LogWarning("two");Debug.LogError("three");Debug.LogAssertion("four");
        MonoBehaviour.print("five");
        Debug.Assert(false,"six");
        var logger=new Logger(Debug.unityLogger.logHandler);
        logger.Log(LogType.Log,"seven");logger.LogWarning("tag","eight");logger.LogError("tag","nine");
        logger.filterLogType=LogType.Warning;
        o.Write("filter",logger.logEnabled,(int)logger.filterLogType,logger.IsLogTypeAllowed(LogType.Log),logger.IsLogTypeAllowed(LogType.Error),logger.IsLogTypeAllowed(LogType.Exception));
        logger.logEnabled=false;logger.LogError("ignored","too");
        ILogger ilog=logger;ilog.logEnabled=true;
        ilog.filterLogType=LogType.Log;
        ilog.Log(LogType.Log,"ten");ilog.LogWarning("tag","eleven");ilog.LogError("tag","twelve");
        Debug.LogFormat("number {0}",13);Debug.LogWarningFormat("number {0}",14);Debug.LogErrorFormat("number {0}",15);
        Debug.LogAssertionFormat("number {0}",16);Debug.AssertFormat(false,"number {0}",17);
        ilog.LogFormat(LogType.Log,"number {0}",18);
        o.Write("ilog",ilog.logEnabled,(int)ilog.filterLogType,ilog.IsLogTypeAllowed(LogType.Log),ilog.logHandler==Debug.unityLogger.logHandler);
        ilog.logHandler.LogFormat(LogType.Log,null,"via {0}",19);
        Application.logMessageReceived-=Capture;
        o.Write("messages",messages.ToArray());
        bool Pass(System.Action action){
            try{ action();return true; } catch(AssertionException){return false;}
        }
        o.Write("assert",Pass(()=>Assert.IsTrue(true)),Pass(()=>Assert.IsFalse(false)),Pass(()=>Assert.AreEqual(2,2)),Pass(()=>Assert.AreNotEqual(1,2)),
            Pass(()=>Assert.IsNull((Object)null)),Pass(()=>Assert.IsNotNull(a)),Pass(()=>Assert.AreApproximatelyEqual(1,1.000001f)),Pass(()=>Assert.AreNotApproximatelyEqual(1,1.1f)));
        var cmp=new UnityEngine.Assertions.Comparers.FloatComparer(.01f);
        o.Write("compare",cmp.Equals(1,1.005f),cmp.Equals(1,1.02f),UnityEngine.Assertions.Comparers.FloatComparer.AreEqual(1,1.01f,.02f),
          UnityEngine.Assertions.Comparers.FloatComparer.AreEqualRelative(10,10.06f,.01f),UnityEngine.Assertions.Comparers.FloatComparer.kEpsilon);
        var wait=new WaitForSecondsRealtime(10);
        wait.Reset();
        var until=new WaitUntil(()=>false);
        var wh=new WaitWhile(()=>true);
        o.Write("wait",wait.waitTime,wait.keepWaiting,until.keepWaiting,wh.keepWaiting,until.MoveNext(),until.Current==null);
        until.Reset();
        o.Write("reset",until.MoveNext(),new YieldInstruction()!=null,new WaitForEndOfFrame()!=null);
        o.Write("defaultCmp",UnityEngine.Assertions.Comparers.FloatComparer.s_ComparerWithDefaultTolerance.Equals(1f,1.000001f));
        var list=new List<int>{3,1};
        list.Insert(1,2);list.Sort();
        o.Write("list",list.Count,list.IndexOf(2),list.Contains(3),list.Remove(1),list[0]);
        list.RemoveAt(0);list.Clear();o.Write("empty",list.Count);
        var loop=PlayerLoop.GetDefaultPlayerLoop();
        var names=System.Array.ConvertAll(loop.subSystemList,x=>x.type.Name);
        o.Write("loop",names);
        int updates=0;
        var custom=new PlayerLoopSystem { type=typeof(Scripts),updateDelegate=()=>updates++ };
        var current=PlayerLoop.GetCurrentPlayerLoop();
        var copy=current;
        System.Array.Resize(ref copy.subSystemList,copy.subSystemList.Length+1);
        copy.subSystemList[copy.subSystemList.Length-1]=custom;
        PlayerLoop.SetPlayerLoop(copy);
        yield return null;
        yield return null;
        var added=PlayerLoop.GetCurrentPlayerLoop().subSystemList;
        o.Write("custom",updates,added[added.Length-1].type==typeof(Scripts),added[added.Length-1].updateDelegate!=null);
        PlayerLoop.SetPlayerLoop(current);
        var scene=SceneManager.CreateScene("Temp");
        AsyncOperation op=SceneManager.UnloadSceneAsync(scene);
        int completed=0;
        op.completed+=done=>completed++;
        op.priority=2;
        o.Write("pending",op.isDone,op.progress,op.priority,op.allowSceneActivation);
        yield return op;
        o.Write("done",op.isDone,op.progress,completed);
        yield return null; o.Write("complete",completed);
        Debug.developerConsoleVisible=false;
        Debug.ClearDeveloperConsole();
        o.Write("startup",Debug.RetrieveStartupLogs().Length,Debug.RetrieveStartupLogs().Length);
        o.Write("console",Debug.developerConsoleEnabled,Debug.developerConsoleVisible);
        o.Write("frame",Time.renderedFrameCount>=0,Time.smoothDeltaTime>0,Time.captureDeltaTimeRational.Count,Time.timeAsRational.Count>0);
        foreach(var type in new[]{typeof(PersistentListenerMode),typeof(UnityEventCallState),typeof(LogOption),typeof(LogType),typeof(StackTraceLogType),typeof(WaitTimeoutMode)})
            o.Write(type.Name,System.Enum.GetNames(type));
    }
}
