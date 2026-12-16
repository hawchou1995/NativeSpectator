using UnityEngine;

namespace ForgeVisual;

public sealed class ImageBoard
{
	private readonly GameObject _object;

	private readonly Material _material;

	public GameObject Root => _object;

	private ImageBoard(GameObject target, Material material)
	{
		_object = target;
		_material = material;
	}

	public static ImageBoard? TryCreate(Transform parent, string name, int layer, Texture2D texture, float width, float height)
	{
		(GameObject, Material)? tuple = WorldBackdrop.SpriteQuad(parent, name, Color.white, 3001, texture, layer);
		if (tuple.HasValue)
		{
			(GameObject, Material) valueOrDefault = tuple.GetValueOrDefault();
			valueOrDefault.Item1.transform.localScale = new Vector3(width, height, 1f);
			return new ImageBoard(valueOrDefault.Item1, valueOrDefault.Item2);
		}
		return null;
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
