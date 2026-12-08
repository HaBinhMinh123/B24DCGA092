using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class HunterKnifeDisplay : MonoBehaviour
    {
        public enum Pose { KnifeHeld, KnifeWalk, KnifeRun }
        public Pose CurrentPose { get; private set; }
        public string CurrentDirection => HunterBow8Display.Directions[direction];
        Animator animator;
        int direction;
        bool initialized;
        void OnEnable() { initialized=false; }
        void OnDisable() { initialized=false; }
        public bool SetMovement(Pose pose,Vector2 facing,bool restart=false)
        {
            if(!animator)animator=GetComponent<Animator>();
            if(!animator||!animator.runtimeAnimatorController||(int)pose<0||(int)pose>(int)Pose.KnifeRun)return false;
            int wanted=direction;
            bool valid=float.IsFinite(facing.x)&&float.IsFinite(facing.y)&&facing.sqrMagnitude>.0001f;
            if(valid)
            {
                float angle=-direction*45*Mathf.Deg2Rad;
                var old=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
                if(!initialized||Vector2.Dot(old,facing.normalized)<Mathf.Cos(26.5f*Mathf.Deg2Rad))wanted=HunterBow8Display.DirectionIndex(facing);
            }
            int state=Animator.StringToHash(pose+"_"+HunterBow8Display.Directions[wanted]);
            if(!animator.HasState(0,state))return false;
            if(initialized&&!restart&&pose==CurrentPose&&wanted==direction)return true;
            float phase=initialized&&!restart&&pose==CurrentPose?Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime,1):0;
            animator.Play(state,0,phase);direction=wanted;CurrentPose=pose;initialized=true;return true;
        }
    }
}
