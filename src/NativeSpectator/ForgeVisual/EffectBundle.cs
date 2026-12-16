using System;
using ForgeCore;

namespace ForgeVisual;

internal static class EffectBundle
{
	internal const string File = "forge-vfx.bundle";

	internal const string Resource = "ForgeVisual.Vfx.forge-vfx.bundle";

	private const string Prefix = "Forge:";

	private static bool _tried;

	internal static void Ensure(string? name)
	{
		if (!_tried && name != null && (name.StartsWith("Forge:", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "Forge", StringComparison.OrdinalIgnoreCase)))
		{
			Load();
		}
	}

	internal static void Load()
	{
		if (!_tried)
		{
			_tried = true;
			Register();
		}
	}

	private static void Register()
	{
		byte[] array = Assets.Embedded("ForgeVisual.Vfx.forge-vfx.bundle");
		if (array.Length == 0)
		{
			Plugin.Logger.ErrorOnce("visual-forge-pack-missing", "ForgeVisual pack Forge was not registered: ForgeVisual.Vfx.forge-vfx.bundle is not embedded in this build, so the Forge effects are refused.");
			return;
		}
		BundleHandle bundleHandle = Bundles.RegisterBuiltIn("forge-vfx.bundle", array);
		if (bundleHandle == null)
		{
			return;
		}
		foreach (ForgeEffectSpec item in ForgeEffects.All)
		{
			Fx.Register(bundleHandle, item.Item, new FxOptions
			{
				DefaultSize = item.DefaultSize,
				Line = item.Line,
				HoldSeconds = item.HoldSeconds
			});
		}
	}
}
