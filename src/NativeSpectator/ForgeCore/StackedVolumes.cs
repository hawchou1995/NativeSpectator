using System;
using AIGraph;
using UnityEngine;

namespace ForgeCore;

public static class StackedVolumes
{
	private static VolumeBoxes _boxes = new VolumeBoxes();

	private static LG_Geomorph[] _rooms = Array.Empty<LG_Geomorph>();

	public static int Count => _boxes.Count;

	public static void Register(eDimensionIndex dimension, Vector3 localMin, Vector3 localMax, LG_Geomorph room)
	{
		LG_Geomorph room2 = room;
		if (room2 == null)
		{
			throw new ArgumentNullException("room");
		}
		Patches.Ensure("Level.StackedVolumes", typeof(GeomorphVolumeLookupHook));
		Transform transform = room2.transform;
		Vector3 position = transform.position;
		VolumeBox box = new VolumeBox((int)dimension, position.x, position.z, transform.eulerAngles.y * ((float)Math.PI / 180f), localMin.x, position.y + localMin.y, localMin.z, localMax.x, position.y + localMax.y, localMax.z);
		int num = Array.FindIndex(_rooms, (LG_Geomorph registered) => registered.Pointer == room2.Pointer);
		if (num >= 0)
		{
			_boxes.Replace(num, box);
			return;
		}
		_boxes.Add(box);
		LG_Geomorph[] rooms = _rooms;
		int num2 = 0;
		LG_Geomorph[] array = new LG_Geomorph[1 + rooms.Length];
		LG_Geomorph[] array2 = rooms;
		foreach (LG_Geomorph lG_Geomorph in array2)
		{
			array[num2] = lG_Geomorph;
			num2++;
		}
		array[num2] = room2;
		num2++;
		_rooms = array;
	}

	public static void Clear()
	{
		_boxes = new VolumeBoxes();
		_rooms = Array.Empty<LG_Geomorph>();
	}

	public static bool Find(eDimensionIndex dimension, Vector3 position, out AIG_GeomorphNodeVolume? volume)
	{
		AIG_GeomorphNodeVolume resultingGeoVolume;
		bool flag = AIG_GeomorphNodeVolume.TryGetGeomorphVolume(0, dimension, position, out resultingGeoVolume);
		volume = ((flag && resultingGeoVolume != null && !resultingGeoVolume.WasCollected) ? resultingGeoVolume : null);
		return volume != null;
	}

	private static AIG_GeomorphNodeVolume? VolumeOf(int index)
	{
		LG_Geomorph lG_Geomorph = _rooms[index];
		if (lG_Geomorph == null || lG_Geomorph.WasCollected)
		{
			return null;
		}
		AIG_GeomorphNodeVolume aIG_GeomorphNodeVolume = lG_Geomorph.m_nodeVolume?.TryCast<AIG_GeomorphNodeVolume>();
		if (!(aIG_GeomorphNodeVolume == null) && !aIG_GeomorphNodeVolume.WasCollected)
		{
			return aIG_GeomorphNodeVolume;
		}
		return null;
	}

	internal static bool TryPick(eDimensionIndex dimension, Vector3 position, out AIG_GeomorphNodeVolume? volume)
	{
		volume = null;
		if (_boxes.Count == 0)
		{
			return false;
		}
		int num = _boxes.Choose(0, (int _, int i) => VolumeOf(i) != null, (int)dimension, position.x, position.y, position.z);
		if (num < 0)
		{
			return false;
		}
		volume = VolumeOf(num);
		return volume != null;
	}
}
