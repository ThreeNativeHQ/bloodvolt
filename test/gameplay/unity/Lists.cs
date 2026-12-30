// A static list of a manager script, changed from other scripts (PRD-019).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Roster : MonoBehaviour {
    public static List<int> numbers=new List<int>();
    public static int total;
}
public static class Lists {
    public static IEnumerator Run(Oracle o) {
        var all=new List<object>();
        Roster.numbers.Add(3); Roster.numbers.Add(5); Roster.numbers.Add(7);
        all.Add(Roster.numbers.Count); all.Add(Roster.numbers[1]); all.Add(Roster.numbers.Contains(7));
        Roster.numbers.Remove(5); all.Add(Roster.numbers.Count); all.Add(Roster.numbers[1]);
        Roster.numbers[0]=4; all.Add(Roster.numbers[0]);
        foreach(var n in Roster.numbers) Roster.total+=n;
        all.Add(Roster.total);
        Roster.numbers.Clear(); all.Add(Roster.numbers.Count);
        Roster.numbers=new List<int>{9,8}; all.Add(Roster.numbers.Count); all.Add(Roster.numbers[1]);
        o.Write("lists",all);
        yield break;
    }
}
