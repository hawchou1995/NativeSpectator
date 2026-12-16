using ForgeCore;

namespace ForgeUI;

internal static class PowerOnShaderBytes
{
	internal const string SourceSha256 = "bd8aa6671f69b97fd1acf1f6a894c01909af8bcfa31ed18a552b4ac05a5b46c4";

	internal const string AssetName = "Assets/ForgeUIPowerOn.shader";

	internal static byte[] Read()
	{
		return Assets.Embedded("ForgeCore.Shaders.forgeui-power-on.shaderbundle");
	}
}
