using UnityEngine;

/// <summary>A jaw hanging by one side. A gun or hand under it lifts it. Pushed down past where it can open, it rips off.</summary>
public class JawFlap : MonoBehaviour
{
    public GoreDummy owner; float push;
    void OnCollisionStay(Collision c)
    {
        if (!owner || owner.JawOff || !c.rigidbody) return; var up = owner.parts[GoreDummy.Head].rb.transform.up; float y = 0; for (int k = 0; k < c.contactCount; k++) y += Vector3.Dot(c.GetContact(k).normal, up) / c.contactCount;
        if (y < -.3f && owner.JawAngle > GoreDummy.JawOpen - 12) { push += Time.fixedDeltaTime * 2; if (push > .2f) { owner.RipJaw(Vector3.down); foreach (var h in PlayerBody.Hands) if (h && h.held && h.held.rb == c.rigidbody) h.Buzz(1, .2f); } }
    }
    void FixedUpdate() => push = Mathf.Max(0, push - Time.fixedDeltaTime);
}
