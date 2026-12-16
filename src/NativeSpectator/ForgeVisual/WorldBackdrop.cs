using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class WorldBackdrop
{
	public const int Queue = 3000;

	public const int PictureQueue = 3001;

	public const int TextQueue = 3002;

	private readonly GameObject _object;

	private readonly Material _material;

	public GameObject Root => _object;

	public Color Color => _material.color;

	private WorldBackdrop(GameObject target, Material material)
	{
		_object = target;
		_material = material;
	}

	public static WorldBackdrop? TryCreate(Transform parent, string name, Color color)
	{
		(GameObject, Material)? tuple = SpriteQuad(parent, name, color, 3000);
		if (tuple.HasValue)
		{
			(GameObject, Material) valueOrDefault = tuple.GetValueOrDefault();
			return new WorldBackdrop(valueOrDefault.Item1, valueOrDefault.Item2);
		}
		return null;
	}

	internal static (GameObject Target, Material Material)? SpriteQuad(Transform parent, string name, Color color, int queue, Texture? texture = null, int? layer = null)
	{
		Shader shader = Shaders.Find("Sprites/Default");
		if (shader == null)
		{
			return null;
		}
		Material material = new Material(shader)
		{
			color = color,
			renderQueue = queue
		};
		GameObject gameObject = new GameObject(name);
		try
		{
			if (texture != null)
			{
				material.mainTexture = texture;
			}
			if (layer.HasValue)
			{
				int valueOrDefault = layer.GetValueOrDefault();
				gameObject.layer = valueOrDefault;
			}
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.AddComponent<MeshFilter>().sharedMesh = Shaders.Quad();
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = material;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		}
		catch
		{
			Object.Destroy(gameObject);
			Object.Destroy(material);
			throw;
		}
		return (gameObject, material);
	}

	public void SetColor(Color color)
	{
		_material.color = color;
	}

	public void Place(Vector2 size, Vector2 center, float depth = 0.01f)
	{
		_object.transform.localScale = new Vector3(size.x, size.y, 1f);
		_object.transform.localPosition = new Vector3(center.x, center.y, depth);
	}

	public void Destroy()
	{
		if (_object != null && !_object.WasCollected)
		{
			Object.Destroy(_object);
		}
		if (_material != null && !_material.WasCollected)
		{
			Object.Destroy(_material);
		}
	}
}
