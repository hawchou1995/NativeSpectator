namespace ForgeCore;

internal sealed record ExitScanScannerState(bool ScanActive, bool ScanRoutine, bool CloseRoutine, int Players, string Status)
{
	public bool Running
	{
		get
		{
			if (!ScanActive && !ScanRoutine)
			{
				return CloseRoutine;
			}
			return true;
		}
	}

	public bool RestartPending
	{
		get
		{
			string status = Status;
			if (status == "Waiting" || status == "Scanning")
			{
				return true;
			}
			return false;
		}
	}

	public bool Settled
	{
		get
		{
			if (!Running)
			{
				return !RestartPending;
			}
			return false;
		}
	}

	public override string ToString()
	{
		return "scanActive=" + ScanActive + " scanRoutine=" + ScanRoutine + " closeRoutine=" + CloseRoutine + " players=" + Players + " status=" + Status;
	}
}
