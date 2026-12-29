using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections;

public class Order : MonoBehaviour {
    Transform joint,fall;
    float before,height;
    bool fixedMode,seen,correct;
    void Update() { if(!fixedMode) before=joint.localPosition.x; }
    void LateUpdate() { if(!fixedMode) { correct |= joint.localPosition.x>before; seen=true; } }
    void FixedUpdate() {
        if(!fixedMode) return;
        height=fall.position.y;
        before=joint.localPosition.x;
    }
    void OnAnimatorMove() {
        if(!fixedMode || GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime<=0) return;
        correct |= fall.position.y==height;
        seen=true;
    }
    public static IEnumerator Run(Oracle o) {
        const string path="Assets/UA011Order.controller";
        var graph=AnimatorController.CreateAnimatorControllerAtPath(path);
        var clip=new AnimationClip();
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,60,60));
        AssetDatabase.AddObjectToAsset(clip,graph);
        graph.layers[0].stateMachine.AddState("go").motion=clip;
        var fall=new GameObject().AddComponent<Rigidbody>();
        foreach(bool fixedMode in new[]{false,true}) {
            var actor=new GameObject();
            var probe=actor.AddComponent<Order>();
            probe.joint=new GameObject("Joint").transform;
            probe.joint.SetParent(actor.transform,false);
            probe.fall=fall.transform;
            probe.fixedMode=fixedMode;
            var anim=actor.AddComponent<Animator>();
            anim.runtimeAnimatorController=graph;
            anim.updateMode=fixedMode?AnimatorUpdateMode.Fixed:AnimatorUpdateMode.Normal;
            for(int j=0;j<30 && !probe.correct;j++) yield return null;
            o.Write("order"+fixedMode,probe.seen,probe.correct);
            Object.DestroyImmediate(actor);
        }
        Object.DestroyImmediate(fall.gameObject);
        AssetDatabase.DeleteAsset(path);
    }
}
public static class LoopOrder { public static IEnumerator Run(Oracle o) { return Order.Run(o); } }
