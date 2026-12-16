using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public static class Impacts
{
	private static FxInstancePool? _pool;

	private static FxInstancePool Pool => _pool ?? (_pool = new FxInstancePool("ForgeVisual impacts"));

	public static void Play(ImpactLook look, Vector3 point, Vector3 normal, float scale = 1f, float strength = 1f)
	{
		if (look != null)
		{
			bool flag = normal.sqrMagnitude > 1E-08f;
			Vector3 vector = (flag ? normal.normalized : Vector3.up);
			if (look.Fx != null)
			{
				Fx.Play(look.Fx, point, flag ? vector : Vector3.zero, look.FxSize * scale, Color.white);
			}
			if (look.Model != null)
			{
				FxInstance fxInstance = Pool.Take(look.Model);
				fxInstance.Place(point, flag ? Quaternion.LookRotation(vector) : Quaternion.identity, look.ModelScale * scale);
				fxInstance.Start();
			}
			PointLightSpec? light = look.Light;
			if (light.HasValue)
			{
				PointLightSpec spec = light.GetValueOrDefault();
				PointLights.Flash(point + vector * look.LightLift, in spec, Time.time, strength);
			}
			if (look.Decal != null)
			{
				Decals.Shared?.Place(look.Decal, point, vector, look.DecalSize * scale, look.DecalColour, look.DecalLife, look.DecalFade);
			}
			ShakeSpec? shake = look.Shake;
			if (shake.HasValue)
			{
				ShakeSpec spec2 = shake.GetValueOrDefault();
				CameraShake.Shake(point, in spec2);
			}
		}
	}

	public static IEnumerable<object?> Prepare(ImpactLook look, int copies)
	{
		if (look?.Model != null)
		{
			return Pool.Prepare(look.Model, copies);
		}
		return Array.Empty<object>();
	}
}
