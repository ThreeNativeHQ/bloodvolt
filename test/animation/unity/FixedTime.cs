using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

// PRD-031 AC-5: when PlayInFixedTime applies its time. Each row: Run, Idle, normalizedTime,
// joint x, IsInTransition, next is Run, next normalizedTime.
public static class FixedTime {
    public static IEnumerator Run(Oracle o) {
        const string path="Assets/UA031.controller";
        var ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm=ctrl.layers[0].stateMachine;
        var idleClip=new AnimationClip {name="Idle"};
        AnimationUtility.SetEditorCurve(idleClip,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,100,1,100));
        AssetDatabase.AddObjectToAsset(idleClip,ctrl);
        var runClip=new AnimationClip {name="Run"};
        AnimationUtility.SetEditorCurve(runClip,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,1));
        AssetDatabase.AddObjectToAsset(runClip,ctrl);
        var idle=sm.AddState("Idle"); idle.motion=idleClip;
        var run=sm.AddState("Run"); run.motion=runClip;
        sm.defaultState=idle;
        // PRD-031 review 1: a second layer, a state of its own in each layer.
        var walkClip=new AnimationClip {name="Walk"};
        AnimationUtility.SetEditorCurve(walkClip,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,1));
        AssetDatabase.AddObjectToAsset(walkClip,ctrl);
        var restClip=new AnimationClip {name="Rest"};
        AnimationUtility.SetEditorCurve(restClip,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,100,1,100));
        AssetDatabase.AddObjectToAsset(restClip,ctrl);
        var waveClip=new AnimationClip {name="Wave"};
        AnimationUtility.SetEditorCurve(waveClip,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,1));
        AssetDatabase.AddObjectToAsset(waveClip,ctrl);
        var walk=sm.AddState("Walk"); walk.motion=walkClip;
        ctrl.AddLayer("Arm");
        var arm=ctrl.layers[1].stateMachine;
        var rest=arm.AddState("Rest"); rest.motion=restClip;
        var wave=arm.AddState("Wave"); wave.motion=waveClip;
        arm.defaultState=rest;
        AssetDatabase.SaveAssets();
        var actor=new GameObject("Actor");
        var joint=new GameObject("Joint").transform;
        joint.SetParent(actor.transform);
        var anim=actor.AddComponent<Animator>();
        anim.runtimeAnimatorController=ctrl;
        anim.Update(0);
        int runHash=Animator.StringToHash("Run"), idleHash=Animator.StringToHash("Idle");
        void Read(string key) {
            var si=anim.GetCurrentAnimatorStateInfo(0);
            var next=anim.GetNextAnimatorStateInfo(0);
            o.Write(key,si.shortNameHash==runHash,si.shortNameHash==idleHash,si.normalizedTime,joint.localPosition.x,anim.IsInTransition(0),next.shortNameHash==runHash,next.normalizedTime);
        }
        void Reset() { anim.speed=1; anim.Play("Idle",0,0); anim.Play("Rest",1,0); anim.Update(0); }
        Read("ftStart");
        anim.PlayInFixedTime("Run",0,.45f);
        Read("ftCall");
        anim.Update(0);
        Read("ftZero");
        Reset();
        anim.PlayInFixedTime("Run",0,.45f);
        anim.Update(1f/60);
        Read("ftStep");
        Reset();
        anim.speed=.5f;
        anim.PlayInFixedTime("Run",0,.45f);
        anim.Update(1f/60);
        Read("ftHalfStep");
        Reset();
        anim.speed=2f;
        anim.PlayInFixedTime("Run",0,.45f);
        anim.Update(1f/60);
        Read("ftDoubleStep");
        Reset();
        anim.speed=0;
        anim.PlayInFixedTime("Run",0,.45f);
        Read("ftStopCall");
        anim.Update(0);
        Read("ftStopZero");
        Reset();
        anim.speed=0;
        anim.PlayInFixedTime("Run",0,.45f);
        anim.Update(1f/60);
        Read("ftStopStep");
        anim.Update(1f/60);
        Read("ftStopStep2");
        Reset();
        anim.PlayInFixedTime("Run",0,.45f);
        anim.Update(0);
        anim.Update(1f/60);
        Read("ftZeroThenStep");
        Reset();
        anim.PlayInFixedTime("Run",0,2.5f);
        anim.Update(0);
        Read("ftWrapZero");
        Reset();
        anim.Play("Run",0,.5f);
        Read("ftPlayCall");
        anim.Update(0);
        Read("ftPlayZero");
        Reset();
        anim.Play("Run",0,.5f);
        anim.Update(1f/60);
        Read("ftPlayStep");
        Reset();
        anim.speed=0;
        anim.Play("Run",0,.5f);
        anim.Update(1f/60);
        Read("ftPlayStopStep");
        Reset();
        anim.PlayInFixedTime(Animator.StringToHash("Run"),0,.25f);
        anim.Update(0);
        Read("ftHash");
        Reset();
        anim.CrossFadeInFixedTime("Run",.2f,0,.3f);
        Read("ftFadeCall");
        anim.Update(0);
        Read("ftFadeZero");
        anim.Update(.1f);
        Read("ftFadeStep");
        Reset();
        anim.CrossFade("Run",.2f,0,.5f);
        anim.Update(0);
        Read("ftFadeNormZero");
        anim.Update(.1f);
        Read("ftFadeNormStep");
        // PRD-031 review 1: one waiting play for each layer, the layer of a -1 call, and an unknown state that
        // leaves the waiting play alone.
        int walkHash=Animator.StringToHash("Walk"), waveHash=Animator.StringToHash("Wave"), restHash=Animator.StringToHash("Rest");
        void Layered(string key) {
            var s0=anim.GetCurrentAnimatorStateInfo(0);
            var s1=anim.GetCurrentAnimatorStateInfo(1);
            o.Write(key,s0.shortNameHash==walkHash,s0.shortNameHash==idleHash,s0.normalizedTime,s1.shortNameHash==waveHash,s1.shortNameHash==restHash,s1.normalizedTime);
        }
        Reset();
        anim.Play("Walk",0,0);
        anim.Play("Wave",1,0);
        anim.Update(0);
        Layered("ftPlayLayers");
        Reset();
        anim.CrossFade("Walk",.2f,0,0);
        anim.CrossFade("Wave",.2f,1,0);
        anim.Update(0);
        anim.Update(.5f);
        Layered("ftFadeLayers");
        Reset();
        anim.Play("Wave",-1,0);
        anim.Update(0);
        Layered("ftPlayLayerMinus");
        Reset();
        anim.CrossFade("Wave",.2f,-1,0);
        anim.Update(0);
        anim.Update(.5f);
        Layered("ftFadeLayerMinus");
        Reset();
        anim.Play("Run",0,.5f);
        anim.Play("Nope",0,.5f);
        anim.Update(0);
        Read("ftPlayUnknown");
        Reset();
        anim.CrossFade("Run",.2f,0,.5f);
        anim.CrossFade("Nope",.2f,0,.5f);
        anim.Update(0);
        anim.Update(.5f);
        Read("ftFadeUnknown");
        // PRD-031 review 2: the speed set after the call, at the next Update(0) and then Update(1/60).
        foreach(var late in new[]{("ftLateStop",0f),("ftLateHalf",.5f),("ftLateDouble",2f)}) {
            Reset();
            anim.PlayInFixedTime("Run",0,.45f);
            anim.speed=late.Item2;
            anim.Update(0);
            Read(late.Item1+"0");
            anim.Update(1f/60);
            Read(late.Item1+"60");
        }
        Object.DestroyImmediate(actor);
        AssetDatabase.DeleteAsset(path);
        yield break;
    }
}
