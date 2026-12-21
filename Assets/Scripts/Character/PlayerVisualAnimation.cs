using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerVisualAnimation : MonoBehaviour
{
    [Serializable]
    private struct BodyFrame
    {
        public Sprite Sprite;
        public Vector2 ScarfAnchor;
        public Vector2 AlignmentAnchor;
        public float AirCenterY;
    }

    private enum Pose
    {
        Idle,
        Run,
        Climb,
        Takeoff,
        Air,
        LandContact,
        Land,
        Freeze,
        Thaw
    }

    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private CapsuleCollider2D bodyCollider;
    [SerializeField] private PlayerScarfRig scarf;
    [SerializeField] private BodyFrame idle;
    [SerializeField] private BodyFrame[] run;
    [SerializeField] private BodyFrame[] climb;
    [SerializeField] private BodyFrame[] takeoff;
    [SerializeField] private BodyFrame[] air;
    [SerializeField] private BodyFrame[] land;
    [SerializeField] private Sprite[] freeze;
    [SerializeField] private Sprite[] thaw;
    [SerializeField, Min(0.01f)] private float runFrameSeconds = 0.075f;
    [SerializeField, Min(0.01f)] private float climbFrameSeconds = 0.1f;
    [SerializeField, Min(0.01f)] private float takeoffFrameSeconds = 0.045f;
    [SerializeField, Min(0.01f)] private float landFrameSeconds = 0.06f;
    [SerializeField, Min(0.01f)] private float frostFrameSeconds = 0.09f;
    [SerializeField, Min(0.01f)] private float apexSpeed = 0.8f;
    [SerializeField, Min(0.01f)] private float runPoseScale = 1.2f;
    [SerializeField, Min(0.01f)] private float jumpPoseScale = 1.25f;
    [SerializeField] private Rect frostFrameBounds = new Rect(-0.63f, -0.53f, 0.97f, 0.97f);

    private Pose pose;
    private float poseTime;
    private bool facingLeft;
    private PlayerMovementState previousMovement;
    private BodyFrame lastBodyFrame;
    private Vector3 initialScale;
    private Vector3 initialPosition;

    internal Sprite IdleSprite => idle.Sprite;
    internal float RunScale => runPoseScale;
    internal float JumpScale => jumpPoseScale;
    internal float LandingDuration => land.Length * landFrameSeconds;

    internal Sprite GetRunSprite(float elapsed) => GetRunFrame(elapsed).Sprite;

    internal Sprite GetJumpSprite(float elapsed, float verticalVelocity)
    {
        if (verticalVelocity > 0f && elapsed < takeoff.Length * takeoffFrameSeconds)
            return takeoff[FrameIndex(takeoff.Length, takeoffFrameSeconds, elapsed)].Sprite;

        return GetAirFrame(verticalVelocity).Sprite;
    }

    internal Sprite GetLandingSprite(float elapsed) => land[FrameIndex(land.Length, landFrameSeconds, elapsed)].Sprite;

    private void Awake()
    {
        initialScale = spriteRenderer.transform.localScale;
        initialPosition = spriteRenderer.transform.localPosition;
        previousMovement = movement.CurrentState;
        ApplyBodyFrame(idle);
        scarf.SetVisible(false);
    }

    private void OnEnable()
    {
        movement.Respawned += ResetVisual;
    }

    private void OnDisable()
    {
        movement.Respawned -= ResetVisual;
    }

    private void LateUpdate()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            return;
        }

        Vector2 velocity = body.velocity;
        PlayerMovementState currentMovement = movement.CurrentState;
        if (currentMovement == PlayerMovementState.Climbing)
            facingLeft = movement.ClimbFacingLeft;
        else
            UpdateFacing(velocity.x);
        Pose nextPose = ResolvePose(currentMovement);
        if (nextPose != pose)
        {
            poseTime = 0f;
        }
        else if (pose != Pose.Climb)
        {
            poseTime += deltaTime;
        }
        else if (!Mathf.Approximately(velocity.y, 0f))
        {
            poseTime = Mathf.Repeat(poseTime + Mathf.Sign(velocity.y) * deltaTime, climb.Length * climbFrameSeconds);
        }
        pose = nextPose;
        previousMovement = currentMovement;

        bool useFrostSprite = pose == Pose.Freeze || pose == Pose.Thaw;
        spriteRenderer.flipX = facingLeft;
        scarf.SetVisible(!useFrostSprite);
        if (useFrostSprite)
        {
            ApplyFrostFrame();
            return;
        }

        bool scaleJumpSprite = pose is Pose.Takeoff or Pose.Air or Pose.LandContact or Pose.Land;
        float visualScale = pose == Pose.Run ? runPoseScale : (scaleJumpSprite ? jumpPoseScale : 1f);
        spriteRenderer.transform.localScale = new Vector3(
            initialScale.x * visualScale, initialScale.y * visualScale, initialScale.z);
        BodyFrame frame = GetBodyFrame(velocity.y);
        ApplyBodyFrame(frame);
        lastBodyFrame = frame;
        scarf.Move(frame.ScarfAnchor, velocity, facingLeft, deltaTime);
    }

    private void ApplyFrostFrame()
    {
        Transform visual = spriteRenderer.transform;
        Transform colliderTransform = bodyCollider.transform;
        Vector3 colliderCenter = visual.parent.InverseTransformPoint(colliderTransform.TransformPoint(bodyCollider.offset));
        Vector3 colliderHeight = visual.parent.InverseTransformVector(
            colliderTransform.TransformVector(Vector3.up * bodyCollider.size.y));
        float scale = Mathf.Abs(colliderHeight.y) / frostFrameBounds.height;
        visual.localScale = new Vector3(scale, scale, initialScale.z);

        Vector2 iceCenter = frostFrameBounds.center * scale;
        colliderCenter.x -= facingLeft ? -iceCenter.x : iceCenter.x;
        colliderCenter.y -= iceCenter.y;
        colliderCenter.z = initialPosition.z;
        visual.localPosition = colliderCenter;

        Sprite[] strip = pose == Pose.Freeze ? freeze : thaw;
        spriteRenderer.sprite = strip[FrameIndex(strip.Length, frostFrameSeconds, poseTime)];
    }

    private void ApplyBodyFrame(BodyFrame frame)
    {
        Vector2 colliderAnchor = bodyCollider.offset;
        Vector2 frameAnchor = frame.AlignmentAnchor;
        if (pose == Pose.Climb)
            colliderAnchor.x += (facingLeft ? -0.5f : 0.5f) * bodyCollider.size.x;
        else if (pose is Pose.Takeoff or Pose.Air)
            frameAnchor.y = frame.AirCenterY;
        else
            colliderAnchor.y -= bodyCollider.size.y * 0.5f;

        Transform visual = spriteRenderer.transform;
        Vector3 anchor = visual.parent.InverseTransformPoint(bodyCollider.transform.TransformPoint(colliderAnchor));
        Vector3 frameOffset = Vector3.Scale(frameAnchor, visual.localScale);
        anchor.x -= facingLeft ? -frameOffset.x : frameOffset.x;
        anchor.y -= frameOffset.y;
        anchor.z = initialPosition.z;
        visual.localPosition = anchor;
        spriteRenderer.sprite = frame.Sprite;
    }

    private Pose ResolvePose(PlayerMovementState state)
    {
        if (movement.IsFrozen)
        {
            return Pose.Freeze;
        }

        if (pose == Pose.Freeze || (pose == Pose.Thaw && poseTime < thaw.Length * frostFrameSeconds))
        {
            return Pose.Thaw;
        }

        if (state == PlayerMovementState.Climbing)
        {
            return climb is { Length: > 0 } ? Pose.Climb : Pose.Air;
        }

        if (IsAirborne(state))
        {
            bool justStartedRising = state == PlayerMovementState.Rising && !IsAirborne(previousMovement)
                && previousMovement != PlayerMovementState.Climbing;
            bool finishingTakeoff = state == PlayerMovementState.Rising && pose == Pose.Takeoff
                && poseTime < takeoff.Length * takeoffFrameSeconds;
            return justStartedRising || finishingTakeoff ? Pose.Takeoff : Pose.Air;
        }

        if (movement.HasGroundSupport)
        {
            if (IsAirborne(previousMovement))
                return pose is Pose.Takeoff or Pose.Air ? Pose.LandContact : Pose.Land;
            if (pose == Pose.LandContact || (pose == Pose.Land && poseTime < LandingDuration))
                return Pose.Land;
        }

        return state == PlayerMovementState.Running ? Pose.Run : Pose.Idle;
    }

    private BodyFrame GetBodyFrame(float verticalVelocity)
    {
        switch (pose)
        {
            case Pose.Run:
                return GetRunFrame(poseTime);
            case Pose.Climb:
                return climb[FrameIndex(climb.Length, climbFrameSeconds, poseTime)];
            case Pose.Takeoff:
                return takeoff[FrameIndex(takeoff.Length, takeoffFrameSeconds, poseTime)];
            case Pose.Air:
                return GetAirFrame(verticalVelocity);
            case Pose.LandContact:
                return lastBodyFrame;
            case Pose.Land:
                return land[FrameIndex(land.Length, landFrameSeconds, poseTime)];
            default:
                return idle;
        }
    }

    private BodyFrame GetRunFrame(float elapsed)
    {
        float loopTime = Mathf.Repeat(elapsed, run.Length * runFrameSeconds);
        return run[FrameIndex(run.Length, runFrameSeconds, loopTime)];
    }

    private BodyFrame GetAirFrame(float verticalVelocity)
    {
        return air[verticalVelocity > apexSpeed ? 0 : verticalVelocity < -apexSpeed ? 2 : 1];
    }

    private void UpdateFacing(float horizontalVelocity)
    {
        if (Mathf.Abs(horizontalVelocity) > 0.01f)
        {
            facingLeft = horizontalVelocity < 0f;
        }
        else if (movement.FacingDirection == PlayerFacingDirection.Left
            || movement.FacingDirection == PlayerFacingDirection.Right)
        {
            facingLeft = movement.FacingDirection == PlayerFacingDirection.Left;
        }
    }

    private static int FrameIndex(int length, float seconds, float elapsed)
    {
        return Mathf.Min((int)(elapsed / seconds), length - 1);
    }

    private void ResetVisual()
    {
        pose = Pose.Idle;
        poseTime = 0f;
        previousMovement = movement.CurrentState;
        scarf.ResetMotion();
    }

    private static bool IsAirborne(PlayerMovementState state)
    {
        return state == PlayerMovementState.Rising || state == PlayerMovementState.Falling;
    }
}
