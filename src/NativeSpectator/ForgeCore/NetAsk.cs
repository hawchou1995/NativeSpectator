using System;

namespace ForgeCore;

public sealed class NetAsk
{
	private readonly NetRequest _request;

	public ulong From { get; }

	public uint Id { get; }

	public byte[] Body { get; }

	public bool Answered { get; private set; }

	internal NetAsk(NetRequest request, ulong from, uint id, byte[] body)
	{
		_request = request;
		From = from;
		Id = id;
		Body = body;
	}

	public void Answer(byte[] body)
	{
		if (Answered)
		{
			throw new InvalidOperationException("This request was already answered.");
		}
		Answered = true;
		_request.Reply(From, Id, body);
	}
}
