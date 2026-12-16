namespace ForgeUI;

public readonly struct CommandState
{
	public int Uses { get; }

	public int CooldownSeconds { get; }

	public bool Cooling => CooldownSeconds > 0;

	public bool Empty => Uses == 0;

	public bool Ready
	{
		get
		{
			if (!Cooling)
			{
				return !Empty;
			}
			return false;
		}
	}

	public CommandState(int uses, int cooldownSeconds)
	{
		Uses = uses;
		CooldownSeconds = cooldownSeconds;
	}
}
