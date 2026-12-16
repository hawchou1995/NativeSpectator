using UnityEngine;

namespace ForgeCore;

public readonly struct ShownEffect
{
	public ShownKind Kind { get; }

	public int Name { get; }

	public int Key { get; }

	public Vector3 At { get; }

	public Vector3 To { get; }

	public float Size { get; }

	public Color Colour { get; }

	public bool Head { get; }

	public float Seconds { get; }

	public float Fade { get; }

	public object? Look { get; }

	internal ShownEffect(ShownKind kind, int name, int key, Vector3 at, Vector3 to, float size, Color colour, bool head = true, float seconds = 0f, float fade = 0f, object? look = null)
	{
		Kind = kind;
		Name = name;
		Key = key;
		At = at;
		To = to;
		Size = size;
		Colour = colour;
		Head = head;
		Seconds = seconds;
		Fade = fade;
		Look = look;
	}
}
