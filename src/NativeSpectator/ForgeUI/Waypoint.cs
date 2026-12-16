using UnityEngine;

namespace ForgeUI;

public struct Waypoint
{
	public Vector3 Position;

	public Transform? Follow;

	public UIText Label;

	public CompassPointKind Kind;

	public Sprite? Icon;

	public Color? Colour;

	public float Lift;

	public bool Row;

	public float? Bar;

	public bool? EdgeArrow;

	public bool? Bearing;

	public Waypoint(Vector3 position, UIText label, CompassPointKind kind = CompassPointKind.Here)
	{
		Row = false;
		Position = position;
		Label = label;
		Kind = kind;
		Follow = null;
		Icon = null;
		Colour = null;
		Lift = 0f;
		Bar = null;
		EdgeArrow = null;
		Bearing = null;
	}
}
