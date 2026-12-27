using System.Collections.Generic;
using System.Text;
using HawReplayAudio;
using HawReplayFoundation;
using HawReplayVisual;
using LevelGeneration;
using UnityEngine;

namespace ForgeReplay;

internal static class ShownPlayback
{
	private sealed class HeldFx
	{
		internal ShownKind Kind;

		internal FxHandle? Handle;

		internal int Key;

		internal Vector3 At;

		internal Vector3 To;

		internal float Size;

		internal Color Colour;

		internal bool Head;

		internal Beam? Beam;

		internal Trail? Trail;
	}

	private sealed class SetObject
	{
		internal string Key = "";

		internal GameObject Body;

		internal Transform Place;

		internal Vector3 P;

		internal Vector3 S;

		internal Quaternion Q;

		internal bool Shown;
	}

	private sealed class Follower
	{
		internal PoseTarget? Target;

		internal PoseCopy? Copy;

		internal Animator? Body;
	}

	private static readonly Dictionary<int, string> Names = new Dictionary<int, string>();

	private static readonly Dictionary<int, FxHandle?> Handles = new Dictionary<int, FxHandle>();

	private static readonly Dictionary<int, BeamStyle?> BeamStyles = new Dictionary<int, BeamStyle>();

	private static readonly Dictionary<int, TrailStyle?> TrailStyles = new Dictionary<int, TrailStyle>();

	private static readonly Dictionary<ulong, HeldFx> Held = new Dictionary<ulong, HeldFx>();

	private static readonly Dictionary<ulong, AudioHandle> Loops = new Dictionary<ulong, AudioHandle>();

	private static readonly Dictionary<ulong, GameObject> Spawned = new Dictionary<ulong, GameObject>();

	private static readonly Dictionary<ulong, List<Renderer>> Hidden = new Dictionary<ulong, List<Renderer>>();

	private static readonly Dictionary<ulong, PersonHide> HiddenPeople = new Dictionary<ulong, PersonHide>();

	private static readonly Dictionary<ulong, (ShownModelRecord Record, WorldState State, float GiveUpAt)> Waiting = new Dictionary<ulong, (ShownModelRecord, WorldState, float)>();

	private static readonly List<ulong> WaitingDone = new List<ulong>();

	private static readonly List<byte[]> Restoring = new List<byte[]>();

	private static WorldState? _restore;

	private static bool _restoreAudible;

	private const float WaitSeconds = 30f;

	private static readonly Dictionary<int, SetObject> SetObjects = new Dictionary<int, SetObject>();

	private static readonly Dictionary<int, string> StatedKeys = new Dictionary<int, string>();

	private const string ObjectMissing = "a recorded world object is not in the replay level";

	private const string StateRefused = "a recorded object state has no owner in this install";

	private static readonly Dictionary<ulong, Follower> Followers = new Dictionary<ulong, Follower>();

	internal static void Present(ushort kind, byte[] payload, WorldState state, SoundTier tier, uint timeMs)
	{
		PayloadReader r = new PayloadReader(payload);
		switch (kind)
		{
		case 95:
		case 102:
			Effect(r, state);
			break;
		case 96:
		case 103:
			Sound(r, state, tier == SoundTier.All);
			break;
		case 99:
		{
			ShownModelRecord m = ShownCodec.ReadModel(r);
			ModelState(in m, state);
			break;
		}
		case 98:
			ShownPoses.Present(r, state, timeMs);
			break;
		case 114:
		{
			TrackedRecord t = ShownCodec.ReadTracked(r);
			Place(in t, state);
			break;
		}
		case 115:
		{
			TrackedStateRecord s = ShownCodec.ReadTrackedState(r);
			Stated(in s, state);
			break;
		}
		}
	}

	private static void Place(in TrackedRecord t, WorldState state)
	{
		SetObject setObject = Declared(t.Name, state);
		if (setObject != null)
		{
			setObject.Place.SetPositionAndRotation(new Vector3(t.X, t.Y, t.Z), new Quaternion(t.Qx, t.Qy, t.Qz, t.Qw));
			setObject.Place.localScale = new Vector3(t.Sx, t.Sy, t.Sz);
			setObject.Body.SetActive(t.Shown);
			Recording.Placed(setObject.Key);
		}
	}

	private static SetObject? Declared(int name, WorldState state)
	{
		if (SetObjects.TryGetValue(name, out SetObject value) && value.Body != null && !value.Body.WasCollected)
		{
			return value;
		}
		string text = Name(state, name);
		if (text == null)
		{
			return null;
		}
		GameObject gameObject = Recording.Find(text);
		if (gameObject == null)
		{
			Skipped.Note("a recorded world object is not in the replay level", text);
			return null;
		}
		Skipped.Resolve("a recorded world object is not in the replay level", text);
		SetObject setObject = Remember(gameObject);
		setObject.Key = text;
		return SetObjects[name] = setObject;
	}

	private static SetObject Remember(GameObject body)
	{
		Transform transform = body.transform;
		return new SetObject
		{
			Body = body,
			Place = transform,
			P = transform.position,
			Q = transform.rotation,
			S = transform.localScale,
			Shown = body.activeSelf
		};
	}

	private static void Stated(in TrackedStateRecord s, WorldState state)
	{
		string text = Name(state, s.Name);
		if (text != null)
		{
			if (Recording.Apply(text, s.Value))
			{
				StatedKeys[s.Name] = text;
				Skipped.Resolve("a recorded object state has no owner in this install", text);
			}
			else
			{
				Skipped.Note("a recorded object state has no owner in this install", text);
			}
		}
	}

	internal static string InspectTracked()
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (SetObject value in SetObjects.Values)
		{
			stringBuilder.Append(value.Key);
			if (value.Body == null || value.Body.WasCollected)
			{
				stringBuilder.Append(" gone\n");
			}
			else
			{
				stringBuilder.Append(" at ").Append(value.Place.position).Append(" scale ")
					.Append(value.Place.localScale)
					.Append(" shown ")
					.Append(value.Body.activeSelf)
					.Append('\n');
			}
		}
		foreach (string value2 in StatedKeys.Values)
		{
			stringBuilder.Append("state ").Append(value2).Append('\n');
		}
		return stringBuilder.ToString();
	}

	private static void PutDeclaredBack()
	{
		foreach (SetObject value in SetObjects.Values)
		{
			if (!(value.Body == null) && !value.Body.WasCollected)
			{
				value.Place.SetPositionAndRotation(value.P, value.Q);
				value.Place.localScale = value.S;
				value.Body.SetActive(value.Shown);
				Recording.Placed(value.Key);
			}
		}
		foreach (string value2 in StatedKeys.Values)
		{
			Recording.Apply(value2, null);
		}
		StatedKeys.Clear();
	}

	internal static void Frame()
	{
		ulong key3;
		if (_restore != null)
		{
			WorldState restore = _restore;
			_restore = null;
			Restoring.Clear();
			byte[] value;
			StateKey key2;
			ushort kind;
			StateKey key;
			foreach (KeyValuePair<StateKey, byte[]> extra in restore.Extras)
			{
				extra.Deconstruct(out key, out value);
				key2 = key;
				key2.Deconstruct(out kind, out key3);
				ushort num = kind;
				byte[] item = value;
				if (num == 99)
				{
					Restoring.Add(item);
				}
			}
			foreach (byte[] item5 in Restoring)
			{
				ShownModelRecord m = ShownCodec.ReadModel(new PayloadReader(item5));
				ModelState(in m, restore);
			}
			foreach (KeyValuePair<StateKey, byte[]> extra2 in restore.Extras)
			{
				extra2.Deconstruct(out key2, out value);
				key = key2;
				key.Deconstruct(out kind, out key3);
				ushort num2 = kind;
				byte[] bytes = value;
				switch (num2)
				{
				case 114:
				{
					TrackedRecord t = ShownCodec.ReadTracked(new PayloadReader(bytes));
					Place(in t, restore);
					break;
				}
				case 115:
				{
					TrackedStateRecord s = ShownCodec.ReadTrackedState(new PayloadReader(bytes));
					Stated(in s, restore);
					break;
				}
				}
			}
			Restoring.Clear();
			foreach (KeyValuePair<StateKey, byte[]> extra3 in restore.Extras)
			{
				extra3.Deconstruct(out key, out value);
				key2 = key;
				key2.Deconstruct(out kind, out key3);
				ushort num3 = kind;
				byte[] item2 = value;
				if (num3 == 102)
				{
					Restoring.Add(item2);
				}
			}
			foreach (byte[] item6 in Restoring)
			{
				Effect(new PayloadReader(item6), restore);
			}
			Restoring.Clear();
			foreach (KeyValuePair<StateKey, byte[]> extra4 in restore.Extras)
			{
				extra4.Deconstruct(out key2, out value);
				key = key2;
				key.Deconstruct(out kind, out key3);
				ushort num4 = kind;
				byte[] item3 = value;
				if (num4 == 103)
				{
					Restoring.Add(item3);
				}
			}
			foreach (byte[] item7 in Restoring)
			{
				Sound(new PayloadReader(item7), restore, _restoreAudible);
			}
		}
		if (Waiting.Count > 0)
		{
			float unscaledTime = HawReplayFoundation.Frame.UnscaledTime;
			foreach (KeyValuePair<ulong, (ShownModelRecord, WorldState, float)> item8 in Waiting)
			{
				item8.Deconstruct(out key3, out var value2);
				ulong item4 = key3;
				(ShownModelRecord, WorldState, float) tuple = value2;
				if (unscaledTime >= tuple.Item3 || ApplyModel(in tuple.Item1, tuple.Item2))
				{
					WaitingDone.Add(item4);
				}
			}
			foreach (ulong item9 in WaitingDone)
			{
				if (Waiting.Remove(item9, out (ShownModelRecord, WorldState, float) value3) && unscaledTime >= value3.Item3)
				{
					Skipped.Note("what a shown model hangs on never appeared", "key " + item9);
				}
			}
			WaitingDone.Clear();
		}
		foreach (HeldFx value4 in Held.Values)
		{
			switch (value4.Kind)
			{
			case ShownKind.Hold:
				if (value4.Handle != null)
				{
					Fx.Hold(value4.Handle, value4.Key, value4.At, value4.To, value4.Size, value4.Colour);
				}
				break;
			case ShownKind.HeldLine:
				if (value4.Handle != null)
				{
					Fx.Line(value4.Handle, value4.Key, value4.At, value4.To, value4.Head, value4.Colour);
				}
				break;
			case ShownKind.Beam:
			{
				Beam beam = value4.Beam;
				if (beam != null && beam.Alive)
				{
					beam.Show(value4.At, value4.To);
				}
				break;
			}
			}
		}
	}

	internal static void Jumped(WorldState state, bool audible)
	{
		ShownPoses.Jumped(state);
		EndAll();
		_restore = state;
		_restoreAudible = audible;
	}

	private static void EndAll()
	{
		foreach (HeldFx value in Held.Values)
		{
			Stop(value);
		}
		Held.Clear();
		foreach (AudioHandle value2 in Loops.Values)
		{
			value2.Stop();
		}
		Loops.Clear();
		foreach (Follower value3 in Followers.Values)
		{
			Unfollow(value3);
		}
		Followers.Clear();
		foreach (GameObject value4 in Spawned.Values)
		{
			if (value4 != null && !value4.WasCollected)
			{
				Object.Destroy(value4);
			}
		}
		Spawned.Clear();
		foreach (List<Renderer> value5 in Hidden.Values)
		{
			Models.ShowRenderers(value5);
		}
		Hidden.Clear();
		foreach (PersonHide value6 in HiddenPeople.Values)
		{
			value6.Release();
		}
		HiddenPeople.Clear();
		Waiting.Clear();
		PutDeclaredBack();
		_restore = null;
	}

	internal static void Reset()
	{
		ShownPoses.Reset();
		EndAll();
		Names.Clear();
		Handles.Clear();
		BeamStyles.Clear();
		TrailStyles.Clear();
		SetObjects.Clear();
	}

	private static void Stop(HeldFx held)
	{
		if (held.Handle != null)
		{
			Fx.Release(held.Handle, held.Key);
		}
		held.Beam?.Release();
		held.Trail?.End();
	}

	internal static string? Name(WorldState state, int id)
	{
		if (id == 0)
		{
			return null;
		}
		if (Names.TryGetValue(id, out string value))
		{
			return value;
		}
		if (!state.Extras.TryGetValue((Kind: (ushort)94, Key: (ulong)id), out byte[] value2))
		{
			Skipped.Note("a shown thing's name is missing from the recording", "entry " + id);
			return null;
		}
		PayloadReader payloadReader = new PayloadReader(value2);
		payloadReader.U();
		return Names[id] = payloadReader.Text();
	}

	private static FxHandle? Handle(WorldState state, int id)
	{
		if (Handles.TryGetValue(id, out FxHandle value))
		{
			return value;
		}
		string text = Name(state, id);
		FxHandle fxHandle = ((text == null) ? null : Fx.Find(text));
		if (text != null && fxHandle == null)
		{
			Skipped.Note("an effect this game or install does not have", text);
		}
		return Handles[id] = fxHandle;
	}

	private static void Effect(PayloadReader r, WorldState state)
	{
		ShownFxRecord shownFxRecord = ShownCodec.ReadFx(r);
		ShownKind kind = (ShownKind)shownFxRecord.Kind;
		if (kind == ShownKind.Release)
		{
			if (Held.Remove(shownFxRecord.Key, out HeldFx value))
			{
				Stop(value);
			}
			return;
		}
		Vector3 vector = new Vector3(shownFxRecord.Ax, shownFxRecord.Ay, shownFxRecord.Az);
		Vector3 vector2 = new Vector3(shownFxRecord.Bx, shownFxRecord.By, shownFxRecord.Bz);
		Color colour = new Color32((byte)shownFxRecord.Colour, (byte)(shownFxRecord.Colour >> 8), (byte)(shownFxRecord.Colour >> 16), (byte)(shownFxRecord.Colour >> 24));
		switch (kind)
		{
		case ShownKind.Play:
		{
			FxHandle fxHandle3 = Handle(state, shownFxRecord.Name);
			if (fxHandle3 != null)
			{
				Fx.Play(fxHandle3, vector, vector2, shownFxRecord.Size, colour);
			}
			break;
		}
		case ShownKind.Line:
		{
			FxHandle fxHandle2 = Handle(state, shownFxRecord.Name);
			if (fxHandle2 != null)
			{
				Fx.Line(fxHandle2, vector, vector2, shownFxRecord.Head, colour);
			}
			break;
		}
		case ShownKind.Hold:
		case ShownKind.HeldLine:
		{
			FxHandle fxHandle = Handle(state, shownFxRecord.Name);
			if (fxHandle != null)
			{
				if (!Held.TryGetValue(shownFxRecord.Key, out HeldFx value2))
				{
					Dictionary<ulong, HeldFx> held = Held;
					ulong key = shownFxRecord.Key;
					HeldFx obj = new HeldFx
					{
						Kind = kind,
						Handle = fxHandle,
						Key = Fx.NewKey()
					};
					value2 = obj;
					held[key] = obj;
				}
				value2.At = vector;
				value2.To = vector2;
				value2.Size = shownFxRecord.Size;
				value2.Colour = colour;
				value2.Head = shownFxRecord.Head;
			}
			break;
		}
		case ShownKind.Beam:
			BeamAt(state, shownFxRecord.Key, shownFxRecord.Name, vector, vector2, shownFxRecord.Size, shownFxRecord.Seconds, colour);
			break;
		case ShownKind.Trail:
			TrailAt(state, shownFxRecord.Key, shownFxRecord.Name, vector, shownFxRecord.Size);
			break;
		case ShownKind.Decal:
			DecalAt(state, shownFxRecord.Name, vector, vector2, shownFxRecord.Size, colour, shownFxRecord.Seconds, shownFxRecord.Fade);
			break;
		case ShownKind.Release:
			break;
		}
	}

	private static void BeamAt(WorldState state, ulong key, int look, Vector3 from, Vector3 to, float width, float opacity, Color colour)
	{
		if (!Held.TryGetValue(key, out HeldFx value))
		{
			if (!BeamStyles.TryGetValue(look, out BeamStyle value2))
			{
				Dictionary<int, BeamStyle?> beamStyles = BeamStyles;
				int key2 = look;
				string text = Name(state, look);
				value2 = (beamStyles[key2] = ((text != null) ? LookText.Read<BeamStyle>(text) : null));
			}
			if (value2 == null)
			{
				return;
			}
			Beam beam = Beams.Create(colour, value2);
			if (beam == null)
			{
				Skipped.Note("a beam could not be made", "style " + look);
				return;
			}
			value = (Held[key] = new HeldFx
			{
				Kind = ShownKind.Beam,
				Beam = beam
			});
		}
		Beam beam2 = value.Beam;
		if (beam2 != null && beam2.Alive)
		{
			beam2.Colour = colour;
			beam2.Width = (float.IsNaN(width) ? 1f : width);
			beam2.Opacity = ((opacity > 0f) ? opacity : 1f);
			value.At = from;
			value.To = to;
			beam2.Show(from, to);
		}
	}

	private static void TrailAt(WorldState state, ulong key, int look, Vector3 at, float progress)
	{
		if (!Held.TryGetValue(key, out HeldFx value))
		{
			if (!TrailStyles.TryGetValue(look, out TrailStyle value2))
			{
				Dictionary<int, TrailStyle?> trailStyles = TrailStyles;
				int key2 = look;
				string text = Name(state, look);
				value2 = (trailStyles[key2] = ((text != null) ? LookText.Read<TrailStyle>(text) : null));
			}
			if (value2 == null)
			{
				return;
			}
			Trail trail = Trails.Rent(at, value2);
			if (trail == null)
			{
				Skipped.Note("a trail could not be made", "style " + look);
				return;
			}
			value = (Held[key] = new HeldFx
			{
				Kind = ShownKind.Trail,
				Trail = trail
			});
		}
		value.Trail?.Move(at, float.IsNaN(progress) ? 0f : progress);
	}

	private static void DecalAt(WorldState state, int name, Vector3 at, Vector3 normal, float size, Color colour, float life, float fade)
	{
		string text = Name(state, name);
		if (text != null)
		{
			SpriteSheet spriteSheet = SpriteSheet.Get(text);
			if (spriteSheet == null)
			{
				Skipped.Note("a sprite sheet this install does not have", text);
			}
			else
			{
				HawReplayVisual.Decals.Shared?.Place(spriteSheet, at, normal, float.IsNaN(size) ? 1f : size, colour, life, fade);
			}
		}
	}

	private static void Sound(PayloadReader r, WorldState state, bool audible)
	{
		ShownSoundRecord shownSoundRecord = ShownCodec.ReadSound(r);
		if (shownSoundRecord.Name == 0)
		{
			if (Loops.Remove(shownSoundRecord.Loop, out AudioHandle value))
			{
				value.Stop();
			}
		}
		else
		{
			if (!audible || (shownSoundRecord.Loop != 0L && Loops.TryGetValue(shownSoundRecord.Loop, out AudioHandle value2) && !value2.Reason.HasValue))
			{
				return;
			}
			int name = shownSoundRecord.Name;
			Vector3 position = new Vector3(shownSoundRecord.X, shownSoundRecord.Y, shownSoundRecord.Z);
			int variant = shownSoundRecord.Variant;
			float pitch = shownSoundRecord.Pitch;
			float gain = shownSoundRecord.Gain;
			ulong loop = shownSoundRecord.Loop;
			string text = Name(state, name);
			if (text == null)
			{
				return;
			}
			int num = text.IndexOf('/');
			AudioLibrary audioLibrary = ((num < 0) ? null : AudioLibrary.Find(text.Substring(0, num)));
			string cue = ((num < 0) ? text : text.Substring(num + 1));
			if (audioLibrary == null)
			{
				Skipped.Note("a sound library this install does not have", (num < 0) ? text : text.Substring(0, num));
				return;
			}
			if (!audioLibrary.Has(cue))
			{
				Skipped.Note("a sound this install's library does not have", text);
				return;
			}
			PlayOptions options = new PlayOptions
			{
				Gain = gain,
				Pitch = pitch,
				Variant = variant
			};
			PlayResult playResult = ((shownSoundRecord.Place == 0) ? audioLibrary.Play(cue, options) : audioLibrary.Play(cue, position, options));
			if (loop != 0L && playResult.Handle != null)
			{
				Loops[loop] = playResult.Handle;
			}
		}
	}

	private static void ModelState(in ShownModelRecord m, WorldState state)
	{
		if (m.Phase == 2)
		{
			Waiting.Remove(m.Key);
		}
		if (ApplyModel(in m, state))
		{
			Waiting.Remove(m.Key);
		}
		else
		{
			Waiting[m.Key] = (m, state, HawReplayFoundation.Frame.UnscaledTime + 30f);
		}
	}

	private static bool ApplyModel(in ShownModelRecord m, WorldState state)
	{
		switch (m.Phase)
		{
		case 2:
		{
			if (Followers.Remove(m.Key, out Follower value2))
			{
				Unfollow(value2);
			}
			if (Spawned.Remove(m.Key, out GameObject value3) && value3 != null && !value3.WasCollected)
			{
				Object.Destroy(value3);
			}
			if (Hidden.Remove(m.Key, out List<Renderer> value4))
			{
				Models.ShowRenderers(value4);
			}
			if (HiddenPeople.Remove(m.Key, out PersonHide value5))
			{
				value5.Release();
			}
			return true;
		}
		case 1:
		{
			if (Hidden.ContainsKey(m.Key) || HiddenPeople.ContainsKey(m.Key))
			{
				return true;
			}
			if (m.Anchor == 1 && m.Path.Length == 0)
			{
				Animator animator = Puppeteer.StandInOf(m.Id)?.Animator;
				if ((object)animator == null || animator.WasCollected)
				{
					return false;
				}
				HiddenPeople[m.Key] = Persons.Hide(animator, "replay hidden person");
				return true;
			}
			List<Renderer> list = new List<Renderer>();
			int num = 0;
			if (m.Anchor == 3)
			{
				Vector3 at = new Vector3(m.X, m.Y, m.Z);
				SentryGunInstance sentryGunInstance = Deployables.SentryNear(at);
				if (sentryGunInstance != null)
				{
					num = Models.HideSentryBody(sentryGunInstance, list);
				}
				else
				{
					LG_PickupItem_Sync lG_PickupItem_Sync = EventPresenter.Setter?.ItemNear(at);
					if ((object)lG_PickupItem_Sync == null)
					{
						return false;
					}
					num = Models.HideRenderers(lG_PickupItem_Sync.transform, null, list);
				}
			}
			else
			{
				Transform transform3 = Anchor(m.Anchor, m.Id, m.Path);
				if (transform3 == null)
				{
					return false;
				}
				num = Models.HideRenderers(transform3, null, list);
			}
			if (num > 0)
			{
				Hidden[m.Key] = list;
			}
			return true;
		}
		default:
		{
			byte anchor = m.Anchor;
			bool flag = (uint)(anchor - 1) <= 1u;
			bool flag2 = flag;
			Vector3 vector = new Vector3(m.X, m.Y, m.Z);
			Quaternion quaternion = new Quaternion(m.Qx, m.Qy, m.Qz, m.Qw);
			string text = Name(state, m.Name);
			if (Spawned.TryGetValue(m.Key, out GameObject value) && value != null && !value.WasCollected)
			{
				Transform transform = value.transform;
				if (flag2)
				{
					transform.localPosition = vector;
					transform.localRotation = quaternion;
				}
				else
				{
					transform.SetPositionAndRotation(vector, quaternion);
				}
				transform.localScale = new Vector3(m.Sx, m.Sy, m.Sz);
				if (text != null)
				{
					return Follow(m.Key, value, text, m.Follows);
				}
				return true;
			}
			if (text == null)
			{
				return true;
			}
			Transform transform2 = (flag2 ? Anchor(m.Anchor, m.Id, m.Path) : null);
			if (flag2 && transform2 == null)
			{
				return false;
			}
			ModelHandle modelHandle = Models.Get(text);
			if (modelHandle == null)
			{
				Skipped.Note("a model this install does not have", text);
				return true;
			}
			GameObject gameObject = modelHandle.Spawn(vector, quaternion, transform2);
			if (gameObject == null)
			{
				return true;
			}
			if (transform2 != null)
			{
				gameObject.transform.localPosition = vector;
				gameObject.transform.localRotation = quaternion;
			}
			gameObject.transform.localScale = new Vector3(m.Sx, m.Sy, m.Sz);
			Spawned[m.Key] = gameObject;
			return Follow(m.Key, gameObject, text, m.Follows);
		}
		}
	}

	private static bool Follow(ulong key, GameObject model, string name, int slot)
	{
		Followers.TryGetValue(key, out Follower value);
		if (slot < 0 && value == null)
		{
			return true;
		}
		Animator animator = ((slot < 0) ? null : Puppeteer.StandInOf(slot)?.Animator);
		if (animator != null && animator.WasCollected)
		{
			animator = null;
		}
		if (value?.Copy != null)
		{
			if (animator != null && value.Body != null && !value.Body.WasCollected && value.Body.Pointer == animator.Pointer)
			{
				return true;
			}
			Unfollow(value);
		}
		if (slot < 0)
		{
			return true;
		}
		if (animator == null)
		{
			return false;
		}
		if (value == null)
		{
			string label = "replay " + name;
			Dictionary<ulong, Follower> followers = Followers;
			Follower follower = new Follower();
			ModelHandle modelHandle = Models.Get(name);
			follower.Target = ((modelHandle != null) ? Models.ReadPoseTarget(model, modelHandle, label) : null);
			Follower follower2 = follower;
			followers[key] = follower;
			value = follower2;
			if (value.Target == null)
			{
				Skipped.Note("a model that followed a body but is not a body model in this install", name);
			}
		}
		if (value.Target == null)
		{
			return true;
		}
		value.Copy = Models.CopyPose(animator, value.Target, "replay " + name);
		if (value.Copy == null)
		{
			return true;
		}
		value.Body = animator;
		value.Copy.Follow();
		return true;
	}

	private static void Unfollow(Follower follower)
	{
		follower.Copy?.Release();
		follower.Copy = null;
		follower.Body = null;
		follower.Target?.Rest();
	}

	private static Transform? Anchor(ulong kind, int id, string path)
	{
		if (kind == 0L)
		{
			return null;
		}
		Transform transform;
		if (kind == 1 && path.StartsWith("~"))
		{
			transform = Puppeteer.StandInOf(id)?.Animator.transform;
			path = path.Substring(1);
		}
		else
		{
			transform = ((kind != 1) ? Puppeteer.EnemyRoot(id) : Puppeteer.BodyOf(id)?.transform);
		}
		if (path.Length == 0 || transform == null)
		{
			return transform;
		}
		string[] array = path.Split('/');
		foreach (string n in array)
		{
			transform = transform.Find(n);
			if (transform == null)
			{
				return null;
			}
		}
		return transform;
	}
}
