using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public sealed class ImportedModelPart
{
	internal Material[] Slots = Array.Empty<Material>();

	public Mesh Mesh { get; }

	public Vector3 Pivot { get; }

	public Quaternion Stand { get; }

	public IReadOnlyList<Material> Materials => Slots;

	public IReadOnlyList<ImportedSubmesh> Submeshes { get; }

	internal ImportedModelPart(Mesh mesh, Vector3 pivot, Quaternion stand, IReadOnlyList<ImportedSubmesh> runs)
	{
		Mesh = mesh;
		Pivot = pivot;
		Stand = stand;
		Submeshes = runs;
	}
}
