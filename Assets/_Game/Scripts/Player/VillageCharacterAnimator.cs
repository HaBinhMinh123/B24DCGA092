using UnityEngine;
using UnityEngine.InputSystem;

namespace MineDemo.Player
{
    public sealed class VillageCharacterAnimator : MonoBehaviour
    {
        public Animator animator;
        public SpriteRenderer visual;
        public SpriteRenderer shadow;
        private PlayerMovement movement;
        private PlayerInputController input;
        private string state;
        private string direction="Down";
        private string actionDirection="Down";
        private bool grounded=true;
        private float landingUntil, interactUntil;
        private Vector3 previousPosition;
        private float lastMotion=-10;
        private void Awake(){movement=GetComponent<PlayerMovement>();input=GetComponent<PlayerInputController>();previousPosition=transform.position;}
        private void Update()
        {
            Vector2 facing=movement.FacingDirection;
            direction=Mathf.Abs(facing.x)>Mathf.Abs(facing.y)?(facing.x>0?"Right":"Left"):(facing.y>0?"Up":"Down");
            if(((Vector2)(transform.position-previousPosition)).sqrMagnitude>.000001f)lastMotion=Time.time;
            previousPosition=transform.position;
            bool moving=movement.MovementInput.sqrMagnitude>.01f&&Time.time-lastMotion<.12f;
            if(!movement.IsGrounded&&grounded)actionDirection=direction;
            if(movement.IsGrounded&&!grounded)landingUntil=Time.time+.28f;
            grounded=movement.IsGrounded;
            if(Keyboard.current!=null&&Keyboard.current.fKey.wasPressedThisFrame&&input!=null&&!input.GameplayBlocked){interactUntil=Time.time+.6f;actionDirection=direction;}
            string next=!grounded?(movement.VisualHeight>.05f&&movement.VisualHeight>=lastHeight?"Jump_":"Fall_")+actionDirection:
                Time.time<landingUntil?"Landing_"+actionDirection:Time.time<interactUntil?"Interact_"+actionDirection:(moving?"Walk_":"Idle_")+direction;
            lastHeight=movement.VisualHeight;
            if(next!=state){state=next;animator.Play(state,0,0);}
        }
        private float lastHeight;
        private void LateUpdate(){int order=1000-Mathf.RoundToInt(transform.position.y*100);visual.sortingOrder=order;if(shadow!=null)shadow.sortingOrder=order-1;}
    }
}
