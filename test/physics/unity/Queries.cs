using UnityEngine;
using System.Collections;

public static class Queries {
    public static IEnumerator Run(Oracle o) {
        var objects = new GameObject[3];
        for (int i=0;i<3;i++) {
            var g = objects[i] = new GameObject(i.ToString());
            g.transform.position = Vector3.right * (i-1)*4;
            if (i==0) g.AddComponent<BoxCollider>();
            if (i==1) g.AddComponent<SphereCollider>();
            if (i==2) g.AddComponent<CapsuleCollider>().height=2;
        }
        Physics.SyncTransforms();
        var random = new System.Random(10010);
        float Rand() => (float)random.NextDouble()*2-1;
        for (int i=0;i<1000;i++) {
            int kind=i%7;
            var p=new Vector3(4*(random.Next(3)-1)+Rand(),kind<4?3:Rand(),Rand());
            var d=Vector3.down;
            float r=.1f+.3f*(Rand()+1)/2;
            var h=Vector3.one*r;
            var a=p+Vector3.up*.25f;
            var b=p-Vector3.up*.25f;
            var q=Quaternion.identity;
            var input=new object[]{kind,p,r};
            if(kind<4){
                var hits=kind==0?Physics.RaycastAll(p,d):kind==1?Physics.SphereCastAll(p,r,d):
                    kind==2?Physics.BoxCastAll(p,h,d,q):Physics.CapsuleCastAll(a,b,r,d);
                var buffer=new RaycastHit[1];
                int count=kind==0?Physics.RaycastNonAlloc(p,d,buffer):kind==1?Physics.SphereCastNonAlloc(p,r,d,buffer):
                    kind==2?Physics.BoxCastNonAlloc(p,h,d,buffer,q):Physics.CapsuleCastNonAlloc(a,b,r,d,buffer);
                RaycastHit hit;
                bool any=kind==0?Physics.Raycast(p,d,out hit):kind==1?Physics.SphereCast(p,r,d,out hit):
                    kind==2?Physics.BoxCast(p,h,d,out hit,q):Physics.CapsuleCast(a,b,r,d,out hit);
                if(count!=hits.Length || any!=(count>0) || any && (hit.collider!=hits[0].collider || buffer[0].collider!=hit.collider))
                    throw new System.Exception("cast mismatch "+i);
                if(hits.Length==0) o.Write("q"+i,input,-1);
                else o.Write("q"+i,input,int.Parse(hits[0].collider.name),hits[0].distance,hits[0].normal);
            } else {
                var hits=kind==4?Physics.OverlapSphere(p,r):kind==5?Physics.OverlapBox(p,h,q):Physics.OverlapCapsule(a,b,r);
                var buffer=new Collider[1];
                int count=kind==4?Physics.OverlapSphereNonAlloc(p,r,buffer):kind==5?Physics.OverlapBoxNonAlloc(p,h,buffer,q):Physics.OverlapCapsuleNonAlloc(a,b,r,buffer);
                bool any=kind==4?Physics.CheckSphere(p,r):kind==5?Physics.CheckBox(p,h,q):Physics.CheckCapsule(a,b,r);
                if(count!=hits.Length || any!=(count>0) || any && buffer[0]!=hits[0]) throw new System.Exception("overlap mismatch "+i);
                o.Write("q"+i,input,hits.Length==0?-1:int.Parse(hits[0].name));
            }
        }
        foreach(var g in objects) Object.Destroy(g);
        yield return null;
    }
}
