using System.Collections;
using UnityEngine;
public static class Quality {
    public static IEnumerator Run(Oracle o) {
        o.Write("quality",QualitySettings.count,QualitySettings.GetQualityLevel(),
            (int)QualitySettings.activeColorSpace,(int)QualitySettings.desiredColorSpace);
        o.Write("levels",(object)QualitySettings.names);
        var initial=QualitySettings.GetQualityLevel();
        var prior=QualitySettings.lodBias;
        var max=QualitySettings.maximumLODLevel;
        var c=new GameObject().AddComponent<Camera>();
        c.clearFlags=CameraClearFlags.SolidColor;
        c.backgroundColor=Color.black;
        c.orthographic=true;
        c.orthographicSize=2;
        var group=new GameObject().AddComponent<LODGroup>();
        var levels=new LOD[2];
        for(int i=0;i<2;i++){
            var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.transform.position=Vector3.forward*5;
            var r=q.GetComponent<Renderer>();
            r.sharedMaterial=new Material(Shader.Find("Unlit/Color")) { color=i==0?Color.red:Color.green };
            levels[i]=new LOD(i==0?.4f:.1f,new[]{r});
        }
        group.SetLODs(levels);
        group.RecalculateBounds();
        try {
            var profile=new float[QualitySettings.count*2];
            for(int i=0;i<QualitySettings.count;i++){
                QualitySettings.SetQualityLevel(i,false);
                profile[i*2]=QualitySettings.lodBias;
                profile[i*2+1]=QualitySettings.maximumLODLevel;
            }
            o.Write("profiles",profile);
            QualitySettings.DecreaseLevel(false);
            o.Picture("scene48",c);
            QualitySettings.IncreaseLevel(false);
            o.Picture("scene49",c);
            QualitySettings.SetQualityLevel(0,false);
            o.Picture("scene50",c);
            QualitySettings.SetQualityLevel(initial,false);
            QualitySettings.SetLODSettings(1,0);
            o.Picture("scene37",c);
            QualitySettings.lodBias=2;
            o.Picture("scene38",c);
            QualitySettings.maximumLODLevel=1;
            o.Picture("scene39",c);
        } finally { QualitySettings.SetQualityLevel(initial,false); QualitySettings.SetLODSettings(prior,max); }
        yield break;
    }
}
