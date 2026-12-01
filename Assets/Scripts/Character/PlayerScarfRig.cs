using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerScarfRig : MonoBehaviour
{
    [SerializeField] private Transform[] bones;
    [SerializeField, Min(0.01f)] private float responseTime = 0.075f;
    [SerializeField, Min(0f)] private float tipDelay = 0.055f;
    [SerializeField, Min(0f)] private float verticalDrag = 0.6f;
    [SerializeField, Min(0f)] private float horizontalDrag = 0.8f;
    [SerializeField, Min(0f)] private float velocityChangeInfluence = 0.35f;
    [SerializeField, Min(0.01f)] private float restTrail = 2f;
    [SerializeField, Min(0f)] private float restDrop = 2.2f;

    private float[] angles;
    private float[] angularVelocities;
    private Vector2 lastVelocity;
    private bool hasMotionSample;
    private bool wasFacingLeft;

    private void Awake()
    {
        angles = new float[bones.Length];
        angularVelocities = new float[bones.Length];
    }

    internal void SetVisible(bool visible)
    {
        if (bones[0].gameObject.activeSelf != visible)
        {
            bones[0].gameObject.SetActive(visible);
            ResetMotion();
        }
    }

    internal void ResetMotion()
    {
        hasMotionSample = false;
    }

    internal void Move(Vector2 anchor, Vector2 velocity, bool facingLeft, float deltaTime)
    {
        float side = facingLeft ? -1f : 1f;
        Transform rootBone = bones[0];
        rootBone.localPosition = new Vector3(anchor.x * side, anchor.y, rootBone.localPosition.z);
        rootBone.localScale = new Vector3(side, 1f, 1f);
        bool startMotion = !hasMotionSample || facingLeft != wasFacingLeft;
        Vector2 motionChange = startMotion ? Vector2.zero : velocity - lastVelocity;
        lastVelocity = velocity;
        wasFacingLeft = facingLeft;
        hasMotionSample = true;

        float trailing = restTrail + Mathf.Abs(velocity.x) * horizontalDrag
            + motionChange.x * side * velocityChangeInfluence;
        float drop = restDrop + velocity.y * verticalDrag + motionChange.y * velocityChangeInfluence;
        float target = Mathf.Atan2(drop, Mathf.Max(0.25f, trailing)) * Mathf.Rad2Deg;
        for (int i = 0; i < bones.Length; i++)
        {
            float parentAngle = i == 0 ? 0f : angles[i - 1];
            float desiredAngle = i == 0 ? target : parentAngle;
            if (startMotion)
            {
                angles[i] = desiredAngle;
                angularVelocities[i] = 0f;
            }
            else
            {
                angles[i] = Mathf.SmoothDampAngle(angles[i], desiredAngle, ref angularVelocities[i],
                    responseTime + i * tipDelay, Mathf.Infinity, deltaTime);
            }

            float jointAngle = Mathf.DeltaAngle(parentAngle, angles[i]);
            bones[i].localRotation = Quaternion.Euler(0f, 0f, i == 0 ? side * jointAngle : jointAngle);
        }
    }
}
