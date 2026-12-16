using UnityEngine;

namespace ForgeVisual;

public readonly record struct InstancedDraw(Mesh Mesh, Material?[] Materials, Matrix4x4 Local, bool[]? ShadowOnly = null);
