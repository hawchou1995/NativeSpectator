namespace ForgeVisual;

internal struct RateDebt
{
	private float _debt;

	internal int Take(float perSecond, float seconds)
	{
		if (perSecond <= 0f || seconds <= 0f)
		{
			return 0;
		}
		_debt += perSecond * seconds;
		int num = (int)_debt;
		_debt -= num;
		return num;
	}

	internal void Reset()
	{
		_debt = 0f;
	}
}
