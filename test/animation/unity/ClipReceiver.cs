using UnityEngine;
public class ClipReceiver : MonoBehaviour {
    public int legacy, modern;
    public bool hasState, hasClip, hasInfo;
    public void Ping(AnimationEvent e) {
        if (e.isFiredByLegacy) {
            legacy++;
            hasState=e.animationState.name=="Ping";
        }
        if (e.isFiredByAnimator) {
            modern++;
            hasClip=e.animatorClipInfo.clip.name=="Move0";
            hasInfo=e.animatorStateInfo.IsName("S0");
        }
    }
}
