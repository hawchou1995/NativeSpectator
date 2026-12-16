using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using GameData;
using Localization;

namespace ForgeCore;

public static class NativeDataBlockTables
{
	private sealed record NativeBlockReader(Func<uint, object?> Get, Func<object, uint> PersistentId);

	public sealed class Transaction
	{
		private enum Kind
		{
			Add,
			Replace,
			Remove
		}

		private enum Phase
		{
			Open,
			Committed,
			Released,
			Reverted,
			Failed
		}

		private sealed class Step
		{
			internal Kind Kind;

			internal Type Table;

			internal uint Id;

			internal string Name = "";

			internal object? Value;

			internal object? Old;

			internal string OldName = "";

			internal JsonElement? Supplied;

			internal object Blocks;

			internal object ById;

			internal object ByName;

			internal int Position = -1;

			internal int[] Shifted = Array.Empty<int>();
		}

		private readonly List<Step> _steps = new List<Step>();

		private readonly HashSet<(Type, uint)> _ids = new HashSet<(Type, uint)>();

		private readonly HashSet<(Type, string)> _names = new HashSet<(Type, string)>();

		private Phase _phase;

		public string Owner { get; }

		public Transaction(string owner)
		{
			if (string.IsNullOrEmpty(owner))
			{
				throw new ArgumentException("Name the owner (a mod ID).", "owner");
			}
			Owner = owner;
		}

		public void Add(NativeDataBlockRegistration definition, bool strictFields = false)
		{
			Stage(Kind.Add, definition, strictFields);
		}

		public void Add(object block)
		{
			Stage(Kind.Add, block, null);
		}

		public void Replace(NativeDataBlockRegistration definition, bool strictFields = false)
		{
			Stage(Kind.Replace, definition, strictFields);
		}

		public void Replace(object block)
		{
			Stage(Kind.Replace, block, null);
		}

		public void Remove(string type, uint id)
		{
			RequirePhase(Phase.Open);
			Type type2 = NativeType("GameData." + type + "DataBlock");
			if (id == 0 || !_ids.Add((type2, id)))
			{
				throw new InvalidOperationException("Duplicate or invalid native block identity: " + type + "/" + id);
			}
			_steps.Add(new Step
			{
				Kind = Kind.Remove,
				Table = type2,
				Id = id
			});
		}

		private void Stage(Kind kind, NativeDataBlockRegistration definition, bool strict)
		{
			RequirePhase(Phase.Open);
			Type type = NativeType("GameData." + definition.Type + "DataBlock");
			uint? sourceId = definition.SourceId;
			if (sourceId.HasValue)
			{
				uint valueOrDefault = sourceId.GetValueOrDefault();
				object obj = Call(type, "GetBlock", valueOrDefault);
				if (obj == null || (uint)Get(obj, "persistentID") != valueOrDefault)
				{
					throw new InvalidOperationException("Missing native source " + definition.Type + "/" + valueOrDefault);
				}
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(definition.Json);
			if (strict)
			{
				Validate(jsonDocument.RootElement, type, definition.Name);
			}
			object obj2 = Deserialize(type, definition.Json);
			if (strict)
			{
				Validate(jsonDocument.RootElement, type, definition.Name, obj2, compare: true);
			}
			if ((uint)Get(obj2, "persistentID") != definition.PersistentId || (string)Get(obj2, "name") != definition.Name)
			{
				throw new InvalidOperationException("Native block identity changed during deserialization: " + definition.Name);
			}
			Stage(kind, obj2, strict ? new JsonElement?(jsonDocument.RootElement.Clone()) : null);
		}

		private void Stage(Kind kind, object block, JsonElement? supplied)
		{
			RequirePhase(Phase.Open);
			var (type, num, text) = Identity(block);
			if (num == 0 || text.Length == 0 || !_ids.Add((type, num)) || !_names.Add((type, text)))
			{
				throw new InvalidOperationException("Duplicate or invalid native block identity: " + text);
			}
			_steps.Add(new Step
			{
				Kind = kind,
				Table = type,
				Id = num,
				Name = text,
				Value = block,
				Supplied = supplied
			});
		}

		public void Commit()
		{
			RequirePhase(Phase.Open);
			_phase = Phase.Failed;
			Step[] collection = _steps.OrderBy((Step step) => (step.Kind != Kind.Remove) ? ((step.Kind == Kind.Replace) ? 1 : 2) : 0).ToArray();
			_steps.Clear();
			_steps.AddRange(collection);
			HashSet<(Type, string)> released = new HashSet<(Type, string)>();
			foreach (Step step in _steps)
			{
				Check(step, released);
			}
			List<Step> list = new List<Step>();
			try
			{
				foreach (Step step2 in _steps)
				{
					list.Add(step2);
					Write(step2);
				}
				foreach (Step step3 in _steps)
				{
					ReadBack(step3, reverted: false);
				}
			}
			catch (Exception error)
			{
				Rollback(list, error);
				throw;
			}
			foreach (Step step4 in _steps)
			{
				if (step4.Kind == Kind.Remove)
				{
					DataBlockLedger.Shared.Forget(step4.Table, step4.Id);
				}
				else
				{
					DataBlockLedger.Shared.Owns(step4.Table, step4.Id, Owner, step4.Name, step4.Value);
				}
			}
			_phase = Phase.Committed;
			foreach (Step step5 in _steps)
			{
				if (step5.Kind == Kind.Remove)
				{
					Withdrawn(step5.Old);
				}
				else
				{
					Published(step5.Value);
				}
			}
		}

		public void Release()
		{
			RequirePhase(Phase.Committed);
			foreach (Step step in _steps)
			{
				step.Old = null;
			}
			_phase = Phase.Released;
		}

		public void Revert()
		{
			RequirePhase(Phase.Committed);
			_phase = Phase.Failed;
			foreach (Step step in _steps)
			{
				if (step.Kind == Kind.Add)
				{
					DataBlockLedger.Shared.Forget(step.Table, step.Id);
				}
				else
				{
					DataBlockLedger.Shared.Owns(step.Table, step.Id, Owner, (step.Kind == Kind.Replace) ? step.OldName : step.Name, step.Old);
				}
			}
			try
			{
				for (int num = _steps.Count - 1; num >= 0; num--)
				{
					Undo(_steps[num]);
				}
				foreach (Step step2 in _steps)
				{
					ReadBack(step2, reverted: true);
				}
			}
			catch (Exception error)
			{
				Audited(error);
				throw;
			}
			_phase = Phase.Reverted;
			foreach (Step step3 in _steps)
			{
				if (step3.Kind == Kind.Add)
				{
					Withdrawn(step3.Value);
				}
				else
				{
					Published(step3.Old);
				}
			}
		}

		private void RequirePhase(Phase phase)
		{
			if (_phase != phase)
			{
				throw new InvalidOperationException("Native table transaction is " + _phase.ToString() + ", not " + phase.ToString() + ".");
			}
		}

		private void Check(Step step, HashSet<(Type, string)> released)
		{
			HashSet<(Type, string)> released2 = released;
			Step step2 = step;
			step2.Blocks = Get(Get(step2.Table, "Wrapper"), "Blocks");
			step2.ById = Get(step2.Table, "s_blockByID");
			step2.ByName = Get(step2.Table, "s_blockIDByName");
			if (step2.Kind == Kind.Add)
			{
				if (Classify(step2.Table, Owner, step2.Id, step2.Name, out string reason, (string name) => released2.Contains((step2.Table, name))) != 0)
				{
					throw new NativeDataBlockConflictException(reason);
				}
				return;
			}
			if (!DataBlockLedger.Shared.TryGet(step2.Table, step2.Id, out var row) || row.Mod != Owner || !Has(step2.ById, step2.Id) || !SameObject(Call(step2.ById, "get_Item", step2.Id), row.Value))
			{
				throw new NativeDataBlockConflictException("Native row is not owned by " + Owner + ": " + Label(step2.Table) + "/" + step2.Id + ((row.Mod == null) ? "" : (" (added by " + row.Mod + ")")));
			}
			step2.Old = row.Value;
			step2.OldName = row.Name;
			if (step2.Kind == Kind.Remove)
			{
				step2.Name = row.Name;
				released2.Add((step2.Table, step2.Name));
			}
			else if (!(step2.Name == row.Name))
			{
				if (Has(step2.ByName, step2.Name) && !released2.Contains((step2.Table, step2.Name)))
				{
					throw new NativeDataBlockConflictException("Native name collision: " + step2.Name + " / " + Call(step2.ByName, "get_Item", step2.Name));
				}
				released2.Add((step2.Table, row.Name));
			}
		}

		private static int Find(object blocks, object value)
		{
			int num = Count(blocks);
			for (int i = 0; i < num; i++)
			{
				if (SameObject(Call(blocks, "get_Item", i), value))
				{
					return i;
				}
			}
			return -1;
		}

		private static void Renumber(object blocks, int from)
		{
			int num = Count(blocks);
			for (int i = from; i < num; i++)
			{
				Set(Call(blocks, "get_Item", i), "Index", i);
			}
		}

		private static void Write(Step step)
		{
			switch (step.Kind)
			{
			case Kind.Add:
				step.Position = Count(step.Blocks);
				Set(step.Value, "Index", step.Position);
				Call(step.Blocks, "Add", step.Value);
				Call(step.ById, "Add", step.Id, step.Value);
				Call(step.ByName, "Add", step.Name, step.Id);
				break;
			case Kind.Replace:
				step.Position = Find(step.Blocks, step.Old);
				if (step.Position < 0)
				{
					throw new InvalidOperationException("Native row is missing from its wrapper: " + step.OldName);
				}
				Set(step.Value, "Index", Get(step.Old, "Index"));
				Call(step.Blocks, "set_Item", step.Position, step.Value);
				Call(step.ById, "set_Item", step.Id, step.Value);
				if (step.Name != step.OldName)
				{
					Call(step.ByName, "Remove", step.OldName);
					Call(step.ByName, "Add", step.Name, step.Id);
				}
				break;
			case Kind.Remove:
			{
				step.Position = Find(step.Blocks, step.Old);
				if (step.Position < 0)
				{
					throw new InvalidOperationException("Native row is missing from its wrapper: " + step.Name);
				}
				int num = Count(step.Blocks);
				step.Shifted = new int[num - step.Position - 1];
				for (int i = 0; i < step.Shifted.Length; i++)
				{
					step.Shifted[i] = (int)Get(Call(step.Blocks, "get_Item", step.Position + 1 + i), "Index");
				}
				Call(step.Blocks, "RemoveAt", step.Position);
				Call(step.ById, "Remove", step.Id);
				Call(step.ByName, "Remove", step.Name);
				Renumber(step.Blocks, step.Position);
				break;
			}
			}
		}

		private static void Undo(Step step)
		{
			switch (step.Kind)
			{
			case Kind.Add:
			{
				int num4 = Find(step.Blocks, step.Value);
				if (num4 >= 0)
				{
					Call(step.Blocks, "RemoveAt", num4);
					Renumber(step.Blocks, num4);
				}
				if (Has(step.ById, step.Id) && SameObject(Call(step.ById, "get_Item", step.Id), step.Value))
				{
					Call(step.ById, "Remove", step.Id);
				}
				if (!Has(step.ById, step.Id) && Has(step.ByName, step.Name) && (uint)Call(step.ByName, "get_Item", step.Name) == step.Id)
				{
					Call(step.ByName, "Remove", step.Name);
				}
				break;
			}
			case Kind.Replace:
			{
				int num3 = Find(step.Blocks, step.Value);
				if (num3 >= 0)
				{
					Call(step.Blocks, "set_Item", num3, step.Old);
				}
				if (Has(step.ById, step.Id) && SameObject(Call(step.ById, "get_Item", step.Id), step.Value))
				{
					Call(step.ById, "set_Item", step.Id, step.Old);
				}
				if (step.Name != step.OldName)
				{
					if (Has(step.ByName, step.Name) && (uint)Call(step.ByName, "get_Item", step.Name) == step.Id)
					{
						Call(step.ByName, "Remove", step.Name);
					}
					if (!Has(step.ByName, step.OldName))
					{
						Call(step.ByName, "Add", step.OldName, step.Id);
					}
				}
				break;
			}
			case Kind.Remove:
				if (step.Position >= 0 && Find(step.Blocks, step.Old) < 0)
				{
					int num = Count(step.Blocks);
					int num2 = Math.Min(step.Position, num);
					Call(step.Blocks, "Insert", num2, step.Old);
					if (num2 == step.Position && num - num2 == step.Shifted.Length)
					{
						for (int i = 0; i < step.Shifted.Length; i++)
						{
							Set(Call(step.Blocks, "get_Item", num2 + 1 + i), "Index", step.Shifted[i]);
						}
					}
					else
					{
						Renumber(step.Blocks, num2);
					}
				}
				if (!Has(step.ById, step.Id))
				{
					Call(step.ById, "Add", step.Id, step.Old);
				}
				if (!Has(step.ByName, step.Name))
				{
					Call(step.ByName, "Add", step.Name, step.Id);
				}
				break;
			}
		}

		private static void ReadBack(Step step, bool reverted)
		{
			if (!SameObject(Get(Get(step.Table, "Wrapper"), "Blocks"), step.Blocks) || !SameObject(Get(step.Table, "s_blockByID"), step.ById) || !SameObject(Get(step.Table, "s_blockIDByName"), step.ByName))
			{
				throw new InvalidOperationException("Native table containers were replaced: " + Label(step.Table));
			}
			bool num = (reverted ? (step.Kind != Kind.Add) : (step.Kind != Kind.Remove));
			object obj = (reverted ? step.Old : ((step.Kind == Kind.Remove) ? step.Old : step.Value));
			string text = ((reverted && step.Kind == Kind.Replace) ? step.OldName : step.Name);
			if (!num)
			{
				if (Has(step.ById, step.Id) || (Has(step.ByName, text) && (uint)Call(step.ByName, "get_Item", text) == step.Id) || Find(step.Blocks, obj) >= 0)
				{
					throw new InvalidOperationException("Native row was not removed: " + Label(step.Table) + "/" + text);
				}
				return;
			}
			object obj2 = (Has(step.ById, step.Id) ? Call(step.ById, "get_Item", step.Id) : null);
			int num2 = Find(step.Blocks, obj);
			object obj3 = Call(step.Table, "GetBlock", step.Id);
			if (!SameObject(obj2, obj) || num2 < 0 || !SameObject(obj3, obj) || !Has(step.ByName, text) || (uint)Call(step.ByName, "get_Item", text) != step.Id || (uint)Get(obj, "persistentID") != step.Id || (string)Get(obj, "name") != text)
			{
				throw new InvalidOperationException("Native table readback failed: " + Label(step.Table) + "/" + text);
			}
			if (step.Kind == Kind.Replace && step.OldName != step.Name)
			{
				string text2 = (reverted ? step.Name : step.OldName);
				if (Has(step.ByName, text2) && (uint)Call(step.ByName, "get_Item", text2) == step.Id)
				{
					throw new InvalidOperationException("Native table kept a replaced name: " + Label(step.Table) + "/" + text2);
				}
			}
			if (!reverted)
			{
				JsonElement? supplied = step.Supplied;
				if (supplied.HasValue)
				{
					JsonElement valueOrDefault = supplied.GetValueOrDefault();
					Validate(valueOrDefault, step.Table, text + ".byID", obj2, compare: true);
					Validate(valueOrDefault, step.Table, text + ".Wrapper", Call(step.Blocks, "get_Item", num2), compare: true);
					Validate(valueOrDefault, step.Table, text + ".GetBlock", obj3, compare: true);
				}
			}
		}

		private void Rollback(List<Step> written, Exception error)
		{
			List<Exception> list = new List<Exception>();
			for (int num = written.Count - 1; num >= 0; num--)
			{
				try
				{
					Undo(written[num]);
				}
				catch (Exception item)
				{
					list.Add(item);
				}
			}
			Audited((list.Count == 0) ? error : new AggregateException(new Exception[1] { error }.Concat(list)));
		}

		private void Audited(Exception error)
		{
			IReadOnlyList<string> readOnlyList = AuditOwnership(_steps.Select((Step step) => step.Table));
			if (readOnlyList.Count == 0)
			{
				return;
			}
			NativeDataBlockAuditException ex = new NativeDataBlockAuditException(error, readOnlyList);
			Log.For(Owner).Error("core-data-blocks-audit-failed", ex.Message + " Stop this mod's content until the game restarts. " + error);
			throw ex;
		}
	}

	private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

	private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public;

	private static PropertyInfo? _pointer;

	private static readonly Dictionary<string, Type> NativeTypes = new Dictionary<string, Type>(StringComparer.Ordinal);

	private static readonly Dictionary<Type, MethodInfo> Deserializers = new Dictionary<Type, MethodInfo>();

	private static readonly Dictionary<Type, NativeBlockReader> BlockReaders = new Dictionary<Type, NativeBlockReader>();

	private static readonly Dictionary<(Type, string, string), MethodInfo> Methods = new Dictionary<(Type, string, string), MethodInfo>();

	public static void RequireSourceLinks(string type, uint sourceId, IReadOnlyDictionary<string, uint> expected)
	{
		object target = RequireBlock(type, sourceId);
		foreach (KeyValuePair<string, uint> item in expected)
		{
			if (!(Get(target, item.Key) is uint num) || num != item.Value)
			{
				throw new InvalidOperationException("Native source link differs: " + type + "/" + sourceId + "." + item.Key);
			}
		}
	}

	public static bool IsPublished(string type, uint id)
	{
		return DataBlockLedger.Shared.OwnerOf(type + "DataBlock", id) != null;
	}

	public static IReadOnlyList<(string Owner, string Type, uint Id)> OwnedRows()
	{
		return DataBlockLedger.Shared.Rows.Select(((uint Id, DataBlockLedger.Row Row) row) => (Mod: row.Row.Mod, Label(row.Row.Table), Id: row.Id)).OrderBy<(string, string, uint), string>(((string Mod, string, uint Id) row) => row.Item2, StringComparer.Ordinal).ThenBy<(string, string, uint), uint>(((string Mod, string, uint Id) row) => row.Id)
			.ToArray();
	}

	public static bool Holds(string owner, string type, uint id)
	{
		Type type2 = NativeType("GameData." + type + "DataBlock");
		if (!DataBlockLedger.Shared.TryGet(type2, id, out var row) || row.Mod != owner)
		{
			return false;
		}
		object obj = Get(type2, "s_blockByID");
		if (Has(obj, id))
		{
			return SameObject(Call(obj, "get_Item", id), row.Value);
		}
		return false;
	}

	public static object RequireBlock(string type, uint id)
	{
		NativeBlockReader nativeBlockReader = BlockReader(NativeType("GameData." + type + "DataBlock"));
		object obj = nativeBlockReader.Get(id);
		if (obj == null || nativeBlockReader.PersistentId(obj) != id)
		{
			throw new InvalidOperationException("Missing native block " + type + "/" + id);
		}
		return obj;
	}

	public static void Register(IReadOnlyList<NativeDataBlockRegistration> definitions, bool strictFields = false, string owner = "Forge content")
	{
		ArgumentNullException.ThrowIfNull(definitions, "definitions");
		Transaction transaction = new Transaction(owner);
		foreach (NativeDataBlockRegistration definition in definitions)
		{
			transaction.Add(definition, strictFields);
		}
		transaction.Commit();
		transaction.Release();
	}

	internal static int Add(string owner, IReadOnlyList<object> blocks)
	{
		ArgumentNullException.ThrowIfNull(blocks, "blocks");
		Transaction transaction = new Transaction(owner);
		int num = 0;
		foreach (object block in blocks)
		{
			var (table, id, name) = Identity(block);
			string reason;
			switch (Classify(table, owner, id, name, out reason))
			{
			case DataBlockResult.Conflict:
				throw new NativeDataBlockConflictException(reason);
			case DataBlockResult.Free:
				transaction.Add(block);
				num++;
				break;
			}
		}
		if (num != 0)
		{
			transaction.Commit();
			transaction.Release();
		}
		return num;
	}

	private static (Type Table, uint Id, string Name) Identity(object block)
	{
		ArgumentNullException.ThrowIfNull(block, "block");
		return (Table: block.GetType(), Id: (uint)Get(block, "persistentID"), Name: ((string)Get(block, "name")) ?? "");
	}

	private static string Label(Type table)
	{
		if (!table.Name.EndsWith("DataBlock", StringComparison.Ordinal))
		{
			return table.Name;
		}
		string name = table.Name;
		return name.Substring(0, name.Length - 9);
	}

	internal static DataBlockResult Classify(Type table, string owner, uint id, string name, out string reason, Func<string, bool>? released = null)
	{
		reason = "";
		object obj = Get(table, "s_blockByID");
		object obj2 = Get(table, "s_blockIDByName");
		string text = (Has(obj, id) ? (((string)Get(Call(obj, "get_Item", id), "name")) ?? "") : null);
		DataBlockResult dataBlockResult = DataBlockLedger.Shared.Decide(table.Name, id, owner, name, text);
		if (dataBlockResult != 0)
		{
			string text2 = DataBlockLedger.Shared.OwnerOf(table.Name, id);
			reason = "Native ID collision: " + name + " and loaded:" + Label(table) + "/" + text + " / " + id + ((text2 == null) ? "" : (" (added by " + text2 + ")"));
			return dataBlockResult;
		}
		if (Has(obj2, name) && (released == null || !released(name)))
		{
			reason = "Native name collision: " + name + " / " + Call(obj2, "get_Item", name);
			return DataBlockResult.Conflict;
		}
		if (DataBlockLedger.Shared.OwnerOf(table.Name, id) != owner)
		{
			int? num = PrefabCollision(table, id);
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				reason = "Native item prefab collision: " + name + " / " + id + " in mode " + valueOrDefault;
				return DataBlockResult.Conflict;
			}
		}
		return DataBlockResult.Free;
	}

	private static int? PrefabCollision(Type table, uint id)
	{
		if (!(table.Name != "ItemDataBlock"))
		{
			Type type = FindNativeType("ItemSpawnManager");
			if ((object)type != null)
			{
				if ((((object)type.GetProperty("m_loadedPrefabsPerItemMode", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)) ?? ((object)type.GetField("m_loadedPrefabsPerItemMode", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy))) != null)
				{
					object obj = Get(type, "m_loadedPrefabsPerItemMode");
					if (obj != null)
					{
						int num = ((obj is Array array) ? array.Length : ((int)Get(obj, "Length")));
						for (int i = 0; i < num; i++)
						{
							object obj2 = ((obj is Array array2) ? array2.GetValue(i) : Call(obj, "get_Item", i));
							if (obj2 != null && Has(obj2, id))
							{
								return i;
							}
						}
						return null;
					}
				}
				return null;
			}
		}
		return null;
	}

	private static void Published(object block)
	{
		if (block is TextDataBlock textDataBlock)
		{
			GameDataTextLocalizationService gameDataTextLocalizationService = CurrentService();
			if (gameDataTextLocalizationService != null)
			{
				gameDataTextLocalizationService.m_texts[textDataBlock.persistentID] = textDataBlock.GetText(gameDataTextLocalizationService.CurrentLanguage);
			}
		}
	}

	private static void Withdrawn(object block)
	{
		if (block is TextDataBlock textDataBlock)
		{
			CurrentService()?.m_texts.Remove(textDataBlock.persistentID);
		}
	}

	private static bool Has(object map, object key)
	{
		return (bool)Call(map, "ContainsKey", key);
	}

	private static int Count(object container)
	{
		return (int)Get(container, "Count");
	}

	private static object ObjectKey(object value)
	{
		Type type = value.GetType();
		while (type != null)
		{
			if (type.FullName == "Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase")
			{
				return (_pointer ?? (_pointer = type.GetProperty("Pointer", BindingFlags.Instance | BindingFlags.Public))).GetValue(value);
			}
			type = type.BaseType;
		}
		return value;
	}

	private static bool SameObject(object? left, object? right)
	{
		if (left == right)
		{
			return true;
		}
		if (left == null || right == null)
		{
			return false;
		}
		object obj = ObjectKey(left);
		if (obj is IntPtr intPtr && intPtr != IntPtr.Zero)
		{
			return obj.Equals(ObjectKey(right));
		}
		return false;
	}

	private static void Validate(JsonElement value, Type type, string path, object? actual = null, bool compare = false)
	{
		string path2 = path;
		Type underlyingType = Nullable.GetUnderlyingType(type);
		if (underlyingType != null)
		{
			if (value.ValueKind == JsonValueKind.Null)
			{
				if (compare && actual != null)
				{
					Mismatch();
				}
				return;
			}
			type = underlyingType;
		}
		if (type.FullName == "Localization.LocalizedText")
		{
			if (value.ValueKind == JsonValueKind.Number && value.TryGetUInt32(out var value2))
			{
				if (compare && (actual == null || !object.Equals(Get(actual, "Id"), value2)))
				{
					Mismatch();
				}
				return;
			}
			if (value.ValueKind == JsonValueKind.String)
			{
				if (compare && (actual == null || !object.Equals(Get(actual, "UntranslatedText"), value.GetString())))
				{
					Mismatch();
				}
				return;
			}
			throw new InvalidOperationException("Invalid native localized text: " + path2);
		}
		bool flag2;
		object objA;
		if (type == typeof(string))
		{
			JsonValueKind valueKind = value.ValueKind;
			bool flag = ((valueKind == JsonValueKind.String || valueKind == JsonValueKind.Null) ? true : false);
			flag2 = flag;
			objA = (flag2 ? value.GetString() : null);
		}
		else if (type == typeof(bool))
		{
			JsonValueKind valueKind = value.ValueKind;
			bool flag = (uint)((int)valueKind - 5) <= (uint)JsonValueKind.Object;
			flag2 = flag;
			objA = flag2 && value.GetBoolean();
		}
		else
		{
			if (type.IsEnum)
			{
				if (value.ValueKind == JsonValueKind.String)
				{
					string @string = value.GetString();
					if (!Enum.GetNames(type).Contains<string>(@string, StringComparer.Ordinal))
					{
						throw new InvalidOperationException("Invalid native enum name: " + path2);
					}
					objA = Enum.Parse(type, @string);
					if (compare && !object.Equals(objA, actual))
					{
						Mismatch();
					}
				}
				else
				{
					Type underlyingType2 = Enum.GetUnderlyingType(type);
					Validate(value, underlyingType2, path2, (compare && actual != null) ? Convert.ChangeType(actual, underlyingType2, CultureInfo.InvariantCulture) : actual, compare);
				}
				return;
			}
			if (type == typeof(byte))
			{
				flag2 = value.TryGetByte(out var value3);
				objA = value3;
			}
			else if (type == typeof(sbyte))
			{
				flag2 = value.TryGetSByte(out var value4);
				objA = value4;
			}
			else if (type == typeof(short))
			{
				flag2 = value.TryGetInt16(out var value5);
				objA = value5;
			}
			else if (type == typeof(ushort))
			{
				flag2 = value.TryGetUInt16(out var value6);
				objA = value6;
			}
			else if (type == typeof(int))
			{
				flag2 = value.TryGetInt32(out var value7);
				objA = value7;
			}
			else if (type == typeof(uint))
			{
				flag2 = value.TryGetUInt32(out var value8);
				objA = value8;
			}
			else if (type == typeof(long))
			{
				flag2 = value.TryGetInt64(out var value9);
				objA = value9;
			}
			else if (type == typeof(ulong))
			{
				flag2 = value.TryGetUInt64(out var value10);
				objA = value10;
			}
			else if (type == typeof(float))
			{
				flag2 = value.TryGetSingle(out var value11) && float.IsFinite(value11);
				objA = value11;
			}
			else
			{
				if (!(type == typeof(double)))
				{
					Type type2 = ListElementType(type);
					if (type2 != null)
					{
						if (value.ValueKind != JsonValueKind.Array)
						{
							throw new InvalidOperationException("Expected native list: " + path2);
						}
						PropertyInfo propertyInfo = (type.IsArray ? null : type.GetProperty("Item", BindingFlags.Instance | BindingFlags.Public, null, type2, new Type[1] { typeof(int) }, null));
						if (compare)
						{
							if (actual == null)
							{
								Mismatch();
							}
							if ((type.IsArray ? ((Array)actual).Length : ((int)Get(actual, (type.GetProperty("Count", BindingFlags.Instance | BindingFlags.Public) != null) ? "Count" : "Length"))) != value.GetArrayLength())
							{
								Mismatch();
							}
						}
						int num = 0;
						{
							foreach (JsonElement item in value.EnumerateArray())
							{
								object actual2 = ((!compare) ? null : (type.IsArray ? ((Array)actual).GetValue(num) : propertyInfo.GetValue(actual, new object[1] { num })));
								Validate(item, type2, path2 + "[" + num++ + "]", actual2, compare);
							}
							return;
						}
					}
					if (value.ValueKind != JsonValueKind.Object)
					{
						throw new InvalidOperationException("Expected native object: " + path2);
					}
					if (compare && actual == null)
					{
						Mismatch();
					}
					HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
					{
						foreach (JsonProperty item2 in value.EnumerateObject())
						{
							if (!hashSet.Add(item2.Name))
							{
								throw new InvalidOperationException("Duplicate native field: " + path2 + "." + item2.Name);
							}
							PropertyInfo property = type.GetProperty(item2.Name, BindingFlags.Instance | BindingFlags.Public);
							FieldInfo field = type.GetField(item2.Name, BindingFlags.Instance | BindingFlags.Public);
							Type type3 = (((object)property != null && property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0) ? property.PropertyType : (((object)field != null && !field.IsInitOnly) ? field.FieldType : null));
							if (type3 == null)
							{
								throw new InvalidOperationException("Unknown or unwritable native field: " + path2 + "." + item2.Name);
							}
							object actual3 = ((!compare) ? null : ((property != null) ? property.GetValue(actual) : field.GetValue(actual)));
							Validate(item2.Value, type3, path2 + "." + item2.Name, actual3, compare);
						}
						return;
					}
				}
				flag2 = value.TryGetDouble(out var value12) && double.IsFinite(value12);
				objA = value12;
			}
		}
		if (!flag2)
		{
			throw new InvalidOperationException("Invalid native field type: " + path2 + " (" + type.Name + ")");
		}
		if (compare && !object.Equals(objA, actual))
		{
			Mismatch();
		}
		void Mismatch()
		{
			throw new InvalidOperationException("Native field value changed: " + path2);
		}
	}

	private static Type? ListElementType(Type type)
	{
		if (type.IsArray)
		{
			return type.GetElementType();
		}
		Type type2 = type;
		while (type2 != null)
		{
			bool flag = type2.IsGenericType;
			if (flag)
			{
				bool flag2;
				switch (type2.GetGenericTypeDefinition().FullName)
				{
				case "System.Collections.Generic.List`1":
				case "Il2CppSystem.Collections.Generic.List`1":
				case "Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase`1":
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			if (flag)
			{
				return type2.GetGenericArguments()[0];
			}
			type2 = type2.BaseType;
		}
		return null;
	}

	private static NativeBlockReader BlockReader(Type type)
	{
		if (BlockReaders.TryGetValue(type, out NativeBlockReader value))
		{
			return value;
		}
		MethodInfo? obj = type.GetMethod("GetBlock", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy, null, new Type[1] { typeof(uint) }, null) ?? throw new MissingMethodException(type.FullName, "GetBlock(uint)");
		if (!obj.IsStatic)
		{
			throw new MissingMethodException(type.FullName, "static GetBlock(uint)");
		}
		PropertyInfo property = type.GetProperty("persistentID", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
		FieldInfo field = type.GetField("persistentID", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
		if (property == null && field == null)
		{
			throw new MissingMemberException(type.FullName, "persistentID");
		}
		ParameterExpression parameterExpression = Expression.Parameter(typeof(uint), "id");
		ParameterExpression parameterExpression2 = Expression.Parameter(typeof(object), "value");
		UnaryExpression expression = Expression.Convert(parameterExpression2, type);
		MemberExpression memberExpression = ((property != null) ? Expression.Property(expression, property) : Expression.Field(expression, field));
		if (memberExpression.Type != typeof(uint))
		{
			throw new InvalidOperationException("Native persistentID is not UInt32: " + type.FullName);
		}
		NativeBlockReader nativeBlockReader = new NativeBlockReader(Expression.Lambda<Func<uint, object>>(Expression.Convert(Expression.Call(obj, parameterExpression), typeof(object)), new ParameterExpression[1] { parameterExpression }).Compile(), Expression.Lambda<Func<object, uint>>(Expression.Convert(memberExpression, typeof(uint)), new ParameterExpression[1] { parameterExpression2 }).Compile());
		BlockReaders.Add(type, nativeBlockReader);
		return nativeBlockReader;
	}

	private static Type NativeType(string name)
	{
		return FindNativeType(name) ?? throw new InvalidOperationException("Native type unavailable: " + name);
	}

	private static Type? FindNativeType(string name)
	{
		string name2 = name;
		if (NativeTypes.TryGetValue(name2, out Type value))
		{
			return value;
		}
		Type type2 = (from assembly in AppDomain.CurrentDomain.GetAssemblies()
			select assembly.GetType(name2, throwOnError: false)).FirstOrDefault((Type type) => type != null);
		if (type2 != null)
		{
			NativeTypes.Add(name2, type2);
		}
		return type2;
	}

	private static object? Get(object target, string name)
	{
		Type type = (target as Type) ?? target.GetType();
		object obj = ((target is Type) ? null : target);
		PropertyInfo property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
		if (!(property != null))
		{
			return (type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy) ?? throw new MissingMemberException(type.FullName, name)).GetValue(obj);
		}
		return property.GetValue(obj);
	}

	private static void Set(object target, string name, object? value)
	{
		Type type = target.GetType();
		PropertyInfo property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
		if (property != null)
		{
			property.SetValue(target, value);
		}
		else
		{
			(type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy) ?? throw new MissingMemberException(type.FullName, name)).SetValue(target, value);
		}
	}

	private static object? Call(object target, string name, params object?[] args)
	{
		string name2 = name;
		object?[] args2 = args;
		Type type = (target as Type) ?? target.GetType();
		(Type, string, string) key = (type, name2, string.Join(",", args2.Select((object arg) => arg?.GetType().FullName ?? "null")));
		if (!Methods.TryGetValue(key, out MethodInfo value))
		{
			Methods.Add(key, value = type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy).Single((MethodInfo candidate) => candidate.Name == name2 && !candidate.IsGenericMethodDefinition && candidate.GetParameters().Length == args2.Length && candidate.GetParameters().Select((ParameterInfo parameter, int index) => args2[index] == null || parameter.ParameterType.IsInstanceOfType(args2[index])).All((bool match) => match)));
		}
		return value.Invoke((target is Type) ? null : target, args2);
	}

	private static object Deserialize(Type type, string json)
	{
		Type type2 = NativeType("CellJSON");
		if (!Deserializers.TryGetValue(type, out MethodInfo value))
		{
			Deserializers.Add(type, value = type2.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy).Single((MethodInfo candidate) => candidate.Name == "Deserialize" && candidate.IsGenericMethodDefinition).MakeGenericMethod(type));
		}
		return value.Invoke(null, new object[2]
		{
			json,
			Get(type2, "JSONSettings_GameData")
		}) ?? throw new InvalidOperationException("Native block deserialization returned null.");
	}

	public static IReadOnlyList<string> AuditOwnership()
	{
		return AuditOwnership(Array.Empty<Type>());
	}

	private static IReadOnlyList<string> AuditOwnership(IEnumerable<Type> touched)
	{
		List<string> list = new List<string>();
		List<(uint, DataBlockLedger.Row)> source = DataBlockLedger.Shared.Rows.ToList();
		foreach (Type table in source.Select<(uint, DataBlockLedger.Row), Type>(((uint Id, DataBlockLedger.Row Row) entry) => entry.Row.Table).Concat(touched).Distinct())
		{
			try
			{
				object obj = Get(Get(table, "Wrapper"), "Blocks");
				object obj2 = Get(table, "s_blockByID");
				object obj3 = Get(table, "s_blockIDByName");
				string text = Label(table);
				int num = Count(obj);
				HashSet<object> hashSet = new HashSet<object>();
				for (int i = 0; i < num; i++)
				{
					object obj4 = Call(obj, "get_Item", i);
					if (obj4 == null)
					{
						list.Add(text + ": empty wrapper slot " + i);
						continue;
					}
					hashSet.Add(ObjectKey(obj4));
					uint num2 = (uint)Get(obj4, "persistentID");
					string text2 = ((string)Get(obj4, "name")) ?? "";
					if (!Has(obj2, num2) || !SameObject(Call(obj2, "get_Item", num2), obj4))
					{
						list.Add(text + "/" + num2 + ": wrapper slot " + i + " is not the row its ID resolves to");
					}
					if (!Has(obj3, text2) || (uint)Call(obj3, "get_Item", text2) != num2)
					{
						list.Add(text + "/" + num2 + ": name " + text2 + " does not map to its ID");
					}
				}
				if (Count(obj2) != num || Count(obj3) != num)
				{
					list.Add(text + ": " + num + " wrapper rows, " + Count(obj2) + " IDs, " + Count(obj3) + " names");
				}
				foreach (var (num3, row) in source.Where<(uint, DataBlockLedger.Row)>(((uint Id, DataBlockLedger.Row Row) entry) => entry.Row.Table == table))
				{
					if (!Has(obj2, num3) || !SameObject(Call(obj2, "get_Item", num3), row.Value) || !hashSet.Contains(ObjectKey(row.Value)))
					{
						list.Add(text + "/" + num3 + ": not the object " + row.Mod + " published");
					}
					if (!Has(obj3, row.Name) || (uint)Call(obj3, "get_Item", row.Name) != num3)
					{
						list.Add(text + "/" + num3 + ": " + row.Mod + "'s name " + row.Name + " does not map to it");
					}
				}
			}
			catch (Exception ex)
			{
				list.Add(Label(table) + ": unreadable (" + ex.GetBaseException().Message + ")");
			}
		}
		return list;
	}

	private static GameDataTextLocalizationService? CurrentService()
	{
		GameDataTextLocalizationService gameDataTextLocalizationService = Text.TextLocalizationService?.TryCast<GameDataTextLocalizationService>();
		if (gameDataTextLocalizationService != null && gameDataTextLocalizationService.CurrentLanguage != 0)
		{
			return gameDataTextLocalizationService;
		}
		return null;
	}
}
