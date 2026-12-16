using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace ForgeVisual;

internal static class Sights
{
	private static readonly ImportedModels Built = new ImportedModels(0L, keep: true);

	internal static GameObject? Attach(Transform root, GunSockets sockets, GunSightFit fit, Quaternion front, string name, out SightKind kind)
	{
		kind = GunSights.Kinds[fit.Sight];
		ImportedModel importedModel = Model(fit.Sight);
		if (importedModel == null)
		{
			return null;
		}
		foreach (string item in fit.Replace)
		{
			Transform? obj = Models.Find(root, item) ?? throw new InvalidDataException("The gun model " + name + " has no part " + item + " for its sight to replace.");
			obj.gameObject.SetActive(value: false);
			obj.SetParent(null, worldPositionStays: false);
			UnityEngine.Object.Destroy(obj.gameObject);
		}
		GameObject gameObject = importedModel.Spawn(root, "ForgeVisual.Sight." + fit.Sight);
		gameObject.transform.localPosition = new Vector3(fit.At.X, fit.At.Y, fit.At.Z);
		gameObject.transform.localRotation = Quaternion.Inverse(front);
		if (sockets.Sight == null)
		{
			Transform transform = new GameObject("SightLook").transform;
			transform.SetParent(root, worldPositionStays: false);
			sockets.Sight = transform;
		}
		sockets.Sight.position = gameObject.transform.TransformPoint(new Vector3(kind.Look.X, kind.Look.Y, kind.Look.Z));
		return gameObject;
	}

	private static ImportedModel? Model(string id)
	{
		ImportedModelFailure failure;
		ImportedModelDescriptor importedModelDescriptor = ImportedModelDescriptor.Parse(GunSights.Text(typeof(Sights).Assembly, "ForgeVisual.Sights." + id + ".model.json"), out failure) ?? throw new InvalidDataException("ForgeVisual's sight " + id + " has a bad descriptor: " + failure.ToString() + ".");
		List<byte[]> list = new List<byte[]>();
		for (int i = 0; i < importedModelDescriptor.Textures.Count; i++)
		{
			list.Add(Bytes(id + ".t" + i + ".png", importedModelDescriptor.Textures[i].Sha256));
		}
		return Built.Create(importedModelDescriptor, Bytes(id + ".forgemesh", importedModelDescriptor.MeshSha256), list).Model;
	}

	private static byte[] Bytes(string file, string sha256)
	{
		using Stream stream = typeof(Sights).Assembly.GetManifestResourceStream("ForgeVisual.Sights." + file) ?? throw new InvalidDataException("ForgeVisual is built without its sight file " + file + ".");
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		byte[] array = memoryStream.ToArray();
		if (!string.Equals(Convert.ToHexString(SHA256.HashData(array)), sha256, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("ForgeVisual's sight file " + file + " is not the one its descriptor names (SHA-256 " + sha256.Substring(0, 8) + ").");
		}
		return array;
	}
}
