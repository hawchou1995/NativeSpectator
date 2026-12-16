namespace ForgeVisual;

internal sealed class FxRandom
{
	private uint _state;

	internal FxRandom(uint seed)
	{
		_state = ((seed == 0) ? 2654435769u : seed);
	}

	internal float Next()
	{
		_state ^= _state << 13;
		_state ^= _state >> 17;
		_state ^= _state << 5;
		return (float)(_state >> 8) * 5.9604645E-08f;
	}

	internal float Range(float low, float high)
	{
		return low + (high - low) * Next();
	}
}
