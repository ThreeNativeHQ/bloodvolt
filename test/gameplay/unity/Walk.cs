// A CharacterController that stands on a floor walks along it (PRD-019).
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class Walk {
    public static IEnumerator Run(Oracle o) {
        var all=new List<object>();
        foreach(var type in new[]{PrimitiveType.Plane,PrimitiveType.Cube}) {
            var ground=GameObject.CreatePrimitive(type);
            ground.transform.localScale=type==PrimitiveType.Plane?new Vector3(3,1,3):new Vector3(30,1,30);
            ground.transform.position=new Vector3(0,type==PrimitiveType.Plane?0:-0.5f,0);
            var hero=new GameObject("hero");
            var controller=hero.AddComponent<CharacterController>();
            controller.center=new Vector3(0,0.9f,0);
            controller.height=1.8f;
            controller.radius=0.4f;
            Physics.SyncTransforms();
            for(int i=0;i<10;i++) controller.Move(new Vector3(0.06f,-0.1f,0));
            var at=hero.transform.position;
            // The height depends on the skin width: only that it stays on the floor.
            all.Add(at.x.ToString("0.0",CultureInfo.InvariantCulture)+(at.y>-0.05f&&at.y<0.15f?" on the floor":" fell"));
            Object.DestroyImmediate(hero);
            Object.DestroyImmediate(ground);
        }
        o.Write("floor",all);
        yield break;
    }
}
