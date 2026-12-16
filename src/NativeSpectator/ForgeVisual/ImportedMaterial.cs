namespace ForgeVisual;

public sealed record ImportedMaterial(string Name, float[] BaseColor, int Texture, float Metallic, float Roughness, bool Cutout, float Cutoff, int NormalTexture, int MetalTexture, float[] EmissiveColor, int EmissiveTexture, bool Glass = false)
{
	public bool Emissive
	{
		get
		{
			if (!(EmissiveColor[0] > 0f) && !(EmissiveColor[1] > 0f))
			{
				return EmissiveColor[2] > 0f;
			}
			return true;
		}
	}
}
