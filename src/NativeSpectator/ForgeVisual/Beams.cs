using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class Beams
{
	private static readonly PooledBodies<Beam> Pool = new PooledBodies<Beam>();

	public static Beam? Create(Color colour, BeamStyle style)
	{
		Material material = Shaders.Marker();
		if (material == null)
		{
			return null;
		}
		Beam beam = Pool.Reuse(Usable) ?? Make(material);
		beam.Begin(style ?? new BeamStyle(), colour);
		Pool.Add(beam);
		return beam;
	}

	private static Beam Make(Material material)
	{
		GameObject gameObject = new GameObject("ForgeVisual.Beam");
		Object.DontDestroyOnLoad(gameObject);
		GameObject gameObject2 = new GameObject("flare");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.AddComponent<MeshFilter>().sharedMesh = Shaders.Quad();
		MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		LineRenderer glow = Line(gameObject, "glow", material);
		LineRenderer core = Line(gameObject, "core", material);
		return new Beam(gameObject, core, glow, meshRenderer);
	}

	internal static LineRenderer Line(GameObject parent, string name, Material material)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.sharedMaterial = material;
		lineRenderer.useWorldSpace = true;
		lineRenderer.textureMode = LineTextureMode.Stretch;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		lineRenderer.receiveShadows = false;
		lineRenderer.numCapVertices = 0;
		lineRenderer.positionCount = 2;
		return lineRenderer;
	}

	internal static void Release(Beam beam)
	{
		if (Pool.Release(beam, delegate(Beam b)
		{
			b.Hide();
		}, Usable(beam)))
		{
			beam.Live = false;
		}
	}

	private static bool Usable(Beam beam)
	{
		if (beam.Object != null)
		{
			return !beam.Object.WasCollected;
		}
		return false;
	}

	internal static void TickAll(float now)
	{
		for (int num = Pool.LiveCount - 1; num >= 0; num--)
		{
			Beam beam = Pool[num];
			if (!Usable(beam))
			{
				beam.Live = false;
				Pool.RemoveAt(num);
			}
			else
			{
				beam.Draw(now);
			}
		}
	}

	internal static void ClearAll()
	{
		for (int num = Pool.LiveCount - 1; num >= 0; num--)
		{
			Release(Pool[num]);
		}
	}
}
