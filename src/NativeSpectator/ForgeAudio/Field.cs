using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeAudio;

internal sealed record Field(string Name, FieldKind Kind, string Summary, double Min = 0.0, double Max = 0.0, object? Default = null, string[]? Values = null, string Unit = "", bool Required = false)
{
	internal string Key => Name.Substring(Name.LastIndexOf('.') + 1);

	internal float MinF => (float)Min;

	internal float MaxF => (float)Max;

	internal int MinI => (int)Min;

	internal int MaxI => (int)Max;

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Name = ");
		builder.Append((object?)Name);
		builder.Append(", Kind = ");
		builder.Append(Kind.ToString());
		builder.Append(", Summary = ");
		builder.Append((object?)Summary);
		builder.Append(", Min = ");
		builder.Append(Min.ToString());
		builder.Append(", Max = ");
		builder.Append(Max.ToString());
		builder.Append(", Default = ");
		builder.Append(Default);
		builder.Append(", Values = ");
		builder.Append(Values);
		builder.Append(", Unit = ");
		builder.Append((object?)Unit);
		builder.Append(", Required = ");
		builder.Append(Required.ToString());
		return true;
	}
}
