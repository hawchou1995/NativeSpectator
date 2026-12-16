using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class HeldSurfaces
{
	private readonly (Renderer Renderer, Il2CppReferenceArray<Material> World, Il2CppReferenceArray<Material> FirstPerson)[] _surfaces;

	private HeldSurfaces((Renderer, Il2CppReferenceArray<Material>, Il2CppReferenceArray<Material>)[] surfaces)
	{
		_surfaces = surfaces;
	}

	public static HeldSurfaces Of(params Transform?[] roots)
	{
		List<(Renderer, Il2CppReferenceArray<Material>, Il2CppReferenceArray<Material>)> list = new List<(Renderer, Il2CppReferenceArray<Material>, Il2CppReferenceArray<Material>)>();
		foreach (Transform transform in roots)
		{
			if (transform == null)
			{
				continue;
			}
			foreach (Renderer componentsInChild in transform.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (Models.IsMesh(componentsInChild))
				{
					Il2CppReferenceArray<Material> sharedMaterials = componentsInChild.sharedMaterials;
					Il2CppReferenceArray<Material> il2CppReferenceArray = new Il2CppReferenceArray<Material>(sharedMaterials.Length);
					for (int j = 0; j < sharedMaterials.Length; j++)
					{
						il2CppReferenceArray[j] = LitMaterial.FirstPerson(sharedMaterials[j]);
					}
					list.Add((componentsInChild, sharedMaterials, il2CppReferenceArray));
				}
			}
		}
		return new HeldSurfaces(list.ToArray());
	}

	public void Show(bool firstPerson)
	{
		(Renderer, Il2CppReferenceArray<Material>, Il2CppReferenceArray<Material>)[] surfaces = _surfaces;
		for (int i = 0; i < surfaces.Length; i++)
		{
			var (renderer, il2CppReferenceArray, il2CppReferenceArray2) = surfaces[i];
			if (!(renderer == null) && !renderer.WasCollected)
			{
				renderer.sharedMaterials = (firstPerson ? il2CppReferenceArray2 : il2CppReferenceArray);
				renderer.shadowCastingMode = ((!firstPerson) ? ShadowCastingMode.On : ShadowCastingMode.Off);
				renderer.receiveShadows = !firstPerson;
			}
		}
	}
}
