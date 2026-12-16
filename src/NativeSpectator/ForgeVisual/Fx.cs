using System;
using System.Collections.Generic;
using FX_EffectSystem;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public static class Fx
{
	private static class Instances
	{
		internal static FxResult Play(FxPrefab prefab, Vector3 position, Quaternion rotation, Vector3 scale, Color colour, bool hold, int key, float stretch = 1f, bool head = true)
		{
			try
			{
				return (!prefab.Play(position, rotation, scale, colour, hold, key, stretch, head)) ? FxResult.Unavailable : FxResult.Played;
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("visual-effect-play-failed", "ForgeVisual effect " + prefab.Name + " failed to play: " + ex);
				prefab.Forget();
				return FxResult.Unavailable;
			}
		}
	}

	private static readonly NameTable<FxHandle> Registered = new NameTable<FxHandle>();

	private static readonly Dictionary<string, FxHandle> GameHandles = new Dictionary<string, FxHandle>(StringComparer.Ordinal);

	private static readonly List<FxPrefab> Prefabs = new List<FxPrefab>();

	private static FxHandle? _tracer;

	private static GameObject? _root;

	private static int _lastKey;

	private const int FlashCopies = 4;

	private static int _cullPrefab;

	private static bool _culling;

	public static IEnumerable<string> GameNames
	{
		get
		{
			foreach (GameEffect item in GameCatalog.All)
			{
				yield return item.Name;
			}
		}
	}

	public static FxHandle? Find(string name)
	{
		if (name != null && name.StartsWith("Game:", StringComparison.Ordinal))
		{
			if (GameHandles.TryGetValue(name, out FxHandle value))
			{
				return value;
			}
			if (GameCatalog.TryGet(name, out GameEffect effect))
			{
				return GameHandles[name] = new FxHandle(name, effect, null);
			}
			Plugin.Logger.ErrorOnce("visual-game-effect-unknown", "ForgeVisual: the game's effect catalog has no " + name + ".");
			return null;
		}
		EffectBundle.Ensure(name);
		HeavyBlast.Ensure(name);
		if (Registered.TryGet(name, out FxHandle value2))
		{
			return value2;
		}
		if (Missing.First("effect", name))
		{
			Plugin.Logger.ErrorOnce("visual-effect-unknown", "ForgeVisual has no effect " + name + ": " + Missing.Why(name, Bundles.Known, "effect") + ".");
		}
		return null;
	}

	public static FxHandle? Register(BundleHandle bundle, string item, FxOptions options)
	{
		return Register(bundle, item, item, options);
	}

	public static FxHandle? Register(BundleHandle bundle, string item, string alias, FxOptions options)
	{
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		if (options == null)
		{
			options = new FxOptions();
		}
		string text = VisualNames.Join(bundle.Pack, alias);
		ModLog modLog = Log.For(bundle.ModId);
		if (!bundle.TryModel(item, out ModelHandle model))
		{
			modLog.ErrorOnce("visual-effect-prefab-missing", "ForgeVisual effect " + text + " not registered: the bundle has no prefab " + item + ".");
			return null;
		}
		if (model.Prefab.GetComponent<ParticleSystem>() == null)
		{
			modLog.ErrorOnce("visual-effect-no-particle-root", "ForgeVisual effect " + text + " not registered: its prefab has no particle system at its root.");
			return null;
		}
		FxPrefab fxPrefab = new FxPrefab(text, model, options);
		FxHandle fxHandle = new FxHandle(text, null, fxPrefab);
		string text2 = Registered.Add(text, fxHandle);
		if (text2 != null)
		{
			modLog.ErrorOnce("visual-effect-not-registered", "ForgeVisual effect " + text + " not registered: " + text2 + ".");
			return null;
		}
		Prefabs.Add(fxPrefab);
		return fxHandle;
	}

	internal static void RegisterLight(FxHandle handle, string modId)
	{
		string text = Registered.Add(handle.Name, handle);
		if (text != null)
		{
			Log.For(modId).ErrorOnce("visual-effect-not-registered", "ForgeVisual effect " + handle.Name + " not registered: " + text + ".");
		}
	}

	public static FxResult Play(FxHandle fx, Vector3 position, Vector3 direction)
	{
		return Play(fx, position, direction, float.NaN, Color.white);
	}

	public static FxResult Play(FxHandle fx, Vector3 position, Vector3 direction, float size, Color colour)
	{
		if (fx == null)
		{
			throw new ArgumentNullException("fx");
		}
		if (fx.IsNothing)
		{
			return FxResult.Played;
		}
		if (fx.Line)
		{
			return Refuse(fx, "is drawn from a point to an end; use Fx.Line");
		}
		if (Recording.Watched)
		{
			ShownEffect effect = new ShownEffect(ShownKind.Play, fx.Seen, 0, position, direction, size, colour);
			Recording.Effect(in effect);
		}
		PointLightSpec? glow = fx.Glow;
		if (glow.HasValue)
		{
			PointLightSpec spec = glow.GetValueOrDefault();
			FxLights.Flash(in spec, fx.GlowDelay, position, colour, 1f, Scene.Now);
			return FxResult.Played;
		}
		Quaternion rotation = Aim(fx.Prefab, direction);
		if (!(fx.Game != null))
		{
			return Instances.Play(fx.Prefab, position, rotation, Vector3.one * Scale(fx.Prefab, size), colour, hold: false, 0);
		}
		return PlayGame(fx, position, rotation);
	}

	public static FxResult Line(FxHandle fx, Vector3 from, Vector3 to)
	{
		return Line(fx, from, to, head: true);
	}

	public static FxResult Line(FxHandle fx, Vector3 from, Vector3 to, bool head)
	{
		return Line(fx, from, to, head, Color.white);
	}

	public static FxResult Line(FxHandle fx, Vector3 from, Vector3 to, bool head, Color colour)
	{
		if (fx != null && fx.Sustained)
		{
			return Refuse(fx, "is a held line; draw it with Fx.Line(handle, key, ...)");
		}
		return Line(fx, 0, from, to, head, colour);
	}

	public static FxResult Line(FxHandle fx, int key, Vector3 from, Vector3 to, bool head, Color colour)
	{
		if (fx == null)
		{
			throw new ArgumentNullException("fx");
		}
		if (fx.IsNothing)
		{
			return FxResult.Played;
		}
		if (!fx.Line)
		{
			return Refuse(fx, "is not a line effect; use Fx.Play");
		}
		if (fx.Sustained && key <= 0)
		{
			return Refuse(fx, "is a held line and needs a hold key from Fx.NewKey()");
		}
		if (Recording.Watched)
		{
			ShownEffect effect = new ShownEffect((!fx.Sustained) ? ShownKind.Line : ShownKind.HeldLine, fx.Seen, fx.Sustained ? key : 0, from, to, float.NaN, colour, head);
			Recording.Effect(in effect);
		}
		Vector3 forward = to - from;
		Quaternion rotation = ((forward.sqrMagnitude > 1E-08f) ? Quaternion.LookRotation(forward) : Quaternion.identity);
		if (fx.Game == null)
		{
			float baseScale = fx.Prefab.Options.BaseScale;
			float magnitude = forward.magnitude;
			if (fx.Prefab.Options.LaserBodies == null)
			{
				return Instances.Play(fx.Prefab, from, rotation, new Vector3(baseScale, baseScale, magnitude / LineLength(fx.Prefab)), colour, fx.Sustained, key, 1f, head);
			}
			return Instances.Play(fx.Prefab, from, rotation, new Vector3(baseScale, baseScale, baseScale), colour, fx.Sustained, key, magnitude / baseScale / LineLength(fx.Prefab), head);
		}
		FX_Manager.EffectTargetPosition = to;
		return PlayGame(fx, from, rotation);
	}

	public static FxResult Tracer(Vector3 from, Vector3 to)
	{
		if ((to - from).sqrMagnitude < 0.25f)
		{
			return FxResult.Played;
		}
		if (_tracer == null)
		{
			_tracer = Find(VisualNames.Join("Game", "FX_Tracer"));
		}
		if (_tracer != null)
		{
			return Line(_tracer, from, to);
		}
		return FxResult.Unavailable;
	}

	public static int NewKey()
	{
		return ++_lastKey;
	}

	public static FxResult Hold(FxHandle fx, int key, Vector3 position, Vector3 direction, float size, Color colour)
	{
		if (fx == null)
		{
			throw new ArgumentNullException("fx");
		}
		if (fx.IsNothing)
		{
			return FxResult.Played;
		}
		if (!fx.Sustained)
		{
			return Refuse(fx, "is not a sustained effect (register it with HoldSeconds)");
		}
		if (key <= 0)
		{
			return Refuse(fx, "is held and needs a hold key from Fx.NewKey()");
		}
		if (Recording.Watched)
		{
			ShownEffect effect = new ShownEffect(ShownKind.Hold, fx.Seen, key, position, direction, size, colour);
			Recording.Effect(in effect);
		}
		return Instances.Play(fx.Prefab, position, Aim(fx.Prefab, direction), Vector3.one * Scale(fx.Prefab, size), colour, hold: true, key);
	}

	public static void Release(FxHandle fx, int key)
	{
		if (fx == null)
		{
			throw new ArgumentNullException("fx");
		}
		if (key > 0)
		{
			if (Recording.Watched)
			{
				ShownEffect effect = new ShownEffect(ShownKind.Release, fx.Seen, key, default(Vector3), default(Vector3), float.NaN, Color.white);
				Recording.Effect(in effect);
			}
			fx.Prefab?.Release(key);
		}
	}

	public static FxField Field(FxHandle fx, Vector3 centre, Vector3 up, float radius, Func<Vector3, Vector3>? settle = null)
	{
		if (fx == null)
		{
			throw new ArgumentNullException("fx");
		}
		float num = fx.Prefab?.Options.Spacing ?? 0f;
		if (num <= 0f)
		{
			return new FxField(fx, new Vector3[1] { centre }, up, radius * 2f);
		}
		float[] array = FieldPoints.Disc(radius, num, fx.Prefab.Options.Copies);
		List<Vector3> list = new List<Vector3>(array.Length / 2);
		for (int i = 0; i < array.Length; i += 2)
		{
			Vector3 vector = centre + new Vector3(array[i], 0f, array[i + 1]);
			if (settle != null)
			{
				Vector3 vector2 = settle(vector);
				if (Mathf.Abs(vector2.y - centre.y) > 2.5f)
				{
					continue;
				}
				vector = vector2;
			}
			list.Add(vector);
		}
		return new FxField(fx, list.ToArray(), up, float.NaN);
	}

	public static Vector3 Seat(FxHandle fx, Vector3 point, Vector3 direction, float size, out float fit)
	{
		if (fx == null)
		{
			throw new ArgumentNullException("fx");
		}
		fit = 1f;
		Bounds? bounds = fx.Prefab?.Options.Body;
		if (bounds.HasValue)
		{
			Bounds valueOrDefault = bounds.GetValueOrDefault();
			Quaternion quaternion = Aim(fx.Prefab, direction);
			float num = Scale(fx.Prefab, size);
			float num2 = 0f;
			float num3 = 0f;
			for (int i = 0; i < 8; i++)
			{
				float b = (quaternion * new Vector3(((i & 1) == 0) ? valueOrDefault.min.x : valueOrDefault.max.x, ((i & 2) == 0) ? valueOrDefault.min.y : valueOrDefault.max.y, ((i & 4) == 0) ? valueOrDefault.min.z : valueOrDefault.max.z)).y * num;
				num2 = Mathf.Min(num2, b);
				num3 = Mathf.Max(num3, b);
			}
			float num4 = 0f - num2;
			float num5 = num4 + num3;
			if (num5 <= 0.001f)
			{
				return point;
			}
			RaycastHit hit;
			float num6 = (Level.FloorBelow(point, num5, out hit) ? hit.point.y : (point.y - num5));
			float num7 = Mathf.Max(point.y, num6 + num4);
			RaycastHit hitInfo;
			float num8 = (Physics.Raycast(point, Vector3.up, out hitInfo, num7 - point.y + num3, Scene.WorldMask, QueryTriggerInteraction.Ignore) ? hitInfo.point.y : float.PositiveInfinity);
			float num9 = num8 - num6;
			if (num9 >= num5)
			{
				return new Vector3(point.x, Mathf.Min(num7, num8 - num3), point.z);
			}
			fit = Mathf.Max(0.05f, num9 / num5);
			return new Vector3(point.x, num6 + num4 * fit, point.z);
		}
		return point;
	}

	private static Quaternion Aim(FxPrefab? prefab, Vector3 direction)
	{
		if (direction.sqrMagnitude <= 1E-08f)
		{
			return Quaternion.identity;
		}
		if (prefab == null || !prefab.Options.AxisUp)
		{
			return Quaternion.LookRotation(direction);
		}
		return Quaternion.FromToRotation(Vector3.up, direction);
	}

	public static AttachedFx? Attach(FxHandle fx, Transform parent)
	{
		if (fx != null && fx.IsNothing)
		{
			return null;
		}
		GameEffect gameEffect = fx?.Game;
		if ((object)gameEffect == null || gameEffect.Source != GameSource.MuzzleFlash)
		{
			Plugin.Logger.ErrorOnce("visual-effect-not-muzzle-flash", "ForgeVisual: " + fx?.Name + " is not a muzzle flash; only those can be attached.");
			return null;
		}
		EX_SpriteMuzzleFlash eX_SpriteMuzzleFlash = MakeFlash(gameEffect, parent);
		if (!(eX_SpriteMuzzleFlash == null))
		{
			return new AttachedFx(eX_SpriteMuzzleFlash, fx.Seen);
		}
		return null;
	}

	private static FxResult PlayGame(FxHandle fx, Vector3 position, Quaternion rotation)
	{
		try
		{
			if (fx.Game.Source == GameSource.MuzzleFlash)
			{
				EX_SpriteMuzzleFlash eX_SpriteMuzzleFlash = NextFlash(fx);
				if (eX_SpriteMuzzleFlash == null)
				{
					return Unavailable(fx);
				}
				eX_SpriteMuzzleFlash.transform.SetPositionAndRotation(position, rotation);
				eX_SpriteMuzzleFlash.Play();
				return FxResult.Played;
			}
			FX_Pool fX_Pool = PoolOf(fx);
			if (fX_Pool == null)
			{
				return Unavailable(fx);
			}
			FX_EffectBase_Poolable fX_EffectBase_Poolable = fX_Pool.AquireEffect();
			if (fX_EffectBase_Poolable == null)
			{
				return Unavailable(fx);
			}
			fX_EffectBase_Poolable.Play(null, position, rotation);
			return FxResult.Played;
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-game-effect-play-failed", "ForgeVisual: playing the game's effect " + fx.Name + " failed: " + ex);
			return FxResult.Unavailable;
		}
	}

	private static FX_Pool? PoolOf(FxHandle fx)
	{
		if (fx.Pool != null && !fx.Pool.WasCollected)
		{
			return fx.Pool;
		}
		fx.Pool = null;
		GameEffect game = fx.Game;
		try
		{
			if (game.Source == GameSource.PreloadedPool)
			{
				fx.Pool = FX_Manager.GetPreloadedEffectPool(game.Native);
				if (fx.Pool == null && game.AssetPath != null)
				{
					GameObject gameObject = GameAssets.Get<GameObject>(game.AssetPath);
					if (gameObject != null)
					{
						fx.Pool = FX_Manager.GetEffectPool(gameObject);
					}
				}
			}
			else
			{
				GameObject gameObject2 = Resources.Load(game.Native)?.TryCast<GameObject>();
				if (gameObject2 != null)
				{
					fx.Pool = FX_Manager.GetEffectPool(gameObject2);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-game-effect-lookup-failed", "ForgeVisual: looking up the game's effect " + fx.Name + " failed: " + ex);
		}
		return fx.Pool;
	}

	private static EX_SpriteMuzzleFlash? NextFlash(FxHandle fx)
	{
		EX_SpriteMuzzleFlash[] array = fx.Flashes ?? (fx.Flashes = new EX_SpriteMuzzleFlash[4]);
		int num = fx.FlashCursor++ % array.Length;
		if (fx.FlashCursor > 1048576)
		{
			fx.FlashCursor = 0;
		}
		EX_SpriteMuzzleFlash eX_SpriteMuzzleFlash = array[num];
		if (eX_SpriteMuzzleFlash != null && !eX_SpriteMuzzleFlash.WasCollected)
		{
			return eX_SpriteMuzzleFlash;
		}
		return array[num] = MakeFlash(fx.Game, Root().transform);
	}

	private static EX_SpriteMuzzleFlash? MakeFlash(GameEffect effect, Transform parent)
	{
		GameObject gameObject = GameAssets.Get<GameObject>(effect.Native);
		if (gameObject == null)
		{
			return null;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, parent, worldPositionStays: false);
		EX_SpriteMuzzleFlash component = gameObject2.GetComponent<EX_SpriteMuzzleFlash>();
		if (component != null)
		{
			return component;
		}
		UnityEngine.Object.Destroy(gameObject2);
		Plugin.Logger.ErrorOnce("visual-game-muzzle-flash-missing", "ForgeVisual: the game's " + effect.Name + " prefab has no EX_SpriteMuzzleFlash.");
		return null;
	}

	private static FxResult Unavailable(FxHandle fx)
	{
		Plugin.Logger.ErrorOnce("visual-game-effect-not-loaded", "ForgeVisual: the game's effect " + fx.Name + " is not loaded in this level; it is not drawn.");
		return FxResult.Unavailable;
	}

	private static FxResult Refuse(FxHandle fx, string why)
	{
		Plugin.Logger.ErrorOnce("visual-effect-refused", "ForgeVisual effect " + fx.Name + " " + why + ".");
		return FxResult.Unsupported;
	}

	internal static float LineLength(FxPrefab prefab)
	{
		if (!float.IsNaN(prefab.Options.DefaultSize) && !(prefab.Options.DefaultSize <= 0f))
		{
			return prefab.Options.DefaultSize;
		}
		return 1f;
	}

	private static float Scale(FxPrefab prefab, float size)
	{
		return ((float.IsNaN(prefab.Options.DefaultSize) || float.IsNaN(size) || prefab.Options.DefaultSize <= 0f) ? 1f : (size / prefab.Options.DefaultSize)) * prefab.Options.BaseScale;
	}

	internal static GameObject Root()
	{
		if (_root != null && !_root.WasCollected)
		{
			return _root;
		}
		_root = new GameObject("ForgeVisual effects");
		UnityEngine.Object.DontDestroyOnLoad(_root);
		Assets.Keep(_root);
		return _root;
	}

	internal static void Tick(float now)
	{
		for (int i = 0; i < Prefabs.Count; i++)
		{
			try
			{
				Prefabs[i].Tick(now);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("visual-effect-update-failed", "ForgeVisual effect " + Prefabs[i].Name + " failed to update: " + ex);
			}
		}
		try
		{
			CullStep();
		}
		catch (Exception ex2)
		{
			Plugin.Logger.ErrorOnce("visual-effect-cull-failed", "ForgeVisual effect culling failed: " + ex2);
		}
	}

	private static void CullStep()
	{
		if (!FxCulling.Enabled || !Scene.HasEye)
		{
			if (_culling)
			{
				_culling = false;
				for (int i = 0; i < Prefabs.Count; i++)
				{
					Prefabs[i].ShowAll();
				}
			}
			return;
		}
		_culling = true;
		int budget = 24;
		int num = Math.Min(Prefabs.Count, 32);
		for (int j = 0; j < num; j++)
		{
			if (budget <= 0)
			{
				break;
			}
			if (_cullPrefab >= Prefabs.Count)
			{
				_cullPrefab = 0;
			}
			if (Prefabs[_cullPrefab].Cull(ref budget))
			{
				_cullPrefab++;
			}
		}
	}

	internal static void Clear()
	{
		FxLights.Clear();
		foreach (FxHandle value in GameHandles.Values)
		{
			value.Pool = null;
		}
		for (int i = 0; i < Prefabs.Count; i++)
		{
			try
			{
				Prefabs[i].Clear();
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("visual-effect-clear-failed", "ForgeVisual effect " + Prefabs[i].Name + " failed to clear: " + ex);
			}
		}
	}
}
