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
    }

    private enum Pose
    {
        Idle,
        Run,
        Takeoff,
        Air,
        Land,
        Freeze,
        Thaw
    }

    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private PlayerScarfRig scarf;
    [SerializeField] private BodyFrame idle;
    [SerializeField] private BodyFrame[] run;
    [SerializeField] private BodyFrame[] takeoff;
    [SerializeField] private BodyFrame[] air;
    [SerializeField] private BodyFrame[] land;
    [SerializeField] private Sprite[] freeze;
    [SerializeField] private Sprite[] thaw;
    [SerializeField, Min(0.01f)] private float runFrameSeconds = 0.075f;
    [SerializeField, Min(0.01f)] private float takeoffFrameSeconds = 0.045f;
    [SerializeField, Min(0.01f)] private float landFrameSeconds = 0.06f;
    [SerializeField, Min(0.01f)] private float frostFrameSeconds = 0.09f;
    [SerializeField, Min(0.01f)] private float apexSpeed = 0.8f;
    [SerializeField, Min(0.01f)] private float runPoseScale = 1.2f;
    [SerializeField, Min(0.01f)] private float jumpPoseScale = 1.25f;
    [SerializeField] private Vector2 frostPoseOffset = new Vector2(0.0395f, 0.10665f);

    private Pose pose;
    private float poseTime;
    private bool facingLeft;
    private PlayerMovementState previousMovement;
    private Vector3 initialScale;
    private Vector3 initialPosition;

    private void Awake()
    {
        initialScale = spriteRenderer.transform.localScale;
        initialPosition = spriteRenderer.transform.localPosition;
        previousMovement = movement.CurrentState;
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
        UpdateFacing(velocity.x);
        Pose nextPose = ResolvePose(currentMovement);
        poseTime = nextPose == pose ? poseTime + deltaTime : 0f;
        pose = nextPose;
        previousMovement = currentMovement;

        bool useFrostSprite = pose == Pose.Freeze || pose == Pose.Thaw;
        bool scaleJumpSprite = pose == Pose.Takeoff || pose == Pose.Air || pose == Pose.Land || useFrostSprite;
        float visualScale = pose == Pose.Run ? runPoseScale : (scaleJumpSprite ? jumpPoseScale : 1f);
        spriteRenderer.flipX = facingLeft;
        spriteRenderer.transform.localScale = new Vector3(
            initialScale.x * visualScale, initialScale.y * visualScale, initialScale.z);
        Vector2 frostOffset = new Vector2(facingLeft ? -frostPoseOffset.x : frostPoseOffset.x, frostPoseOffset.y);
        spriteRenderer.transform.localPosition = initialPosition + (useFrostSprite ? (Vector3)frostOffset : Vector3.zero);

        scarf.SetVisible(!useFrostSprite);
        if (useFrostSprite)
        {
            Sprite[] strip = pose == Pose.Freeze ? freeze : thaw;
            spriteRenderer.sprite = strip[FrameIndex(strip.Length, frostFrameSeconds)];
            return;
        }

        BodyFrame frame = GetBodyFrame(velocity.y);
        spriteRenderer.sprite = frame.Sprite;
        scarf.Move(frame.ScarfAnchor, velocity, facingLeft, deltaTime);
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
            return Pose.Air;
        }

        if (IsAirborne(state))
        {
            bool justStartedRising = state == PlayerMovementState.Rising && !IsAirborne(previousMovement)
                && previousMovement != PlayerMovementState.Climbing;
            bool finishingTakeoff = state == PlayerMovementState.Rising && pose == Pose.Takeoff
                && poseTime < takeoff.Length * takeoffFrameSeconds;
            return justStartedRising || finishingTakeoff ? Pose.Takeoff : Pose.Air;
        }

        if (movement.HasGroundSupport && (IsAirborne(previousMovement)
            || (pose == Pose.Land && poseTime < land.Length * landFrameSeconds)))
        {
            return Pose.Land;
        }

        return state == PlayerMovementState.Running ? Pose.Run : Pose.Idle;
    }

    private BodyFrame GetBodyFrame(float verticalVelocity)
    {
        switch (pose)
        {
            case Pose.Run:
                int runFrame = (int)(Mathf.Repeat(poseTime, run.Length * runFrameSeconds) / runFrameSeconds);
                return run[Mathf.Min(runFrame, run.Length - 1)];
            case Pose.Takeoff:
                return takeoff[FrameIndex(takeoff.Length, takeoffFrameSeconds)];
            case Pose.Air:
                return air[verticalVelocity > apexSpeed ? 0 : verticalVelocity < -apexSpeed ? 2 : 1];
            case Pose.Land:
                return land[FrameIndex(land.Length, landFrameSeconds)];
            default:
                return idle;
        }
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

    private int FrameIndex(int length, float seconds)
    {
        return Mathf.Min((int)(poseTime / seconds), length - 1);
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
