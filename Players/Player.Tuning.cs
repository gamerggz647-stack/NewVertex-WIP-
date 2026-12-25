// All movement numbers live here.
public partial class Player
{
    // body
    const float Radius = .4f, Skin = .0005f, Gravity = 28;
    const float StepHeight = 1.1f;          // ledges this low are walked up

    // ground
    const float Run = 8, Sprint = 13, Crouch = 4;
    const float LandGrace = .1f;            // seconds without friction after landing
    const float SlideStartSpeed = 10.5f, SlideBoost = 3, SlideBoostBelow = 20;

    // jumps and wall run
    const float JumpPower = 20, AirJumpPower = 15;
    const float CoyoteTime = .12f, JumpBuffer = .12f, WallRunTime = 1.6f;
    public const int AirJumpCapacity = 3;

    // gas
    const float GasMax = 100, GroundRegen = 40, AirRegen = 6;


    // hooks
    const float HookRange = 250, HookSpeed = 500;
    const float ThrustAccel = 45;           // how hard the gas pushes
    const float SteerRate = 3;              // how fast gas turns you (higher = sharper)
    const float BrakeBoost = 1.7f;          // extra push when thrusting against your motion
    const float ThrustCost = 8, ThrustGravity = .4f, SwingControl = 14;

    // speed: above the start, gains halve every half step (no hard limit)
    const float SoftCapStart = 120, SoftCapHalfStep = 60;

    static readonly Vector3 Spawn = new(0, 1, 10);
}
