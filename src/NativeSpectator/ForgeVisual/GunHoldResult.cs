using System.Numerics;

namespace ForgeVisual;

public readonly record struct GunHoldResult(float Scale, Vector3 Origin, GunFrame Right, GunFrame Left, float ShownLength);
