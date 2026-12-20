using System;
using System.Collections.Generic;
using BepInEx.Logging;
using GTFO.API;
using LevelGeneration;
using UnityEngine;

namespace ForgeCore;

internal static class BorkenCells
{
	private sealed class BorkenWatch : ILogListener, IDisposable
	{
		public LogLevel LogLevelFilter => LogLevel.All;

		public void LogEvent(object sender, LogEventArgs args)
		{
			if (!_seen)
			{
				object data = args.Data;
				if (data != null && data.ToString().Contains("Borken cell"))
				{
					_seen = true;
				}
			}
		}

		public void Dispose()
		{
		}
	}

	private static readonly Dictionary<eDimensionIndex, LG_Grid> Grids = new Dictionary<eDimensionIndex, LG_Grid>();

	private static readonly HashSet<IntPtr> Written = new HashSet<IntPtr>();

	private static bool _live;

	private static readonly BorkenWatch _watch = new BorkenWatch();

	private static volatile bool _seen;

	private static bool _hooked;

	private static bool _built;

	internal static void Start()
	{
		if (!Settings.Bind("HawChow.NativeSpectator.Core", "Logs", "BorkenCellOnce", value: true, "Writes the game's \"Borken cell\" error once per grid cell and level instead of every frame while a player stands outside the rooms.").Value)
		{
			return;
		}
		LevelAPI.OnBuildStart += Forget;
		LevelAPI.OnLevelCleanup += Forget;
		LevelAPI.OnBuildDone += delegate
		{
			_built = true;
			_live = _hooked;
		};
		BepInEx.Logging.Logger.Listeners.Add(_watch);
		Frame.OnUpdate("HawChow.NativeSpectator.Core", delegate
		{
			if (!_seen || _hooked)
			{
				return;
			}
			try
			{
				Patches.Ensure("Level.StackedVolumes", typeof(GeomorphVolumeLookupHook));
				_hooked = true;
				_live = _built;
			}
			catch (Exception ex)
			{
				_hooked = true;
				Plugin.Logger.ErrorOnce("core-borken-cell-hook-failed", "The Borken cell line stays every frame: " + ex);
			}
		});
	}

	private static void Forget()
	{
		_live = (_built = false);
		Written.Clear();
		Grids.Clear();
	}

	internal static bool AlreadyWritten(eDimensionIndex dimension, Vector3 pos)
	{
		if (Written.Count != 0 && Grids.TryGetValue(dimension, out LG_Grid value))
		{
			LG_Cell lG_Cell = CellAt(value, pos);
			if (lG_Cell != null && Written.Contains(lG_Cell.Pointer))
			{
				return Roomless(lG_Cell);
			}
		}
		return false;
	}

	internal static void Refused(eDimensionIndex dimension, Vector3 pos)
	{
		if (!_live)
		{
			return;
		}
		LG_Floor currentFloor = Builder.CurrentFloor;
		if ((object)currentFloor == null || !currentFloor.GetDimension(dimension, out var dimension2))
		{
			return;
		}
		LG_Grid lG_Grid = dimension2?.Grid;
		if (lG_Grid != null)
		{
			LG_Cell lG_Cell = CellAt(lG_Grid, pos);
			if (lG_Cell != null && Roomless(lG_Cell))
			{
				Written.Add(lG_Cell.Pointer);
				Grids[dimension] = lG_Grid;
			}
		}
	}

	private static LG_Cell? CellAt(LG_Grid grid, Vector3 pos)
	{
		Vector3 vector = pos - grid.m_gridPosition;
		float cellDim = grid.m_cellDim;
		float cellDimHalf = grid.m_cellDimHalf;
		return grid.GetCell(Mathf.RoundToInt((vector.x - cellDimHalf) / cellDim), Mathf.RoundToInt((vector.z - cellDimHalf) / cellDim));
	}

	private static bool Roomless(LG_Cell cell)
	{
		LG_Tile grouping = cell.m_grouping;
		if (grouping != null)
		{
			return grouping.m_geoRoot == null;
		}
		return true;
	}
}
