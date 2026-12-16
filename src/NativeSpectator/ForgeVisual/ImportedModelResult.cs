namespace ForgeVisual;

public sealed class ImportedModelResult
{
	public ImportedModel? Model { get; }

	public ImportedModelFailure Failure { get; }

	public bool Ok => Model != null;

	internal ImportedModelResult(ImportedModel? model, ImportedModelFailure failure)
	{
		Model = model;
		Failure = failure;
	}
}
