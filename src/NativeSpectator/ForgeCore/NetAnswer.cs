namespace ForgeCore;

public readonly struct NetAnswer
{
	public uint Id { get; }

	public ulong From { get; }

	public NetAnswerStatus Status { get; }

	public byte[] Body { get; }

	internal NetAnswer(uint id, ulong from, NetAnswerStatus status, byte[] body)
	{
		Id = id;
		From = from;
		Status = status;
		Body = body;
	}
}
