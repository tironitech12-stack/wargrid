using UnityEngine;

namespace Wargrid {
public sealed partial class OperatorPresentation {
    // Both team prefabs use OperadorWargridController. Keep its original state machine.
    public void Pose(float lookPitch,bool ads,float speed,float dt){
        UpdateWeapon(dt);
        pitch=lookPitch;aiming=ads;kick=Mathf.MoveTowards(kick,0f,dt*5f);
        bool airPose=owner.Airborne||owner.LandingTime>0f;
        rig.SetFloat("Speed",owner.Airborne?0f:speed);
        rig.SetBool("IsCrouching",owner.low&&!airPose);
        crouchPose?.Update(owner.low&&!airPose,!owner.Airborne,owner.replicaVelocity!=Vector3.zero?owner.replicaVelocity:owner.motor.velocity,dt);
    }
    public void Fire(){kick=1f;}
}
}
