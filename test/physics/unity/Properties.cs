using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class Properties {
    static void Read(Oracle o,Type t,object value) {
        var flags=BindingFlags.Public|BindingFlags.DeclaredOnly|(value==null?BindingFlags.Static:BindingFlags.Instance);
        foreach(var prop in t.GetProperties(flags).Where(p=>p.CanRead&&p.GetIndexParameters().Length==0&&!p.IsDefined(typeof(ObsoleteAttribute)))) {
            Type k=prop.PropertyType;
            if(!k.IsPrimitive&&!k.IsEnum&&k!=typeof(Vector3)&&k!=typeof(Quaternion)&&k!=typeof(LayerMask)&&
                !k.Name.StartsWith("Joint")&&!k.Name.StartsWith("SoftJoint"))continue;
            var result=prop.GetValue(value);
            if(k==typeof(LayerMask))result=((LayerMask)result).value;
            else if(!k.IsPrimitive&&!k.IsEnum&&k!=typeof(Vector3)&&k!=typeof(Quaternion))
                result=k.GetProperties(flags).Where(p=>p.CanRead&&!p.IsDefined(typeof(ObsoleteAttribute))).OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>p.GetValue(result)).Concat(k.GetFields(flags).Where(f=>!f.IsDefined(typeof(ObsoleteAttribute))).OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>p.GetValue(result))).ToArray();
            o.Write(t.Name+"."+prop.Name,result);
        }
    }
    public static IEnumerator Run(Oracle o) {
        Read(o,typeof(Physics),null);
        Read(o,typeof(PhysicsMaterial),new PhysicsMaterial());
        foreach(Type t in new[]{typeof(BoxCollider),typeof(SphereCollider),typeof(CapsuleCollider),typeof(CharacterController),typeof(Rigidbody),typeof(ConstantForce),typeof(HingeJoint),typeof(ConfigurableJoint),typeof(CharacterJoint),typeof(SpringJoint),typeof(FixedJoint)}) {
            var g=new GameObject();
            var c=g.AddComponent(t);
            if(c is BoxCollider)Read(o,typeof(Collider),c);
            if(c is FixedJoint)Read(o,typeof(Joint),c);
            Read(o,t,c);
            UnityEngine.Object.Destroy(g);
        }
        foreach(Type t in new[]{typeof(CollisionDetectionMode),typeof(CollisionFlags),typeof(ConfigurableJointMotion),typeof(ForceMode),typeof(JointProjectionMode),typeof(PhysicsMaterialCombine),typeof(QueryTriggerInteraction),typeof(RigidbodyConstraints),typeof(RigidbodyInterpolation),typeof(RotationDriveMode),typeof(SimulationMode),typeof(SimulationOption),typeof(SimulationStage)})
            o.Write(t.Name,Enum.GetNames(t),Enum.GetValues(t).Cast<object>().Select(Convert.ToInt32).ToArray());
        var wheel=new WheelFrictionCurve {extremumSlip=1,extremumValue=2,asymptoteSlip=3,asymptoteValue=4,stiffness=5};
        o.Write("wheel",wheel.extremumSlip,wheel.extremumValue,wheel.asymptoteSlip,wheel.asymptoteValue,wheel.stiffness);
        o.Write("layersConst",Physics.AllLayers,Physics.DefaultRaycastLayers,Physics.IgnoreRaycastLayer);
        var qp=QueryParameters.Default;
        o.Write("queryDefaults",qp.layerMask,qp.hitMultipleFaces,qp.hitTriggers,qp.hitBackfaces);
        yield return null;
    }
}
