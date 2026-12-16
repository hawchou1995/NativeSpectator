namespace ForgeUI;

public readonly struct ConfirmTicket
{
	private readonly int _ticket;

	public bool Asked => _ticket > 0;

	internal ConfirmTicket(int ticket)
	{
		_ticket = ticket;
	}

	public bool Withdraw()
	{
		if (_ticket > 0)
		{
			return ConfirmDialogs.Queue.Withdraw(_ticket);
		}
		return false;
	}
}
