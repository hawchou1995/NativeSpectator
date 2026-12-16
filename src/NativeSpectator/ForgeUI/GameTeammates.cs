using System;
using ForgeCore;
using Player;
using SNetwork;

namespace ForgeUI;

public sealed class GameTeammates
{
	private struct Cache
	{
		internal IntPtr Agent;

		internal int Frame;

		internal string? Name;

		internal float Ammo;

		internal bool Speaking;

		internal TeammateGear Gear;
	}

	private const int Max = 8;

	private readonly TeammateState[] _states = new TeammateState[8];

	private readonly Cache[] _cache = new Cache[8];

	private int _count;

	private int _frame = -1;

	private int _lastFrame = -1;

	private float _nextNames;

	private float _nextSlow;

	private ulong _speaker;

	private bool _namesDue;

	private bool _slowDue;

	public int Count
	{
		get
		{
			Read();
			return _count;
		}
	}

	internal GameTeammates()
	{
	}

	public TeammateState Get(int index)
	{
		Read();
		if ((uint)index >= (uint)_count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return _states[index];
	}

	internal static bool IsDowned(PlayerAgent agent)
	{
		return Players.Motion(agent) == PlayerMotion.Downed;
	}

	internal static PlayerHold HoldOf(PlayerAgent agent)
	{
		switch (Players.Motion(agent))
		{
		case PlayerMotion.GrabbedByTrap:
		case PlayerMotion.GrabbedByTank:
		case PlayerMotion.GrabbedByPouncer:
			return PlayerHold.Grabbed;
		case PlayerMotion.Stunned:
			return PlayerHold.Stunned;
		default:
			return PlayerHold.None;
		}
	}

	private int CacheOf(IntPtr agent)
	{
		int num = -1;
		for (int i = 0; i < 8; i++)
		{
			if (_cache[i].Agent == agent)
			{
				return i;
			}
			if (num < 0 && (_cache[i].Agent == IntPtr.Zero || (_cache[i].Frame != _frame && _cache[i].Frame != _lastFrame)))
			{
				num = i;
			}
		}
		num = Math.Max(num, 0);
		_cache[num] = new Cache
		{
			Agent = agent,
			Frame = _frame,
			Name = null,
			Ammo = -1f
		};
		return num;
	}

	private void Read()
	{
		if (_frame == Frame.Count)
		{
			return;
		}
		_lastFrame = _frame;
		_frame = Frame.Count;
		_count = 0;
		try
		{
			float unscaledTime = Frame.UnscaledTime;
			_namesDue = unscaledTime >= _nextNames;
			if (_namesDue)
			{
				_nextNames = unscaledTime + 1f;
			}
			_slowDue = unscaledTime >= _nextSlow;
			if (_slowDue)
			{
				_nextSlow = unscaledTime + 0.25f;
				_speaker = Speaker();
			}
			Players.Each(this, delegate(GameTeammates self, PlayerInfo info)
			{
				self.ReadTeammate(info);
			});
			for (int i = 1; i < _count; i++)
			{
				int num = i;
				while (num > 0 && _states[num].Slot < _states[num - 1].Slot)
				{
					ref TeammateState reference = ref _states[num];
					ref TeammateState reference2 = ref _states[num - 1];
					TeammateState teammateState = _states[num - 1];
					TeammateState teammateState2 = _states[num];
					reference = teammateState;
					reference2 = teammateState2;
					num--;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-reading-teammates-failed", "Reading the teammates failed: " + ex);
		}
	}

	private void ReadTeammate(PlayerInfo info)
	{
		PlayerAgent agent = info.Agent;
		if (_count < 8 && !info.IsLocal)
		{
			int num = CacheOf(agent.Pointer);
			bool num2 = _cache[num].Name == null;
			_cache[num].Frame = _frame;
			if (num2 || _namesDue)
			{
				_cache[num].Name = agent.PlayerName ?? "";
			}
			SNet_Player owner = agent.Owner;
			if (num2 || _slowDue)
			{
				_cache[num].Ammo = AmmoOf(owner);
				_cache[num].Gear = TeammateGearReading.Of(owner);
				_cache[num].Speaking = _speaker != 0L && owner != null && owner.Lookup == _speaker;
			}
			string name = _cache[num].Name ?? "";
			Dam_PlayerDamageBase damage = agent.Damage;
			float health = ((damage != null && damage.HealthMax > 0f) ? Ease.Clamp01(damage.Health / damage.HealthMax) : 0f);
			float infection = ((damage != null) ? Ease.Clamp01(damage.Infection) : (-1f));
			_states[_count++] = new TeammateState(agent.Owner, name, health, IsDowned(agent), HoldOf(agent), agent.Alive, info.Slot, infection, _cache[num].Ammo, _cache[num].Speaking, _cache[num].Gear);
		}
	}

	private static ulong Speaker()
	{
		PlayerChatManager current = PlayerChatManager.Current;
		SNet_Player sNet_Player = ((current != null && !current.WasCollected) ? current.CurrentSNetSpeaker : null);
		if (!(sNet_Player != null))
		{
			return 0uL;
		}
		return sNet_Player.Lookup;
	}

	private static float AmmoOf(SNet_Player? owner)
	{
		if (owner == null || !PlayerBackpackManager.TryGetBackpack(owner, out var backpack) || backpack == null)
		{
			return -1f;
		}
		PlayerAmmoStorage ammoStorage = backpack.AmmoStorage;
		InventorySlotAmmo inventorySlotAmmo = ammoStorage?.StandardAmmo;
		if (inventorySlotAmmo == null)
		{
			return -1f;
		}
		InventorySlotAmmo specialAmmo = ammoStorage.SpecialAmmo;
		return TeammateAmmo.Rel(inventorySlotAmmo.AmmoInPack, inventorySlotAmmo.AmmoMaxCap, specialAmmo?.AmmoInPack ?? 0f, specialAmmo?.AmmoMaxCap ?? 0f);
	}
}
