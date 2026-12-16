using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public sealed class ImportedModels : IDisposable
{
	private sealed class Staged
	{
		internal Task<(ImportedMesh? Data, ImportedModelFailure Failure, BoneWeight[]? Weights, float[]? Outline)> Read;

		internal Mesh? Still;

		internal Matrix4x4[]? Rest;

		internal ImportedModelPart[] Facing = Array.Empty<ImportedModelPart>();

		internal Mesh[] Collision = Array.Empty<Mesh>();

		internal readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();

		internal readonly List<ImageJob> Jobs = new List<ImageJob>();

		internal int Waiting = -1;

		internal string Thrown = "";
	}

	private readonly Dictionary<string, ImportedModel> _models = new Dictionary<string, ImportedModel>(StringComparer.Ordinal);

	private readonly Dictionary<string, ImportedModelFailure> _failures = new Dictionary<string, ImportedModelFailure>(StringComparer.Ordinal);

	private readonly ImageTextures _images;

	private readonly bool _keep;

	private static readonly int OutlineNormalsFlag = Shader.PropertyToID("_OutlineNormals");

	private readonly Dictionary<string, Staged> _staged = new Dictionary<string, Staged>(StringComparer.Ordinal);

	public long BudgetBytes { get; set; }

	public long ResidentBytes { get; private set; }

	public int Count => _models.Count;

	public double LongestStepMs { get; private set; }

	public ImportedModels(long budgetBytes = 0L, bool keep = false)
	{
		BudgetBytes = budgetBytes;
		_keep = keep;
		_images = new ImageTextures(surface: true, keep);
	}

	public bool Prepare(ImportedModelDescriptor descriptor, IReadOnlyList<byte[]> textures)
	{
		return Prepare(descriptor, null, textures);
	}

	public bool Prepare(ImportedModelDescriptor descriptor, byte[]? mesh, IReadOnlyList<byte[]> textures)
	{
		if (_models.ContainsKey(descriptor.Key) || _failures.ContainsKey(descriptor.Key) || textures.Count != descriptor.Textures.Count)
		{
			return true;
		}
		bool flag = Pictures(descriptor, textures);
		if (mesh != null)
		{
			return Meshes(descriptor, mesh, textures) && flag;
		}
		return true;
	}

	private bool Pictures(ImportedModelDescriptor descriptor, IReadOnlyList<byte[]> textures)
	{
		ImportedModelDescriptor descriptor2 = descriptor;
		IReadOnlyList<byte[]> textures2 = textures;
		bool flag = true;
		foreach (ImportedMaterial material in descriptor2.Materials)
		{
			if (!material.Glass)
			{
				if (material.Texture >= 0)
				{
					flag &= One(material.Texture, linear: false);
				}
				if (material.MetalTexture >= 0)
				{
					flag &= One(material.MetalTexture, linear: true);
				}
				if (material.NormalTexture >= 0)
				{
					flag &= One(material.NormalTexture, linear: true, normal: true);
				}
				if (material.Emissive && material.EmissiveTexture >= 0)
				{
					flag &= One(material.EmissiveTexture, linear: false);
				}
			}
		}
		return flag;
		bool One(int index, bool linear, bool normal = false)
		{
			ImportedTexture importedTexture = descriptor2.Textures[index];
			return _images.Prepare(importedTexture.Sha256, textures2[index], importedTexture.Width, importedTexture.Height, linear, normal);
		}
	}

	private bool Meshes(ImportedModelDescriptor d, byte[] mesh, IReadOnlyList<byte[]> textures)
	{
		ImportedModelDescriptor d2 = d;
		byte[] mesh2 = mesh;
		IReadOnlyList<byte[]> textures2 = textures;
		if (!_staged.TryGetValue(d2.Key, out Staged s))
		{
			_staged[d2.Key] = (s = new Staged());
			s.Read = Task.Run(delegate
			{
				ImportedModelFailure failure;
				ImportedMesh importedMesh = d2.ReadFiles(mesh2, textures2, out failure);
				return (importedMesh?.BoneIndices == null) ? (data: importedMesh, failure: failure, null, null) : (data: importedMesh, failure: failure, Weights(importedMesh), OutlineNormals.Smooth(importedMesh.Positions, importedMesh.Normals));
			});
		}
		if (!s.Read.IsCompleted)
		{
			return false;
		}
		if (!s.Read.IsFaulted)
		{
			ImportedMesh data = s.Read.Result.Data;
			if (data != null)
			{
				if (s.Waiting < 0)
				{
					BoneWeight[] item = s.Read.Result.Weights;
					float[] item2 = s.Read.Result.Outline;
					float[] outline = item2;
					BoneWeight[] weights = item;
					s.Facing = new ImportedModelPart[d2.Facing.Count];
					s.Collision = new Mesh[data.Collision.Length];
					s.Waiting = 1 + s.Facing.Length + s.Collision.Length;
					Step(s, delegate
					{
						s.Still = Kept(s, StillMesh(d2, data, weights, outline, out s.Rest));
					});
					for (int i = 0; i < s.Facing.Length; i++)
					{
						int index2 = i;
						Step(s, delegate
						{
							s.Facing[index2] = FacingPart(d2, data, index2);
							Kept(s, s.Facing[index2].Mesh);
						});
					}
					for (int j = 0; j < s.Collision.Length; j++)
					{
						int index = j;
						Step(s, delegate
						{
							s.Collision[index] = Kept(s, CollisionMesh(d2, data, index));
						});
					}
				}
				return s.Waiting == 0;
			}
		}
		return true;
	}

	private void Step(Staged s, Action make)
	{
		Action make2 = make;
		Staged s2 = s;
		s2.Jobs.Add(Images.QueueStep(delegate
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			make2();
			LongestStepMs = Math.Max(LongestStepMs, stopwatch.Elapsed.TotalMilliseconds);
		}, delegate(string thrown)
		{
			s2.Waiting--;
			if (thrown.Length != 0 && s2.Thrown.Length == 0)
			{
				s2.Thrown = thrown;
			}
		}));
	}

	private T Kept<T>(Staged s, T made) where T : UnityEngine.Object
	{
		s.Owned.Add(made);
		if (_keep)
		{
			Assets.Keep(made);
		}
		return made;
	}

	private static void Drop(Staged s)
	{
		foreach (ImageJob job in s.Jobs)
		{
			job.Cancel();
		}
		foreach (UnityEngine.Object item in s.Owned)
		{
			if (item != null && !item.WasCollected)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
	}

	public ImportedModelResult Create(ImportedModelDescriptor descriptor, byte[] mesh, IReadOnlyList<byte[]> textures)
	{
		string key = descriptor.Key;
		if (_models.TryGetValue(key, out ImportedModel value))
		{
			return new ImportedModelResult(value, default(ImportedModelFailure));
		}
		if (_failures.TryGetValue(key, out var value2))
		{
			return new ImportedModelResult(null, value2);
		}
		if (BudgetBytes != 0L && ResidentBytes + descriptor.EstimatedBytes > BudgetBytes)
		{
			return Refuse(descriptor, new ImportedModelFailure("imported-model-over-budget", descriptor.EstimatedBytes + " bytes on top of " + ResidentBytes + " pass the budget of " + BudgetBytes), remember: false);
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		_staged.TryGetValue(key, out Staged value3);
		if (value3 != null && (value3.Waiting != 0 || !value3.Read.IsCompleted))
		{
			Drop(value3);
			_staged.Remove(key);
			value3 = null;
		}
		ImportedModelFailure failure;
		ImportedMesh importedMesh;
		if (value3 != null)
		{
			if (!value3.Read.IsFaulted)
			{
				ImportedMesh? item = value3.Read.Result.Data;
				ImportedModelFailure item2 = value3.Read.Result.Failure;
				failure = item2;
				importedMesh = item;
			}
			else
			{
				ImportedModelFailure item2 = new ImportedModelFailure("imported-model-build-failed", value3.Read.Exception.GetBaseException().Message);
				failure = item2;
				importedMesh = null;
			}
		}
		else
		{
			importedMesh = descriptor.ReadFiles(mesh, textures, out failure);
		}
		if (importedMesh == null)
		{
			if (value3 != null)
			{
				Drop(value3);
				_staged.Remove(key);
			}
			return Refuse(descriptor, failure, remember: true);
		}
		if (Shaders.Find("Cell/Player/CustomGearShader") == null)
		{
			return Refuse(descriptor, new ImportedModelFailure("imported-model-shader-unavailable", "the game's gear shader is not loaded yet; models show once a level has been built"), remember: false);
		}
		_staged.Remove(key);
		List<UnityEngine.Object> list = value3?.Owned ?? new List<UnityEngine.Object>();
		try
		{
			if (value3 != null)
			{
				string thrown = value3.Thrown;
				if (thrown != null && thrown.Length > 0)
				{
					throw new InvalidOperationException(value3.Thrown);
				}
			}
			ImportedModel importedModel;
			if (value3 != null)
			{
				importedModel = Build(descriptor, importedMesh, textures, list, value3.Still, value3.Rest, value3.Facing, value3.Collision, out failure);
			}
			else
			{
				bool flag = importedMesh.BoneIndices != null;
				Matrix4x4[] rest;
				Mesh mesh2 = StillMesh(descriptor, importedMesh, flag ? Weights(importedMesh) : null, flag ? OutlineNormals.Smooth(importedMesh.Positions, importedMesh.Normals) : null, out rest);
				list.Add(mesh2);
				ImportedModelPart[] array = new ImportedModelPart[descriptor.Facing.Count];
				for (int i = 0; i < array.Length; i++)
				{
					list.Add((array[i] = FacingPart(descriptor, importedMesh, i)).Mesh);
				}
				Mesh[] array2 = new Mesh[importedMesh.Collision.Length];
				for (int j = 0; j < array2.Length; j++)
				{
					list.Add(array2[j] = CollisionMesh(descriptor, importedMesh, j));
				}
				importedModel = Build(descriptor, importedMesh, textures, list, mesh2, rest, array, array2, out failure);
			}
			if (importedModel == null)
			{
				foreach (UnityEngine.Object item3 in list)
				{
					if (item3 != null && !item3.WasCollected)
					{
						UnityEngine.Object.Destroy(item3);
					}
				}
				return Refuse(descriptor, failure, remember: true);
			}
			if (_keep)
			{
				foreach (UnityEngine.Object item4 in list)
				{
					Assets.Keep(item4);
				}
			}
			_models.Add(key, importedModel);
			ResidentBytes += descriptor.EstimatedBytes;
			if (value3 != null)
			{
				LongestStepMs = Math.Max(LongestStepMs, stopwatch.Elapsed.TotalMilliseconds);
			}
			return new ImportedModelResult(importedModel, default(ImportedModelFailure));
		}
		catch (Exception ex)
		{
			foreach (UnityEngine.Object item5 in list)
			{
				if (item5 != null && !item5.WasCollected)
				{
					UnityEngine.Object.Destroy(item5);
				}
			}
			return Refuse(descriptor, new ImportedModelFailure("imported-model-build-failed", ex.Message), remember: true);
		}
	}

	private static Mesh StillMesh(ImportedModelDescriptor d, ImportedMesh data, BoneWeight[]? weights, float[]? outline, out Matrix4x4[]? rest)
	{
		Mesh mesh = Part("Forge imported " + d.MeshSha256.Substring(0, 8), data, 0, d.StillVertices, d.Submeshes);
		if (outline != null)
		{
			int stillVertices = d.StillVertices;
			Il2CppStructArray<Vector4> tangents = mesh.tangents;
			float[] array = new float[stillVertices * 4];
			for (int i = 0; i < stillVertices; i++)
			{
				Vector4 vector = tangents[i];
				array[i * 4] = vector.x;
				array[i * 4 + 1] = vector.y;
				array[i * 4 + 2] = vector.z;
				array[i * 4 + 3] = vector.w;
			}
			float[] array2 = OutlineNormals.Encode((data.Normals.Length == stillVertices * 3) ? data.Normals : data.Normals[..(stillVertices * 3)], array, (outline.Length == stillVertices * 3) ? outline : outline[..(stillVertices * 3)]);
			Vector2[] array3 = new Vector2[stillVertices];
			for (int j = 0; j < stillVertices; j++)
			{
				array3[j] = new Vector2
				{
					x = array2[j * 2],
					y = array2[j * 2 + 1]
				};
			}
			mesh.uv2 = new Il2CppStructArray<Vector2>(array3);
		}
		rest = null;
		if (d.Bones != null)
		{
			rest = new Matrix4x4[d.Bones.Count];
			Matrix4x4[] array4 = new Matrix4x4[rest.Length];
			for (int k = 0; k < rest.Length; k++)
			{
				float[] rest2 = d.Bones[k].Rest;
				rest[k] = new Matrix4x4(new Vector4(rest2[0], rest2[1], rest2[2], rest2[3]), new Vector4(rest2[4], rest2[5], rest2[6], rest2[7]), new Vector4(rest2[8], rest2[9], rest2[10], rest2[11]), new Vector4(rest2[12], rest2[13], rest2[14], rest2[15]));
				array4[k] = rest[k].inverse;
			}
			mesh.boneWeights = new Il2CppStructArray<BoneWeight>(weights ?? Weights(data));
			mesh.bindposes = new Il2CppStructArray<Matrix4x4>(array4);
		}
		mesh.UploadMeshData(rest == null);
		return mesh;
	}

	private static ImportedModelPart FacingPart(ImportedModelDescriptor d, ImportedMesh data, int f)
	{
		ImportedFacingPart importedFacingPart = d.Facing[f];
		Mesh mesh = Part("Forge imported " + d.MeshSha256.Substring(0, 8) + " facing " + f, data, importedFacingPart.VertexStart, importedFacingPart.VertexCount, importedFacingPart.Submeshes);
		mesh.UploadMeshData(markNoLongerReadable: true);
		return new ImportedModelPart(mesh, new Vector3(importedFacingPart.Pivot[0], importedFacingPart.Pivot[1], importedFacingPart.Pivot[2]), Quaternion.AngleAxis(importedFacingPart.Yaw * 57.29578f, Vector3.up), importedFacingPart.Submeshes);
	}

	private static Mesh CollisionMesh(ImportedModelDescriptor d, ImportedMesh data, int i)
	{
		return StaticColliders.Mesh("Forge imported collision " + d.MeshSha256.Substring(0, 8) + "." + i, data.Collision[i].Positions, data.Collision[i].Indices);
	}

	private ImportedModel? Build(ImportedModelDescriptor d, ImportedMesh data, IReadOnlyList<byte[]> pngs, List<UnityEngine.Object> owned, Mesh mesh, Matrix4x4[]? rest, ImportedModelPart[] facing, Mesh[] collision, out ImportedModelFailure failure)
	{
		ImportedModelDescriptor d2 = d;
		IReadOnlyList<byte[]> pngs2 = pngs;
		failure = default(ImportedModelFailure);
		Material[] array = new Material[d2.Materials.Count];
		for (int i = 0; i < array.Length; i++)
		{
			ImportedMaterial importedMaterial = d2.Materials[i];
			if (importedMaterial.Glass)
			{
				Material material = LitMaterial.Glass("Forge imported " + importedMaterial.Name, new Color(importedMaterial.BaseColor[0], importedMaterial.BaseColor[1], importedMaterial.BaseColor[2], importedMaterial.BaseColor[3]));
				if (material == null)
				{
					failure = new ImportedModelFailure("imported-model-shader-unavailable", importedMaterial.Name + ": the game's glass shader is not loaded yet");
					return null;
				}
				owned.Add(material);
				array[i] = material;
				continue;
			}
			Texture texture;
			if (importedMaterial.Texture >= 0)
			{
				Texture2D texture2D = Decode(importedMaterial, importedMaterial.Texture, linear: false, out failure);
				if (texture2D == null)
				{
					return null;
				}
				texture = texture2D;
			}
			else
			{
				texture = Flat(importedMaterial.Name + " colour", linear: false, ImportedColour.LinearToSrgbByte(importedMaterial.BaseColor[0]), ImportedColour.LinearToSrgbByte(importedMaterial.BaseColor[1]), ImportedColour.LinearToSrgbByte(importedMaterial.BaseColor[2]), ImportedColour.UnitToByte(importedMaterial.BaseColor[3]));
				owned.Add(texture);
			}
			Texture texture2;
			if (importedMaterial.MetalTexture >= 0)
			{
				Texture2D texture2D2 = Decode(importedMaterial, importedMaterial.MetalTexture, linear: true, out failure);
				if (texture2D2 == null)
				{
					return null;
				}
				texture2 = texture2D2;
			}
			else
			{
				texture2 = Flat(importedMaterial.Name + " surface", linear: true, ImportedColour.UnitToByte(importedMaterial.Metallic), ImportedColour.UnitToByte(1f - importedMaterial.Roughness), byte.MaxValue, byte.MaxValue);
				owned.Add(texture2);
			}
			bool cutout = importedMaterial.Cutout || rest != null;
			string why;
			Material material2 = LitMaterial.Create("Forge imported " + importedMaterial.Name, texture, texture2, cutout, importedMaterial.Cutout ? importedMaterial.Cutoff : 0f, out why);
			if (material2 == null)
			{
				failure = new ImportedModelFailure(importedMaterial.Cutout ? "imported-model-cutout-unsupported" : "imported-model-shader-unavailable", importedMaterial.Name + ": " + why);
				return null;
			}
			owned.Add(material2);
			if (rest != null)
			{
				material2.SetFloat(OutlineNormalsFlag, 1f);
			}
			if (importedMaterial.NormalTexture >= 0)
			{
				Texture2D texture2D3 = Decode(importedMaterial, importedMaterial.NormalTexture, linear: true, out failure, normal: true);
				if (texture2D3 == null)
				{
					return null;
				}
				LitMaterial.SetRelief(material2, texture2D3);
			}
			if (importedMaterial.Emissive)
			{
				Texture2D texture2D4 = SolidTextures.White;
				if (importedMaterial.EmissiveTexture >= 0)
				{
					texture2D4 = Decode(importedMaterial, importedMaterial.EmissiveTexture, linear: false, out failure);
					if (texture2D4 == null)
					{
						return null;
					}
				}
				Glow.Write(material2, new Color(importedMaterial.EmissiveColor[0] * 0.01f, importedMaterial.EmissiveColor[1] * 0.01f, importedMaterial.EmissiveColor[2] * 0.01f, 1f), texture2D4);
			}
			array[i] = material2;
		}
		Material[] array2 = new Material[d2.Submeshes.Count];
		for (int j = 0; j < array2.Length; j++)
		{
			array2[j] = array[d2.Submeshes[j].Material];
		}
		foreach (ImportedModelPart importedModelPart in facing)
		{
			importedModelPart.Slots = new Material[importedModelPart.Submeshes.Count];
			for (int l = 0; l < importedModelPart.Slots.Length; l++)
			{
				importedModelPart.Slots[l] = array[importedModelPart.Submeshes[l].Material];
			}
		}
		return new ImportedModel(d2, mesh, array2, owned, rest, collision, facing);
		Texture2D? Decode(ImportedMaterial spec, int index, bool linear, out ImportedModelFailure fault, bool normal = false)
		{
			fault = default(ImportedModelFailure);
			ImportedTexture importedTexture = d2.Textures[index];
			if (_images.TryGet(importedTexture.Sha256, pngs2[index], importedTexture.Width, importedTexture.Height, out Texture2D texture3, out string code, out Exception error, linear, normal))
			{
				return texture3;
			}
			fault = new ImportedModelFailure("imported-model-texture-decode-failed", spec.Name + ": texture " + index + " (" + code + ((error == null) ? "" : (", " + error.Message)) + ")");
			return null;
		}
	}

	private static Mesh Part(string name, ImportedMesh data, int first, int count, IReadOnlyList<ImportedSubmesh> runs)
	{
		if (first == 0 && count * 3 == data.Positions.Length)
		{
			(int, int)[] array = new(int, int)[runs.Count];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = (runs[i].IndexStart, runs[i].IndexCount);
			}
			return MeshArrays.Build(name, data.Positions, data.Normals, data.Uvs, null, data.Indices, array);
		}
		float[] array2 = new float[count * 3];
		float[] array3 = new float[count * 3];
		float[] array4 = new float[count * 2];
		Array.Copy(data.Positions, first * 3, array2, 0, array2.Length);
		Array.Copy(data.Normals, first * 3, array3, 0, array3.Length);
		Array.Copy(data.Uvs, first * 2, array4, 0, array4.Length);
		int num = 0;
		foreach (ImportedSubmesh run in runs)
		{
			num += run.IndexCount;
		}
		int[] array5 = new int[num];
		(int, int)[] array6 = new(int, int)[runs.Count];
		int j = 0;
		int item = 0;
		for (; j < array6.Length; j++)
		{
			array6[j] = (item, runs[j].IndexCount);
			for (int k = 0; k < runs[j].IndexCount; k++)
			{
				array5[item++] = data.Indices[runs[j].IndexStart + k] - first;
			}
		}
		return MeshArrays.Build(name, array2, array3, array4, null, array5, array6);
	}

	private static BoneWeight[] Weights(ImportedMesh data)
	{
		int[] boneIndices = data.BoneIndices;
		float[] boneWeights = data.BoneWeights;
		BoneWeight[] array = new BoneWeight[boneIndices.Length / 4];
		Span<int> span = stackalloc int[4];
		for (int i = 0; i < array.Length; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				span[j] = j;
			}
			for (int k = 1; k < 4; k++)
			{
				int num = k;
				while (num > 0 && boneWeights[i * 4 + span[num]] > boneWeights[i * 4 + span[num - 1]])
				{
					ref int reference = ref span[num];
					ref int reference2 = ref span[num - 1];
					int num2 = span[num - 1];
					int num3 = span[num];
					reference = num2;
					reference2 = num3;
					num--;
				}
			}
			array[i] = new BoneWeight
			{
				boneIndex0 = boneIndices[i * 4 + span[0]],
				weight0 = boneWeights[i * 4 + span[0]],
				boneIndex1 = boneIndices[i * 4 + span[1]],
				weight1 = boneWeights[i * 4 + span[1]],
				boneIndex2 = boneIndices[i * 4 + span[2]],
				weight2 = boneWeights[i * 4 + span[2]],
				boneIndex3 = boneIndices[i * 4 + span[3]],
				weight3 = boneWeights[i * 4 + span[3]]
			};
		}
		return array;
	}

	private static Texture2D Flat(string name, bool linear, byte r, byte g, byte b, byte a)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear)
		{
			name = "Forge imported " + name
		};
		Color32 color = new Color32(r, g, b, a);
		texture2D.SetPixels32(new Il2CppStructArray<Color32>(new Color32[4] { color, color, color, color }));
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private ImportedModelResult Refuse(ImportedModelDescriptor descriptor, ImportedModelFailure failure, bool remember)
	{
		if (remember)
		{
			_failures[descriptor.Key] = failure;
		}
		Plugin.Logger.ErrorOnce("visual-imported-model-not-built", "ForgeVisual imported model " + descriptor.MeshSha256.Substring(0, 8) + " was not built, " + failure.ToString() + ".");
		return new ImportedModelResult(null, failure);
	}

	public void Dispose()
	{
		foreach (Staged value in _staged.Values)
		{
			Drop(value);
		}
		_staged.Clear();
		foreach (ImportedModel value2 in _models.Values)
		{
			value2.DestroySpawned();
			foreach (UnityEngine.Object item in value2.Owned)
			{
				if (item != null && !item.WasCollected)
				{
					UnityEngine.Object.Destroy(item);
				}
			}
		}
		_models.Clear();
		_failures.Clear();
		ResidentBytes = 0L;
		_images.Dispose();
	}
}
