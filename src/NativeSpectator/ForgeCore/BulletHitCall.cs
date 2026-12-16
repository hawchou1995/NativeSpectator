namespace ForgeCore;

public sealed class BulletHitCall
{
	public Weapon.WeaponHitData Data { get; internal set; }

	public bool DoDamage { get; internal set; }

	public float AdditionalDistance { get; internal set; }

	public uint DamageSearchId { get; internal set; }

	public bool AllowDirectionalBonus { get; internal set; }

	public bool Skipped { get; private set; }

	public bool Result { get; internal set; }

	public void Skip(bool result = false)
	{
		Skipped = true;
		Result = result;
	}

	internal void Reset()
	{
		Skipped = false;
		Result = false;
		Data = null;
	}
}
