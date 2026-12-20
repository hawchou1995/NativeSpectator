using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ForgeAudio;

internal static class Assets
{
	private sealed class Prepared
	{
		internal byte[] Data = Array.Empty<byte>();

		internal OggInfo Info;

		internal string Hash = "";

		internal AudioFailure? Failure;
	}

	private sealed class Loading
	{
		internal readonly AudioLibrary Library;

		internal readonly string[] Files;

		internal readonly CancellationTokenSource Cancel = new CancellationTokenSource();

		internal readonly Dictionary<string, ClipLease> Clips = new Dictionary<string, ClipLease>(StringComparer.OrdinalIgnoreCase);

		internal readonly Dictionary<string, AudioFailure> Failed = new Dictionary<string, AudioFailure>(StringComparer.OrdinalIgnoreCase);

		internal Dictionary<string, DecodedAudio> Pcm = new Dictionary<string, DecodedAudio>(StringComparer.OrdinalIgnoreCase);

		internal readonly Dictionary<string, int> PcmUsers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

		internal readonly Dictionary<string, (MixProfile[] Profiles, ClipLease[]?[] Clips)> Mixed = new Dictionary<string, (MixProfile[], ClipLease[][])>(StringComparer.OrdinalIgnoreCase);

		internal readonly HashSet<string> DirectFiles;

		internal readonly HashSet<string> MixedFiles;

		internal Queue<CueDefinition>? Todo;

		internal CueDefinition? MixCue;

		internal MixProfile[] MixProfiles = Array.Empty<MixProfile>();

		internal ClipLease[]?[] MixClips = Array.Empty<ClipLease[]>();

		internal int MixProfile;

		internal int MixVariant;

		internal int MixVariants;

		internal Task<MixedAudio?>? Mixing;

		internal int Index;

		internal Task<Prepared>? Preparing;

		internal Prepared? Ready;

		internal Task<DecodedAudio>? Decoding;

		internal string File => Files[Index];

		internal Loading(AudioLibrary library, string[] files)
		{
			Library = library;
			Files = files;
			DirectFiles = library.Catalog.DirectFiles;
			MixedFiles = library.Catalog.MixedFiles;
		}
	}

	private static readonly Queue<Loading> Pending = new Queue<Loading>();

	private static readonly Dictionary<string, ClipLease> Cache = new Dictionary<string, ClipLease>(StringComparer.Ordinal);

	private static readonly List<AudioLibrary> Libraries = new List<AudioLibrary>();

	private static readonly Dictionary<string, AudioLibrary> ByIdentity = new Dictionary<string, AudioLibrary>(StringComparer.OrdinalIgnoreCase);

	private static Loading? _active;

	internal static long CompressedBytes;

	internal static long DecodedBytes;

	internal static IReadOnlyList<AudioLibrary> Loaded => Libraries;

	internal static AudioLibrary? Find(string identity)
	{
		if (!ByIdentity.TryGetValue(identity, out AudioLibrary value))
		{
			return null;
		}
		return value;
	}

	internal static AudioLibrary Load(string identity, string folder, IReadOnlyDictionary<string, string>? files, string? cues, IReadOnlyDictionary<string, byte[]>? clips = null, double maxSeconds = 3600.0)
	{
		AudioLibrary audioLibrary = new AudioLibrary(identity ?? "", folder);
		if (files != null)
		{
			audioLibrary.Files = new Dictionary<string, string>(files, StringComparer.OrdinalIgnoreCase);
		}
		if (clips != null)
		{
			audioLibrary.Bytes = new Dictionary<string, byte[]>(clips, StringComparer.OrdinalIgnoreCase);
		}
		AudioFailure? audioFailure = null;
		if (!AudioKit.Ready)
		{
			audioFailure = new AudioFailure(AudioError.NotReady, "ForgeAudio is not loaded; ensure the NativeSpectator Core runtime is loaded before your plugin.");
		}
		else if (!AudioKit.OnMainThread)
		{
			audioFailure = new AudioFailure(AudioError.WrongThread, "AudioKit.Load must run on the Unity main thread (your plugin's Load).");
		}
		else
		{
			AudioFailure? failure = ClipUpload.Failure;
			if (failure.HasValue)
			{
				AudioFailure valueOrDefault = failure.GetValueOrDefault();
				audioFailure = valueOrDefault;
			}
			else if (!AudioKit.ValidIdentity(identity))
			{
				audioFailure = new AudioFailure(AudioError.InvalidIdentity, "identity '" + identity + "' must be letters, digits, '.', '_' or '-' (at most 100).");
			}
			else if (ByIdentity.ContainsKey(audioLibrary.Identity))
			{
				audioFailure = new AudioFailure(AudioError.DuplicateLibrary, "a library named '" + identity + "' is already loaded.");
			}
			else if (audioLibrary.Files != null)
			{
				KeyValuePair<string, string> keyValuePair = audioLibrary.Files.FirstOrDefault<KeyValuePair<string, string>>((KeyValuePair<string, string> row) => !Path.IsPathFullyQualified(row.Value));
				if (keyValuePair.Key != null)
				{
					audioFailure = new AudioFailure(AudioError.PathOutsideRoot, "clip '" + keyValuePair.Key + "' is not an absolute path.");
				}
			}
			else if (audioLibrary.Bytes != null)
			{
				foreach (KeyValuePair<string, byte[]> @byte in audioLibrary.Bytes)
				{
					@byte.Deconstruct(out var key, out var value);
					string text = key;
					Result<OggInfo> result = AssetValidation.Ogg(value ?? Array.Empty<byte>(), maxSeconds);
					if (!result.Success)
					{
						audioFailure = new AudioFailure(result.Error.Code, "clip '" + text + "': " + result.Error.Detail);
						break;
					}
				}
			}
			else if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder))
			{
				audioFailure = new AudioFailure(AudioError.PathOutsideRoot, "audio folder '" + folder + "' is not an absolute path; pass the folder to AudioKit.Load.");
			}
			else if (!Directory.Exists(folder))
			{
				audioFailure = new AudioFailure(AudioError.InvalidSource, "audio folder not found: " + folder);
			}
		}
		if (!audioFailure.HasValue)
		{
			try
			{
				if (audioLibrary.Files != null || audioLibrary.Bytes != null)
				{
					IEnumerable<string> enumerable = audioLibrary.Files?.Keys;
					audioLibrary.Catalog = CueCatalog.Build(enumerable ?? audioLibrary.Bytes.Keys, cues);
				}
				else
				{
					string root = Path.GetFullPath(folder);
					string[] files2 = (from file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
						select Path.GetRelativePath(root, file)).ToArray();
					string path = Path.Combine(root, "cues.forge");
					audioLibrary.Catalog = CueCatalog.Build(files2, File.Exists(path) ? File.ReadAllText(path) : null);
				}
				audioFailure = audioLibrary.Catalog.Error;
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				audioFailure = new AudioFailure(AudioError.InvalidSource, "audio folder unreadable: " + ex);
			}
		}
		if (audioFailure.HasValue)
		{
			AudioFailure valueOrDefault2 = audioFailure.GetValueOrDefault();
			audioLibrary.Error = new AudioFailure(valueOrDefault2.Code, identity + ": " + valueOrDefault2.Detail + " No sounds will play.");
			audioLibrary.IsLoaded = true;
			AudioLog.Report(audioLibrary.Error.Value);
			return audioLibrary;
		}
		foreach (KeyValuePair<string, AudioFailure> failure2 in audioLibrary.Catalog.Failures)
		{
			AudioLog.Report(failure2.Value.Code, identity + ": " + failure2.Value.Detail);
		}
		Libraries.Add(audioLibrary);
		ByIdentity[audioLibrary.Identity] = audioLibrary;
		SyncPlays.Register(audioLibrary);
		Loading item = new Loading(audioLibrary, audioLibrary.Catalog.Files);
		Pending.Enqueue(item);
		return audioLibrary;
	}

	internal static void Tick()
	{
		if (_active == null && Pending.Count != 0)
		{
			_active = Pending.Dequeue();
		}
		Loading r = _active;
		if (r == null)
		{
			return;
		}
		if (r.Library.IsDisposed)
		{
			Abort(r);
			return;
		}
		if (r.Index == r.Files.Length)
		{
			if (BuildNext(r))
			{
				Complete(r);
			}
			return;
		}
		string file = r.File;
		try
		{
			bool flag = r.MixedFiles.Contains(file);
			bool flag2 = r.DirectFiles.Contains(file);
			if (r.Ready == null)
			{
				Loading loading = r;
				if (loading.Preparing == null)
				{
					loading.Preparing = Task.Run(() => Prepare(r.Library, file, r.Cancel.Token));
				}
				if (!r.Preparing.IsCompleted)
				{
					return;
				}
				r.Ready = r.Preparing.GetAwaiter().GetResult();
				r.Preparing = null;
				AudioFailure? failure = r.Ready.Failure;
				if (failure.HasValue)
				{
					AudioFailure valueOrDefault = failure.GetValueOrDefault();
					Fail(r, valueOrDefault);
					return;
				}
				if (flag2 && !flag && Cache.TryGetValue(r.Ready.Hash, out ClipLease value))
				{
					value.References++;
					Accept(r, value);
					return;
				}
				OggInfo info = r.Ready.Info;
				int num = (flag ? 1 : 0) + ((flag2 && !Cache.ContainsKey(r.Ready.Hash)) ? 1 : 0);
				if (DecodedBytes + num * info.DecodedBytes > 536870912 || CompressedBytes + r.Ready.Data.Length > 268435456)
				{
					Fail(r, new AudioFailure(AudioError.AssetLimit, "the audio cache is full (" + 512L + " MiB decoded / " + 256L + " MiB compressed in total)."));
					return;
				}
			}
			if (r.Decoding == null)
			{
				Prepared prepared = r.Ready;
				CancellationToken token = r.Cancel.Token;
				r.Decoding = Task.Run(() => VorbisDecode.Decode(prepared.Data, prepared.Info, token));
			}
			else if (r.Decoding.IsCompleted)
			{
				DecodedAudio result = r.Decoding.GetAwaiter().GetResult();
				r.Decoding = null;
				if (flag)
				{
					r.Pcm[file] = result;
					DecodedBytes += (long)result.Samples.Length * 4L;
				}
				if (!flag2)
				{
					Next(r);
					return;
				}
				if (Cache.TryGetValue(r.Ready.Hash, out ClipLease value2))
				{
					value2.References++;
					Accept(r, value2);
					return;
				}
				AudioClip clip = MakeClip(r.Library.Identity + "/" + CueCatalog.CueName(file), result);
				ClipLease clipLease = new ClipLease(r.Ready.Hash, clip, r.Ready.Data.Length, (long)result.Frames * (long)result.Channels * 4)
				{
					References = 1
				};
				Cache.Add(clipLease.Key, clipLease);
				CompressedBytes += clipLease.CompressedBytes;
				DecodedBytes += clipLease.DecodedBytes;
				Accept(r, clipLease);
			}
		}
		catch (OperationCanceledException)
		{
			Abort(r);
		}
		catch (Exception ex2)
		{
			Fail(r, new AudioFailure(AudioError.DecodeFailed, ex2.ToString()));
		}
	}

	private static AudioClip MakeClip(string name, DecodedAudio audio)
	{
		AudioClip audioClip = AudioClip.Create(name, audio.Frames, audio.Channels, audio.SampleRate, stream: false) ?? throw new InvalidDataException("Unity returned no clip.");
		try
		{
			ClipUpload.SetData(audioClip, audio);
			if (audioClip.samples != audio.Frames || audioClip.channels != audio.Channels)
			{
				throw new InvalidDataException("Unity clip size disagrees with the decoded audio.");
			}
			double num = (double)audio.Frames / (double)audio.SampleRate;
			if (audioClip.frequency != audio.SampleRate || Math.Abs((double)audioClip.length - num) > num * 0.01 + 0.001)
			{
				throw new InvalidDataException("Unity clip plays at " + audioClip.frequency + " Hz for " + audioClip.length.ToString("F3", CultureInfo.InvariantCulture) + " s, but the audio is " + audio.SampleRate + " Hz for " + num.ToString("F3", CultureInfo.InvariantCulture) + " s, so it would play at the wrong speed.");
			}
			return audioClip;
		}
		catch
		{
			UnityEngine.Object.Destroy(audioClip);
			throw;
		}
	}

	private static bool BuildNext(Loading r)
	{
		Loading r2 = r;
		AudioLibrary library = r2.Library;
		if (r2.Todo == null)
		{
			r2.Todo = new Queue<CueDefinition>(library.Catalog.Cues.Values.Where((CueDefinition cue) => !cue.IsDirect && !cue.Clips.Any(r2.Failed.ContainsKey)).OrderBy<CueDefinition, string>((CueDefinition cue) => cue.Name, StringComparer.OrdinalIgnoreCase));
			foreach (string item in r2.Todo.SelectMany((CueDefinition cue) => cue.Clips))
			{
				r2.PcmUsers[item] = r2.PcmUsers.GetValueOrDefault(item) + 1;
			}
		}
		CueDefinition cue2 = r2.MixCue;
		try
		{
			if (cue2 == null)
			{
				if (r2.Todo.Count == 0)
				{
					return true;
				}
				cue2 = (r2.MixCue = r2.Todo.Dequeue());
				r2.MixProfiles = CueMix.Profiles(cue2);
				r2.MixVariants = CueMix.Variants(cue2);
				r2.MixClips = new ClipLease[r2.MixProfiles.Length][];
				r2.MixProfile = (r2.MixVariant = 0);
			}
			while (r2.MixProfile < r2.MixProfiles.Length && r2.MixProfiles[r2.MixProfile].Silent)
			{
				r2.MixProfile++;
			}
			if (r2.MixProfile == r2.MixProfiles.Length)
			{
				r2.Mixed[cue2.Name] = (r2.MixProfiles, r2.MixClips);
				EndMix(r2);
				return false;
			}
			if (r2.Mixing == null)
			{
				MixProfile profile = r2.MixProfiles[r2.MixProfile];
				int variant = r2.MixVariant;
				Dictionary<string, DecodedAudio> pcm = r2.Pcm;
				r2.Mixing = Task.Run(() => CueMix.Render(cue2, profile, variant, (string file) => pcm[file]));
				return false;
			}
			if (!r2.Mixing.IsCompleted)
			{
				return false;
			}
			Task<MixedAudio?>? mixing = r2.Mixing;
			r2.Mixing = null;
			MixedAudio result = mixing.GetAwaiter().GetResult();
			if (!CueMix.Fits(DecodedBytes, result, 536870912L))
			{
				Report(library, cue2, new AudioFailure(AudioError.AssetLimit, "the mix would exceed the audio cache (" + 512L + " MiB decoded in total)."));
				DropMixed(r2);
				EndMix(r2);
				return false;
			}
			DecodedAudio decodedAudio = new DecodedAudio(result.Samples, result.Channels, result.SampleRate);
			string text = cue2.Name + "#" + r2.MixProfile + "." + r2.MixVariant;
			AudioClip clip = MakeClip(library.Identity + "/" + text, decodedAudio);
			ClipLease clipLease = new ClipLease("mix:" + library.Identity + "/" + text, clip, 0L, (long)decodedAudio.Samples.Length * 4L)
			{
				References = 1
			};
			DecodedBytes += clipLease.DecodedBytes;
			library.Assets.Add(clipLease);
			ClipLease[][] mixClips = r2.MixClips;
			int mixProfile = r2.MixProfile;
			(mixClips[mixProfile] ?? (mixClips[mixProfile] = new ClipLease[r2.MixVariants]))[r2.MixVariant] = clipLease;
			if (++r2.MixVariant == r2.MixVariants)
			{
				r2.MixVariant = 0;
				r2.MixProfile++;
			}
		}
		catch (Exception ex) when (((ex is InvalidDataException || ex is KeyNotFoundException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Report(library, cue2, new AudioFailure(AudioError.DecodeFailed, library.Identity + ": cue '" + cue2.Name + "' cannot be mixed: " + ex));
			DropMixed(r2);
			EndMix(r2);
		}
		return false;
	}

	private static void DropMixed(Loading r)
	{
		ClipLease[][] mixClips = r.MixClips;
		foreach (ClipLease[] array in mixClips)
		{
			if (array == null)
			{
				continue;
			}
			ClipLease[] array2 = array;
			foreach (ClipLease clipLease in array2)
			{
				if (clipLease != null)
				{
					r.Library.Assets.Remove(clipLease);
					Release(clipLease);
				}
			}
		}
	}

	private static void Report(AudioLibrary library, CueDefinition cue, AudioFailure failure)
	{
		if (failure.Code == AudioError.AssetLimit)
		{
			failure = new AudioFailure(failure.Code, library.Identity + ": cue '" + cue.Name + "' cannot be mixed: " + failure.Detail);
		}
		library.Catalog.Failures[cue.Name] = failure;
		AudioLog.Report(failure);
	}

	private static void EndMix(Loading r)
	{
		foreach (string clip in r.MixCue.Clips)
		{
			if (--r.PcmUsers[clip] == 0 && r.Pcm.Remove(clip, out DecodedAudio value))
			{
				DecodedBytes -= (long)value.Samples.Length * 4L;
			}
		}
		r.MixCue = null;
		r.MixClips = Array.Empty<ClipLease[]>();
	}

	private static void FreePcm(Loading r)
	{
		foreach (DecodedAudio value in r.Pcm.Values)
		{
			DecodedBytes -= (long)value.Samples.Length * 4L;
		}
		r.Pcm = new Dictionary<string, DecodedAudio>(StringComparer.OrdinalIgnoreCase);
	}

	private static Prepared Prepare(AudioLibrary library, string file, CancellationToken cancellation)
	{
		Prepared prepared = new Prepared();
		try
		{
			cancellation.ThrowIfCancellationRequested();
			byte[] array;
			if (library.Bytes != null)
			{
				array = library.Bytes[file];
			}
			else
			{
				string text = library.PathOf(file);
				if (new FileInfo(text).Length > 67108864)
				{
					prepared.Failure = new AudioFailure(AudioError.AssetLimit, "file exceeds 64 MiB.");
					return prepared;
				}
				array = File.ReadAllBytes(text);
			}
			Result<OggInfo> result = AssetValidation.Ogg(array);
			if (!result.Success)
			{
				prepared.Failure = result.Error;
				return prepared;
			}
			prepared.Data = array;
			prepared.Info = result.Value;
			prepared.Hash = Convert.ToHexString(SHA256.HashData(array));
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			prepared.Failure = new AudioFailure(AudioError.InvalidSource, "unreadable: " + ex2);
		}
		return prepared;
	}

	private static void Accept(Loading r, ClipLease lease)
	{
		r.Clips[r.File] = lease;
		r.Library.Assets.Add(lease);
		Next(r);
	}

	private static void Fail(Loading r, AudioFailure failure)
	{
		r.Failed[r.File] = new AudioFailure(failure.Code, r.File + ": " + failure.Detail);
		Next(r);
	}

	private static void Next(Loading r)
	{
		r.Ready = null;
		r.Preparing = null;
		r.Decoding = null;
		r.Index++;
	}

	private static void Complete(Loading r)
	{
		Loading r2 = r;
		AudioLibrary library = r2.Library;
		CueDefinition[] array = library.Catalog.Cues.Values.ToArray();
		foreach (CueDefinition cueDefinition in array)
		{
			if (library.Catalog.Failures.ContainsKey(cueDefinition.Name))
			{
				continue;
			}
			string text = cueDefinition.Clips.FirstOrDefault(r2.Failed.ContainsKey);
			if (text != null)
			{
				AudioFailure value = r2.Failed[text];
				library.Catalog.Failures[cueDefinition.Name] = value;
				AudioLog.Report(value.Code, library.Identity + ": cue '" + cueDefinition.Name + "' unavailable, " + value.Detail);
				continue;
			}
			BusDefinition bus = library.Catalog.Buses[cueDefinition.Bus];
			(MixProfile[], ClipLease[][]) value2;
			if (cueDefinition.IsDirect)
			{
				ClipLease[] array2 = cueDefinition.Layers[0].Clips.Select((string file) => r2.Clips[file]).ToArray();
				library.Cues[cueDefinition.Name] = new CueHandle(library, cueDefinition, bus, new MixProfile[1]
				{
					new MixProfile(0f, float.PositiveInfinity, 1)
				}, new ClipLease[1][] { array2 });
			}
			else if (r2.Mixed.TryGetValue(cueDefinition.Name, out value2))
			{
				library.Cues[cueDefinition.Name] = new CueHandle(library, cueDefinition, bus, value2.Item1, value2.Item2);
			}
		}
		foreach (CueHandle value4 in library.Cues.Values)
		{
			ulong key = SyncKey.Of(value4.Definition.Name);
			if (library.CueKeys.TryGetValue(key, out CueHandle value3))
			{
				AudioLog.Report(AudioError.InvalidSettings, library.Identity + ": cues '" + value3.Definition.Name + "' and '" + value4.Definition.Name + "' have the same network name; '" + value4.Definition.Name + "' is not played for other players.");
			}
			else
			{
				library.CueKeys[key] = value4;
			}
		}
		FreePcm(r2);
		library.Bytes = null;
		library.IsLoaded = true;
		_active = null;
		r2.Cancel.Dispose();
	}

	private static void Abort(Loading r)
	{
		r.Cancel.Cancel();
		FreePcm(r);
		if (_active == r)
		{
			_active = null;
		}
		r.Library.IsLoaded = true;
	}

	internal static void ReleaseLibrary(AudioLibrary library)
	{
		if (_active?.Library == library)
		{
			Abort(_active);
		}
		foreach (ClipLease asset in library.Assets)
		{
			Release(asset);
		}
		library.Assets.Clear();
		library.Cues.Clear();
		library.CueKeys.Clear();
		Libraries.Remove(library);
		if (ByIdentity.TryGetValue(library.Identity, out AudioLibrary value) && value == library)
		{
			ByIdentity.Remove(library.Identity);
		}
		SyncPlays.Forget(library);
	}

	private static void Release(ClipLease lease)
	{
		if (--lease.References == 0)
		{
			Cache.Remove(lease.Key);
			CompressedBytes -= lease.CompressedBytes;
			DecodedBytes -= lease.DecodedBytes;
			if (lease.Clip != null && !lease.Clip.WasCollected)
			{
				UnityEngine.Object.Destroy(lease.Clip);
			}
		}
	}

	internal static void Clear()
	{
		while (Libraries.Count != 0)
		{
			Libraries[Libraries.Count - 1].Dispose();
		}
		while (Pending.Count != 0)
		{
			Abort(Pending.Dequeue());
		}
		if (_active != null)
		{
			Abort(_active);
		}
	}
}
