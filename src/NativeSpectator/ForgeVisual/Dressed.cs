using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public sealed class Dressed
{
	private readonly List<Renderer> _hidden;

	public GameObject Native { get; }

	public GameObject Look { get; }

	public float Scale { get; }

	public int Hidden => _hidden.Count;

	public bool Alive
	{
		get
		{
			if (Native != null && !Native.WasCollected && Look != null)
			{
				return !Look.WasCollected;
			}
			return false;
		}
	}

	internal Dressed(GameObject native, GameObject look, List<Renderer> hidden, float scale)
	{
		Native = native;
		Look = look;
		_hidden = hidden;
		Scale = scale;
	}

	public int HideLate()
	{
		if (!Alive)
		{
			return 0;
		}
		int count = _hidden.Count;
		Transform look = Look.transform;
		Models.HideRenderers(Native.transform, (Renderer renderer) => !Models.IsMesh(renderer) || renderer.transform.IsChildOf(look), _hidden);
		return _hidden.Count - count;
	}

	public void Undo()
	{
		Models.ShowRenderers(_hidden);
		if (Look != null && !Look.WasCollected)
		{
			Object.Destroy(Look);
		}
	}
}
