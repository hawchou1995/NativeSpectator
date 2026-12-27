using System;
using System.Collections.Generic;
using System.Text;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class ReplayHeader
{
	private sealed class Writer
	{
		private byte[] _buffer = new byte[256];

		private int _position;

		internal byte[] ToArray()
		{
			byte[] array = new byte[_position];
			Array.Copy(_buffer, array, _position);
			return array;
		}

		private void Room(int extra)
		{
			if (_position + extra > _buffer.Length)
			{
				Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, _position + extra));
			}
		}

		internal void Byte(byte b)
		{
			Room(1);
			_buffer[_position++] = b;
		}

		internal void Var(ulong v)
		{
			Room(10);
			Compact.WriteVar(_buffer, ref _position, v);
		}

		internal void Int(int v)
		{
			Room(10);
			Compact.WriteVarSigned(_buffer, ref _position, v);
		}

		internal void Count(int v)
		{
			Var((ulong)v);
		}

		internal void Text(string s)
		{
			Bytes(Encoding.UTF8.GetBytes(s));
		}

		internal void Bytes(byte[] bytes)
		{
			Count(bytes.Length);
			Room(bytes.Length);
			Array.Copy(bytes, 0, _buffer, _position, bytes.Length);
			_position += bytes.Length;
		}
	}

	private sealed class Reader
	{
		private const int MaxItems = 1048576;

		private readonly byte[] _data;

		private int _position;

		internal Reader(byte[] data)
		{
			_data = data;
		}

		internal byte Byte()
		{
			if (_position >= _data.Length)
			{
				throw new FormatException("The header is cut off.");
			}
			return _data[_position++];
		}

		internal ulong Var()
		{
			return Compact.ReadVar(_data, ref _position);
		}

		internal int Int()
		{
			return checked((int)Compact.ReadVarSigned(_data, ref _position));
		}

		internal int Count()
		{
			ulong num = Var();
			if (num > 1048576)
			{
				throw new FormatException("A header list claims " + num + " items.");
			}
			return (int)num;
		}

		internal string Text()
		{
			return Encoding.UTF8.GetString(Bytes());
		}

		internal byte[] Bytes()
		{
			int num = Count();
			if (_position + num > _data.Length)
			{
				throw new FormatException("A header field runs past the end.");
			}
			byte[] array = new byte[num];
			Array.Copy(_data, _position, array, 0, num);
			_position += num;
			return array;
		}

		internal void End()
		{
			if (_position != _data.Length)
			{
				throw new FormatException("The header has " + (_data.Length - _position) + " unread bytes.");
			}
		}
	}

	internal const uint FormatVersion = 13u;

	internal string ReplayVersion { get; set; } = "";

	internal int GameRevision { get; set; }

	internal List<PluginEntry> Plugins { get; set; } = new List<PluginEntry>();

	internal uint RundownId { get; set; }

	internal int Tier { get; set; }

	internal int Index { get; set; }

	internal int BuildSeed { get; set; }

	internal int HostIdSeed { get; set; }

	internal int SessionSeed { get; set; }

	internal string GenerationHash { get; set; } = "";

	internal List<NamedHash> GenerationSections { get; set; } = new List<NamedHash>();

	internal string RecorderName { get; set; } = "";

	internal int RecorderSlot { get; set; } = -1;

	internal bool RecorderIsHost { get; set; }

	internal StartMode Start { get; set; }

	internal List<PlayerEntry> Players { get; set; } = new List<PlayerEntry>();

	internal List<ContentEntry> Content { get; set; } = new List<ContentEntry>();

	internal string RundownName { get; set; } = "";

	internal byte[] Encode()
	{
		Writer writer = new Writer();
		writer.Text(ReplayVersion);
		writer.Int(GameRevision);
		writer.Count(Plugins.Count);
		foreach (PluginEntry plugin in Plugins)
		{
			writer.Text(plugin.Guid);
			writer.Text(plugin.Version);
			writer.Text(plugin.DllHash);
		}
		writer.Var(RundownId);
		writer.Int(Tier);
		writer.Int(Index);
		writer.Int(BuildSeed);
		writer.Int(HostIdSeed);
		writer.Int(SessionSeed);
		writer.Text(GenerationHash);
		writer.Count(GenerationSections.Count);
		foreach (NamedHash generationSection in GenerationSections)
		{
			writer.Text(generationSection.Name);
			writer.Text(generationSection.Hash);
		}
		writer.Text(RecorderName);
		writer.Int(RecorderSlot);
		writer.Byte(RecorderIsHost ? ((byte)1) : ((byte)0));
		writer.Byte((byte)Start);
		writer.Count(Players.Count);
		foreach (PlayerEntry player in Players)
		{
			writer.Int(player.Slot);
			writer.Text(player.Name);
			writer.Text(player.Loadout);
		}
		writer.Count(Content.Count);
		foreach (ContentEntry item in Content)
		{
			writer.Text(item.Package);
			writer.Text(item.Hash);
		}
		writer.Text(RundownName);
		return writer.ToArray();
	}

	internal static ReplayHeader Decode(byte[] data)
	{
		Reader reader = new Reader(data);
		ReplayHeader replayHeader = new ReplayHeader
		{
			ReplayVersion = reader.Text(),
			GameRevision = reader.Int()
		};
		for (int num = reader.Count(); num > 0; num--)
		{
			replayHeader.Plugins.Add(new PluginEntry(reader.Text(), reader.Text(), reader.Text()));
		}
		replayHeader.RundownId = checked((uint)reader.Var());
		replayHeader.Tier = reader.Int();
		replayHeader.Index = reader.Int();
		replayHeader.BuildSeed = reader.Int();
		replayHeader.HostIdSeed = reader.Int();
		replayHeader.SessionSeed = reader.Int();
		replayHeader.GenerationHash = reader.Text();
		for (int num2 = reader.Count(); num2 > 0; num2--)
		{
			replayHeader.GenerationSections.Add(new NamedHash(reader.Text(), reader.Text()));
		}
		replayHeader.RecorderName = reader.Text();
		replayHeader.RecorderSlot = reader.Int();
		replayHeader.RecorderIsHost = reader.Byte() == 1;
		byte b = reader.Byte();
		if (b > 1)
		{
			throw new FormatException("The start mode " + b + " is unknown.");
		}
		replayHeader.Start = (StartMode)b;
		for (int num3 = reader.Count(); num3 > 0; num3--)
		{
			replayHeader.Players.Add(new PlayerEntry(reader.Int(), reader.Text(), reader.Text()));
		}
		for (int num4 = reader.Count(); num4 > 0; num4--)
		{
			replayHeader.Content.Add(new ContentEntry(reader.Text(), reader.Text()));
		}
		replayHeader.RundownName = reader.Text();
		reader.End();
		return replayHeader;
	}
}
