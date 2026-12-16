using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeVisual;

internal sealed record GameEffect(string Item, GameSource Source, string Native, string? AssetPath, bool Line)
{
	internal string Name => VisualNames.Join("Game", Item);

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Item = ");
		builder.Append((object?)Item);
		builder.Append(", Source = ");
		builder.Append(Source.ToString());
		builder.Append(", Native = ");
		builder.Append((object?)Native);
		builder.Append(", AssetPath = ");
		builder.Append((object?)AssetPath);
		builder.Append(", Line = ");
		builder.Append(Line.ToString());
		return true;
	}
}
