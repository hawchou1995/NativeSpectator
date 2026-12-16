using System.Collections.Generic;

namespace ForgeVisual;

public sealed record ImportedFacingPart(int VertexStart, int VertexCount, float[] Pivot, float Yaw, IReadOnlyList<ImportedSubmesh> Submeshes);
