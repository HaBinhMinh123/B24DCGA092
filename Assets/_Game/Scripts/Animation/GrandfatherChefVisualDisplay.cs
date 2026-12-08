using System;
using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent,RequireComponent(typeof(Animator),typeof(SpriteRenderer))]
    public sealed class GrandfatherChefVisualDisplay : MonoBehaviour
    {
        public enum Pose { Idle, Walk }
        public enum Direction { Down, Left, Right, Up }
        public Pose CurrentPose { get; private set; }
        public Direction Facing { get; private set; }=Direction.Down;
        public event Action Footstep;
        Animator animator;bool initialized;
        void OnEnable()=>initialized=false;
        void OnDisable()=>initialized=false;
        public void SetLocomotion(Vector2 velocity,Vector2 facing)
        {
            bool valid=float.IsFinite(velocity.x)&&float.IsFinite(velocity.y);
            SetPose(valid&&velocity.sqrMagnitude>.0001f?Pose.Walk:Pose.Idle,facing);
        }
        public void SetPose(Pose pose,Vector2 facing,bool restart=false)
        {
            if(pose!=Pose.Idle&&pose!=Pose.Walk)return;
            if(!animator)animator=GetComponent<Animator>();if(!animator||!animator.runtimeAnimatorController)return;
            var direction=Facing;
            if(float.IsFinite(facing.x)&&float.IsFinite(facing.y)&&facing.sqrMagnitude>.0001f)
                direction=Mathf.Abs(facing.x)>Mathf.Abs(facing.y)?(facing.x<0?Direction.Left:Direction.Right):(facing.y<0?Direction.Down:Direction.Up);
            if(initialized&&!restart&&pose==CurrentPose&&direction==Facing)return;
            int hash=Animator.StringToHash(pose+"_"+direction);if(!animator.HasState(0,hash))return;
            float phase=initialized&&!restart&&pose==CurrentPose?Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime,1):0;
            animator.Play(hash,0,phase);CurrentPose=pose;Facing=direction;initialized=true;
        }
        public void AE_Footstep()=>Footstep?.Invoke();
    }
}
