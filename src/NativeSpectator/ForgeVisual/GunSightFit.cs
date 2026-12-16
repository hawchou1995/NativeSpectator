using System.Collections.Generic;
using System.Numerics;

namespace ForgeVisual;

public sealed record GunSightFit(string Sight, Vector3 At, IReadOnlyList<string> Replace);
