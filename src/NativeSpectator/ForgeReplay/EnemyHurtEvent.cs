using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeReplay;

internal readonly record struct EnemyHurtEvent(int Entity, int Kind, float Damage, ulong Attacker, ulong LimbId, bool Settled, float Taken, bool Lethal, float Overkill, int LimbType, float Multiplier, bool Behind, ulong Gear, float Metres)
{
	internal bool Weak => LimbType == 1;

	internal static EnemyHurtEvent Read(PayloadReader read)
	{
		return new EnemyHurtEvent((int)read.U(), (int)read.U(), (float)read.U() / 10f, read.U(), read.U(), read.U() == 1, (float)read.U() / 10f, read.U() == 1, (float)read.U() / 10f, (int)read.U(), (float)read.U() / 100f, read.U() == 1, read.U(), (float)read.U() / 100f);
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Entity = ");
		builder.Append(Entity.ToString());
		builder.Append(", Kind = ");
		builder.Append(Kind.ToString());
		builder.Append(", Damage = ");
		builder.Append(Damage.ToString());
		builder.Append(", Attacker = ");
		builder.Append(Attacker.ToString());
		builder.Append(", LimbId = ");
		builder.Append(LimbId.ToString());
		builder.Append(", Settled = ");
		builder.Append(Settled.ToString());
		builder.Append(", Taken = ");
		builder.Append(Taken.ToString());
		builder.Append(", Lethal = ");
		builder.Append(Lethal.ToString());
		builder.Append(", Overkill = ");
		builder.Append(Overkill.ToString());
		builder.Append(", LimbType = ");
		builder.Append(LimbType.ToString());
		builder.Append(", Multiplier = ");
		builder.Append(Multiplier.ToString());
		builder.Append(", Behind = ");
		builder.Append(Behind.ToString());
		builder.Append(", Gear = ");
		builder.Append(Gear.ToString());
		builder.Append(", Metres = ");
		builder.Append(Metres.ToString());
		return true;
	}
}
