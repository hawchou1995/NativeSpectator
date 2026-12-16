using FX_EffectSystem;
using ForgeCore;

namespace ForgeVisual;

public sealed class FxHandle
{
	internal readonly int Seen;

	internal static readonly FxHandle Nothing = new FxHandle("(nothing)", null, null);

	internal FX_Pool? Pool;

	internal EX_SpriteMuzzleFlash?[]? Flashes;

	internal int FlashCursor;

	public string Name { get; }

	internal PointLightSpec? Glow { get; }

	internal float GlowDelay { get; }

	public bool IsNothing => this == Nothing;

	public bool Line => Game?.Line ?? Prefab?.Options.Line ?? false;

	public bool Sustained
	{
		get
		{
			if (Prefab != null)
			{
				return Prefab.Options.HoldSeconds > 0f;
			}
			return false;
		}
	}

	internal GameEffect? Game { get; }

	internal FxPrefab? Prefab { get; }

	internal FxHandle(string name, GameEffect? game, FxPrefab? prefab)
	{
		Name = name;
		Game = game;
		Prefab = prefab;
		Seen = RecordingNames.Of(name);
	}

	internal FxHandle(string name, PointLightSpec glow, float glowDelay)
		: this(name, null, null)
	{
		Glow = glow;
		GlowDelay = glowDelay;
	}
}
