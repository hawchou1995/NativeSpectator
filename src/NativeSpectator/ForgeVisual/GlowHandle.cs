using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class GlowHandle : IDisposable
{
	private readonly Material[] _materials;

	private readonly bool[] _hdr;

	private readonly (Renderer Renderer, Material[] Shared)[] _owners;

	public Color Colour { get; private set; }

	public int Materials => _materials.Length;

	internal GlowHandle(Material[] materials, (Renderer, Material[])[] owners)
	{
		_materials = materials;
		_hdr = Array.ConvertAll(materials, (Material material) => Glow.IsHdr(material, "_EmissiveColor"));
		_owners = owners;
	}

	public void Set(Color hdr)
	{
		Colour = hdr;
		Color color = new Color(ColourSpace.ToSrgb(hdr.r), ColourSpace.ToSrgb(hdr.g), ColourSpace.ToSrgb(hdr.b), hdr.a);
		for (int i = 0; i < _materials.Length; i++)
		{
			Material material = _materials[i];
			if (material != null && !material.WasCollected)
			{
				material.SetColor(Glow.EmissiveColor, _hdr[i] ? hdr : color);
			}
		}
	}

	public void Dispose()
	{
		(Renderer, Material[])[] owners = _owners;
		for (int i = 0; i < owners.Length; i++)
		{
			var (renderer, array) = owners[i];
			if (renderer != null && !renderer.WasCollected)
			{
				renderer.sharedMaterials = array;
			}
		}
		Material[] materials = _materials;
		foreach (Material material in materials)
		{
			if (material != null && !material.WasCollected)
			{
				UnityEngine.Object.Destroy(material);
			}
		}
	}
}
