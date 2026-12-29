using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Objects {
    public class A : MonoBehaviour {}
    public class B : MonoBehaviour {}
    public static IEnumerator Run(Oracle o) {
        var go = new GameObject("Player");
        go.tag = "Player";
        go.layer = 8;
        var a = go.AddComponent<A>();
        var b = go.AddComponent<B>();
        b.enabled = false;
        o.Write("components",go.GetComponentCount(),a.GetComponentIndex(),go.GetComponent<A>()==a,
            a.gameObject==go,a.transform==go.transform,b.enabled,b.isActiveAndEnabled,go.CompareTag("Player"),go.layer,
            GameObject.Find("Player")==go,go.GetComponentAtIndex(2)==b,go.GetComponentIndex(b));
        Object.DestroyImmediate(a);
        go.AddComponent<A>();
        string error = "";
        try { var t = a.transform; } catch(System.Exception ex) { error=ex.GetType().Name; }
        o.Write("dead",a==null,a!=null,error);
        Object.Destroy(go);
        o.Write("before",go!=null);
        yield return null;
        o.Write("after",go==null,b==null);
        var camera=new GameObject("Camera").AddComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color32(0x31,0x4d,0x79,255);
        var root=GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.transform.position=new Vector3(-1,0,6);
        for(int j=0;j<3;j++){
            var cube=j==0?root:GameObject.CreatePrimitive(PrimitiveType.Cube);
            if(j>0){cube.transform.SetParent(root.transform,false);cube.transform.localPosition=new Vector3(2,j==1?1:-1,j);}
            cube.GetComponent<Renderer>().material=new Material(Shader.Find("Unlit/Color")) { color=j==0?Color.red:j==1?Color.green:Color.blue };
        }
        o.Picture("cubes",camera);
        var batch=new GameObject("Batch");
        var cubeA=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var cubeB=GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeA.transform.SetParent(batch.transform,false);
        cubeB.transform.SetParent(batch.transform,false);
        StaticBatchingUtility.Combine(batch);
        o.Write("batched",cubeA.GetComponent<Renderer>().isPartOfStaticBatch,cubeB.GetComponent<Renderer>().isPartOfStaticBatch);
        Object.DestroyImmediate(batch);
        var r=root.transform;
        var child=r.GetChild(0);
        r.Rotate(new Vector3(0,30,0));
        r.localScale=new Vector3(2,2,2);
        var pt=new Vector3(1,2,3);
        o.Write("space",child.TransformPoint(pt),child.InverseTransformPoint(pt),child.TransformDirection(pt),child.InverseTransformDirection(pt),child.TransformVector(pt),child.InverseTransformVector(pt),child.worldToLocalMatrix,child.right,child.up,child.forward,child.eulerAngles,child.root==r,child.IsChildOf(r));
        child.SetParent(null,true);
        o.Write("detach",child.localPosition,child.localRotation,child.localScale,child.parent==null);
        child.LookAt(child.position+Vector3.right);
        child.Translate(Vector3.forward);
        child.RotateAround(Vector3.zero,Vector3.up,30);
        o.Write("look",child.position,child.rotation);
        o.Write("layers",LayerMask.NameToLayer("UI"),LayerMask.LayerToName(0),LayerMask.GetMask("UI","Default"));
        var scene=SceneManager.CreateScene("Tree");
        SceneManager.SetActiveScene(scene);
        var nodes=new GameObject[50];
        for(int i=0;i<50;i++){
            nodes[i]=new GameObject("tree"+i);
            if(i>0) nodes[i].transform.SetParent(nodes[(i-1)/3].transform,false);
        }
        o.Write("scene",scene.name,scene.IsValid(),scene.isLoaded,scene.rootCount,scene.GetRootGameObjects()[0]==nodes[0],
            SceneManager.GetActiveScene()==scene,SceneManager.GetSceneByName("Tree")==scene,nodes[0].scene==scene);
        var random=new System.Random(3003);
        for(int step=0;step<200;step++){
            int i,op=random.Next(7),v=random.Next(1,9);
            do { i=random.Next(1,50); } while(!nodes[i] || (op==5 && nodes[i].transform.childCount!=0));
            int p=random.Next(i);
            while(!nodes[p]) p=random.Next(i);
            var t=nodes[i].transform;
            o.Write("edit"+step,op,i,v,p);
            switch(op){
                case 0:t.SetParent(nodes[p].transform,false);break;
                case 1:t.localPosition=new Vector3(v,-v,i);break;
                case 2:t.localRotation=new Quaternion(0,0.5f,0,0.8660254f);break;
                case 3:t.localScale=new Vector3(v,1,2);break;
                case 4:t.SetSiblingIndex(v);break;
                case 5:Object.DestroyImmediate(nodes[i]);break;
                case 6:nodes[i].SetActive(v%2==0);break;
            }
            var rows=new ArrayList();
            foreach(var n in nodes){
                if(!n){rows.Add(null);continue;}
                var x=n.transform;
                rows.Add(new object[]{x.position,x.rotation,x.lossyScale,x.GetSiblingIndex(),x.childCount,n.activeSelf,n.activeInHierarchy,x.localToWorldMatrix});
            }
            o.Write("tree"+step,rows);
        }
    }
}
