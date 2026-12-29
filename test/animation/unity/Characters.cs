using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class Characters {
    public static IEnumerator Run(Oracle o) {
        var g = new GameObject("Rig");
        var joint = new GameObject("Joint").transform;
        joint.SetParent(g.transform);
        var a = g.AddComponent<Animation>();
        var clips = new AnimationClip[6];
        var poses = new float[60 * 7 * 3];
        int n = 0;
        for (int i = 0; i < 6; i++) {
            var c = clips[i] = new AnimationClip { legacy = true, name = "C" + i };
            c.SetCurve("Joint", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0,i,1,2*i+1));
            c.SetCurve("Joint", typeof(Transform), "localPosition.y", AnimationCurve.EaseInOut(0,-i,1,i+2));
            c.SetCurve("Joint", typeof(Transform), "localPosition.z", AnimationCurve.Linear(0,1,1,-i));
            a.AddClip(c,c.name);
            for (int j = 0; j < 60; j++) {
                c.SampleAnimation(g,j/60f);
                for (int k = 0; k < 3; k++) poses[n++] = joint.localPosition[k];
            }
        }
        a.clip = clips[0];
        for (int i = 0; i < 3; i++) {
            var s = a["C"+i];
            s.enabled = true;
            s.layer = i == 2 ? 1 : 0;
            s.weight = i == 0 ? .25f : i == 1 ? .75f : .4f;
        }
        for (int j = 0; j < 60; j++) {
            for (int i = 0; i < 3; i++) a["C"+i].time = j/60f;
            a.Sample();
            for (int k = 0; k < 3; k++) poses[n++] = joint.localPosition[k];
        }
        o.Write("poses",poses);
        var st = a["C2"];
        o.Write("legacy",a.GetClipCount(),a.GetClip("C1")==clips[1],a.clip==clips[0],a.isPlaying,a.IsPlaying("C2"),st.enabled,st.layer,st.weight,st.speed,st.time,st.normalizedTime,st.normalizedSpeed,st.length,st.clip==clips[2],st.name=="C2",(int)st.blendMode,(int)st.wrapMode,(int)a.wrapMode,a.playAutomatically,a.animatePhysics,(int)a.cullingType,(int)a.updateMode);
        a.Stop();
        a.RemoveClip("C1");
        o.Write("stop",a.isPlaying,a.GetClipCount(),a.Play("C0"),a.IsPlaying("C0"));
        a.Stop();
        var clip = clips[0];
        clip.AddEvent(new AnimationEvent { time=.25f, functionName="Hit", stringParameter="A", floatParameter=3, intParameter=4, objectReferenceParameter=g });
        var e = clip.events[0];
        o.Write("clip",clip.empty,clip.frameRate,clip.length,clip.legacy,(int)clip.wrapMode,clip.humanMotion,clip.hasGenericRootTransform,clip.hasMotionCurves,clip.hasMotionFloatCurves,clip.hasRootCurves,clip.events.Length,e.time,e.functionName=="Hit",e.stringParameter=="A",e.floatParameter,e.intParameter,e.objectReferenceParameter==g,(int)e.messageOptions,e.isFiredByAnimator,e.isFiredByLegacy,clip.isLooping,clip.averageDuration,clip.apparentSpeed,clip.averageAngularSpeed,clip.isHumanMotion);
        a.Rewind("C0");
        a.Blend("C0",.5f,0);
        a.CrossFade("C2",0);
        a.SyncLayer(1);
        var queued=a.PlayQueued("C3");
        var queuedFade=a.CrossFadeQueued("C4");
        var count=0;
        foreach(AnimationState entry in a) count++;
        a["C2"].AddMixingTransform(joint);
        a["C2"].RemoveMixingTransform(joint);
        clip.EnsureQuaternionContinuity();
        var bounds=new Bounds(Vector3.one,Vector3.one);
        clip.localBounds=bounds;
        a.localBounds=bounds;
        o.Write("more",a["C0"].time,a.IsPlaying("C2"),queued!=null,queuedFade!=null,count,clip.localBounds.center,a.localBounds.center);
        a.Stop();
        clip.ClearCurves();
        o.Write("clear",clip.empty,clip.length);
        a.AddClip(clips[3],"slice",12,42);
        a.AddClip(clips[4],"loop",15,30,true);
        o.Write("slices",a["slice"].length,a["loop"].length,a.GetClip("slice")==clips[3]);
        var receiver=g.AddComponent<ClipReceiver>();
        var ping=clips[5];
        ping.AddEvent(new AnimationEvent { time=.01f, functionName="Ping" });
        a.AddClip(ping,"Ping");
        a.Play("Ping",PlayMode.StopAll);
        for(int i=0;i<8 && receiver.legacy==0;i++) yield return null;
        o.Write("legacyEvent",receiver.legacy,receiver.hasState);
        Object.DestroyImmediate(g);
        foreach(var c in clips) Object.DestroyImmediate(c);

        var rig = new GameObject("Body");
        var bone = new GameObject("Bone").transform;
        bone.SetParent(rig.transform);
        var skin = rig.AddComponent<SkinnedMeshRenderer>();
        var mesh = new Mesh { vertices = new[]{Vector3.right,Vector3.up,Vector3.forward}, triangles = new[]{0,1,2} };
        var w = new BoneWeight { weight0=1 };
        mesh.bindposes = new[]{Matrix4x4.identity};
        mesh.boneWeights = new[]{w,w,w};
        mesh.AddBlendShapeFrame("Smile",100,new[]{Vector3.up,Vector3.zero,Vector3.zero},null,null);
        skin.sharedMesh=mesh;
        skin.bones=new[]{bone};
        skin.rootBone=bone;
        skin.SetBlendShapeWeight(0,50);
        bone.localPosition=new Vector3(1,2,3);
        var baked=new Mesh();
        skin.BakeMesh(baked);
        o.Write("skin",skin.sharedMesh==mesh,skin.bones[0]==bone,skin.rootBone==bone,skin.GetBlendShapeWeight(0),(int)skin.quality,skin.updateWhenOffscreen,skin.skinnedMotionVectors,skin.forceMatrixRecalculationPerRender,(int)skin.vertexBufferTarget,baked.vertices);
        skin.SetShaderUserValue(123);
        o.Write("shader",skin.GetShaderUserValue());
        Object.DestroyImmediate(rig);
        Object.DestroyImmediate(mesh);
        Object.DestroyImmediate(baked);

        const string path="Assets/UA011.controller";
        var ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("dir", AnimatorControllerParameterType.Int);
        ctrl.AddParameter("rate", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("active", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("jump", AnimatorControllerParameterType.Trigger);
        var sm=ctrl.layers[0].stateMachine;
        var states=new AnimatorState[8];
        for(int i=0;i<8;i++) {
            var c=new AnimationClip {name="Move"+i};
            AnimationUtility.SetEditorCurve(c,EditorCurveBinding.FloatCurve("Joint",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,i,1,i+1));
            if(i==0) AnimationUtility.SetAnimationEvents(c,new[]{new AnimationEvent { time=.01f, functionName="Ping" }});
            AssetDatabase.AddObjectToAsset(c,ctrl);
            states[i]=sm.AddState("S"+i);
            states[i].motion=c;
            states[i].tag="Move";
        }
        for(int i=0;i<7;i++) for(int d=0;d<2;d++) {
            var tr=states[i+d].AddTransition(states[i+1-d]);
            tr.hasExitTime=false;
            tr.hasFixedDuration=true;
            tr.duration=.1f;
            tr.AddCondition(AnimatorConditionMode.Equals,d==0?i+1:i,"dir");
        }
        var layers=ctrl.layers;
        layers[0].iKPass=true;
        ctrl.layers=layers;
        states[0].AddStateMachineBehaviour<StateProbe>();
        AssetDatabase.SaveAssets();
        var actor=new GameObject("Actor");
        new GameObject("Joint").transform.SetParent(actor.transform);
        var modern=actor.AddComponent<ClipReceiver>();
        var anim=actor.AddComponent<Animator>();
        anim.runtimeAnimatorController=ctrl;
        anim.Update(0);
        anim.SetFloat("rate",.75f);
        anim.SetBool("active",true);
        anim.SetTrigger("jump");
        anim.ResetTrigger("jump");
        var p=anim.GetParameter(0);
        var si=anim.GetCurrentAnimatorStateInfo(0);
        o.Write("controller",anim.layerCount,anim.GetLayerIndex("Base Layer"),anim.GetLayerName(0)=="Base Layer",anim.GetLayerWeight(0),anim.parameterCount,anim.parameters.Length,p.name=="dir",p.nameHash,(int)p.type,p.defaultInt,p.defaultFloat,p.defaultBool,anim.GetFloat("rate"),anim.GetBool("active"),anim.GetBool("jump"),anim.HasState(0,Animator.StringToHash("S7")),anim.runtimeAnimatorController==ctrl,ctrl.animationClips.Length,si.IsName("S0"),si.IsTag("Move"),si.shortNameHash,si.fullPathHash,si.tagHash,si.length,si.speed,si.speedMultiplier,si.loop,si.normalizedTime,anim.GetCurrentAnimatorClipInfoCount(0),anim.GetCurrentAnimatorClipInfo(0)[0].weight,anim.GetCurrentAnimatorClipInfo(0)[0].clip==states[0].motion);
        o.Write("animator",anim.speed,anim.animatePhysics,anim.applyRootMotion,anim.fireEvents,anim.hasRootMotion,anim.hasTransformHierarchy,anim.isHuman,anim.isInitialized,anim.isOptimizable,anim.keepAnimatorStateOnDisable,anim.logWarnings,anim.writeDefaultValuesOnDisable,(int)anim.cullingMode,(int)anim.updateMode,(int)anim.recorderMode,anim.playbackTime,anim.recorderStartTime,anim.recorderStopTime);
        int[] log=new int[600*4];
        for(int f=0;f<600;f++) {
            int j=(f/30)%14;
            anim.SetInteger("dir",j<=7?j:14-j);
            anim.Update(1f/60);
            log[4*f]=anim.GetInteger("dir");
            log[4*f+1]=anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
            log[4*f+2]=anim.GetNextAnimatorStateInfo(0).shortNameHash;
            log[4*f+3]=anim.IsInTransition(0)?1:0;
            if(f==32) {
                var tr=anim.GetAnimatorTransitionInfo(0);
                o.Write("transition",tr.duration,(int)tr.durationUnit,tr.normalizedTime,tr.anyState,tr.fullPathHash,tr.nameHash,tr.userNameHash,tr.IsName("S0 -> S1"),tr.IsUserName("none"),anim.GetNextAnimatorClipInfoCount(0),anim.GetNextAnimatorClipInfo(0)[0].weight);
            }
        }
        o.Write("states",log);
        var behaviour=anim.GetBehaviour<StateProbe>();
        o.Write("callbacks",anim.GetBehaviours<StateProbe>().Length,behaviour.entered,behaviour.updated,behaviour.exited,behaviour.moved,behaviour.ik);
        o.Write("modernEvent",modern.modern,modern.hasClip,modern.hasInfo);
        anim.Play("S4",0,.25f);
        anim.Update(0);
        o.Write("play",anim.GetCurrentAnimatorStateInfo(0).shortNameHash,anim.GetCurrentAnimatorStateInfo(0).normalizedTime);
        anim.PlayInFixedTime("S2",0,.5f);
        anim.Update(0);
        o.Write("fixed",anim.GetCurrentAnimatorStateInfo(0).shortNameHash,anim.GetCurrentAnimatorStateInfo(0).normalizedTime);
        anim.CrossFade("S5",.5f,0,0f);
        anim.Update(0);
        o.Write("fade",anim.GetNextAnimatorStateInfo(0).shortNameHash,anim.IsInTransition(0));
        anim.CrossFadeInFixedTime("S6",.1f,0,0f);
        anim.Update(0);
        o.Write("fixedFade",anim.GetNextAnimatorStateInfo(0).shortNameHash,anim.IsInTransition(0));
        anim.Rebind();
        anim.Update(0);
        anim.SetLayerWeight(0,.25f);
        anim.WriteDefaultValues();
        o.Write("rebind",anim.GetLayerWeight(0),anim.GetCurrentAnimatorStateInfo(0).shortNameHash,anim.GetInteger("dir"),anim.IsParameterControlledByCurve("dir"),anim.deltaPosition,anim.deltaRotation,anim.velocity,anim.angularVelocity,anim.rootPosition,anim.rootRotation);
        anim.StartRecording(10);
        anim.Update(.02f);
        int record=(int)anim.recorderMode;
        anim.StopRecording();
        anim.StartPlayback();
        int playback=(int)anim.recorderMode;
        anim.StopPlayback();
        o.Write("record",record,playback,(int)anim.recorderMode);
        var oc = new AnimatorOverrideController(ctrl);
        var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>>();
        oc.GetOverrides(overrides);
        var original=(AnimationClip)states[0].motion;
        var replacement=(AnimationClip)states[1].motion;
        oc[original]=replacement;
        bool same=oc[original]==replacement;
        oc.ApplyOverrides(overrides);
        o.Write("overrides",oc.runtimeAnimatorController==ctrl,oc.overridesCount,overrides.Count,same,oc[original]==original);
        Motion motion=original;
        o.Write("motion",motion.averageDuration,motion.apparentSpeed,motion.averageAngularSpeed,motion.averageSpeed,motion.isHumanMotion,motion.isLooping,motion.legacy);
        var mask=new MatchTargetWeightMask(new Vector3(.1f,.2f,.3f),.4f);
        var param=new AnimatorControllerParameter { name="other", type=AnimatorControllerParameterType.Int,defaultInt=7 };
        o.Write("mask",mask.positionXYZWeight,mask.rotationWeight,param.nameHash,param.defaultInt);
        anim.SetInteger("dir",2);
        anim.ResetControllerState(true);
        anim.Update(0);
        anim.ApplyBuiltinRootMotion();
        o.Write("reset",anim.GetInteger("dir"),anim.GetCurrentAnimatorStateInfo(0).shortNameHash,anim.rootPosition);
        var rot=new AnimationClip {legacy=true};
        rot.SetCurve("",typeof(Transform),"localRotation.w",AnimationCurve.Linear(0,1,1,-1));
        foreach(var axis in new[]{"x","y","z"}) rot.SetCurve("",typeof(Transform),"localRotation."+axis,AnimationCurve.Linear(0,0,1,0));
        rot.EnsureQuaternionContinuity();
        rot.SampleAnimation(actor,.75f);
        o.Write("continuity",actor.transform.localRotation);
        Object.DestroyImmediate(rot);
        o.Write("AnimationBlendMode",(int)AnimationBlendMode.Additive,(int)AnimationBlendMode.Blend);
        o.Write("AnimationCullingType",(int)AnimationCullingType.AlwaysAnimate,(int)AnimationCullingType.BasedOnRenderers);
        o.Write("AnimationPlayMode",(int)AnimationPlayMode.Mix,(int)AnimationPlayMode.Queue,(int)AnimationPlayMode.Stop);
        o.Write("AnimationUpdateMode",(int)AnimationUpdateMode.Fixed,(int)AnimationUpdateMode.Normal);
        o.Write("AnimatorControllerParameterType",(int)AnimatorControllerParameterType.Bool,(int)AnimatorControllerParameterType.Float,(int)AnimatorControllerParameterType.Int,(int)AnimatorControllerParameterType.Trigger);
        o.Write("AnimatorCullingMode",(int)AnimatorCullingMode.AlwaysAnimate,(int)AnimatorCullingMode.CullCompletely,(int)AnimatorCullingMode.CullUpdateTransforms);
        o.Write("AnimatorRecorderMode",(int)AnimatorRecorderMode.Offline,(int)AnimatorRecorderMode.Playback,(int)AnimatorRecorderMode.Record);
        o.Write("AnimatorUpdateMode",(int)AnimatorUpdateMode.Fixed,(int)AnimatorUpdateMode.Normal,(int)AnimatorUpdateMode.UnscaledTime);
        o.Write("DurationUnit",(int)DurationUnit.Fixed,(int)DurationUnit.Normalized);
        o.Write("PlayMode",(int)PlayMode.StopAll,(int)PlayMode.StopSameLayer);
        o.Write("QueueMode",(int)QueueMode.CompleteOthers,(int)QueueMode.PlayNow);
        o.Write("SkinQuality",(int)SkinQuality.Auto,(int)SkinQuality.Bone1,(int)SkinQuality.Bone2,(int)SkinQuality.Bone4);
        var sub=sm.AddStateMachine("Nested");
        sub.AddStateMachineBehaviour<StateProbe>();
        var step=sub.AddState("Step");
        step.motion=states[1].motion;
        var enter=states[0].AddTransition(sub);
        enter.duration=0;
        enter.hasExitTime=false;
        enter.AddCondition(AnimatorConditionMode.If,0,"jump");
        var leave=step.AddExitTransition();
        leave.hasExitTime=false;
        leave.duration=0;
        leave.AddCondition(AnimatorConditionMode.If,0,"active");
        sm.AddStateMachineTransition(sub,states[2]);
        AssetDatabase.SaveAssets();
        anim.runtimeAnimatorController=null;
        anim.runtimeAnimatorController=ctrl;
        anim.Rebind();
        anim.Update(.01f);
        anim.SetTrigger("jump");
        for(int i=0;i<4;i++) anim.Update(.01f);
        bool nested=anim.GetCurrentAnimatorStateInfo(0).IsName("Step");
        anim.SetBool("active",true);
        for(int i=0;i<4;i++) anim.Update(.01f);
        int entries=0,exits=0;
        foreach(var script in anim.GetBehaviours<StateProbe>()) { entries+=script.machinesIn; exits+=script.machinesOut; }
        o.Write("machine",nested,entries,exits);
        Object.DestroyImmediate(oc);
        Object.DestroyImmediate(actor);
        AssetDatabase.DeleteAsset(path);
        var runner=new GameObject("Runner");
        var player=runner.AddComponent<Animator>();
        var graph=AnimatorController.CreateAnimatorControllerAtPath(path);
        graph.AddParameter("mix",AnimatorControllerParameterType.Float);
        var tree=new BlendTree { blendType=BlendTreeType.Simple1D, blendParameter="mix", useAutomaticThresholds=false };
        AssetDatabase.AddObjectToAsset(tree,graph);
        for(int i=0;i<2;i++) {
            var walk=new AnimationClip { name="Stride"+i };
            AnimationUtility.SetEditorCurve(walk,EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalPosition.x"),AnimationCurve.Linear(0,0,1,2+4*i));
            AssetDatabase.AddObjectToAsset(walk,graph);
            tree.AddChild(walk,i);
        }
        graph.layers[0].stateMachine.AddState("Move").motion=tree;
        AssetDatabase.SaveAssets();
        player.runtimeAnimatorController=graph;
        foreach(bool apply in new[]{false,true}) {
            runner.transform.position=Vector3.zero;
            player.applyRootMotion=apply;
            player.Rebind();
            player.SetFloat("mix",.25f);
            player.Update(0);
            player.Update(.25f);
            player.Update(.25f);
            o.Write("stride"+apply,player.hasRootMotion,runner.transform.position.x,player.deltaPosition.x,player.velocity.x);
        }
        Object.DestroyImmediate(runner);
        AssetDatabase.DeleteAsset(path);
        yield break;
    }
}
