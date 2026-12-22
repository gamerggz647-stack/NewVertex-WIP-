// All movement numbers live here.
public partial class Player
{
    const float Radius = .4f, Skin = .0005f, Gravity = 28;
    const float Run = 8, Sprint = 13, Crouch = 4;
    const float JumpPower = 20, AirJumpPower = 10, GasBoost = 23.3f;
    const float Soft_Cap_Start = 120, halfStep = 60, DoubleTapWindow = .28f;
    static readonly bool HoldToJumpHigher = false;   // true = variable jump height
    public const int AirJumpCapacity = 3;
    static readonly Vector3 Spawn = new(0, 1, 10);
}
