// Scripts that another script adds in Start and in Update: when do they get Start, Update and LateUpdate (PRD-019)?
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Early : MonoBehaviour {
    public string log="";
    void Start() { log+=$" {Maker.Frame}S"; }
    void Update() { log+=$" {Maker.Frame}U"; }
    void LateUpdate() { log+=$" {Maker.Frame}L"; }
}
public class Zlast : MonoBehaviour {
    public string log="";
    void Start() { log+=$" {Maker.Frame}S"; }
    void Update() { log+=$" {Maker.Frame}U"; }
    void LateUpdate() { log+=$" {Maker.Frame}L"; }
}
public class Later : MonoBehaviour {
    public string log="";
    void Start() { log+=$" {Maker.Frame}S"; }
    void Update() { log+=$" {Maker.Frame}U"; }
    void LateUpdate() { log+=$" {Maker.Frame}L"; }
}
public class Maker : MonoBehaviour {
    public static int first;
    public static int Frame => Time.frameCount-first;
    public static List<Early> early=new List<Early>();
    public static List<Zlast> last=new List<Zlast>();
    public static List<Later> later=new List<Later>();
    Early fixedOne;
    void FixedUpdate() { if(fixedOne==null) fixedOne=new GameObject("fixed").AddComponent<Early>(); }
    void Add() { early.Add(gameObject.AddComponent<Early>()); last.Add(gameObject.AddComponent<Zlast>()); later.Add(gameObject.AddComponent<Later>()); }
    void Start() { Add(); }
    void Update() { if(Frame==2) Add(); }
}
public static class Starts {
    public static IEnumerator Run(Oracle o) {
        Maker.first=Time.frameCount;
        var g=new GameObject("maker");
        g.AddComponent<Maker>();
        for(int i=0;i<4;i++) yield return null;
        var all=new List<object>();
        foreach(var s in Maker.early) all.Add("early"+s.log);
        foreach(var s in Maker.last) all.Add("last"+s.log);
        foreach(var s in Maker.later) all.Add("later"+s.log);
        // Added in FixedUpdate: only the order of the first two calls, as the frame of the first step can differ.
        var marks=GameObject.Find("fixed").GetComponent<Early>().log.Split(' ');
        all.Add("fixed "+marks[1].Substring(marks[1].Length-1)+marks[2].Substring(marks[2].Length-1));
        Object.DestroyImmediate(GameObject.Find("fixed"));
        o.Write("starts",all);
        Object.DestroyImmediate(g);
    }
}
