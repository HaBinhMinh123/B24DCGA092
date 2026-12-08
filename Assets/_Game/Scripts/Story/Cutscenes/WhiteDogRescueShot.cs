using System;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class WhiteDogRescueShot : MonoBehaviour
    {
        public const float Duration = 18.4f;
        public const float HealingStart = 9.2f;
        public const float RecoveryStart = 11.6f;
        public const float HomewardStart = 12.6f;
        public enum Beat { Encounter, Discovery, Combat, Healing, Recovery, Homeward, Home }
        public SpriteRenderer hunter, dog, wolfA, wolfB, healing;
        public AnimationClip hunterIdleLeft, hunterIdleRight, hunterRunRight, hunterWalkLeft, hunterAttackRight;
        public AnimationClip wolfAttackLeft, wolfAttackRight, wolfDieLeft, wolfHurtLeft;
        public AnimationClip wounded, bandage, recover, dogWalk, dogIdle;
        [Serializable]
        public sealed class SpriteTrack
        {
            public AnimationClip clip;
            public Sprite[] frames;
            public float[] times;
            public bool flipX;
        }
        public SpriteTrack[] tracks;
        public bool playOnEnable;
        public event Action PreviewCompleted;
        public float Elapsed { get; private set; }
        public bool Playing { get; private set; }
        public Beat CurrentBeat { get; private set; }
        public float PreviewCameraX => Mathf.Lerp(-.2f, -5.4f, Mathf.Clamp01((Elapsed-HomewardStart)/5));
        static readonly Vector2 DogAt = new Vector2(.3f,-.5f);
        static readonly Vector2 WolfAAt = new Vector2(-1.05f,-.2f);
        static readonly Vector2 WolfBAt = new Vector2(1.75f,-.2f);

        void OnEnable() { Playing = playOnEnable; Sample(0); }
        void Update()
        {
            if (!Playing) return;
            Sample(Elapsed+Time.deltaTime);
            if (Elapsed >= Duration) { Playing = false; PreviewCompleted?.Invoke(); }
        }
        public void PlayPreview() { Sample(0); Playing = true; }
        public void PausePreview() => Playing = false;

        static void Hide(SpriteRenderer r) { if (r) r.enabled = false; }
        void Pose(SpriteRenderer r, AnimationClip clip, Vector2 position, float time, bool loop = false)
        {
            if (!r || !clip) return;
            r.enabled = true; r.color = Color.white;
            r.transform.localPosition = new Vector3(position.x,position.y,0);
            if (tracks != null) foreach (var track in tracks)
            {
                if (track.clip != clip || track.frames == null || track.frames.Length == 0) continue;
                float phase = loop ? Mathf.Repeat(Mathf.Max(0,time),clip.length) : Mathf.Max(0,time);
                int index = 0;
                while (index+1 < track.frames.Length && track.times[index+1] <= phase+.00001f) index++;
                r.sprite = track.frames[index]; r.flipX = track.flipX; break;
            }
            r.sortingOrder = 1000-Mathf.RoundToInt(position.y*100);
        }
        static float Lunge(float time)
        {
            float p = Mathf.Repeat(time,1);
            return p < .45f ? Mathf.Sin(p/.45f*Mathf.PI)*.32f : 0;
        }
        void DeadWolves(float time)
        {
            if (time >= 4.8f) Pose(wolfA,wolfDieLeft,WolfAAt+new Vector2(.12f,0),time-4.8f);
            if (time >= 7.6f) Pose(wolfB,wolfDieLeft,WolfBAt+new Vector2(.15f,0),time-7.6f);
            if (time >= 8.4f)
            {
                float alpha = Mathf.Clamp01((HealingStart-time)/.8f);
                wolfA.color = wolfB.color = new Color(1,1,1,alpha);
                wolfA.enabled = wolfB.enabled = alpha > 0;
            }
        }
        void HurtDog(float time)
        {
            Pose(dog,wounded,DogAt,time,true);
        }

        public void Sample(float time)
        {
            Elapsed = Mathf.Clamp(float.IsFinite(time) ? time : 0,0,Duration); float t = Elapsed;
            Hide(hunter); Hide(dog); Hide(wolfA); Hide(wolfB); Hide(healing);
            if (t < 2)
            {
                CurrentBeat = Beat.Encounter; HurtDog(t);
                Pose(wolfA,wolfAttackRight,WolfAAt+new Vector2(1,-.55f)*Lunge(t),t,true);
                Pose(wolfB,wolfAttackLeft,WolfBAt+new Vector2(-1,-.55f)*Lunge(t+.5f),t+.3f,true);
            }
            else if (t < 3.4f)
            {
                CurrentBeat = Beat.Discovery; HurtDog(t);
                Pose(wolfA,wolfAttackRight,WolfAAt+new Vector2(1,-.55f)*Lunge(t),t,true);
                Pose(wolfB,wolfAttackLeft,WolfBAt+new Vector2(-1,-.55f)*Lunge(t+.5f),t,true);
                Pose(hunter,hunterRunRight,Vector2.Lerp(new Vector2(-3.8f,-.05f),new Vector2(-2.15f,-.05f),(t-2)/1.4f),t-2,true);
            }
            else if (t < 5.4f)
            {
                CurrentBeat = Beat.Combat; HurtDog(t);
                Pose(hunter,hunterAttackRight,new Vector2(-2.15f,-.05f),t-3.4f,true);
                if (t < 4.8f) Pose(wolfA,Mathf.Repeat(t-3.4f,.6f)<.3f ? wolfAttackLeft : wolfHurtLeft,WolfAAt+Vector2.right*(Mathf.Abs(Mathf.Sin((t-3.4f)*8))*.07f),t,true);
                Pose(wolfB,wolfAttackLeft,WolfBAt+Vector2.left*Lunge(t+.5f),t,true);
            }
            else if (t < 6.2f)
            {
                CurrentBeat = Beat.Combat; HurtDog(t);
                float p = (t-5.4f)/.8f;
                Pose(hunter,hunterRunRight,Vector2.Lerp(new Vector2(-2.15f,-.05f),new Vector2(.55f,.15f),p)+Vector2.up*(Mathf.Sin(p*Mathf.PI)*.6f),t,true);
                Pose(wolfB,wolfAttackLeft,WolfBAt,t,true);
            }
            else if (t < 8.2f)
            {
                CurrentBeat = Beat.Combat; HurtDog(t);
                Pose(hunter,hunterAttackRight,new Vector2(.55f,.15f),t-6.2f,true);
                if (t < 7.6f) Pose(wolfB,Mathf.Repeat(t-6.2f,.6f)<.3f ? wolfAttackLeft : wolfHurtLeft,WolfBAt+Vector2.right*(Mathf.Abs(Mathf.Sin((t-6.2f)*8))*.07f),t,true);
            }
            else if (t < HealingStart)
            {
                CurrentBeat = Beat.Combat; HurtDog(t);
                Pose(hunter,hunterWalkLeft,Vector2.Lerp(new Vector2(.55f,.15f),new Vector2(-.68f,-.5f),t-8.2f),t,true);
            }
            else if (t < RecoveryStart)
            {
                CurrentBeat = Beat.Healing;
                Pose(healing,bandage,DogAt-new Vector2(.35f,0),t-HealingStart);
            }
            else if (t < HomewardStart)
            {
                CurrentBeat = Beat.Recovery;
                Pose(hunter,hunterIdleRight,new Vector2(-.68f,-.5f),0);
                Pose(dog,recover,DogAt,t-RecoveryStart);
            }
            else if (t < 17.6f)
            {
                CurrentBeat = Beat.Homeward; float p = (t-HomewardStart)/5;
                Pose(hunter,hunterWalkLeft,Vector2.Lerp(new Vector2(-.68f,-.5f),new Vector2(-6.3f,-.5f),p),t-HomewardStart,true);
                Pose(dog,dogWalk,Vector2.Lerp(DogAt,new Vector2(-5.25f,-.5f),p),t-HomewardStart,true);
            }
            else
            {
                CurrentBeat = Beat.Home;
                Pose(hunter,hunterIdleLeft,new Vector2(-6.3f,-.5f),0);
                Pose(dog,dogIdle,new Vector2(-5.25f,-.5f),0);
            }
            DeadWolves(t);
        }
    }
}
