using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class NavMarkerHandle
{
	private NavMarker? _marker;

	private string _title;

	private GameObject? _anchor;

	private MarkerCountdown? _countdown;

	public bool Beside { get; set; } = true;

	public float BesideGap { get; set; } = 0.24f;

	public float Remaining => _countdown?.Remaining ?? 0f;

	public NavMarker? Native => _marker;

	public bool IsPlaced
	{
		get
		{
			if (_marker != null)
			{
				return !_marker.WasCollected;
			}
			return false;
		}
	}

	public string Title
	{
		get
		{
			return _title;
		}
		set
		{
			if (value == null)
			{
				value = "";
			}
			if (value == _title)
			{
				return;
			}
			_title = value;
			if (!IsPlaced)
			{
				return;
			}
			try
			{
				_marker.SetTitle(value);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-changing-text-world-marker-failed", "Changing the text of the world marker failed: " + ex);
			}
		}
	}

	internal NavMarkerHandle(NavMarker marker, string title)
	{
		_marker = marker;
		_title = title;
	}

	internal void Attach(GameObject anchor, MarkerCountdown countdown)
	{
		_anchor = anchor;
		_countdown = countdown;
	}

	public void Update()
	{
		GameObject anchor = _anchor;
		MarkerCountdown countdown = _countdown;
		if (!(anchor == null) && countdown != null && !anchor.WasCollected && IsPlaced)
		{
			anchor.transform.position = countdown.Anchor(Beside, BesideGap);
			if (countdown.Changed)
			{
				Title = countdown.Label();
			}
		}
	}

	public void Remove()
	{
		GameObject anchor = _anchor;
		_anchor = null;
		_countdown = null;
		if (anchor != null && !anchor.WasCollected)
		{
			UnityEngine.Object.Destroy(anchor);
		}
		NavMarker marker = _marker;
		_marker = null;
		if (marker == null || marker.WasCollected)
		{
			return;
		}
		try
		{
			NavMarkers.Remove(marker);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-removing-world-marker-failed", "Removing a world marker failed: " + ex);
		}
	}
}
