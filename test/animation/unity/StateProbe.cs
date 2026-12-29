using UnityEngine;

public class StateProbe : StateMachineBehaviour {
    public int machinesIn, machinesOut;
    public override void OnStateMachineEnter(Animator animator, int stateMachinePathHash) { machinesIn++; }
    public override void OnStateMachineExit(Animator animator, int stateMachinePathHash) { machinesOut++; }
    public int entered, updated, exited, moved, ik;
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { entered++; }
    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { updated++; }
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { exited++; }
    public override void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { moved++; }
    public override void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) { ik++; }
}
