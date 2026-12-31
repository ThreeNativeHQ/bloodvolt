// SortingGroup and SpriteMask values.
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class Sorting {
    public static IEnumerator Run(Oracle o) {
        o.Write("#sorting", 0);
        var sgGo = new GameObject("sg");
        var sg = sgGo.AddComponent<SortingGroup>();
        o.Write("sg.default", sg.sortAtRoot);
        o.Write("sg.def", sg.sortingLayerID, sg.sortingLayerName, sg.sortingOrder, sg.enabled, sg.isActiveAndEnabled);
        sg.sortingOrder = 5;
        sg.sortingLayerName = "Default";
        o.Write("sg.set", sg.sortingLayerID, sg.sortingLayerName, sg.sortingOrder);
        var cgGo = new GameObject("cg");
        cgGo.transform.SetParent(sgGo.transform, false);
        var cg = cgGo.AddComponent<SortingGroup>();
        cg.sortingOrder = 2;
        o.Write("sg.nested", cg.sortingOrder, cg.sortingLayerName, sg.sortingOrder);
        sgGo.SetActive(false);
        o.Write("sg.off", sg.isActiveAndEnabled, cg.isActiveAndEnabled);
        sgGo.SetActive(true);
        sg.sortAtRoot = false;
        var rootOff = sg.sortAtRoot;
        sg.sortAtRoot = true;
        SortingGroup.UpdateAllSortingGroups();
        o.Write("sg.root", rootOff, sg.sortAtRoot);
        // SpriteMask.
        var maskGo = new GameObject("mask");
        var mask = maskGo.AddComponent<SpriteMask>();
        o.Write("mask.def", mask.sprite == null, mask.alphaCutoff, (int)mask.maskSource, mask.isCustomRangeActive,
            mask.frontSortingLayerID, mask.frontSortingOrder, mask.backSortingLayerID, mask.backSortingOrder, (int)mask.spriteSortPoint);
        var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        var sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16, 0, SpriteMeshType.FullRect);
        mask.sprite = sprite;
        mask.alphaCutoff = 0.5f;
        mask.maskSource = SpriteMask.MaskSource.SupportedRenderers;
        mask.isCustomRangeActive = true;
        mask.frontSortingOrder = 3;
        mask.backSortingOrder = -1;
        mask.frontSortingLayerID = 0;
        mask.backSortingLayerID = 0;
        mask.spriteSortPoint = SpriteSortPoint.Center;
        yield return null;
        o.Write("mask.set", mask.sprite == sprite, mask.alphaCutoff, (int)mask.maskSource, mask.isCustomRangeActive,
            mask.frontSortingOrder, mask.backSortingOrder, (int)mask.spriteSortPoint, mask.frontSortingLayerID, mask.backSortingLayerID);
        // SpriteRenderer.maskInteraction on a mask.
        var spGo = new GameObject("sp");
        var sp = spGo.AddComponent<SpriteRenderer>();
        sp.sprite = sprite;
        sp.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        o.Write("sp.mask", (int)sp.maskInteraction, sp.sprite == sprite);
        Object.Destroy(sgGo); Object.Destroy(maskGo); Object.Destroy(spGo); Object.Destroy(tex);
        yield return null;
    }
}
