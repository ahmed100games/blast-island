using UnityEngine;

// Keeps a face mask sitting on the head bone without depending on how the rig's bones are
// oriented: the mask is placed in world space from the head bone's position and the character's
// facing direction, so it follows the head as the body moves and turns.
public class MaskFollower : MonoBehaviour {
    public Transform head;        // bone the mask rides on
    public Transform facing;      // the character root: its forward is the face direction
    public float forward = 0.075f; // metres in front of the head bone
    public float up = 0.055f;      // metres above the head bone
    public float scale = 0.85f;    // 1.0 = the asset's real-world size

    void LateUpdate() {
        if (head == null) return;
        Vector3 f = facing != null ? facing.forward : head.forward;
        f.y = 0f;
        if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
        f.Normalize();
        transform.position = head.position + f * forward + Vector3.up * up;
        transform.rotation = Quaternion.LookRotation(f, Vector3.up);
        transform.localScale = Vector3.one * scale;
    }
}
