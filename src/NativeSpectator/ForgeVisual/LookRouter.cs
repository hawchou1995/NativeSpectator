namespace ForgeVisual;

internal sealed class LookRouter<TProvider> where TProvider : class
{
	public string? Id { get; private set; }

	public TProvider? Provider { get; private set; }

	public bool Provide(string id, TProvider provider)
	{
		if (Provider != null)
		{
			return false;
		}
		Id = id;
		Provider = provider;
		return true;
	}

	public void Withdraw(TProvider provider)
	{
		if (Provider == provider)
		{
			Provider = null;
			Id = null;
		}
	}

	public TProvider? For(PlayerLook look)
	{
		if (Provider == null || look.Data == null || !(Id == look.ProviderId))
		{
			return null;
		}
		return Provider;
	}
}
