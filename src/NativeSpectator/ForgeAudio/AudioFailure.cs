namespace ForgeAudio;

public readonly struct AudioFailure
{
	public AudioError Code { get; }

	public string Detail { get; }

	internal AudioFailure(AudioError code, string detail)
	{
		Code = code;
		Detail = detail;
	}

	public override string ToString()
	{
		return Code.ToString() + ": " + Detail;
	}
}
