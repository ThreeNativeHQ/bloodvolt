using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Queries {
    public class Link : MonoBehaviour {
        public GameObject target;
        public int hits;
        void Ping(int n){hits+=n;}
    }
    public static IEnumerator Run(Oracle o) {
        var a=new GameObject("Parent");
        var x=a.AddComponent<Link>();
        var b=new GameObject("Child");
        b.transform.SetParent(a.transform,false);
        var y=b.AddComponent<Link>();
        x.target=b;
        y.target=a;
        a.tag="Player";
        b.layer=5;
        var clone=Object.Instantiate(a);
        var link=clone.GetComponent<Link>();
        o.Write("clone",clone.name,link.target==clone.transform.GetChild(0).gameObject,link.target.GetComponent<Link>().target==clone,
          link.target.layer,clone.tag,clone.gameObject==clone,clone.isStatic,clone.IsDestroying(),clone.GetEntityId()!=a.GetEntityId(),
          GameObject.GetScene(clone.GetEntityId())==clone.scene,clone.transformHandle.Equals(clone.transform.transformHandle));
        Object.DestroyImmediate(clone);
        o.Write("find",GameObject.Find("Parent/Child")==b,a.transform.Find("Child")==b.transform,GameObject.FindWithTag("Player")==a,
          GameObject.FindGameObjectWithTag("Player")==a,GameObject.FindGameObjectsWithTag("Player").Length,
          x.tag,x.CompareTag("Player"),x.GetComponent<Link>()==x,x.GetComponents<Link>().Length,a.GetComponents<Link>().Length,
          a.TryGetComponent<Link>(out var first)&&first==x,x.TryGetComponent<Link>(out var other)&&other==x,
          Object.FindObjectsByType<Link>().Length,Object.FindAnyObjectByType<Link>()!=null);
        b.SetActive(false);
        o.Write("query",a.GetComponentInChildren<Link>()==x,x.GetComponentInChildren<Link>()==x,
          b.GetComponentInParent<Link>()==y,y.GetComponentInParent<Link>()==y,
          a.GetComponentsInChildren<Link>().Length,x.GetComponentsInChildren<Link>(true).Length,
          b.GetComponentsInParent<Link>().Length,y.GetComponentsInParent<Link>(true).Length,
          Object.FindObjectsByType<Link>(FindObjectsInactive.Include).Length);
        b.SetActive(true);
        a.SendMessage("Ping",1);
        x.SendMessage("Ping",2);
        b.SendMessageUpwards("Ping",4);
        y.SendMessageUpwards("Ping",8);
        a.BroadcastMessage("Ping",16);
        x.BroadcastMessage("Ping",32);
        a.SendMessage("Absent",SendMessageOptions.DontRequireReceiver);
        o.Write("message",x.hits,y.hits);
        var t=a.transform;
        var u=b.transform;
        var v=new GameObject("Other").transform;
        v.SetParent(t,false);
        v.SetAsFirstSibling();
        o.Write("first",t.GetChild(0)==v,t.hierarchyCount,t.hierarchyCapacity);
        v.SetAsLastSibling();
        var iterator=t.GetEnumerator();
        o.Write("last",iterator.MoveNext() && (Transform)iterator.Current==u);
        u.hasChanged=false;
        u.SetLocalPositionAndRotation(new Vector3(3,2,1),Quaternion.identity);
        u.GetLocalPositionAndRotation(out var pos,out var rot);
        o.Write("local",pos,rot,u.hasChanged,u.localEulerAngles);
        u.SetPositionAndRotation(new Vector3(4,5,6),Quaternion.Euler(0,90,0));
        u.GetPositionAndRotation(out pos,out rot);
        o.Write("world",pos,rot);
        var pts=new[]{Vector3.one,Vector3.right};
        u.TransformPoints(pts);o.Write("points",pts);
        u.InverseTransformPoints(pts);o.Write("invpoints",pts);
        u.TransformDirections(pts);o.Write("dirs",pts);
        u.InverseTransformDirections(pts);o.Write("invdirs",pts);
        u.TransformVectors(pts);o.Write("vectors",pts);
        u.InverseTransformVectors(pts);o.Write("invvectors",pts);
        t.DetachChildren();
        o.Write("detached",t.childCount,u.parent==null);
        var mask=(LayerMask)33;
        o.Write("mask",mask.value,(int)mask,LayerMask.NameToLayer("Absent"));
        var old=a.scene;
        var count=SceneManager.sceneCount;
        var create=new CreateSceneParameters(LocalPhysicsMode.None);
        var load=new LoadSceneParameters(LoadSceneMode.Additive,LocalPhysicsMode.Physics3D);
        var s=SceneManager.CreateScene("Second",create);
        SceneManager.MoveGameObjectToScene(a,s);
        var handle=s.handle;
        var copy=SceneHandle.FromRawData(handle.GetRawData());
        o.Write("settings",(int)create.localPhysicsMode,(int)load.loadSceneMode,(int)load.localPhysicsMode,s.path,s.buildIndex,s.isDirty,s.isSubScene);
        o.Write("scenes",s!=old,a.scene==s,SceneManager.sceneCount-count,SceneManager.loadedSceneCount-count,
           SceneManager.GetSceneAt(count)==s,handle.Equals(copy),handle==copy,handle!=SceneHandle.None,SceneHandle.None.GetRawData());
        SceneManager.MergeScenes(s,old);
        o.Write("merged",a.scene==old,s.IsValid());
        Object.DontDestroyOnLoad(a);
        o.Write("persist",a.scene.name);
        yield return null;
    }
}
