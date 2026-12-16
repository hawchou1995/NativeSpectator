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
Console.WriteLine($"PASS: {count} offline checks");

namespace ForgeReplay
{
	internal static partial class SpectatorLobby
	{
		internal static bool Probe(string path) => Ready(path);
	}
}
