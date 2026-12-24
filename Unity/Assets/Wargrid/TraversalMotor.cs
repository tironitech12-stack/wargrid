using UnityEngine;

namespace Wargrid {
public enum TraversalKind { None, Vault, Window, Climb }

internal sealed class TraversalMotor {
    public const float CompactHeight=1.05f, StandingHeight=1.87f;
    const float Reach=.96f, LipClearance=.075f, MaxLedge=2.35f;
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    Vector3 start,lift,over,end,hang;
    float duration,elapsed;
    public TraversalKind Kind{get;private set;}
    public Vector3 Contact{get;private set;}
    public Vector3 Forward{get;private set;}
    public float Progress=>duration>0f?Mathf.Clamp01(elapsed/duration):0f;

    public bool TryStart(CharacterController motor,Vector3 heading,bool grounded){
        var feet=motor.transform.position;
        var probe=feet+Vector3.up*.46f;
        // Some grab attempts are already above the bottom of the obstacle.
        if(!Physics.Raycast(probe,heading,out var face,Reach,Morro.Mask,Ignore)&&
           !Physics.Raycast(feet+Vector3.up*.94f,heading,out face,Reach,Morro.Mask,Ignore))return false;
        if(Mathf.Abs(face.normal.y)>.25f)return false;
        var forward=Vector3.ProjectOnPlane(-face.normal,Vector3.up).normalized;
        if(Vector3.Dot(heading,forward)<.72f)return false;
        var wall=new Vector3(face.point.x,feet.y,face.point.z);
        if(!Down(wall+forward*.10f+Vector3.up*(MaxLedge+.025f),MaxLedge-.25f,out var lip))return false;
        float rise=lip.point.y-feet.y;
        if(rise<.38f||rise>MaxLedge)return false;
        var contact=wall+Vector3.up*rise;
        bool lintel=Physics.Raycast(contact-forward*.30f+Vector3.up*1.55f,forward,.68f,Morro.Mask,Ignore);
        if(grounded&&rise<=1.30f){
            for(int i=0;i<4;i++){
                var far=contact+forward*(.80f+i*.23f);
                if(!Down(far+Vector3.up*LipClearance,rise+1.40f,out var landing)||landing.point.y>lip.point.y-.24f)continue;
                if(SetPlan(motor,lintel?TraversalKind.Window:TraversalKind.Vault,forward,contact,landing.point+Vector3.up*.045f))return true;
            }
        }
        if(lintel||rise<.78f)return false;
        var onto=contact+forward*.55f;
        if(!Down(onto+Vector3.up*.10f,.24f,out var top)||Mathf.Abs(top.point.y-contact.y)>.12f)return false;
        return SetPlan(motor,TraversalKind.Climb,forward,contact,top.point+Vector3.up*.045f);
    }

    bool SetPlan(CharacterController motor,TraversalKind kind,Vector3 forward,Vector3 contact,Vector3 landing){
        var feet=motor.transform.position;
        var raised=new Vector3(feet.x,contact.y+LipClearance,feet.z);
        var across=new Vector3(landing.x,raised.y,landing.z);
        if(!Clear(motor,landing,StandingHeight)||!Sweep(motor,feet,raised)||!Sweep(motor,raised,across)||!Sweep(motor,across,landing))return false;
        Kind=kind;Forward=forward;Contact=contact;
        start=feet;lift=raised;over=across;end=landing;
        hang=new Vector3(feet.x,Mathf.Max(feet.y,contact.y-1.20f),feet.z);
        elapsed=0f;duration=kind==TraversalKind.Climb?.89f:kind==TraversalKind.Window?.66f:.53f;
        return true;
    }

    public bool Step(CharacterController motor,float dt){
        elapsed+=dt;
        float t=Progress;
        var next=Kind==TraversalKind.Climb&&t<.26f?
            Blend(start,hang,0f,.16f,t):t<.46f?
            Blend(Kind==TraversalKind.Climb?hang:start,lift,Kind==TraversalKind.Climb?.26f:0f,.46f,t):
            t<.79f?Blend(lift,over,.46f,.79f,t):Blend(over,end,.79f,1f,t);
        // Split long frames at phase boundaries so the controller cannot cut through a sill.
        float previous=Mathf.Clamp01((elapsed-dt)/duration);
        if(Kind==TraversalKind.Climb&&previous<.26f&&t>=.26f&&!MoveTo(motor,hang))return Stop();
        if(previous<.46f&&t>=.46f&&!MoveTo(motor,lift))return Stop();
        if(previous<.79f&&t>=.79f&&!MoveTo(motor,over))return Stop();
        if(!MoveTo(motor,next))return Stop();
        if(t<1f)return true;
        return Stop();
    }

    bool Stop(){Kind=TraversalKind.None;return false;}
    static bool MoveTo(CharacterController motor,Vector3 next){
        var delta=next-motor.transform.position;
        if(delta.sqrMagnitude>.000001f)motor.Move(delta);
        return (motor.transform.position-next).sqrMagnitude<.0036f;
    }
    static Vector3 Blend(Vector3 a,Vector3 b,float from,float to,float t)=>Vector3.Lerp(a,b,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(from,to,t)));
    static bool Down(Vector3 from,float depth,out RaycastHit hit)=>Physics.Raycast(from,Vector3.down,out hit,depth,Morro.Mask,Ignore)&&hit.normal.y>.6f;
    static void Capsule(CharacterController motor,Vector3 feet,float height,out Vector3 a,out Vector3 b,out float radius){
        radius=motor.radius-.01f;
        a=feet+Vector3.up*(radius+.025f);b=feet+Vector3.up*(height-radius);
    }
    public static bool Clear(CharacterController motor,Vector3 feet,float height){
        Capsule(motor,feet,height,out var a,out var b,out var radius);
        return !Physics.CheckCapsule(a,b,radius,Morro.Mask,Ignore);
    }
    static bool Sweep(CharacterController motor,Vector3 from,Vector3 to){
        if(!Clear(motor,to,CompactHeight))return false;
        var delta=to-from;
        if(delta.sqrMagnitude<.000001f)return true;
        Capsule(motor,from,CompactHeight,out var a,out var b,out var radius);
        return !Physics.CapsuleCast(a,b,radius,delta.normalized,delta.magnitude,Morro.Mask,Ignore);
    }
}
}
