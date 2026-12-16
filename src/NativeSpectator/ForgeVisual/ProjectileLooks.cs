using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public static class ProjectileLooks
{
	public static GameObject? Copy(ProjectileType type, Vector3 origin, Quaternion rotation, bool needsSpeed, out float speed, out string reason)
	{
		speed = float.NaN;
		reason = "";
		ProjectileManager current = ProjectileManager.Current;
		if (current == null)
		{
			reason = "manager-unavailable";
			return null;
		}
		Il2CppReferenceArray<GameObject> projectilePrefabs = current.m_projectilePrefabs;
		if (projectilePrefabs == null)
		{
			reason = "prefab-table-unavailable";
			return null;
		}
		if ((int)type < 0 || (int)type >= projectilePrefabs.Length)
		{
			reason = "prefab-index-out-of-range";
			return null;
		}
		if (projectilePrefabs[(int)type] == null)
		{
			reason = "prefab-missing";
			return null;
		}
		GameObject gameObject = projectilePrefabs[(int)type];
		if (needsSpeed)
		{
			ProjectileTargeting component = gameObject.GetComponent<ProjectileTargeting>();
			speed = ((component == null) ? float.NaN : component.Speed);
			if (!float.IsFinite(speed))
			{
				reason = "native-speed-unavailable";
				return null;
			}
		}
		GameObject gameObject2 = null;
		GameObject gameObject3 = null;
		try
		{
			gameObject2 = new GameObject();
			gameObject2.name = "ForgeProjectile.Staging";
			gameObject2.SetActive(value: false);
			gameObject3 = UnityEngine.Object.Instantiate(gameObject, gameObject2.transform);
			for (int i = 0; i < 4; i++)
			{
				bool flag = false;
				foreach (Component componentsInChild in gameObject3.GetComponentsInChildren<Component>(includeInactive: true))
				{
					if (!(componentsInChild == null) && !Presentation(componentsInChild))
					{
						UnityEngine.Object.DestroyImmediate(componentsInChild);
						flag = true;
					}
				}
				if (!flag)
				{
					break;
				}
			}
			foreach (Component componentsInChild2 in gameObject3.GetComponentsInChildren<Component>(includeInactive: true))
			{
				if (componentsInChild2 != null && !Presentation(componentsInChild2))
				{
					throw new InvalidOperationException("projectile-visual-not-pure");
				}
			}
			gameObject3.name = "ForgeProjectile.Visual";
			gameObject3.transform.position = origin;
			gameObject3.transform.rotation = rotation;
			gameObject3.transform.SetParent(null, worldPositionStays: true);
			gameObject3.SetActive(value: true);
			return gameObject3;
		}
		catch
		{
			if (gameObject3 != null)
			{
				UnityEngine.Object.Destroy(gameObject3);
			}
			throw;
		}
		finally
		{
			if (gameObject2 != null)
			{
				UnityEngine.Object.Destroy(gameObject2);
			}
		}
	}

	private static bool Presentation(Component component)
	{
		if (!(component.TryCast<Transform>() != null) && !(component.TryCast<MeshFilter>() != null) && !(component.TryCast<MeshRenderer>() != null) && !(component.TryCast<SkinnedMeshRenderer>() != null) && !(component.TryCast<LODGroup>() != null) && !(component.TryCast<Light>() != null) && !(component.TryCast<ParticleSystem>() != null) && !(component.TryCast<ParticleSystemRenderer>() != null) && !(component.TryCast<TrailRenderer>() != null))
		{
			return component.TryCast<LineRenderer>() != null;
		}
		return true;
	}
}
