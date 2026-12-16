using UnityEngine;

namespace ForgeVisual;

public sealed class SurfaceSplit
{
	public Mesh Source { get; }

	public Mesh Result { get; }

	public int[] OriginSubMesh { get; }

	public int[] Group { get; }

	public SurfaceSplit? Shadow { get; internal set; }

	public GameObject? ShadowObject { get; internal set; }

	internal SurfaceSplit(Mesh source, Mesh result, int[] originSubMesh, int[] group)
	{
		Source = source;
		Result = result;
		OriginSubMesh = originSubMesh;
		Group = group;
	}

	public void Destroy()
	{
		if (ShadowObject != null)
		{
			Object.Destroy(ShadowObject);
		}
		Shadow?.Destroy();
		if (Result != null)
		{
			Object.Destroy(Result);
		}
	}
}
