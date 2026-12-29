using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections;
using System.Linq;

public static class RigPictures {
    public static IEnumerator Run(Oracle o) {
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=new Color32(49,77,121,255);
        c.allowHDR=c.allowMSAA=c.enabled=false;
        c.farClipPlane=32;
        c.orthographic=true;
        c.orthographicSize=2;
        var color=new Material(Shader.Find("Unlit/Color")) {color=new Color(1,1,0)};
        var root=new GameObject("Body");
        root.transform.position=Vector3.forward*4;
        var arm=new GameObject("Arm").transform;
        arm.SetParent(root.transform,false);
        var skin=root.AddComponent<SkinnedMeshRenderer>();
        var mesh=new Mesh();
        mesh.vertices=new[]{new Vector3(-.65f,-1),new Vector3(.65f,-1),new Vector3(-.65f,0),new Vector3(.65f,0),new Vector3(-.65f,1),new Vector3(.65f,1)};
        mesh.triangles=new[]{0,2,1,1,2,3,2,4,3,3,4,5};
        mesh.RecalculateNormals();
        mesh.bindposes=new[]{Matrix4x4.identity,Matrix4x4.identity};
        mesh.boneWeights=Enumerable.Range(0,6).Select(i=>new BoneWeight{boneIndex0=i>=4?1:0,weight0=1}).ToArray();
        var delta=new Vector3[6];
        delta[4]=Vector3.left; delta[5]=Vector3.right;
        mesh.AddBlendShapeFrame("Wide",100,delta,null,null);
        skin.sharedMesh=mesh;
        skin.bones=new[]{root.transform,arm};
        skin.rootBone=root.transform;
        skin.sharedMaterial=color;
        skin.updateWhenOffscreen=true;
        arm.localPosition=Vector3.right*.6f;
        o.Picture("rig0",c);
        skin.SetBlendShapeWeight(0,65);
        yield return null;
        o.Picture("rig1",c);
        skin.SetBlendShapeWeight(0,0);
        var animation=root.AddComponent<Animation>();
        foreach(int n in new[]{-1,1}) {
            var clip=new AnimationClip{legacy=true};
            clip.SetCurve("Arm",typeof(Transform),"localPosition.x",AnimationCurve.Linear(0,0,1,n));
            animation.AddClip(clip,"clip"+n);
            var state=animation["clip"+n];
            state.enabled=true;
            state.time=.8f;
            state.speed=0;
            state.weight=n<0?.75f:.25f;
        }
        animation.Sample();
        yield return null;
        o.Picture("rig5",c);
        animation.Stop();
        arm.localPosition=Vector3.zero;
        var wall=GameObject.CreatePrimitive(PrimitiveType.Quad);
        wall.transform.position=Vector3.forward*6;
        wall.transform.localScale=Vector3.one*4;
        var paint=new Material(Shader.Find("Standard")){color=new Color(.8f,.6f,.4f)};
        paint.SetFloat("_Glossiness",0);
        wall.GetComponent<Renderer>().sharedMaterial=paint;
        skin.sharedMaterial=paint;
        var block=new MaterialPropertyBlock();
        block.SetColor("_Color",new Color(.3f,.65f,.9f));
        skin.SetPropertyBlock(block);
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowDistance=20;
        QualitySettings.shadowCascades=0;
        RenderSettings.reflectionIntensity=0;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=Color.black;
        var lamp=new GameObject().AddComponent<Light>();
        lamp.type=LightType.Directional;
        lamp.transform.rotation=Quaternion.Euler(0,30,0);
        lamp.intensity=.7f;
        lamp.shadows=LightShadows.Hard;
        var turn=arm.gameObject.AddComponent<Turn>();
        yield return null;
        yield return null;
        o.Picture("rig6",c);
        Object.DestroyImmediate(wall);
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(lamp.gameObject);
        const string file="Assets/Cases/mannequin.fbx";
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(file));
        var walk=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().First(x=>!x.name.StartsWith("__preview"));
        model.transform.position=new Vector3(0,-.9f,5);
        foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>()) {
            renderer.sharedMaterials=Enumerable.Repeat(color,renderer.sharedMaterials.Length).ToArray();
            renderer.updateWhenOffscreen=true;
        }
        for(int i=0;i<3;i++) {
            walk.SampleAnimation(model,i/3f);
            yield return null;
            o.Picture("rig"+(i+2),c);
        }
        Object.DestroyImmediate(model);
        Object.DestroyImmediate(c.gameObject);
    }
}
