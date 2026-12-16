using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeReplay;

internal readonly record struct Highlight(uint TimeMs, HighlightKind Kind, int Slot, int Count, float Score, int Entity = -1, ulong EnemyDataId = 0uL, uint SpawnMs = 0u)
{
	internal uint JumpMs => Highlights.Before(TimeMs, (Kind == HighlightKind.BossKill) ? SpawnMs : 0u);

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("TimeMs = ");
		builder.Append(TimeMs.ToString());
		builder.Append(", Kind = ");
		builder.Append(Kind.ToString());
		builder.Append(", Slot = ");
		builder.Append(Slot.ToString());
		builder.Append(", Count = ");
		builder.Append(Count.ToString());
		builder.Append(", Score = ");
		builder.Append(Score.ToString());
		builder.Append(", Entity = ");
		builder.Append(Entity.ToString());
		builder.Append(", EnemyDataId = ");
		builder.Append(EnemyDataId.ToString());
		builder.Append(", SpawnMs = ");
		builder.Append(SpawnMs.ToString());
		return true;
	}
}
