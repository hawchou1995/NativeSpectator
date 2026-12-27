using System;
using System.IO;
using System.Linq;
using HawReplayFoundation;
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

// HawCore is the required runtime front door. ForgeCore presence must never make a missing HawCore acceptable.
var compatLogs = new System.Collections.Generic.List<string>();
var compatDisabled = ForgeCoreCompatBridge.Attach(() => null, false, compatLogs.Add);
Check(compatDisabled.Source == CompatSource.Disabled && compatLogs.Count == 1 && !compatDisabled.AllowBroadcast("k1", false), "compat: no HawCore disables safely");
var compatForgeCorePresent = ForgeCoreCompatBridge.Attach(() => null, true, compatLogs.Add);
Check(compatForgeCorePresent.Source == CompatSource.Disabled && compatLogs.Count == 2 && !compatForgeCorePresent.AllowBroadcast("k1", false), "compat: ForgeCore cannot replace required HawCore");
var compatHaw = ForgeCoreCompatBridge.Attach(() => new object(), true, compatLogs.Add);
Check(compatHaw.Source == CompatSource.HawCore && compatLogs.Count == 3, "compat: present HawCore selects the HawCore path");
Check(compatHaw.AllowBroadcast("k1", false) && !compatHaw.AllowBroadcast("k1", false), "compat: HawCore path deduplicates by business key");
compatHaw.BeginRound("r2");
Check(compatHaw.AllowBroadcast("k1", false), "compat: new round clears the dedupe table");
compatHaw.BeginRound("r2");
Check(!compatHaw.AllowBroadcast("", false), "compat: empty business key is refused");
compatLogs.Clear();
var compatThrown = ForgeCoreCompatBridge.Attach(() => throw new InvalidOperationException("probe"), true, compatLogs.Add);
Check(compatThrown.Source == CompatSource.Disabled && compatLogs.Count == 2, "compat: failed HawCore probe stays disabled");
Check(ForgeCoreCompatBridge.DiscoverHawCore(new[] { typeof(ForgeCoreCompatBridge).Assembly }) == null, "compat: discovery without HawCore plugin returns null");
var readyService = new ReadyService();
var compatReady = ForgeCoreCompatBridge.Attach(() => readyService, true, compatLogs.Add);
Check(compatReady.Source == CompatSource.HawCore && compatReady.HawCoreAuthoritative, "compat: Ready HawCore is authoritative");
Check(!compatReady.AllowBroadcast("hs|1|1"), "compat: authoritative HawCore suppresses every ForgeCore send");
var compatReadyNotAuthority = new NotReadyService();
var compatLegacy2 = ForgeCoreCompatBridge.Attach(() => compatReadyNotAuthority, true, compatLogs.Add);
Check(!compatLegacy2.HawCoreAuthoritative && compatLegacy2.AllowBroadcast("hs|1|1") && !compatLegacy2.AllowBroadcast("hs|1|1"), "compat: HawCore not-ready path deduplicates safely");
compatLegacy2.BeginRound("hs-2");
Check(compatLegacy2.AllowBroadcast("hs|1|1"), "compat: new round clears HostSync dedupe");
var compatDisabled2 = ForgeCoreCompatBridge.Attach(() => null, true, compatLogs.Add);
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
// Recording policy: two tiers (HawCore global wins), per-process switch never persists.
Check(RecordingPolicy.HasNoRecordingSwitch(new[] { "game.exe", RecordingPolicy.NoRecordingSwitch }) && !RecordingPolicy.HasNoRecordingSwitch(new[] { "game.exe" }) && !RecordingPolicy.HasNoRecordingSwitch(null), "recording: no-recording switch detection");
var recLegacy = new RecordingValues(true, "C:/legacy", 200);
var recGlobal = new RecordingValues(false, "C:/global", 500);
Check(RecordingPolicy.Resolve(recLegacy, recGlobal, globalAvailable: true) == recGlobal, "recording: global configuration wins when HawCore is available");
Check(RecordingPolicy.Resolve(recLegacy, recGlobal, globalAvailable: false) == recLegacy, "recording: legacy configuration is used without HawCore");
Check(!RecordingPolicy.AllowsRecording(false, false) && !RecordingPolicy.AllowsRecording(true, true) && RecordingPolicy.AllowsRecording(true, false), "recording: both switches must allow");
Check(!RecordingPolicy.ShouldBindGlobal(true) && RecordingPolicy.ShouldBindGlobal(false), "recording: no-recording switch skips global binding");
int bindCalls = 0;
var recSessionOff = RecordingPolicy.Startup(true, recLegacy, () => { bindCalls++; return recGlobal; });
Check(bindCalls == 0 && recSessionOff == recLegacy, "recording: startup with no-recording never calls global binding");
var recGlobalChosen = RecordingPolicy.Startup(false, recLegacy, () => { bindCalls++; return recGlobal; });
Check(bindCalls == 1 && recGlobalChosen == recGlobal, "recording: startup uses global values when binding succeeds");
var recFallback = RecordingPolicy.Startup(false, recLegacy, () => null);
Check(recFallback == recLegacy, "recording: startup falls back to legacy when global binding fails");
Check(RecordingPolicy.Section == "录像" && RecordingPolicy.EnabledKey == "启用录像" && RecordingPolicy.FolderKey == "录像文件夹" && RecordingPolicy.LimitKey == "磁盘上限（MB）", "recording: HawCore section and keys");
// BLOCK2 regression: HawCore master switch (HawModule.Active) gates recording and key mirroring.
Check(RecordingPolicy.MasterAllows(hawCorePresent: false, moduleActive: false), "recording: no HawCore keeps the legacy fallback open");
Check(!RecordingPolicy.MasterAllows(hawCorePresent: true, moduleActive: false), "recording: inactive HawCore module closes the master gate");
Check(RecordingPolicy.MasterAllows(hawCorePresent: true, moduleActive: true), "recording: active HawCore module keeps the master gate open");
Check(!RecordingPolicy.CanStart(true, false, hawCorePresent: true, moduleActive: false), "recording: disabled module never starts a recording even when configured on");
Check(RecordingPolicy.CanStart(true, false, hawCorePresent: true, moduleActive: true), "recording: enabled module with configured switch on starts");
Check(!RecordingPolicy.CanStart(true, true, hawCorePresent: false, moduleActive: true), "recording: command line switch still wins without HawCore");
Check(!RecordingPolicy.CanStart(false, false, hawCorePresent: false, moduleActive: true), "recording: configured off still refuses without HawCore");
Check(RecordingPolicy.AllowsMirror(false, hawCorePresent: true, moduleActive: true), "mirror: active HawCore module allows mirroring");
Check(!RecordingPolicy.AllowsMirror(false, hawCorePresent: true, moduleActive: false), "mirror: inactive HawCore module stops mirroring");
Check(RecordingPolicy.AllowsMirror(false, hawCorePresent: false, moduleActive: false), "mirror: no HawCore keeps mirroring on the legacy path");
Check(!RecordingPolicy.AllowsMirror(true, hawCorePresent: false, moduleActive: true), "mirror: command line switch stops mirroring");
// BLOCK3 regression: void SetMode must be confirmed by reading back the real mode; bool keeps its contract.
Check(RecordingPolicy.ConfirmsModeApplication(typeof(void), null, "Double", "Double"), "mode: void SetMode confirmed by read-back");
Check(!RecordingPolicy.ConfirmsModeApplication(typeof(void), null, "Press", "Double"), "mode: void SetMode rejected when read-back differs");
Check(!RecordingPolicy.ConfirmsModeApplication(typeof(void), null, null, "Double"), "mode: void SetMode rejected when mode cannot be read back");
Check(RecordingPolicy.ConfirmsModeApplication(typeof(bool), true, "Double", "Double"), "mode: bool SetMode true accepted");
Check(!RecordingPolicy.ConfirmsModeApplication(typeof(bool), false, "Double", "Double"), "mode: bool SetMode false rejected");
Check(!RecordingPolicy.ConfirmsModeApplication(typeof(bool), true, "Press", "Double"), "mode: bool true without the real change rejected");
Check(!RecordingPolicy.ConfirmsModeApplication(typeof(bool), null, "Double", "Double"), "mode: bool SetMode with null result rejected");
Check(!RecordingPolicy.ConfirmsModeApplication(typeof(int), 1, "Double", "Double"), "mode: unexpected SetMode return type rejected");
Check(!RecordingPolicy.ConfirmsModeApplication(null, null, "Double", "Double"), "mode: missing SetMode metadata rejected");

// Key file location/migration and Chinese labels.
Check(HawKeyPolicy.ChooseKeysPath("C:/HawCore", "C:/BepInEx/config/HawChow.NativeSpectator.Core.keys.cfg") == Path.Combine("C:/HawCore", "NativeSpectator.keys.cfg"), "keys: HawCore root selects the shared keys file");
Check(HawKeyPolicy.ChooseKeysPath(null, "C:/legacy.keys.cfg") == "C:/legacy.keys.cfg" && HawKeyPolicy.ChooseKeysPath("", "C:/legacy.keys.cfg") == "C:/legacy.keys.cfg", "keys: no HawCore falls back to the legacy file");
var keyTmp = Path.Combine(Path.GetTempPath(), "ns-keys-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(keyTmp);
try
{
	var newKeys = Path.Combine(keyTmp, "NativeSpectator.keys.cfg");
	var oldKeys = Path.Combine(keyTmp, "HawChow.NativeSpectator.Core.keys.cfg");
	Check(!HawKeyPolicy.ShouldMigrate(newKeys, oldKeys), "keys: nothing is migrated when both files are absent");
	File.WriteAllText(oldKeys, "old");
	File.WriteAllText(newKeys, "new");
	Check(!HawKeyPolicy.ShouldMigrate(newKeys, oldKeys), "keys: an existing global file is never overwritten");
	File.Delete(newKeys);
	Check(HawKeyPolicy.ShouldMigrate(newKeys, oldKeys), "keys: legacy file is copied once when the global file is absent");
	File.Copy(oldKeys, newKeys);
	Check(File.ReadAllText(newKeys) == "old" && File.ReadAllText(oldKeys) == "old", "keys: migration copy leaves the legacy file untouched");
	Check(!HawKeyPolicy.ShouldMigrate(oldKeys, oldKeys), "keys: identical paths are never migrated");
}
finally
{
	Directory.Delete(keyTmp, true);
}
Check(HawKeyPolicy.ChineseLabel("keys.confirm", "Confirm", _ => "") == "确认" && HawKeyPolicy.ChineseLabel("keys.cancel", "Cancel", _ => "") == "取消", "keys: confirm/cancel labels are Chinese");
Check(HawKeyPolicy.ChineseLabel("keys.foo", "Foo", _ => "Foo") == "Foo", "keys: English lookup falls back to the action name");
Check(HawKeyPolicy.ChineseLabel("keys.foo", "Foo", _ => "测试动作") == "测试动作", "keys: Chinese lookup is used");
Check(HawKeyPolicy.HasChinese("测试") && !HawKeyPolicy.HasChinese("Test"), "keys: Chinese detection");

// KeyBindMirror: global priority, validation, write-back and loop protection.
var fakeStore = new FakeMirrorStore();
int keySaves = 0;
var keyMirror = new KeyBindMirror(() => keySaves++);
keyMirror.UseStore(fakeStore);
var fakeAction = new FakeMirrorAction();
Check(keyMirror.Ready && keyMirror.Attach("确认", fakeAction) == 4, "mirror: attaches four entries for one action");
Check(fakeAction.Key == "G" && fakeAction.Mode == "Press" && fakeStore.Entry("确认").Value == "G" && fakeStore.Entry("确认·模式").Value == "Press", "mirror: initial values are copied from the action");
Check(keyMirror.Attach("确认", fakeAction) == 0 && keyMirror.Mirrors.Count == 4, "mirror: duplicate attach binds nothing");
// A stored global value wins at attach time and is applied to the action.
var globalStore = new FakeMirrorStore();
globalStore.Preload("取消", "Ctrl+H");
int globalSaves = 0;
var globalMirror = new KeyBindMirror(() => globalSaves++);
globalMirror.UseStore(globalStore);
var globalAction = new FakeMirrorAction();
globalMirror.Attach("取消", globalAction);
Check(globalAction.Key == "Ctrl+H" && globalStore.Entry("取消").Value == "Ctrl+H" && globalSaves == 1, "mirror: existing global value wins at attach");
// Page edit: valid key is applied and the key file is saved.
var editStore = new FakeMirrorStore();
int editKeySaves = 0;
var editMirror = new KeyBindMirror(() => editKeySaves++);
editMirror.UseStore(editStore);
var editAction = new FakeMirrorAction();
editMirror.Attach("确认", editAction);
editKeySaves = 0;
editStore.Entry("确认").Set("Mouse3");
Check(editAction.Key == "Mouse3" && editKeySaves == 1 && editStore.Entry("确认").Value == "Mouse3", "mirror: page edit changes the action and saves the key file");
// Invalid key is refused and the mirror is restored from the action.
editStore.Entry("确认").Set("NotAKey");
Check(editAction.Key == "Mouse3" && editStore.Entry("确认").Value == "Mouse3", "mirror: invalid key is rejected and restored");
// Mode edit and unsupported mode.
editStore.Entry("确认·模式").Set("Double");
Check(editAction.Mode == "Double" && editStore.Entry("确认·模式").Value == "Double", "mirror: valid mode is applied");
editStore.Entry("确认·模式").Set("Bogus");
Check(editAction.Mode == "Double" && editStore.Entry("确认·模式").Value == "Double", "mirror: invalid mode is rejected and restored");
editStore.Entry("确认·模式").Set("Tap");
Check(editAction.Mode == "Double" && editStore.Entry("确认·模式").Value == "Double", "mirror: unsupported mode is rejected and restored");
// Hold/window edits: valid, out of range, NaN and non-numeric.
editStore.Entry("确认·长按秒").Set("0.5");
Check(editAction.Hold == 0.5f && editStore.Entry("确认·长按秒").Value == "0.5", "mirror: valid hold seconds are applied");
editStore.Entry("确认·长按秒").Set("2");
Check(editAction.Hold == 0.5f && editStore.Entry("确认·长按秒").Value == "0.5", "mirror: out-of-range hold is rejected and restored");
editStore.Entry("确认·长按秒").Set("NaN");
Check(editAction.Hold == 0.5f && editStore.Entry("确认·长按秒").Value == "0.5", "mirror: NaN hold is rejected and restored");
editStore.Entry("确认·长按秒").Set("abc");
Check(editAction.Hold == 0.5f && editStore.Entry("确认·长按秒").Value == "0.5", "mirror: non-numeric hold is rejected and restored");
editStore.Entry("确认·双击秒").Set("0.4");
Check(editAction.Window == 0.4f && editStore.Entry("确认·双击秒").Value == "0.4", "mirror: valid window seconds are applied");
editStore.Entry("确认·双击秒").Set("0.7");
Check(editAction.Window == 0.4f && editStore.Entry("确认·双击秒").Value == "0.4", "mirror: out-of-range window is rejected and restored");
// Action -> mirror push on key save, no loop, and exact equality avoids writes.
editAction.Key = "F5";
editMirror.OnKeysSaved();
Check(editStore.Entry("确认").Value == "F5", "mirror: key save pushes the action value to the mirror");
int savesBefore = editStore.Saves;
editMirror.OnKeysSaved();
Check(editStore.Saves == savesBefore, "mirror: unchanged values do not rewrite storage");
editAction.Key = "NotAKey";
editMirror.OnKeysSaved();
Check(editStore.Entry("确认").Value == "NotAKey" && editAction.Key == "NotAKey", "mirror: push does not re-enter the validation loop");
// External edit picked up by polling (HawCore Reload does not raise SettingChanged).
editStore.Entry("确认").QuietSet("F6");
editMirror.PollStore();
Check(editAction.Key == "F6" && editStore.Entry("确认").Value == "F6", "mirror: polling applies an external file edit");
editStore.Entry("确认").QuietSet("Bad+Key");
editMirror.PollStore();
Check(editStore.Entry("确认").Value == "F6" && editAction.Key == "F6", "mirror: polling restores an invalid external value");
// BLOCK2 regression: a closed master gate blocks validation write-back and storage saves, and
// an open gate resumes without losing the stored values.
bool gateOpen = false;
var gateStore = new FakeMirrorStore();
int gateSaves = 0;
var gateMirror = new KeyBindMirror(() => gateSaves++);
gateMirror.UseStore(gateStore);
gateMirror.UseGate(() => gateOpen);
var gateAction = new FakeMirrorAction();
Check(gateMirror.Attach("确认", gateAction) == 0 && gateMirror.Mirrors.Count == 0 && gateStore.Saves == 0, "mirror: closed master gate attaches nothing");
gateOpen = true;
Check(gateMirror.Attach("确认", gateAction) == 4 && gateAction.Key == "G" && gateStore.Entry("确认").Value == "G", "mirror: reopening the master gate resumes attach");
gateOpen = false;
gateStore.Entry("确认").Set("Bad+Key");
Check(gateAction.Key == "G" && gateStore.Entry("确认").Value == "Bad+Key" && gateStore.Saves == 0, "mirror: closed master gate stops validation write-back and save");
int gateSavesBefore = gateStore.Saves;
gateMirror.OnKeysSaved();
Check(gateStore.Saves == gateSavesBefore, "mirror: closed master gate stops pushing keys");
gateStore.Entry("确认").QuietSet("F7");
gateMirror.PollStore();
Check(gateAction.Key == "G" && gateStore.Entry("确认").Value == "F7", "mirror: closed master gate stops polling external edits");
gateOpen = true;
gateMirror.PollStore();
Check(gateAction.Key == "F7" && gateStore.Entry("确认").Value == "F7", "mirror: reopening the master gate applies the stored edit");
// Hot reload regression: HawCore global switch/folder/master are re-evaluated in the same level.
Check(RecordingPolicyHot.Decide(recording: false, allowed: false, "C:/old", "C:/old") == RecordingAction.Keep, "hot: idle disabled stays idle");
Check(RecordingPolicyHot.Decide(recording: true, allowed: false, "C:/old", "C:/old") == RecordingAction.Stop, "hot: disabling recording stops and seals the active file");
Check(RecordingPolicyHot.Decide(recording: true, allowed: true, "C:/old", "C:/old") == RecordingAction.Keep, "hot: unchanged settings keep recording");
Check(RecordingPolicyHot.Decide(recording: true, allowed: true, "C:/old", "C:/new") == RecordingAction.Restart, "hot: folder change seals the old segment and starts a new one");
string hotEquivRoot = Path.Combine(Path.GetTempPath(), "ns-hot-equiv");
Check(RecordingPolicyHot.Decide(recording: true, allowed: true, hotEquivRoot + Path.DirectorySeparatorChar, hotEquivRoot) == RecordingAction.Keep, "hot: equivalent folder spelling (platform trailing separator) does not restart");
Check(RecordingPolicyHot.Decide(recording: true, allowed: true, Path.Combine(hotEquivRoot, "..", "ns-hot-equiv"), hotEquivRoot) == RecordingAction.Keep, "hot: equivalent folder spelling (dot-dot segment) does not restart");
if (OperatingSystem.IsWindows())
    Check(RecordingPolicyHot.Decide(recording: true, allowed: true, "C:/old/", "C:\\old") == RecordingAction.Keep, "hot: equivalent Windows folder spelling does not restart");
Check(RecordingPolicyHot.Decide(recording: true, allowed: false, "C:/old", "C:/new") == RecordingAction.Stop, "hot: disabling wins over folder change");
Check(!RecordingPolicyHot.ShouldStartRecording(allowed: false, levelActive: true, headerReady: true, headerPending: false, replayPending: false, sessionDisabled: false), "hot: disabled cannot start in level");
Check(RecordingPolicyHot.ShouldStartRecording(allowed: true, levelActive: true, headerReady: true, headerPending: false, replayPending: false, sessionDisabled: false), "hot: enabling mid-level starts a recording after the level header is ready");
Check(!RecordingPolicyHot.ShouldStartRecording(allowed: true, levelActive: false, headerReady: true, headerPending: false, replayPending: false, sessionDisabled: false), "hot: no mid-level start after level cleanup");
Check(!RecordingPolicyHot.ShouldStartRecording(allowed: true, levelActive: true, headerReady: false, headerPending: false, replayPending: false, sessionDisabled: false), "hot: no start before a header exists");
Check(!RecordingPolicyHot.ShouldStartRecording(allowed: true, levelActive: true, headerReady: true, headerPending: true, replayPending: false, sessionDisabled: false), "hot: no start while the header is still building");
Check(!RecordingPolicyHot.ShouldStartRecording(allowed: true, levelActive: true, headerReady: true, headerPending: false, replayPending: true, sessionDisabled: false), "hot: no start during replay playback");
Check(!RecordingPolicyHot.ShouldStartRecording(allowed: true, levelActive: true, headerReady: true, headerPending: false, replayPending: false, sessionDisabled: true), "hot: per-process no-recording switch always wins");
Check(RecordingPolicyHot.ShouldCaptureHeader(sessionDisabled: false) && !RecordingPolicyHot.ShouldCaptureHeader(sessionDisabled: true), "hot: header is captured for later enable unless the process switch is set");
Check(RecordingPolicy.Resolve(legacy: new RecordingValues(false, "C:/legacy", 200), global: new RecordingValues(true, "C:/global", 500), globalAvailable: true) == new RecordingValues(true, "C:/global", 500), "hot: live global values win when HawCore is available");
Check(RecordingPolicy.Resolve(legacy: new RecordingValues(false, "C:/legacy", 200), global: new RecordingValues(true, "C:/global", 500), globalAvailable: false) == new RecordingValues(false, "C:/legacy", 200), "hot: no HawCore keeps the legacy fallback values");
string levelSession = File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/NativeSpectator/ForgeReplay/Session.cs")));
Check(!levelSession.Contains("!_levelActive || _header == null") && levelSession.Contains("RecordingPolicyHot.Decide("), "hot: completed header must enter the live decision path");
Check(RecordingPolicyHot.Decide(false, true, "", "C:/recordings") == RecordingAction.Start, "hot: first eligible frame starts a segment");
Check(levelSession.Contains("Replayer.Pending != null || Replayer.Active") && levelSession.Contains("_settled && _stream == null"), "hot: a running replay or settled level cannot start a new recording");
string tempSegments = Path.Combine(Path.GetTempPath(), "recording-switch-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tempSegments);
try
{
    string firstPath = Path.Combine(tempSegments, "same.frpl");
    string secondPath = Path.Combine(tempSegments, "same-2.frpl");
    Check(RecordingPolicyHot.ResolveSegmentFile("same", tempSegments, firstPath, false) == firstPath, "hot: first recording keeps the original name");
    File.WriteAllText(firstPath, "first");
    Check(RecordingPolicyHot.ResolveSegmentFile("same", tempSegments, firstPath, true) == secondPath, "hot: a second recording must never overwrite the first");
    File.WriteAllText(secondPath, "second");
    Check(RecordingPolicyHot.ResolveSegmentFile("same", tempSegments, firstPath, true) == Path.Combine(tempSegments, "same-3.frpl") && File.ReadAllText(firstPath) == "first" && File.ReadAllText(secondPath) == "second", "hot: third segment preserves both previous files");
}
finally { Directory.Delete(tempSegments, true); }

// Self-contained integrated release regressions: HawCore is the only functional mod dependency,
// external ForgeCore is never declared/pulled/borrowed, and private core identity is preserved.
string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var coreFailures = new System.Collections.Generic.List<string>();
void CheckCore(bool ok, string name) { if (!ok) coreFailures.Add(name); else count++; }
var privateCoreLogs = new System.Collections.Generic.List<string>();
ForgeCoreCompatBridge.Attach(() => new object(), true, privateCoreLogs.Add);
CheckCore(privateCoreLogs.Count == 1 && privateCoreLogs[0].Contains("HawCore replay support", StringComparison.OrdinalIgnoreCase), "compat log identifies HawCore replay support: " + string.Join(" | ", privateCoreLogs));
CheckCore(privateCoreLogs.Count == 1 && !privateCoreLogs[0].Contains("single core runtime", StringComparison.OrdinalIgnoreCase), "compat log never claims external ForgeCore is the single core runtime");
string tsManifestText = File.ReadAllText(Path.Combine(repoRoot, "Thunderstore/manifest.json"));
using (var tsManifest = System.Text.Json.JsonDocument.Parse(tsManifestText))
{
	string manifestVersion = tsManifest.RootElement.GetProperty("version_number").GetString() ?? "";
	var deps = tsManifest.RootElement.GetProperty("dependencies").EnumerateArray().Select(e => e.GetString() ?? "").ToArray();
	CheckCore(!deps.Any(d => d.Contains("ForgeCore", StringComparison.OrdinalIgnoreCase)), "Thunderstore manifest declares NO ForgeCore dependency (no auto-pull, no hard/soft dependency)");
	CheckCore(deps.Any(d => d.StartsWith("HawChow-HawCore-", StringComparison.Ordinal)), "Thunderstore manifest keeps HawCore dependency");
	string desc = tsManifest.RootElement.GetProperty("description").GetString() ?? "";
	CheckCore(desc.Contains("HawCore", StringComparison.Ordinal) && !desc.Contains("NAinfini-ForgeCore", StringComparison.Ordinal), "Thunderstore manifest description states HawCore front door without ForgeCore requirement");
	string replayPluginSource0 = File.ReadAllText(Path.Combine(repoRoot, "src/NativeSpectator/ForgeReplay/Plugin.cs"));
	var vm = System.Text.RegularExpressions.Regex.Match(replayPluginSource0, "const string Version = \"([^\"]+)\"");
	CheckCore(vm.Success && vm.Groups[1].Value == manifestVersion, $"Plugin.Version ({(vm.Success ? vm.Groups[1].Value : "?")}) matches manifest version_number ({manifestVersion})");
}
string tsReadme = File.ReadAllText(Path.Combine(repoRoot, "Thunderstore/README.md"));
CheckCore(tsReadme.Contains("不内置核心") && tsReadme.Contains("HawCore") && !tsReadme.Contains("由外部 ForgeCore 提供"), "Thunderstore README documents no embedded core and HawCore dependency");
string replayPluginSource = File.ReadAllText(Path.Combine(repoRoot, "src/NativeSpectator/ForgeReplay/Plugin.cs"));
CheckCore(!replayPluginSource.Contains("NAinfini.ForgeCore") && !replayPluginSource.Contains("SoftDependency") && !replayPluginSource.Contains("FORGECORE_EXTERNAL"), "Plugin.cs has no external ForgeCore dependency and no external-only build branch");
CheckCore(replayPluginSource.Contains("ForgeCoreCompatBridge.HawCoreGuid, \">=1.2.3\"") && !replayPluginSource.Contains("[BepInDependency(\"HawChow.NativeSpectator.Core\")"), "Plugin.cs hard-depends on HawCore 1.2.3 and has no private core dependency");
string netNodeSource = File.ReadAllText(Path.Combine(repoRoot, "../HawCore/Modules/ReplayFoundation/ForgeCore/NetNode.cs"));
CheckCore(netNodeSource.Contains("\"NativeSpectator/hello\"") && netNodeSource.Contains("\"NativeSpectator/world\"") && netNodeSource.Contains("\"NativeSpectator/formats\""), "embedded NetNode uses private NativeSpectator/* GTFO-API event names instead of shared Forge/*");
if (coreFailures.Count > 0) throw new InvalidOperationException("Integrated release regressions failed (" + coreFailures.Count + "):\n - " + string.Join("\n - ", coreFailures));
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

internal sealed class NotReadyService
{
	public bool IsReady => false;
}

internal sealed class FakeMirrorStore : ForgeReplay.IKeyMirrorStore
{
	private readonly System.Collections.Generic.Dictionary<string, FakeMirrorEntry> _entries = new System.Collections.Generic.Dictionary<string, FakeMirrorEntry>();

	internal int Saves { get; private set; }

	internal FakeMirrorEntry Entry(string key) => _entries[key];

	internal void Preload(string key, string value)
	{
		_entries[key] = new FakeMirrorEntry(value);
	}

	public ForgeReplay.IKeyMirrorEntry Bind(string key, string defaultValue, string description)
	{
		if (!_entries.TryGetValue(key, out FakeMirrorEntry entry))
		{
			entry = new FakeMirrorEntry(defaultValue);
			_entries[key] = entry;
		}
		return entry;
	}

	public void Save()
	{
		Saves++;
	}
}

internal sealed class FakeMirrorEntry : ForgeReplay.IKeyMirrorEntry
{
	private Action _changed = delegate { };

	internal FakeMirrorEntry(string value)
	{
		Value = value;
	}

	public string Value { get; set; }

	public void SetChangedHandler(Action changed)
	{
		_changed = changed;
	}

	internal void Set(string value)
	{
		Value = value;
		_changed();
	}

	internal void QuietSet(string value)
	{
		Value = value;
	}
}

internal sealed class FakeMirrorAction : ForgeReplay.IKeyMirrorAction
{
	internal string Key = "G";
	internal string Mode = "Press";
	internal float Hold = 0.25f;
	internal float Window = 0.3f;

	public string Id => "HawChow.NativeSpectator.Core.confirm";
	public string KeyText => Key;
	public string ModeText => Mode;
	public string HoldText => Hold.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
	public string WindowText => Window.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

	public bool TrySetKey(string value, out bool changed)
	{
		changed = false;
		if (value.Length == 0 || value == "NotAKey" || value.Contains('+') && value != "Ctrl+H")
		{
			return false;
		}
		changed = value != Key;
		Key = value;
		return true;
	}

	public bool TrySetMode(string value, out bool changed)
	{
		changed = false;
		if (value != "Press" && value != "Double")
		{
			return false;
		}
		changed = value != Mode;
		Mode = value;
		return true;
	}

	public bool TrySetHold(string value, out bool changed)
	{
		changed = false;
		if (!float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) || !(seconds >= 0.1f && seconds <= 1f))
		{
			return false;
		}
		changed = Math.Abs(seconds - Hold) >= 0.001f;
		Hold = seconds;
		return true;
	}

	public bool TrySetWindow(string value, out bool changed)
	{
		changed = false;
		if (!float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) || !(seconds >= 0.1f && seconds <= 0.6f))
		{
			return false;
		}
		changed = Math.Abs(seconds - Window) >= 0.001f;
		Window = seconds;
		return true;
	}
}
