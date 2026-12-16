using System;
using AIGraph;
using ForgeCore;
using Player;
using UnityEngine;

namespace ForgeUI;

public sealed class GameLocation
{
	private const float ZoneEvery = 0.5f;

	private readonly LocationReadout _readout = new LocationReadout();

	private int _frame = -1;

	private float _zoneAt = -1f;

	public string Zone
	{
		get
		{
			Read();
			return _readout.Zone;
		}
	}

	public string Heading
	{
		get
		{
			Read();
			return _readout.Heading;
		}
	}

	public string Altitude
	{
		get
		{
			Read();
			return _readout.Altitude;
		}
	}

	public int Version
	{
		get
		{
			Read();
			return _readout.Version;
		}
	}

	internal GameLocation()
	{
	}

	private void Read()
	{
		if (_frame == Frame.Count)
		{
			return;
		}
		_frame = Frame.Count;
		try
		{
			PlayerAgent local = Players.Local;
			if (local == null || local.WasCollected)
			{
				_readout.Clear();
				_zoneAt = -1f;
				return;
			}
			float gameTime = Frame.GameTime;
			if (gameTime >= _zoneAt)
			{
				_zoneAt = gameTime + 0.5f;
				AIG_CourseNode courseNode = local.CourseNode;
				_readout.SetZone((courseNode != null && courseNode.m_zone != null) ? new int?(courseNode.m_zone.NavInfo.Number) : null);
			}
			Vector3 vector = ((local.FPSCamera != null) ? local.FPSCamera.Forward : local.transform.forward);
			_readout.SetHeading(vector.x, vector.z);
			_readout.SetAltitude(local.transform.position.y);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-location-readout-could-not-be-read", "The location readout could not be read: " + ex);
		}
	}
}
