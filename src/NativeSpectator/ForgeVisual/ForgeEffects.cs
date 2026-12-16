using System.Collections.Generic;

namespace ForgeVisual;

internal static class ForgeEffects
{
	internal static readonly IReadOnlyList<ForgeEffectSpec> All = new ForgeEffectSpec[11]
	{
		new ForgeEffectSpec("forge_energy_beam", Line: true, float.NaN, 0.12f),
		new ForgeEffectSpec("forge_lightning_arc", Line: true, float.NaN, 0f),
		new ForgeEffectSpec("forge_blast_tracer", Line: true, float.NaN, 0f),
		new ForgeEffectSpec("forge_plasma_discharge", Line: true, float.NaN, 0f),
		new ForgeEffectSpec("forge_plasma_orb", Line: false, 0.3f, 0.25f),
		new ForgeEffectSpec("forge_plasma_explosion", Line: false, 3f, 0f),
		new ForgeEffectSpec("forge_explosion", Line: false, 2.2f, 0f),
		new ForgeEffectSpec("forge_flame", Line: false, 8f, 0.12f),
		new ForgeEffectSpec("forge_flame_impact", Line: false, float.NaN, 0f),
		new ForgeEffectSpec("forge_sparks", Line: false, float.NaN, 0f),
		new ForgeEffectSpec("forge_black_hole", Line: false, 8f, 0.5f)
	};
}
