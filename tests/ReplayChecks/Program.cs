using System;
using System.IO;
using System.Linq;
using ForgeCore;
using ForgeReplay;

int count = 0;
void Check(bool result, string name)
{
	if (!result) throw new InvalidOperationException(name);
	count++;
}
void Reject<T>(Action action, string name) where T : Exception
{
	try { action(); }
	catch (T) { count++; return; }
	throw new InvalidOperationException(name);
}

// Task 4: HawCore compat bridge - degrade, legacy fallback, dedupe and authority suppression.
var compatLogs = new System.Collections.Generic.List<string>();
var compatDisabled = ForgeCoreCompatBridge.Attach(() => null, false, compatLogs.Add);
Check(compatDisabled.Source == CompatSource.Disabled && compatLogs.Count == 1 && !compatDisabled.AllowBroadcast("k1", false), "compat: no HawCore and no ForgeCore disables safely");
var compatLegacy = ForgeCoreCompatBridge.Attach(() => null, true, compatLogs.Add);
Check(compatLegacy.Source == CompatSource.ForgeCoreLegacy && compatLogs.Count == 2, "compat: missing HawCore falls back to legacy ForgeCore");
Check(compatLegacy.AllowBroadcast("k1", false) && !compatLegacy.AllowBroadcast("k1", false), "compat: legacy ForgeCore path deduplicates by business key");
Check(!compatLegacy.AllowBroadcast("k2", true), "compat: HawCore authority suppresses the ForgeCore broadcast");
var compatHaw = ForgeCoreCompatBridge.Attach(() => new object(), true, compatLogs.Add);
Check(compatHaw.Source == CompatSource.HawCore && compatLogs.Count == 3, "compat: present HawCore selects the HawCore path");
Check(compatHaw.AllowBroadcast("k1", false) && !compatHaw.AllowBroadcast("k1", false), "compat: HawCore path deduplicates by business key");
compatHaw.BeginRound("r2");
Check(compatHaw.AllowBroadcast("k1", false), "compat: new round clears the dedupe table");
compatHaw.BeginRound("r2");
Check(!compatHaw.AllowBroadcast("", false), "compat: empty business key is refused");
compatLogs.Clear();
var compatThrown = ForgeCoreCompatBridge.Attach(() => throw new InvalidOperationException("probe"), true, compatLogs.Add);
Check(compatThrown.Source == CompatSource.ForgeCoreLegacy && compatLogs.Count == 2, "compat: throwing probe degrades to legacy ForgeCore");
Check(ForgeCoreCompatBridge.DiscoverHawCore(new[] { typeof(ForgeCoreCompatBridge).Assembly }) == null, "compat: discovery without HawCore plugin returns null");
var readyService = new ReadyService();
var compatReady = ForgeCoreCompatBridge.Attach(() => readyService, true, compatLogs.Add);
Check(compatReady.Source == CompatSource.HawCore && compatReady.HawCoreAuthoritative, "compat: Ready HawCore is authoritative");
Check(!compatReady.AllowBroadcast("hs|1|1"), "compat: authoritative HawCore suppresses every ForgeCore send");
var compatLegacy2 = ForgeCoreCompatBridge.Attach(() => null, true, compatLogs.Add);
Check(!compatLegacy2.HawCoreAuthoritative && compatLegacy2.AllowBroadcast("hs|1|1") && !compatLegacy2.AllowBroadcast("hs|1|1"), "compat: legacy ForgeCore sends once per key");
compatLegacy2.BeginRound("hs-2");
Check(compatLegacy2.AllowBroadcast("hs|1|1"), "compat: new round clears HostSync dedupe");
var compatDisabled2 = ForgeCoreCompatBridge.Attach(() => null, false, compatLogs.Add);
Check(!compatDisabled2.AllowBroadcast("hs|1|2"), "compat: disabled bridge suppresses ForgeCore send");

var metadata = new ReplayHeader
{
	RundownId = 7, Tier = 2, Index = 1, BuildSeed = -111, HostIdSeed = 42, SessionSeed = 77,
	RundownName = "本地检查", Start = StartMode.MidJoin,
	Plugins = { new PluginEntry("Example", "1", "hash") }
};
var header = metadata.Encode();
var decoded = ReplayHeader.Decode(header);
Check(decoded.BuildSeed == -111 && decoded.HostIdSeed == 42 && decoded.SessionSeed == 77 &&
	decoded.RundownId == 7 && decoded.Tier == 2 && decoded.Index == 1 && decoded.RundownName == "本地检查" &&
	decoded.Start == StartMode.MidJoin && decoded.Plugins.SequenceEqual(metadata.Plugins), "map and seeds");
Reject<FormatException>(() => ReplayHeader.Decode(header.Concat(new byte[] { 1 }).ToArray()), "trailing bytes");
using var recording = new MemoryStream();
var writer = ChunkLog.Create(recording, 13);
// Live playback sees this file in fragments, before the writer finishes.
writer.Append(0, 0, 0, header);
var firstLength = (int)writer.Length;
byte[] data = Enumerable.Repeat((byte)7, 8192).ToArray();
writer.Append(1, 10, 3000, data);
var prefix = recording.ToArray();
Check(prefix.Length < data.Length, "Brotli compression");
using var live = new MemoryStream();
live.Write(prefix, 0, prefix.Length - 1);
var reader = ChunkLog.Open(live, 13);
Check(!reader.IsComplete && !reader.HasInvalidChunk && reader.Chunks.Count == 1, "partial tail");
Check(reader.ReadableBytes == firstLength && reader.Read(reader.Chunks[0]).SequenceEqual(header), "header");
var path = Path.GetTempFileName();
try
{
	File.WriteAllBytes(path, prefix[..firstLength]);
	Check(!SpectatorLobby.Probe(path), "header is not playable");
	File.WriteAllBytes(path, prefix[..^1]);
	Check(!SpectatorLobby.Probe(path), "partial chunk is not playable");
	File.WriteAllBytes(path, prefix);
	Check(SpectatorLobby.Probe(path), "first timed chunk is playable before finish");
	using var events = new MemoryStream();
	var eventWriter = ChunkLog.Create(events, 13);
	eventWriter.Append(0, 0, 0, header);
	eventWriter.Append(1, 0, 0, data);
	eventWriter.Append(3, 0, 100, data);
	File.WriteAllBytes(path, events.ToArray());
	Check(!SpectatorLobby.Probe(path), "zero end and unrelated types are ignored");
	eventWriter.Append(2, 1, 100, data);
	File.WriteAllBytes(path, events.ToArray());
	Check(SpectatorLobby.Probe(path), "timed type 2 is playable");
}
finally { File.Delete(path); }
Check(!SpectatorLobby.Probe(path), "missing file can be retried");
live.Position = live.Length;
live.WriteByte(prefix[^1]);
reader.Refresh();
reader.Refresh();
Check(reader.Chunks.Count == 2 && reader.Chunks[1].EndMs == 3000, "incremental refresh is idempotent");
Check(reader.Read(reader.Chunks[1]).SequenceEqual(data), "compressed payload");
prefix[^1] ^= 1;
using var broken = new MemoryStream(prefix);
var bad = ChunkLog.Open(broken, 13);
Check(bad.HasInvalidChunk && bad.Chunks.Count == 1, "broken CRC preserves earlier chunk");
Reject<ChunkLogFormatException>(() => ChunkLog.Open(live, 12), "wrong format");
Reject<ArgumentException>(() => writer.Append(1, 2, 1, header), "inverted time");
writer.Finish();
var archived = ChunkLog.Open(recording, 13);
Check(archived.IsComplete && archived.Chunks.Count == 2, "finished index");
Check(archived.Read(archived.Chunks[1]).SequenceEqual(data), "indexed read");
Reject<InvalidOperationException>(() => writer.Append(1, 0, 1, data), "append after finish");

var clock = new PlaybackClock(1000, followGrowingFile: true);
clock.Play();
clock.Advance(1.5f);
Check(clock.AtEnd && !clock.Playing, "caught up");
clock.Extend(1500);
Check(clock.Playing && clock.PositionMs == 1000, "auto-resume");
clock.Advance(1);
clock.Pause();
clock.Extend(2000);
Check(!clock.Playing && clock.DurationMs == 2000, "manual pause survives extension");
clock.Seek(3000);
clock.Step(-1);
Check(clock.PositionMs == 1967, "bounded seek and step");
var offline = new PlaybackClock(100);
offline.Play();
offline.Advance(1);
offline.Extend(200);
Check(!offline.Playing, "offline playback stays paused");
var diff = ModDifference.Of(new[] { new PluginEntry("A", "1", "x"), new PluginEntry("B", "1", "x") },
	new[] { new PluginEntry("A", "1", "y"), new PluginEntry("B", "2", "x"), new PluginEntry("C", "1", "z") });
Check(diff.OtherVersion.Single().Guid == "B" && diff.OnlyHere.Single() == "C" && diff.OnlyRecorded.Count == 0,
	"mod comparison uses identifiers and versions");
byte[] png = Convert.FromHexString("89504E470D0A1A0A0000000D4948445200000140000000F0");
Check(Png.TrySize(png, out var w, out var h) && w == 320 && h == 240, "IHDR dimensions");
png[15] ^= 1;
Check(!Png.TrySize(png, out _, out _) && !Png.TrySize(Array.Empty<byte>(), out _, out _), "invalid PNG");
// A live Timeline keeps one reader: growing the file scans only appended bytes and reads new chunks.
byte[] EventBlock(byte key)
{
	byte[] payload = new byte[512];
	new Random(7).NextBytes(payload);
	payload[0] = key;
	byte[] block = new byte[1 + 1 + 2 + 2 + payload.Length];
	int position = 0;
	block[position++] = 2; // event record
	block[position++] = 0; // delta ms
	block[position++] = 20; // Door state event (u16)
	block[position++] = 0;
	Compact.WriteVar(block, ref position, (ulong)payload.Length);
	Buffer.BlockCopy(payload, 0, block, position, payload.Length);
	position += payload.Length;
	return block[..position];
}
var timelineLog = new MemoryStream();
var timelineWriter = ChunkLog.Create(timelineLog, 13);
timelineWriter.Append(0, 0, 0, header);
for (int i = 0; i < 8; i++)
{
	timelineWriter.Append(2, (uint)(i * 1000), (uint)(i * 1000 + 900), EventBlock((byte)(i + 1)));
}
int prefixLength = (int)timelineWriter.Length;
timelineWriter.Append(2, 8000, 8900, EventBlock(9));
int middleLength = (int)timelineWriter.Length;
timelineWriter.Append(2, 9000, 9900, EventBlock(10));
byte[] timelineBytes = timelineLog.ToArray();
using var timelineStream = new MemoryStream();
timelineStream.Write(timelineBytes, 0, prefixLength);
var timelineCounter = new CountingStream(timelineStream);
var timeline = new Timeline(ChunkLog.Open(timelineCounter, 13));
Check(timeline.DurationMs == 7900 && timeline.State.Objects.ContainsKey(new StateKey(20, 1)),
	"timeline starts from the live prefix");
timelineStream.Position = timelineStream.Length;
timelineStream.Write(timelineBytes, prefixLength, middleLength - prefixLength);
long timelineMark = timelineCounter.BytesRead;
timeline.Refresh();
long timelineGrown = timelineCounter.BytesRead - timelineMark;
Check(timeline.DurationMs == 8900 && timelineGrown > 0 && timelineGrown < prefixLength,
	"timeline refresh scans only appended bytes");
timelineMark = timelineCounter.BytesRead;
timeline.Refresh();
Check(timelineCounter.BytesRead == timelineMark && timeline.DurationMs == 8900,
	"timeline refresh without growth reads nothing");
timelineStream.Position = timelineStream.Length;
timelineStream.Write(timelineBytes, middleLength, timelineBytes.Length - middleLength);
timelineMark = timelineCounter.BytesRead;
timeline.Refresh();
timelineGrown = timelineCounter.BytesRead - timelineMark;
Check(timeline.DurationMs == 9900 && timelineGrown > 0 && timelineGrown < prefixLength,
	"timeline refresh reuses the same reader");
timeline.Seek(9900);
Check(timeline.PositionMs == 9900 && timeline.State.Objects.ContainsKey(new StateKey(20, 10)),
	"timeline reads chunks added after refresh");
timeline.Seek(500);
Check(timeline.PositionMs == 500 && timeline.State.Objects.ContainsKey(new StateKey(20, 1))
	&& !timeline.State.Objects.ContainsKey(new StateKey(20, 2)), "timeline seeks after refresh");
Console.WriteLine($"PASS: {count} offline checks");

sealed class CountingStream : Stream
{
	private readonly Stream _inner;
	internal long BytesRead { get; private set; }
	internal CountingStream(Stream inner) { _inner = inner; }
	public override bool CanRead => _inner.CanRead;
	public override bool CanSeek => _inner.CanSeek;
	public override bool CanWrite => _inner.CanWrite;
	public override long Length => _inner.Length;
	public override long Position { get => _inner.Position; set => _inner.Position = value; }
	public override void Flush() => _inner.Flush();
	public override int Read(byte[] buffer, int offset, int count)
	{
		int read = _inner.Read(buffer, offset, count);
		BytesRead += read;
		return read;
	}
	public override int Read(Span<byte> buffer)
	{
		int read = _inner.Read(buffer);
		BytesRead += read;
		return read;
	}
	public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
	public override void SetLength(long value) => _inner.SetLength(value);
	public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);
}

namespace ForgeReplay
{
	internal static partial class SpectatorLobby
	{
		internal static bool Probe(string path) => Ready(path);
	}
}

internal sealed class ReadyService
{
	public bool IsReady => true;
}
