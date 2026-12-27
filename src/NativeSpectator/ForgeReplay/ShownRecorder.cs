using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using HawReplayFoundation;
using HawReplayVisual;
using UnityEngine;

namespace ForgeReplay;

internal sealed class ShownRecorder : IShownObserver
{
	private struct Held
	{
		internal ulong Kind;

		internal ulong Name;

		internal long Ax;

		internal long Ay;

		internal long Az;

		internal long Bx;

		internal long By;

		internal long Bz;

		internal long Size;

		internal long Colour;

		internal long Seconds;

		internal int Frame;
	}

	private sealed class DeclaredObject
	{
		internal int Name;

		internal GameObject Body;

		internal Transform Place;

		internal int HotUntil;

		internal readonly long[] Last = new long[11];
	}

	private sealed class TrackedModel
	{
		internal GameObject Model;

		internal Transform Place;

		internal ulong Key;

		internal int Name;

		internal int Id;

		internal byte Anchor;

		internal string Path = "";

		internal int Follows = -1;

		internal bool Written;

		internal readonly long[] Last = new long[10];
	}

	private const int LookBase = 16777216;

	private const int MoveEveryFrames = 3;

	private const int StaleFrames = 3;

	private static readonly ShownRecorder Instance = new ShownRecorder();

	private static IDisposable? _subscription;

	private static IDisposable? _notes;

	private static bool[] _named = new bool[256];

	private static readonly List<(object Look, int Id)> Looks = new List<(object, int)>();

	private static readonly Dictionary<int, Held> HeldNow = new Dictionary<int, Held>();

	private static readonly List<int> Stale = new List<int>();

	private static readonly HashSet<long> Loops = new HashSet<long>();

	private static readonly List<TrackedModel> Models = new List<TrackedModel>();

	private static readonly List<(object Token, int Id)> Tokens = new List<(object, int)>();

	private static int _nextToken;

	private const int SweepPerFrame = 32;

	private const int StillFrames = 60;

	private static readonly Dictionary<int, DeclaredObject> DeclaredByName = new Dictionary<int, DeclaredObject>();

	private static readonly List<DeclaredObject> Declared = new List<DeclaredObject>();

	private static readonly List<DeclaredObject> Hot = new List<DeclaredObject>();

	private static readonly Dictionary<int, string?> States = new Dictionary<int, string>();

	private static int _sweep;

	internal static void Start()
	{
		Stop();
		_subscription = Recording.Observe(Instance);
		_notes = Recording.ObserveNotes(Note);
	}

	private static void Note(RecordingNote note)
	{
		if (!Rec.On)
		{
			return;
		}
		try
		{
			Rec.Begin().Text(note.ModId).Text(note.Kind)
				.Text(note.Payload, 1024)
				.U((ulong)(note.Mark ? 1 : 0));
			Rec.Emit(101);
		}
		catch (Exception error)
		{
			Rec.Fail("note", error);
		}
	}

	internal static void Stop()
	{
		_subscription?.Dispose();
		_subscription = null;
		_notes?.Dispose();
		_notes = null;
		Array.Clear(_named);
		Looks.Clear();
		HeldNow.Clear();
		Loops.Clear();
		Models.Clear();
		Tokens.Clear();
		_nextToken = 0;
		DeclaredByName.Clear();
		Declared.Clear();
		Hot.Clear();
		States.Clear();
		_sweep = 0;
	}

	public void Tracked(int name, GameObject? body)
	{
		if (DeclaredByName.Remove(name, out DeclaredObject value))
		{
			Declared.Remove(value);
			Hot.Remove(value);
		}
		if (!(body == null) && !body.WasCollected)
		{
			DeclaredObject declaredObject = new DeclaredObject
			{
				Name = name,
				Body = body,
				Place = body.transform
			};
			Look(declaredObject, write: false);
			DeclaredByName[name] = declaredObject;
			Declared.Add(declaredObject);
		}
	}

	public void StateChanged(int name, string? value)
	{
		if (!Rec.On || (States.TryGetValue(name, out string value2) && value2 == value))
		{
			return;
		}
		States[name] = value;
		try
		{
			int num = (int)NameId(name);
			PayloadWriter w = Rec.Begin();
			TrackedStateRecord s = new TrackedStateRecord(num, value);
			ShownCodec.Write(w, in s);
			Rec.EmitState(115, (ulong)num, 0, 0);
		}
		catch (Exception error)
		{
			Rec.Fail("tracked-state", error);
		}
	}

	private static void SweepDeclared(int frame)
	{
		int count = Declared.Count;
		for (int i = 0; i < Math.Min(32, count); i++)
		{
			if (count <= 0)
			{
				break;
			}
			_sweep = (_sweep + 1) % count;
			DeclaredObject declaredObject = Declared[_sweep];
			if (declaredObject.HotUntil <= frame)
			{
				if (!Check(declaredObject, frame))
				{
					count = Declared.Count;
				}
				else if (declaredObject.HotUntil > frame)
				{
					Hot.Add(declaredObject);
				}
			}
		}
		if (Hot.Count == 0 || frame % 3 != 0)
		{
			return;
		}
		for (int num = Hot.Count - 1; num >= 0; num--)
		{
			DeclaredObject declaredObject2 = Hot[num];
			if (!Check(declaredObject2, frame) || declaredObject2.HotUntil <= frame)
			{
				Hot.RemoveAt(num);
			}
		}
	}

	private static bool Check(DeclaredObject d, int frame)
	{
		if (d.Body == null || d.Body.WasCollected)
		{
			DeclaredByName.Remove(d.Name);
			Declared.Remove(d);
			return false;
		}
		if (Look(d, write: true))
		{
			d.HotUntil = frame + 60;
		}
		return true;
	}

	private static bool Look(DeclaredObject d, bool write)
	{
		UnityEngine.Vector3 p;
		UnityEngine.Quaternion q;
		UnityEngine.Vector3 s;
		bool flag = Moved(d.Place, local: false, d.Last, out p, out q, out s);
		long num = (d.Body.activeSelf ? 1 : 0);
		if (d.Last[10] != num)
		{
			d.Last[10] = num;
			flag = true;
		}
		if (!flag || !write)
		{
			return flag;
		}
		try
		{
			int num2 = (int)NameId(d.Name);
			PayloadWriter w = Rec.Begin();
			TrackedRecord t = new TrackedRecord(num2, num == 1, p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z);
			ShownCodec.Write(w, in t);
			Rec.EmitState(114, (ulong)num2, 0, 0);
		}
		catch (Exception error)
		{
			Rec.Fail("tracked-object", error);
		}
		return true;
	}

	internal static void Tick()
	{
		if (_subscription == null || !Rec.On)
		{
			return;
		}
		int count = Frame.Count;
		if (Declared.Count > 0)
		{
			SweepDeclared(count);
		}
		if (HeldNow.Count > 0)
		{
			foreach (var (item, held2) in HeldNow)
			{
				if (count - held2.Frame >= 3)
				{
					Stale.Add(item);
				}
			}
			foreach (int item2 in Stale)
			{
				HeldNow.Remove(item2);
				WriteRelease(item2);
			}
			Stale.Clear();
		}
		if (Models.Count <= 0 || count % 3 != 0)
		{
			return;
		}
		for (int num2 = Models.Count - 1; num2 >= 0; num2--)
		{
			TrackedModel trackedModel = Models[num2];
			if (trackedModel.Model == null || trackedModel.Model.WasCollected)
			{
				Models.RemoveAt(num2);
				WriteEnd(trackedModel.Key);
			}
			else
			{
				WriteState(trackedModel);
			}
		}
	}

	private static void WriteState(TrackedModel tracked)
	{
		byte anchor = tracked.Anchor;
		bool flag = (uint)(anchor - 1) <= 1u;
		bool local = flag;
		if (Moved(tracked.Place, local, tracked.Last, out var p, out var q, out var s) || !tracked.Written)
		{
			tracked.Written = true;
			PayloadWriter w = Rec.Begin();
			ShownModelRecord m = new ShownModelRecord(tracked.Key, 0, tracked.Name, tracked.Anchor, tracked.Id, tracked.Path, p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z, tracked.Follows);
			ShownCodec.Write(w, in m);
			Rec.EmitState(99, tracked.Key, 0, 0);
		}
	}

	private static bool Moved(Transform t, bool local, long[] last, out UnityEngine.Vector3 p, out UnityEngine.Quaternion q, out UnityEngine.Vector3 s)
	{
		long[] last2 = last;
		p = (local ? t.localPosition : t.position);
		q = (local ? t.localRotation : t.rotation);
		s = t.localScale;
		bool changed = false;
		Put(0, Q(p.x));
		Put(1, Q(p.y));
		Put(2, Q(p.z));
		Put(3, (long)MathF.Round(q.x * 1000f));
		Put(4, (long)MathF.Round(q.y * 1000f));
		Put(5, (long)MathF.Round(q.z * 1000f));
		Put(6, (long)MathF.Round(q.w * 1000f));
		Put(7, (long)MathF.Round(s.x * 100f));
		Put(8, (long)MathF.Round(s.y * 100f));
		Put(9, (long)MathF.Round(s.z * 100f));
		return changed;
		void Put(int i, long v)
		{
			if (last2[i] != v)
			{
				last2[i] = v;
				changed = true;
			}
		}
	}

	private static void WriteEnd(ulong key)
	{
		PayloadWriter w = Rec.Begin();
		ShownModelRecord m = ShownCodec.EndedModel(key);
		ShownCodec.Write(w, in m);
		Rec.EmitState(99, key, 0, 0);
	}

	private static ulong NameId(int id)
	{
		if (id == 0)
		{
			return 0uL;
		}
		if (id >= _named.Length)
		{
			Array.Resize(ref _named, Math.Max(id + 1, _named.Length * 2));
		}
		if (_named[id])
		{
			return (ulong)id;
		}
		_named[id] = true;
		ShownCodec.Name(Rec.Begin(), id, RecordingNames.Name(id));
		Rec.EmitState(94, (ulong)id, 0, 0);
		return (ulong)id;
	}

	private static ulong LookId(object? look)
	{
		if (look == null)
		{
			return 0uL;
		}
		foreach (var (obj, num) in Looks)
		{
			if (obj == look)
			{
				return (ulong)num;
			}
		}
		int num2 = 16777216 + Looks.Count;
		Looks.Add((look, num2));
		ShownCodec.Name(Rec.Begin(), num2, LookText.Write(look), 6000);
		Rec.EmitState(94, (ulong)num2, 0, 0);
		return (ulong)num2;
	}

	private static long Q(float v)
	{
		return (long)MathF.Round(v * 100f);
	}

	public void Effect(in ShownEffect e)
	{
		if (!Rec.On)
		{
			return;
		}
		if (e.Kind == ShownKind.Release)
		{
			if (e.Key != 0 && HeldNow.Remove(e.Key))
			{
				WriteRelease(e.Key);
			}
			return;
		}
		ShownKind kind = e.Kind;
		bool flag = (uint)((int)kind - 5) <= (uint)ShownKind.Line;
		ulong num = (flag ? LookId(e.Look) : NameId(e.Name));
		kind = e.Kind;
		flag = (((uint)((int)kind - 2) <= (uint)ShownKind.Line || (uint)((int)kind - 5) <= (uint)ShownKind.Line) ? true : false);
		bool flag2 = flag;
		if (flag2)
		{
			if (e.Key == 0)
			{
				return;
			}
			Held held = default(Held);
			held.Kind = (ulong)e.Kind;
			held.Name = num;
			held.Ax = Q(e.At.x);
			held.Ay = Q(e.At.y);
			held.Az = Q(e.At.z);
			held.Bx = Q(e.To.x);
			held.By = Q(e.To.y);
			held.Bz = Q(e.To.z);
			held.Size = (float.IsNaN(e.Size) ? long.MinValue : ((long)MathF.Round(e.Size * 1000f)));
			held.Colour = Pack(e.Colour);
			held.Seconds = (long)MathF.Round(e.Seconds * 100f);
			held.Frame = Frame.Count;
			Held held2 = held;
			bool exists;
			ref Held valueRefOrAddDefault = ref CollectionsMarshal.GetValueRefOrAddDefault(HeldNow, e.Key, out exists);
			bool num2 = exists && valueRefOrAddDefault.Kind == held2.Kind && valueRefOrAddDefault.Name == held2.Name && valueRefOrAddDefault.Ax == held2.Ax && valueRefOrAddDefault.Ay == held2.Ay && valueRefOrAddDefault.Az == held2.Az && valueRefOrAddDefault.Bx == held2.Bx && valueRefOrAddDefault.By == held2.By && valueRefOrAddDefault.Bz == held2.Bz && valueRefOrAddDefault.Size == held2.Size && valueRefOrAddDefault.Colour == held2.Colour && valueRefOrAddDefault.Seconds == held2.Seconds;
			valueRefOrAddDefault = held2;
			if (num2)
			{
				return;
			}
		}
		PayloadWriter w = Rec.Begin();
		ShownFxRecord e2 = new ShownFxRecord((byte)e.Kind, (int)num, (ulong)e.Key, e.At.x, e.At.y, e.At.z, e.To.x, e.To.y, e.To.z, e.Size, (uint)Pack(e.Colour), e.Head, e.Seconds, e.Fade);
		ShownCodec.Write(w, in e2);
		if (flag2)
		{
			Rec.EmitState(102, (ulong)e.Key, 0, 0);
		}
		else
		{
			Rec.Emit(95);
		}
	}

	private static long Pack(Color colour)
	{
		Color32 color = colour;
		return (long)(color.r | ((ulong)color.g << 8) | ((ulong)color.b << 16) | ((ulong)color.a << 24));
	}

	private static void WriteRelease(int key)
	{
		PayloadWriter w = Rec.Begin();
		ShownFxRecord e = new ShownFxRecord(4, 0, (ulong)key, 0f, 0f, 0f, 0f, 0f, 0f, float.NaN, uint.MaxValue, Head: true, 0f, 0f);
		ShownCodec.Write(w, in e);
		Rec.EmitState(102, (ulong)key, 0, 0);
	}

	public void Sound(in ShownSound s)
	{
		if (!Rec.On)
		{
			return;
		}
		ulong num = NameId(s.Name);
		if (num != 0L)
		{
			PayloadWriter w = Rec.Begin();
			ShownSoundRecord s2 = new ShownSoundRecord((int)num, (byte)s.Place, s.Self, s.At.x, s.At.y, s.At.z, s.Variant, s.Pitch, s.Gain, (ulong)((s.Loop > 0) ? s.Loop : 0));
			ShownCodec.Write(w, in s2);
			if (s.Loop > 0)
			{
				Loops.Add(s.Loop);
				Rec.EmitState(103, (ulong)s.Loop, 0, 0);
			}
			else
			{
				Rec.Emit(96);
			}
		}
	}

	public void SoundEnded(long loop)
	{
		if (loop != 0L && Loops.Remove(loop) && Rec.On)
		{
			PayloadWriter w = Rec.Begin();
			ShownSoundRecord s = new ShownSoundRecord(0, 0, Self: false, 0f, 0f, 0f, 0, 0f, 0f, (ulong)loop);
			ShownCodec.Write(w, in s);
			Rec.EmitState(103, (ulong)loop, 0, 0);
		}
	}

	public void Model(in ShownModel m)
	{
		if (!Rec.On)
		{
			return;
		}
		switch (m.Kind)
		{
		case ShownModelKind.Spawned:
			if (!(m.Instance == null))
			{
				TrackedModel trackedModel = new TrackedModel
				{
					Model = m.Instance,
					Place = m.Instance.transform,
					Key = ShownCodec.ModelKey(Rec.Key(m.Instance), hidden: false),
					Name = (int)NameId(m.Name)
				};
				trackedModel.Anchor = Resolve(m.On, out trackedModel.Id, out trackedModel.Path);
				Models.Add(trackedModel);
				WriteState(trackedModel);
			}
			break;
		case ShownModelKind.Hidden:
			if (m.Token != null && !(m.On == null))
			{
				int id;
				string path;
				byte b = Resolve(m.On, out id, out path);
				UnityEngine.Vector3 position = m.On.position;
				if (b == 0)
				{
					b = 3;
					id = 0;
					path = "";
				}
				int num2 = ++_nextToken;
				Tokens.Add((m.Token, num2));
				PayloadWriter w = Rec.Begin();
				ShownModelRecord m2 = new ShownModelRecord(ShownCodec.ModelKey((ulong)num2, hidden: true), 1, 0, b, id, path, position.x, position.y, position.z, 0f, 0f, 0f, 1f, 1f, 1f, 1f);
				ShownCodec.Write(w, in m2);
				Rec.EmitState(99, ShownCodec.ModelKey((ulong)num2, hidden: true), 0, 0);
			}
			break;
		case ShownModelKind.Follows:
		{
			if (!(m.Token is Transform transform))
			{
				break;
			}
			int id2;
			string path2;
			int num3 = ((m.On != null && Resolve(m.On, out id2, out path2) == 1) ? id2 : (-1));
			{
				foreach (TrackedModel model in Models)
				{
					if (!(model.Model == null) && !model.Model.WasCollected && !(model.Place.Pointer != transform.Pointer))
					{
						if (model.Follows != num3)
						{
							model.Follows = num3;
							model.Written = false;
							WriteState(model);
						}
						break;
					}
				}
				break;
			}
		}
		case ShownModelKind.Shown:
		{
			for (int num = Tokens.Count - 1; num >= 0; num--)
			{
				if (Tokens[num].Token == m.Token)
				{
					WriteEnd(ShownCodec.ModelKey((ulong)Tokens[num].Id, hidden: true));
					Tokens.RemoveAt(num);
				}
			}
			break;
		}
		}
	}

	public void Pose(in ShownPose p)
	{
		if (!Rec.On)
		{
			return;
		}
		ShownAnchor anchor = p.Anchor;
		byte anchor2;
		int num;
		if (anchor.Kind == AnchorKind.Player && anchor.Player != null && (uint)anchor.Player.PlayerSlotIndex < 4u)
		{
			anchor2 = 1;
			num = anchor.Player.PlayerSlotIndex;
		}
		else
		{
			if (anchor.Kind != AnchorKind.Enemy || !(anchor.Enemy != null))
			{
				return;
			}
			int num2 = EnemyRecorder.Entity(anchor.Enemy);
			if (num2 < 0)
			{
				return;
			}
			anchor2 = 2;
			num = num2;
		}
		ShownPoseRecord p2;
		if (p.Kind == ShownPoseKind.Stop)
		{
			PayloadWriter w = Rec.Begin();
			p2 = new ShownPoseRecord(Stopped: true, anchor2, num, p.Track, 0, 0L, Loop: false, 0f, 0f, 0f, 0uL, null, p.FadeOut);
			ShownCodec.Write(w, in p2);
			Rec.EmitState(98, (ulong)num, p.Track, anchor2);
			return;
		}
		ulong num3 = NameId(p.Name);
		if (num3 == 0L || p.Joints == null)
		{
			return;
		}
		ulong num4 = 0uL;
		bool flag = true;
		for (int i = 0; i < p.Joints.Length; i++)
		{
			if (p.Joints[i] > 0f)
			{
				num4 |= (ulong)(1L << i);
				flag &= p.Joints[i] >= 0.995f;
			}
		}
		byte[] array = null;
		if (!flag)
		{
			array = new byte[BitOperations.PopCount(num4)];
			int num5 = 0;
			for (int j = 0; j < p.Joints.Length; j++)
			{
				if (p.Joints[j] > 0f)
				{
					array[num5++] = (byte)Math.Clamp((int)MathF.Round(p.Joints[j] * 100f), 1, 100);
				}
			}
		}
		long startMs = PlayerRecorder.Now - (long)MathF.Round(p.Elapsed * 1000f);
		PayloadWriter w2 = Rec.Begin();
		p2 = new ShownPoseRecord(Stopped: false, anchor2, num, p.Track, (int)num3, startMs, p.Loop, p.Weight, p.FadeIn, p.FadeOut, num4, array, 0f);
		ShownCodec.Write(w2, in p2);
		Rec.EmitState(98, (ulong)num, p.Track, anchor2);
	}

	private static byte Resolve(Transform? on, out int id, out string path)
	{
		id = 0;
		path = "";
		ShownAnchor shownAnchor = Recording.Anchor(on);
		if (shownAnchor.Kind == AnchorKind.Player && shownAnchor.Player != null && (uint)shownAnchor.Player.PlayerSlotIndex < 4u)
		{
			string text = ((shownAnchor.Node == null) ? "" : PathUnder(shownAnchor.Node, shownAnchor.Player.transform));
			if (text == null && shownAnchor.Player.AnimatorBody != null)
			{
				string text2 = PathUnder(shownAnchor.Node, shownAnchor.Player.AnimatorBody.transform);
				if (text2 != null)
				{
					text = "~" + text2;
				}
			}
			if (text != null)
			{
				id = shownAnchor.Player.PlayerSlotIndex;
				path = text;
				return 1;
			}
		}
		else if (shownAnchor.Kind == AnchorKind.Enemy && shownAnchor.Enemy != null)
		{
			int num = EnemyRecorder.Entity(shownAnchor.Enemy);
			if (num >= 0)
			{
				string text3 = ((shownAnchor.Node == null) ? "" : PathUnder(shownAnchor.Node, shownAnchor.Enemy.transform));
				if (text3 != null)
				{
					id = num;
					path = text3;
					return 2;
				}
			}
		}
		return 0;
	}

	private static string? PathUnder(Transform node, Transform root)
	{
		string text = "";
		Transform transform = node;
		while (transform != null)
		{
			if (transform.Pointer == root.Pointer)
			{
				return text;
			}
			text = ((text.Length == 0) ? transform.name : (transform.name + "/" + text));
			transform = transform.parent;
		}
		return null;
	}

	void IShownObserver.Effect(in ShownEffect effect)
	{
		Effect(in effect);
	}

	void IShownObserver.Sound(in ShownSound sound)
	{
		Sound(in sound);
	}

	void IShownObserver.Model(in ShownModel model)
	{
		Model(in model);
	}

	void IShownObserver.Pose(in ShownPose pose)
	{
		Pose(in pose);
	}
}
