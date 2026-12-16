using System;
using System.Collections.Generic;
using System.Text.Json;
using ForgeCore;

namespace ForgeVisual;

public sealed class ImportedModelDescriptor
{
	private sealed class Document
	{
		public int format { get; set; }

		public MeshEntry? mesh { get; set; }

		public SubmeshEntry[]? submeshes { get; set; }

		public MaterialEntry[]? materials { get; set; }

		public TextureEntry[]? textures { get; set; }

		public SkinEntry? skin { get; set; }

		public CollisionEntry[]? collision { get; set; }

		public FacingEntry[]? facing { get; set; }
	}

	private sealed class CollisionEntry
	{
		public int vertices { get; set; }

		public int indices { get; set; }
	}

	private sealed class FacingEntry
	{
		public int vertexStart { get; set; }

		public int vertexCount { get; set; }

		public float[]? pivot { get; set; }

		public float yaw { get; set; }

		public SubmeshEntry[]? submeshes { get; set; }
	}

	private sealed class SkinEntry
	{
		public BoneEntry[]? bones { get; set; }
	}

	private sealed class BoneEntry
	{
		public string? name { get; set; }

		public int parent { get; set; }

		public float[]? rest { get; set; }
	}

	private sealed class MeshEntry
	{
		public string? sha256 { get; set; }

		public int vertices { get; set; }

		public int indices { get; set; }
	}

	private sealed class SubmeshEntry
	{
		public int start { get; set; }

		public int count { get; set; }

		public int material { get; set; }
	}

	private sealed class TextureEntry
	{
		public string? sha256 { get; set; }

		public int width { get; set; }

		public int height { get; set; }
	}

	private sealed class MaterialEntry
	{
		public string? name { get; set; }

		public float[]? baseColor { get; set; }

		public int texture { get; set; } = -1;

		public float metallic { get; set; }

		public float roughness { get; set; } = 1f;

		public string? alpha { get; set; }

		public float cutoff { get; set; } = 0.5f;

		public int normalTexture { get; set; } = -1;

		public int metalTexture { get; set; } = -1;

		public float[]? emissiveColor { get; set; }

		public int emissiveTexture { get; set; } = -1;

	}

	public const int Format = 1;

	public const int SkinnedFormat = 2;

	public const int MaxArray = 2147483591;

	public const int MaxTextureSide = 16384;

	public const int MaxBones = 65536;

	public string Key { get; }

	public string MeshSha256 { get; }

	public int Vertices { get; }

	public int Indices { get; }

	public int DrawnIndices { get; }

	public IReadOnlyList<ImportedSubmesh> Submeshes { get; }

	public IReadOnlyList<ImportedMaterial> Materials { get; }

	public IReadOnlyList<ImportedTexture> Textures { get; }

	public IReadOnlyList<ImportedBone>? Bones { get; }

	public IReadOnlyList<ImportedCollisionShape> Collision { get; }

	public IReadOnlyList<ImportedFacingPart> Facing { get; }

	public int StillVertices
	{
		get
		{
			if (Facing.Count != 0)
			{
				return Facing[0].VertexStart;
			}
			return Vertices;
		}
	}

	public long EstimatedBytes
	{
		get
		{
			long num = (long)Vertices * 48L + (long)DrawnIndices * 4L + ((Bones == null) ? 0 : ((long)Vertices * 40L));
			foreach (ImportedCollisionShape item in Collision)
			{
				num += (long)item.Vertices * 12L + (long)item.Indices * 4L;
			}
			foreach (ImportedTexture texture in Textures)
			{
				num += (long)texture.Width * (long)texture.Height * 16 / 3;
			}
			return num;
		}
	}

	private ImportedModelDescriptor(string key, string meshSha256, int vertices, int indices, ImportedSubmesh[] submeshes, ImportedMaterial[] materials, ImportedTexture[] textures, ImportedBone[]? bones, ImportedCollisionShape[] collision, ImportedFacingPart[] facing, int drawn)
	{
		Key = key;
		Collision = collision;
		Facing = facing;
		Bones = bones;
		MeshSha256 = meshSha256;
		Vertices = vertices;
		Indices = indices;
		Submeshes = submeshes;
		DrawnIndices = drawn;
		Materials = materials;
		Textures = textures;
	}

	public static ImportedModelDescriptor? Parse(string json, out ImportedModelFailure failure)
	{
		failure = default(ImportedModelFailure);
		Document d;
		string fault;
		ImportedMaterial[] materials;
		long drawn;
		ImportedSubmesh[]? Runs(SubmeshEntry[]? rows, string owner)
		{
			ImportedSubmesh[] array8 = new ImportedSubmesh[(rows != null) ? rows.Length : 0];
			if (array8.Length < 1)
			{
				fault = owner + " has no submesh";
				return null;
			}
			for (int n = 0; n < array8.Length; n++)
			{
				SubmeshEntry submeshEntry = rows[n];
				if (submeshEntry == null)
				{
					fault = owner + " submesh " + n + " is empty";
					return null;
				}
				if (submeshEntry.start < 0 || submeshEntry.count < 3 || submeshEntry.count % 3 != 0 || submeshEntry.start % 3 != 0 || (long)submeshEntry.start + (long)submeshEntry.count > d.mesh.indices)
				{
					fault = owner + " submesh " + n + " (" + submeshEntry.start + ", " + submeshEntry.count + ") is not whole triangles inside the " + d.mesh.indices + " indices";
					return null;
				}
				if (submeshEntry.material < 0 || submeshEntry.material >= materials.Length)
				{
					fault = owner + " submesh " + n + " names the unknown material " + submeshEntry.material;
					return null;
				}
				array8[n] = new ImportedSubmesh(submeshEntry.start, submeshEntry.count, submeshEntry.material);
				drawn += submeshEntry.count;
				if (drawn > 2147483591)
				{
					fault = "the submeshes draw " + drawn + " indices in all (up to " + 2147483591 + "); a range listed twice counts twice";
					return null;
				}
			}
			return array8;
		}

		try
		{
			d = JsonSerializer.Deserialize<Document>(json);
		}
		catch (JsonException ex)
		{
			failure = Refuse("the descriptor is not valid JSON: " + ex.Message);
			return null;
		}
		if (d == null)
		{
			failure = Refuse("the descriptor is empty");
			return null;
		}
		if (d.format != 1 && d.format != 2)
		{
			failure = Refuse("descriptor format " + d.format + " is not " + 1 + " or " + 2);
			return null;
		}
		if (d.skin != null != (d.format == 2))
		{
			failure = Refuse("a skeleton comes with format " + 2 + " and only with it");
			return null;
		}
		if (d.mesh == null || !IsHash(d.mesh.sha256))
		{
			failure = Refuse("the mesh has no SHA-256");
			return null;
		}
		if (d.mesh.vertices < 3)
		{
			failure = Refuse("the mesh has " + d.mesh.vertices + " vertices (3 or more)");
			return null;
		}
		if (d.mesh.indices < 3 || d.mesh.indices % 3 != 0)
		{
			failure = Refuse("the mesh has " + d.mesh.indices + " indices (a multiple of 3)");
			return null;
		}
		CollisionEntry[]? collision = d.collision;
		ImportedCollisionShape[] array = new ImportedCollisionShape[(collision != null) ? collision.Length : 0];
		if (d.collision != null && (array.Length < 1 || d.skin != null))
		{
			failure = Refuse("collision comes only with a still model and lists one shape or more");
			return null;
		}
		for (int i = 0; i < array.Length; i++)
		{
			CollisionEntry collisionEntry = d.collision[i];
			if (collisionEntry == null || collisionEntry.vertices < 3 || collisionEntry.indices < 3 || collisionEntry.indices % 3 != 0)
			{
				failure = Refuse("collision shape " + i + " is not 3 or more points and whole triangles");
				return null;
			}
			array[i] = new ImportedCollisionShape(collisionEntry.vertices, collisionEntry.indices);
		}
		if (ImportedMesh.Bytes(d.mesh.vertices, d.mesh.indices, d.skin != null, array) > 2147483591)
		{
			failure = Refuse("the mesh file of " + d.mesh.vertices + " vertices and " + d.mesh.indices + " indices passes " + 2147483591 + " bytes");
			return null;
		}
		TextureEntry[]? textures = d.textures;
		ImportedTexture[] array2 = new ImportedTexture[(textures != null) ? textures.Length : 0];
		for (int j = 0; j < array2.Length; j++)
		{
			TextureEntry textureEntry = d.textures[j];
			if (textureEntry == null || !IsHash(textureEntry.sha256))
			{
				failure = Refuse("texture " + j + " has no SHA-256");
				return null;
			}
			int width = textureEntry.width;
			bool flag = ((width < 1 || width > 16384) ? true : false);
			bool flag2 = flag;
			if (!flag2)
			{
				int height = textureEntry.height;
				bool flag3 = ((height < 1 || height > 16384) ? true : false);
				flag2 = flag3;
			}
			if (flag2)
			{
				failure = Refuse("texture " + j + " is " + textureEntry.width + "x" + textureEntry.height + " (1 to " + 16384 + " a side)");
				return null;
			}
			array2[j] = new ImportedTexture(textureEntry.sha256, textureEntry.width, textureEntry.height);
		}
		MaterialEntry[]? materials2 = d.materials;
		materials = new ImportedMaterial[(materials2 != null) ? materials2.Length : 0];
		if (materials.Length < 1)
		{
			failure = Refuse("the model lists no material");
			return null;
		}
		for (int k = 0; k < materials.Length; k++)
		{
			MaterialEntry materialEntry = d.materials[k];
			if (materialEntry == null)
			{
				failure = Refuse("material " + k + " is empty");
				return null;
			}
			string text = (string.IsNullOrEmpty(materialEntry.name) ? ("material " + k) : materialEntry.name);
			float[] baseColor = materialEntry.baseColor;
			if (baseColor == null || baseColor.Length != 4 || !Unit(baseColor))
			{
				failure = Refuse(text + ": baseColor must be four numbers from 0 to 1");
				return null;
			}
			if (materialEntry.texture < -1 || materialEntry.texture >= array2.Length)
			{
				failure = Refuse(text + ": texture " + materialEntry.texture + " is not listed");
				return null;
			}
			if (materialEntry.texture >= 0 && (baseColor[0] != 1f || baseColor[1] != 1f || baseColor[2] != 1f || baseColor[3] != 1f))
			{
				failure = Refuse(text + ": a texture carries the colour, so baseColor must be white");
				return null;
			}
			if (!Unit(materialEntry.metallic) || !Unit(materialEntry.roughness))
			{
				failure = Refuse(text + ": metallic and roughness must be from 0 to 1");
				return null;
			}
			bool flag4 = materialEntry.alpha == "mask";
			bool flag5 = materialEntry.alpha == "glass";
			bool flag2;
			switch (materialEntry.alpha)
			{
			case null:
			case "opaque":
			case "mask":
			case "glass":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			if (!flag2)
			{
				failure = Refuse(text + ": alpha '" + materialEntry.alpha + "' is not opaque, mask or glass");
				return null;
			}
			if (flag5 && (materialEntry.texture >= 0 || materialEntry.normalTexture >= 0 || materialEntry.metalTexture >= 0 || materialEntry.emissiveColor != null || materialEntry.emissiveTexture >= 0))
			{
				failure = Refuse(text + ": a glass pane is one flat tint, with no texture, map or emission");
				return null;
			}
			if (!Unit(materialEntry.cutoff))
			{
				failure = Refuse(text + ": cutoff must be from 0 to 1");
				return null;
			}
			if (flag4 && materialEntry.texture < 0)
			{
				failure = Refuse(text + ": a cut-out needs a texture to cut by");
				return null;
			}
			if (materialEntry.normalTexture < -1 || materialEntry.normalTexture >= array2.Length)
			{
				failure = Refuse(text + ": normal texture " + materialEntry.normalTexture + " is not listed");
				return null;
			}
			if (materialEntry.metalTexture < -1 || materialEntry.metalTexture >= array2.Length)
			{
				failure = Refuse(text + ": metal texture " + materialEntry.metalTexture + " is not listed");
				return null;
			}
			float[] array3 = materialEntry.emissiveColor ?? new float[3];
			if (array3.Length != 3 || !Array.TrueForAll(array3, (float v) => v >= 0f && float.IsFinite(v)))
			{
				failure = Refuse(text + ": emissiveColor must be three finite numbers of 0 or more");
				return null;
			}
			if (materialEntry.emissiveTexture < -1 || materialEntry.emissiveTexture >= array2.Length)
			{
				failure = Refuse(text + ": emissive texture " + materialEntry.emissiveTexture + " is not listed");
				return null;
			}
			if (materialEntry.emissiveTexture >= 0 && array3[0] <= 0f && array3[1] <= 0f && array3[2] <= 0f)
			{
				failure = Refuse(text + ": an emission map needs a non-zero emissiveColor");
				return null;
			}
			materials[k] = new ImportedMaterial(text, (float[])baseColor.Clone(), materialEntry.texture, materialEntry.metallic, materialEntry.roughness, flag4, materialEntry.cutoff, materialEntry.normalTexture, materialEntry.metalTexture, (float[])array3.Clone(), materialEntry.emissiveTexture, flag5);
		}
		drawn = 0L;
		fault = null;
		ImportedSubmesh[] array4 = Runs(d.submeshes, "the model");
		if (array4 == null)
		{
			failure = Refuse(fault);
			return null;
		}
		FacingEntry[]? facing = d.facing;
		ImportedFacingPart[] array5 = new ImportedFacingPart[(facing != null) ? facing.Length : 0];
		if (d.facing != null && (array5.Length < 1 || d.skin != null))
		{
			failure = Refuse("facing comes only with a still model and lists one part or more");
			return null;
		}
		int l = 0;
		int num = -1;
		for (; l < array5.Length; l++)
		{
			FacingEntry facingEntry = d.facing[l];
			if (facingEntry == null || facingEntry.vertexStart < 3 || facingEntry.vertexCount < 3 || (num >= 0 && facingEntry.vertexStart != num) || (long)facingEntry.vertexStart + (long)facingEntry.vertexCount > d.mesh.vertices)
			{
				failure = Refuse("facing part " + l + " is not the next run of 3 or more vertices after the still part");
				return null;
			}
			float[] pivot = facingEntry.pivot;
			if (pivot == null || pivot.Length != 3 || !Array.TrueForAll(pivot, float.IsFinite) || !float.IsFinite(facingEntry.yaw))
			{
				failure = Refuse("facing part " + l + " needs a finite pivot and yaw");
				return null;
			}
			ImportedSubmesh[] array6 = Runs(facingEntry.submeshes, "facing part " + l);
			if (array6 == null)
			{
				failure = Refuse(fault);
				return null;
			}
			num = facingEntry.vertexStart + facingEntry.vertexCount;
			array5[l] = new ImportedFacingPart(facingEntry.vertexStart, facingEntry.vertexCount, (float[])pivot.Clone(), facingEntry.yaw, array6);
			if (l == array5.Length - 1 && num != d.mesh.vertices)
			{
				failure = Refuse("the facing parts end at vertex " + num + ", not at the mesh's " + d.mesh.vertices);
				return null;
			}
		}
		ImportedBone[] array7 = null;
		if (d.skin != null)
		{
			BoneEntry[] bones = d.skin.bones;
			if (bones == null || bones.Length < 1 || bones.Length > 65536)
			{
				failure = Refuse("a skeleton needs 1 to " + 65536 + " bones");
				return null;
			}
			array7 = new ImportedBone[bones.Length];
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			for (int m = 0; m < bones.Length; m++)
			{
				BoneEntry boneEntry = bones[m];
				if (boneEntry == null || string.IsNullOrEmpty(boneEntry.name) || !hashSet.Add(boneEntry.name))
				{
					failure = Refuse("bone " + m + " has no name of its own");
					return null;
				}
				if (boneEntry.parent < -1 || boneEntry.parent >= m)
				{
					failure = Refuse(boneEntry.name + ": its parent " + boneEntry.parent + " is not an earlier bone");
					return null;
				}
				float[] rest = boneEntry.rest;
				if (rest == null || rest.Length != 16 || !Array.TrueForAll(rest, float.IsFinite))
				{
					failure = Refuse(boneEntry.name + ": rest must be sixteen finite numbers");
					return null;
				}
				array7[m] = new ImportedBone(boneEntry.name, boneEntry.parent, (float[])rest.Clone());
			}
		}
		return new ImportedModelDescriptor(JsonSerializer.Serialize(d), d.mesh.sha256, d.mesh.vertices, d.mesh.indices, array4, materials, array2, array7, array, array5, (int)drawn);
	}

	public bool CheckFiles(byte[] mesh, IReadOnlyList<byte[]> textures, out ImportedModelFailure failure)
	{
		return ReadFiles(mesh, textures, out failure) != null;
	}

	internal ImportedMesh? ReadFiles(byte[] mesh, IReadOnlyList<byte[]> textures, out ImportedModelFailure failure)
	{
		failure = default(ImportedModelFailure);
		if (textures.Count != Textures.Count)
		{
			failure = new ImportedModelFailure("imported-model-texture-count", "the descriptor lists " + Textures.Count + " textures, " + textures.Count + " came");
			return null;
		}
		for (int i = 0; i < textures.Count; i++)
		{
			string text = null;
			int width;
			int height;
			if (Dds.IsDds(textures[i]))
			{
				(bool, bool)? tuple = Reading(i);
				if (tuple.HasValue)
				{
					(bool, bool) valueOrDefault = tuple.GetValueOrDefault();
					string failure2;
					Dds dds = Dds.TryRead(textures[i], valueOrDefault.Item1, valueOrDefault.Item2, out failure2);
					if (dds == null)
					{
						text = failure2;
					}
					else if (dds.Width != Textures[i].Width || dds.Height != Textures[i].Height)
					{
						text = dds.Width + "x" + dds.Height + ", not " + Textures[i].Width + "x" + Textures[i].Height;
					}
				}
				else
				{
					text = "a DDS read two ways (colour and numbers): only a PNG is";
				}
			}
			else if (!Png.TrySize(textures[i], out width, out height) || width != Textures[i].Width || height != Textures[i].Height)
			{
				text = "not a " + Textures[i].Width + "x" + Textures[i].Height + " PNG or DDS";
			}
			if (text != null)
			{
				failure = new ImportedModelFailure("imported-model-texture-decode-failed", "texture " + i + ": " + text);
				return null;
			}
		}
		return ImportedMesh.Read(mesh, this, out failure);
	}

	public (bool Linear, bool Normal)? Reading(int index)
	{
		(bool Linear, bool Normal)? use = null;
		bool twoWays = false;
		foreach (ImportedMaterial material in Materials)
		{
			if (!material.Glass)
			{
				Read(material.Texture, linear: false, normal: false);
				Read(material.MetalTexture, linear: true, normal: false);
				Read(material.NormalTexture, linear: true, normal: true);
				if (material.Emissive)
				{
					Read(material.EmissiveTexture, linear: false, normal: false);
				}
			}
		}
		if (!twoWays)
		{
			return use ?? (false, false);
		}
		return null;
		void Read(int texture, bool linear, bool normal)
		{
			if (texture == index)
			{
				if (use.HasValue)
				{
					(bool, bool) valueOrDefault = use.GetValueOrDefault();
					(bool, bool) tuple = valueOrDefault;
					bool flag = linear;
					bool flag2 = normal;
					if (tuple.Item1 != flag || tuple.Item2 != flag2)
					{
						twoWays = true;
					}
				}
				use = (linear, normal);
			}
		}
	}

	public static bool IsMeshFile(byte[] head)
	{
		if (head.Length >= 4)
		{
			return BitConverter.ToUInt32(head, 0) == 1213418822;
		}
		return false;
	}

	private static ImportedModelFailure Refuse(string detail)
	{
		return new ImportedModelFailure("imported-model-descriptor-invalid", detail);
	}

	private static bool Unit(float value)
	{
		if (value >= 0f)
		{
			return value <= 1f;
		}
		return false;
	}

	private static bool Unit(float[] values)
	{
		for (int i = 0; i < values.Length; i++)
		{
			if (!Unit(values[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsHash(string? text)
	{
		if (text == null || text.Length != 64)
		{
			return false;
		}
		foreach (char c in text)
		{
			if ((c < '0' || c > '9') && (c < 'a' || c > 'f'))
			{
				return false;
			}
		}
		return true;
	}
}
