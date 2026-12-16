using ForgeCore;

namespace ForgeVisual;

internal static class ZoneShaderBytes
{
	internal const string SourceSha256 = "46f04a20d220de02876474d34bc5ebd9abb41671437fd8205682abcec8acc3f2";

	internal static byte[] Read()
	{
		return Assets.Embedded("ForgeCore.Shaders.forgevisual-zone-shader.shaderbundle");
	}
}
