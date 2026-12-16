namespace ForgeUI;

public sealed class KeyAction
{
	internal readonly UIKitMod Mod;

	internal readonly int Index;

	internal KeyGesture Pulse;

	internal int Code;

	internal int OwnMod;

	internal float TapWait;

	private int _driven;

	internal string? ShownName;

	internal int ShownVersion = -1;

	internal string ShownLanguage = "";

	public string Id => KeyBinds.Book[Index].FullId;

	public KeyMode Mode => KeyBinds.Book[Index].Mode;

	public KeyChord Chord => KeyBinds.Book[Index].Effective;

	public bool Pressed
	{
		get
		{
			KeyBinds.Sync();
			return Pulse.Pressed;
		}
	}

	public bool Held
	{
		get
		{
			KeyBinds.Sync();
			return Pulse.Held;
		}
	}

	public bool Released
	{
		get
		{
			KeyBinds.Sync();
			return Pulse.Released;
		}
	}

	public bool On
	{
		get
		{
			KeyBinds.Sync();
			return Pulse.On;
		}
		set
		{
			Pulse.On = value;
		}
	}

	public string Name => KeyBinds.NameOf(this);

	internal bool Driven => _driven != 0;

	public static int Version => KeyBinds.Book.Version;

	internal KeyAction(UIKitMod mod, int index)
	{
		Mod = mod;
		Index = index;
	}

	public static KeyAction? Find(string fullId)
	{
		int num = KeyBinds.Book.IndexOf(fullId);
		if (num >= 0)
		{
			return KeyBinds.Actions[num];
		}
		return null;
	}

	public void HoldDriven()
	{
		_driven = 1;
	}

	public void ReleaseDriven()
	{
		if (_driven == 1)
		{
			_driven = 2;
		}
	}

	internal bool DrivenDown()
	{
		bool result = _driven == 1;
		if (_driven == 2)
		{
			_driven = 0;
		}
		return result;
	}
}
