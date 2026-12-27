using System;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class HostLink
{
	internal sealed class Writer
	{
		private readonly byte[] _buffer = new byte[1000];

		private int _length = 1;

		internal bool Empty => _length == 1;

		internal bool Full => _length > 936;

		internal int Length => _length;

		internal void Reset()
		{
			_length = 1;
		}

		internal void Hit(in HostHit hit)
		{
			_buffer[_length++] = 1;
			_buffer[_length++] = (byte)(((uint)hit.Kind & 3u) | (uint)((hit.Slot & 3) << 2) | (uint)((hit.Limb & 3) << 4) | (hit.Lethal ? 64u : 0u) | (hit.Behind ? 128u : 0u));
			_buffer[_length++] = (byte)hit.Key;
			_buffer[_length++] = (byte)(hit.Key >> 8);
			Compact.WriteVar(_buffer, ref _length, hit.TakenTenths);
			Compact.WriteVar(_buffer, ref _length, hit.AgeMs);
			Compact.WriteVar(_buffer, ref _length, hit.Gear);
			Compact.WriteVar(_buffer, ref _length, hit.DistanceCm);
		}

		internal void Wake(in HostWake wake)
		{
			_buffer[_length++] = 2;
			_buffer[_length++] = (byte)wake.Key;
			_buffer[_length++] = (byte)(wake.Key >> 8);
			_buffer[_length++] = (byte)((wake.Propagated ? 1u : 0u) | (wake.Heard ? 2u : 0u) | (uint)((wake.Detection & 7) << 2) | (wake.HasPropagator ? 32u : 0u));
			_buffer[_length++] = (byte)(((uint)wake.Player & 7u) | (uint)((wake.Action & 0xF) << 3));
			if (wake.HasPropagator)
			{
				_buffer[_length++] = (byte)wake.PropagatorKey;
				_buffer[_length++] = (byte)(wake.PropagatorKey >> 8);
			}
			Compact.WriteVar(_buffer, ref _length, wake.AgeMs);
		}

		internal void Hurt(in HostHurt hurt)
		{
			_buffer[_length++] = 4;
			_buffer[_length++] = (byte)((uint)hurt.Slot & 3u);
			_buffer[_length++] = (byte)(((uint)hurt.Kind & 7u) | (uint)(((hurt.FromPlayer + 1) & 7) << 3));
			_buffer[_length++] = (byte)hurt.EnemyKey;
			_buffer[_length++] = (byte)(hurt.EnemyKey >> 8);
			Compact.WriteVar(_buffer, ref _length, hurt.DamageTenths);
			Compact.WriteVar(_buffer, ref _length, hurt.AgeMs);
		}

		internal void Supply(in HostSupply supply)
		{
			_buffer[_length++] = 5;
			_buffer[_length++] = (byte)((uint)supply.Giver & 3u);
			_buffer[_length++] = (byte)((uint)supply.Receiver & 3u);
			_buffer[_length++] = (byte)((uint)supply.Kind & 3u);
			Compact.WriteVar(_buffer, ref _length, supply.AgeMs);
		}

		internal void Pack(in HostPack pack)
		{
			_buffer[_length++] = 6;
			_buffer[_length++] = (byte)((uint)pack.Slot & 3u);
			Compact.WriteVar(_buffer, ref _length, pack.AgeMs);
		}

		internal void Ray(in HostRay ray)
		{
			_buffer[_length++] = 7;
			_buffer[_length++] = (byte)(((uint)ray.Slot & 3u) | (ray.Hit ? 4u : 0u));
			Compact.WriteVar(_buffer, ref _length, ray.AgeMs);
		}

		internal void Snapshot(int mask, ReadOnlySpan<HostTotals> totals)
		{
			_buffer[_length++] = 3;
			_buffer[_length++] = (byte)((uint)mask & 0xFu);
			for (int i = 0; i < 4; i++)
			{
				if (((uint)(mask >> i) & (true ? 1u : 0u)) != 0)
				{
					HostTotals hostTotals = totals[i];
					Compact.WriteVar(_buffer, ref _length, hostTotals.BulletTenths);
					Compact.WriteVar(_buffer, ref _length, hostTotals.MeleeTenths);
					Compact.WriteVar(_buffer, ref _length, hostTotals.ExplosionTenths);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Kills);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Landed);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Weak);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Backstabs);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Woken);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Packs);
					Compact.WriteVar(_buffer, ref _length, hostTotals.Supplied);
				}
			}
		}

		internal byte[] Seal()
		{
			_buffer[0] = 72;
			byte[] array = new byte[_length];
			Buffer.BlockCopy(_buffer, 0, array, 0, _length);
			_length = 1;
			return array;
		}
	}

	internal interface IRecords
	{
		void OnHit(in HostHit hit);

		void OnWake(in HostWake wake);

		void OnSnapshot(int mask, ReadOnlySpan<HostTotals> totals);

		void OnHurt(in HostHurt hurt);

		void OnSupply(in HostSupply supply);

		void OnPack(in HostPack pack);

		void OnRay(in HostRay ray);
	}

	internal const byte DataPacket = 72;

	internal const int HeaderBytes = 1;

	internal const int MaxPacketBytes = 1000;

	internal const int RecordRoom = 64;

	internal const int Version = 3;

	internal const int RecordHit = 1;

	internal const int RecordWake = 2;

	internal const int RecordSnapshot = 3;

	internal const int RecordHurt = 4;

	internal const int RecordSupply = 5;

	internal const int RecordPack = 6;

	internal const int RecordRay = 7;

	internal const uint MaxTakenTenths = 100000u;

	internal const uint MaxPlayerTenths = 1000000u;

	internal const uint MaxAgeMs = 600000u;

	internal const uint MaxDistanceCm = 100000u;

	internal const uint MaxCount = 1000000u;

	internal const uint MaxDamageTenths = 100000000u;

	internal const int MaxHurtKind = 6;

	internal const int MaxSupplyKind = 2;

	internal static bool Read(byte[]? data, IRecords into)
	{
		if (data == null || data.Length <= 1 || data.Length > 1000 || data[0] != 72)
		{
			return false;
		}
		uint span = 0u;
		if (!Walk(data, null, ref span))
		{
			return false;
		}
		Walk(data, into, ref span);
		return true;
	}

	private static bool Walk(byte[] data, IRecords? into, ref uint span)
	{
		int position = 1;
		Span<HostTotals> span2 = stackalloc HostTotals[4];
		try
		{
			while (position < data.Length)
			{
				switch (data[position++])
				{
				case 1:
				{
					if (position + 3 > data.Length)
					{
						return false;
					}
					byte b4 = data[position++];
					ushort key2 = (ushort)(data[position] | (data[position + 1] << 8));
					position += 2;
					ulong num5 = Compact.ReadVar(data, ref position);
					ulong num6 = Compact.ReadVar(data, ref position);
					ulong num7 = Compact.ReadVar(data, ref position);
					ulong num8 = Compact.ReadVar(data, ref position);
					if (num5 > 100000 || num6 > 600000 || num7 > uint.MaxValue || num8 > 100000)
					{
						return false;
					}
					if (into == null)
					{
						span = Math.Max(span, (uint)num6);
					}
					int num9 = (b4 >> 4) & 3;
					if (num9 == 3)
					{
						return false;
					}
					if (into != null)
					{
						HostHit hit = new HostHit(key2, b4 & 3, (b4 >> 2) & 3, num9, (b4 & 0x40) != 0, (b4 & 0x80) != 0, (uint)num5, (uint)num7, (uint)num8, span - (uint)(int)num6);
						into.OnHit(in hit);
					}
					break;
				}
				case 2:
				{
					if (position + 4 > data.Length)
					{
						return false;
					}
					ushort key = (ushort)(data[position] | (data[position + 1] << 8));
					position += 2;
					byte b2 = data[position++];
					byte b3 = data[position++];
					bool flag = (b2 & 0x20) != 0;
					ushort propagatorKey = 0;
					if (flag)
					{
						if (position + 2 > data.Length)
						{
							return false;
						}
						propagatorKey = (ushort)(data[position] | (data[position + 1] << 8));
						position += 2;
					}
					ulong num2 = Compact.ReadVar(data, ref position);
					int num3 = b3 & 7;
					if (num2 > 600000 || num3 > 4 || (b2 & 0xC0u) != 0)
					{
						return false;
					}
					if (into == null)
					{
						span = Math.Max(span, (uint)num2);
					}
					if (into != null)
					{
						HostWake wake = new HostWake(key, (b2 & 1) != 0, (b2 & 2) != 0, (b2 >> 2) & 7, num3, (b3 >> 3) & 0xF, flag, propagatorKey, span - (uint)(int)num2);
						into.OnWake(in wake);
					}
					break;
				}
				case 3:
				{
					if (position >= data.Length)
					{
						return false;
					}
					byte b6 = data[position++];
					if ((b6 & 0xFFFFFFF0u) != 0)
					{
						return false;
					}
					span2.Clear();
					for (int i = 0; i < 4; i++)
					{
						if (((uint)(b6 >> i) & (true ? 1u : 0u)) != 0)
						{
							span2[i] = new HostTotals
							{
								BulletTenths = Damage(data, ref position),
								MeleeTenths = Damage(data, ref position),
								ExplosionTenths = Damage(data, ref position),
								Kills = Count(data, ref position),
								Landed = Count(data, ref position),
								Weak = Count(data, ref position),
								Backstabs = Count(data, ref position),
								Woken = Count(data, ref position),
								Packs = Count(data, ref position),
								Supplied = Count(data, ref position)
							};
						}
					}
					into?.OnSnapshot(b6, span2);
					break;
				}
				case 4:
				{
					if (position + 4 > data.Length)
					{
						return false;
					}
					int slot2 = data[position++] & 3;
					byte b5 = data[position++];
					ushort enemyKey = (ushort)(data[position] | (data[position + 1] << 8));
					position += 2;
					int num10 = b5 & 7;
					int num11 = ((b5 >> 3) & 7) - 1;
					ulong num12 = Compact.ReadVar(data, ref position);
					ulong num13 = Compact.ReadVar(data, ref position);
					if (num10 > 6 || num11 > 3 || num12 > 1000000 || num13 > 600000 || (b5 & 0xC0u) != 0)
					{
						return false;
					}
					if (into == null)
					{
						span = Math.Max(span, (uint)num13);
					}
					if (into != null)
					{
						HostHurt hurt = new HostHurt(slot2, num10, num11, enemyKey, (uint)num12, span - (uint)(int)num13);
						into.OnHurt(in hurt);
					}
					break;
				}
				case 5:
				{
					if (position + 3 > data.Length)
					{
						return false;
					}
					int giver = data[position++] & 3;
					int receiver = data[position++] & 3;
					byte b7 = data[position++];
					ulong num14 = Compact.ReadVar(data, ref position);
					if (b7 > 2 || num14 > 600000)
					{
						return false;
					}
					if (into == null)
					{
						span = Math.Max(span, (uint)num14);
					}
					if (into != null)
					{
						HostSupply supply = new HostSupply(giver, receiver, b7, span - (uint)(int)num14);
						into.OnSupply(in supply);
					}
					break;
				}
				case 6:
				{
					if (position >= data.Length)
					{
						return false;
					}
					int slot = data[position++] & 3;
					ulong num4 = Compact.ReadVar(data, ref position);
					if (num4 > 600000)
					{
						return false;
					}
					if (into == null)
					{
						span = Math.Max(span, (uint)num4);
					}
					if (into != null)
					{
						HostPack pack = new HostPack(slot, span - (uint)(int)num4);
						into.OnPack(in pack);
					}
					break;
				}
				case 7:
				{
					if (position >= data.Length)
					{
						return false;
					}
					byte b = data[position++];
					ulong num = Compact.ReadVar(data, ref position);
					if (num > 600000 || (b & 0xF8u) != 0)
					{
						return false;
					}
					if (into == null)
					{
						span = Math.Max(span, (uint)num);
					}
					if (into != null)
					{
						HostRay ray = new HostRay(b & 3, (b & 4) != 0, span - (uint)(int)num);
						into.OnRay(in ray);
					}
					break;
				}
				default:
					return false;
				}
			}
			return true;
		}
		catch (FormatException)
		{
			return false;
		}
	}

	private static uint Damage(byte[] data, ref int at)
	{
		ulong num = Compact.ReadVar(data, ref at);
		if (num > 100000000)
		{
			throw new FormatException("A damage total is out of range.");
		}
		return (uint)num;
	}

	private static uint Count(byte[] data, ref int at)
	{
		ulong num = Compact.ReadVar(data, ref at);
		if (num > 1000000)
		{
			throw new FormatException("A count is out of range.");
		}
		return (uint)num;
	}

	internal static void WriteHit(PayloadWriter w, int entity, in HostHit h)
	{
		w.U((ulong)entity).U((ulong)h.Kind).U((ulong)h.Slot)
			.U(h.TakenTenths)
			.U((ulong)h.Limb)
			.U((ulong)(h.Lethal ? 1 : 0) | (ulong)(h.Behind ? 2 : 0))
			.U(h.Gear)
			.U(h.DistanceCm)
			.U(h.AgeMs);
	}

	internal static void WriteWake(PayloadWriter w, int entity, int propagatorEntity, in HostWake k)
	{
		w.U((ulong)entity).U((ulong)(k.Propagated ? 1 : 0)).U((ulong)k.Detection)
			.U((ulong)(k.Heard ? 1 : 0))
			.U((ulong)k.Player)
			.U((ulong)k.Action)
			.U((propagatorEntity < 0) ? 0 : ((ulong)propagatorEntity + 1uL))
			.U(k.AgeMs);
	}

	internal static void WriteLink(PayloadWriter w, bool live, int mask, ReadOnlySpan<HostTotals> totals)
	{
		w.U((ulong)(live ? 2 : 0));
		if (!live)
		{
			return;
		}
		w.U((ulong)(int)((uint)mask & 0xFu));
		for (int i = 0; i < 4; i++)
		{
			if (((uint)(mask >> i) & (true ? 1u : 0u)) != 0)
			{
				HostTotals hostTotals = totals[i];
				w.U(hostTotals.BulletTenths).U(hostTotals.MeleeTenths).U(hostTotals.ExplosionTenths)
					.U(hostTotals.Kills)
					.U(hostTotals.Landed)
					.U(hostTotals.Weak)
					.U(hostTotals.Backstabs)
					.U(hostTotals.Woken)
					.U(hostTotals.Packs)
					.U(hostTotals.Supplied);
			}
		}
	}

	internal static HostTotals[] ReadLink(PayloadReader read, out bool live, out int mask, out bool extended)
	{
		int num = (int)read.U();
		bool flag = (uint)(num - 1) <= 1u;
		live = flag;
		extended = num == 2;
		mask = 0;
		HostTotals[] array = new HostTotals[4];
		if (!live)
		{
			return array;
		}
		mask = (int)read.U() & 0xF;
		for (int i = 0; i < 4; i++)
		{
			if (((uint)(mask >> i) & (true ? 1u : 0u)) != 0)
			{
				array[i] = new HostTotals
				{
					BulletTenths = (uint)read.U(),
					MeleeTenths = (uint)read.U(),
					ExplosionTenths = (uint)read.U(),
					Kills = (uint)read.U(),
					Landed = (uint)read.U(),
					Weak = (uint)read.U(),
					Backstabs = (uint)read.U(),
					Woken = (uint)read.U(),
					Packs = (uint)(extended ? read.U() : 0u),
					Supplied = (uint)(extended ? read.U() : 0u)
				};
			}
		}
		return array;
	}

	internal static void WriteHurt(PayloadWriter w, in HostHurt h, int entity)
	{
		w.U((ulong)h.Slot).U((ulong)h.Kind).U(h.DamageTenths)
			.U((ulong)(h.FromPlayer + 1))
			.U((entity < 0) ? 0 : ((ulong)entity + 1uL))
			.U(h.AgeMs);
	}

	internal static void WriteSupply(PayloadWriter w, in HostSupply s)
	{
		w.U((ulong)s.Giver).U((ulong)s.Receiver).U((ulong)s.Kind)
			.U(s.AgeMs);
	}

	internal static void WritePack(PayloadWriter w, in HostPack p)
	{
		w.U((ulong)p.Slot).U(p.AgeMs);
	}

	internal static void WriteRay(PayloadWriter w, in HostRay r)
	{
		w.U((ulong)r.Slot).U((ulong)(r.Hit ? 1 : 0)).U(r.AgeMs);
	}
}
