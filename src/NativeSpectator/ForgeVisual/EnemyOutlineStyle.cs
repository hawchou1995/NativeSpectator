using ForgeCore;

namespace ForgeVisual;

public sealed class EnemyOutlineStyle
{
	public const int MaxEnemiesLimit = 128;

	public const float RangeLimit = 500f;

	public const float WidthLimit = 16f;

	public float Range { get; init; } = 35f;

	public float FadeDistance { get; init; } = 5f;

	public int MaxEnemies { get; init; } = 24;

	public float Width { get; init; } = 1.6f;

	public OutlineColor Sleeping { get; init; } = new OutlineColor(0.23f, 0.4f, 0.44f, 0.4f);

	public OutlineColor Awake { get; init; } = new OutlineColor(0.8f, 0.56f, 0.22f, 0.65f);

	public OutlineColor Hunting { get; init; } = new OutlineColor(0.8f, 0.18f, 0.18f, 0.8f);

	public bool XRay { get; init; }

	public int Priority { get; init; }

	public OutlineColor ColorOf(EnemyAlert state)
	{
		return state switch
		{
			EnemyAlert.Sleeping => Sleeping,
			EnemyAlert.Awake => Awake,
			EnemyAlert.Hunting => Hunting,
			_ => default(OutlineColor),
		};
	}

	public string? Problem()
	{
		if (!float.IsFinite(Range) || Range <= 0f || Range > 500f)
		{
			return "Range must be above 0 and at most " + 500f + " metres";
		}
		if (!float.IsFinite(FadeDistance) || FadeDistance < 0f || FadeDistance > Range)
		{
			return "FadeDistance must be between 0 and Range";
		}
		if (MaxEnemies < 1 || MaxEnemies > 128)
		{
			return "MaxEnemies must be between 1 and " + 128;
		}
		if (!float.IsFinite(Width) || Width <= 0f || Width > 16f)
		{
			return "Width must be above 0 and at most " + 16f + " pixels";
		}
		if (!Sleeping.Valid || !Awake.Valid || !Hunting.Valid)
		{
			return "colours must be finite, not negative, with alpha 0..1";
		}
		return null;
	}
}
