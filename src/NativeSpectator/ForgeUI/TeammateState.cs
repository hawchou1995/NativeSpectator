using SNetwork;

namespace ForgeUI;

public readonly struct TeammateState
{
	public float Infection { get; }

	public float Ammo { get; }

	public bool Speaking { get; }

	public SNet_Player Player { get; }

	public string Name { get; }

	public float Health { get; }

	public bool Downed { get; }

	public PlayerHold Held { get; }

	public bool Alive { get; }

	public int Slot { get; }

	public TeammateGear Gear { get; }

	internal TeammateState(SNet_Player player, string name, float health, bool downed, PlayerHold held, bool alive, int slot, float infection, float ammo, bool speaking, TeammateGear gear)
	{
		Gear = gear;
		Player = player;
		Name = name;
		Health = health;
		Downed = downed;
		Held = held;
		Alive = alive;
		Slot = slot;
		Infection = infection;
		Ammo = ammo;
		Speaking = speaking;
	}
}
