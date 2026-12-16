using System;
using System.Collections.Generic;
using GameData;

namespace ForgeCore;

public static class DataBlocks
{
	public static T Clone<T>(T donor, string name, uint id) where T : GameDataBlockBase<T>
	{
		if (donor == null)
		{
			throw new ArgumentNullException("donor");
		}
		T val = donor.MemberwiseClone().Cast<T>();
		val.name = name;
		val.persistentID = id;
		val.internalEnabled = true;
		return val;
	}

	public static DataBlockResult Check<T>(string modId, T block) where T : GameDataBlockBase<T>
	{
		if (block == null)
		{
			throw new ArgumentNullException("block");
		}
		string reason;
		return NativeDataBlockTables.Classify(typeof(T), modId, block.persistentID, block.name, out reason);
	}

	public static DataBlockResult Add<T>(string modId, T block) where T : GameDataBlockBase<T>
	{
		if (block != null)
		{
			return AddAll(modId, new object[1] { block });
		}
		throw new ArgumentNullException("block");
	}

	public static DataBlockResult AddAll(string modId, IReadOnlyList<object> blocks)
	{
		try
		{
			return (NativeDataBlockTables.Add(modId, blocks) != 0) ? DataBlockResult.Added : DataBlockResult.AlreadyAdded;
		}
		catch (NativeDataBlockConflictException ex)
		{
			Log.For(modId).Error("core-data-blocks-refused", "Data blocks refused: " + ex.Message + ".");
			return DataBlockResult.Conflict;
		}
		catch (NativeDataBlockAuditException)
		{
			return DataBlockResult.AuditFailed;
		}
		catch (Exception ex3)
		{
			Log.For(modId).Error("core-data-blocks-were-not-added-all", "Data blocks were not added (all removed again): " + ex3.Message);
			return DataBlockResult.ReadbackFailed;
		}
	}
}
