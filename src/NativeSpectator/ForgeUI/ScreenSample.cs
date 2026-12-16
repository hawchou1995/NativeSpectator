namespace ForgeUI;

internal readonly record struct ScreenSample(float CentreX, float CentreY, float HalfWidth, float HalfHeight)
{
	public bool Usable
	{
		get
		{
			if (float.IsFinite(CentreX) && float.IsFinite(CentreY) && float.IsFinite(HalfWidth) && float.IsFinite(HalfHeight) && HalfWidth > 1f)
			{
				return HalfHeight > 1f;
			}
			return false;
		}
	}
}
