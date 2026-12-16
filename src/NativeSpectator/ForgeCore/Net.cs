using System;
using System.Collections.Generic;
using System.Threading;

namespace ForgeCore;

public static class Net
{
	private static long _sentMessages;

	private static long _sentBytes;

	private static long _lossyMessages;

	private static long _lossyBytes;

	private static readonly Dictionary<string, long> Drops = new Dictionary<string, long>(StringComparer.Ordinal);

	private static readonly HashSet<(string ModId, string Code)> Noticed = new HashSet<(string, string)>();

	internal const string DropOversized = "net-body-oversized";

	internal const string DropMalformed = "net-body-malformed";

	internal const string DropFormatsUnreadable = "net-formats-unreadable";

	internal const string DropLobbyMalformed = "net-lobby-malformed";

	internal const string DropStateSize = "net-state-size";

	internal const string DropStateInvalid = "net-state-invalid";

	internal const string DropPeerRefused = "net-peer-refused";

	internal const string DropPeerUnverified = "net-peer-unverified";

	internal const string DropManifestMalformed = "net-manifest-malformed";

	internal const string DropStaleWorld = "net-stale-world";

	internal const string DropOutOfOrder = "net-out-of-order";

	internal const string DropNotHost = "net-not-host";

	internal const string DropHelloVersion = "net-hello-version";

	internal const string DropChunk = "net-chunk-orphan";

	internal const string DropBulkVoid = "net-bulk-void";

	internal const string DropRequestStale = "net-request-stale";

	internal const string DropRequestDuplicate = "net-request-duplicate";

	internal const string DropAnswerUnknown = "net-answer-unknown";

	internal const string DropTableGap = "net-table-gap";

	internal static NetNode? Node { get; set; }

	private static NetNode Process => Node ?? throw new InvalidOperationException("ForgeCore's network is not ready (GTFO-API missing?).");

	public static NetWorld World => Node?.World ?? default(NetWorld);

	public static NetTraffic Traffic => new NetTraffic(Interlocked.Read(ref _sentMessages), Interlocked.Read(ref _sentBytes), Interlocked.Read(ref _lossyMessages), Interlocked.Read(ref _lossyBytes));

	internal static Action<string> Notice { get; set; } = delegate
	{
	};

	public static event Action<NetWorld>? WorldChanged
	{
		add
		{
			Process.WorldChanged += value;
		}
		remove
		{
			Process.WorldChanged -= value;
		}
	}

	public static NetChannel Open(string modId)
	{
		return Process.Open(modId);
	}

	internal static void CountSent(int bytes, NetDelivery delivery)
	{
		Interlocked.Increment(ref _sentMessages);
		Interlocked.Add(ref _sentBytes, bytes);
		if (delivery == NetDelivery.Lossy)
		{
			Interlocked.Increment(ref _lossyMessages);
			Interlocked.Add(ref _lossyBytes, bytes);
		}
	}

	public static void Drop(string code)
	{
		lock (Drops)
		{
			Drops[code] = (Drops.TryGetValue(code, out var value) ? (value + 1) : 1);
		}
	}

	public static long Dropped(string code)
	{
		lock (Drops)
		{
			long value;
			return Drops.TryGetValue(code, out value) ? value : 0;
		}
	}

	internal static bool FirstDrop(string modId, string code)
	{
		Drop(code);
		lock (Noticed)
		{
			return Noticed.Add((modId, code));
		}
	}

	internal static void NoteDrop(string modId, string code, string detail)
	{
		Notice("net.drop mod=" + modId + " code=" + code + " " + detail + " (later ones are only counted)");
	}
}
