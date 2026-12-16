using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal sealed class ImportedMesh
{
	public const int HeaderBytes = 16;

	public const uint Magic = 1213418822u;

	private const float MinNormalSquared = 0.25f;

	public int[]? BoneIndices { get; }

	public float[]? BoneWeights { get; }

	public float[] Positions { get; }

	public float[] Normals { get; }

	public float[] Uvs { get; }

	public int[] Indices { get; }

	public (float[] Positions, int[] Indices)[] Collision { get; }

	private ImportedMesh(float[] positions, float[] normals, float[] uvs, int[] indices, int[]? boneIndices, float[]? boneWeights, (float[] Positions, int[] Indices)[] collision)
	{
		Collision = collision;
		Positions = positions;
		Normals = normals;
		Uvs = uvs;
		Indices = indices;
		BoneIndices = boneIndices;
		BoneWeights = boneWeights;
	}

	public static long Bytes(long vertices, long indices, bool skinned, IReadOnlyList<ImportedCollisionShape>? collision = null)
	{
		long num = 16 + vertices * 32 + indices * 4 + (skinned ? (vertices * 24) : 0);
		if (collision != null)
		{
			foreach (ImportedCollisionShape item in collision)
			{
				num += (long)item.Vertices * 12L + (long)item.Indices * 4L;
			}
		}
		return num;
	}

	public static ImportedMesh? Read(byte[] bytes, ImportedModelDescriptor descriptor, out ImportedModelFailure failure)
	{
		failure = default(ImportedModelFailure);
		int vertices = descriptor.Vertices;
		int indices = descriptor.Indices;
		int num = descriptor.Bones?.Count ?? 0;
		uint num2 = ((num == 0) ? 1u : 2u);
		long num3 = Bytes(vertices, indices, num != 0, descriptor.Collision);
		if (bytes.Length != num3)
		{
			failure = Bad("the mesh is " + bytes.Length + " bytes, the descriptor's " + vertices + " vertices and " + indices + " indices make " + num3);
			return null;
		}
		if (BitConverter.ToUInt32(bytes, 0) != 1213418822 || BitConverter.ToUInt32(bytes, 4) != num2)
		{
			failure = Bad("the mesh is not a format-" + num2 + " Forge mesh");
			return null;
		}
		if (BitConverter.ToUInt32(bytes, 8) != (uint)vertices || BitConverter.ToUInt32(bytes, 12) != (uint)indices)
		{
			failure = Bad("the mesh header disagrees with the descriptor's counts");
			return null;
		}
		float[] array = new float[vertices * 3];
		float[] array2 = new float[vertices * 3];
		float[] array3 = new float[vertices * 2];
		int num4 = 16;
		for (int i = 0; i < vertices; i++)
		{
			int num5 = 0;
			while (num5 < 3)
			{
				array[i * 3 + num5] = BitConverter.ToSingle(bytes, num4);
				num5++;
				num4 += 4;
			}
			int num6 = 0;
			while (num6 < 3)
			{
				array2[i * 3 + num6] = BitConverter.ToSingle(bytes, num4);
				num6++;
				num4 += 4;
			}
			int num7 = 0;
			while (num7 < 2)
			{
				array3[i * 2 + num7] = BitConverter.ToSingle(bytes, num4);
				num7++;
				num4 += 4;
			}
			if (!float.IsFinite(array[i * 3]) || !float.IsFinite(array[i * 3 + 1]) || !float.IsFinite(array[i * 3 + 2]) || !float.IsFinite(array2[i * 3]) || !float.IsFinite(array2[i * 3 + 1]) || !float.IsFinite(array2[i * 3 + 2]) || !float.IsFinite(array3[i * 2]) || !float.IsFinite(array3[i * 2 + 1]))
			{
				failure = Bad("vertex " + i + " holds a number that is not finite");
				return null;
			}
			if (array2[i * 3] * array2[i * 3] + array2[i * 3 + 1] * array2[i * 3 + 1] + array2[i * 3 + 2] * array2[i * 3 + 2] < 0.25f)
			{
				failure = Bad("vertex " + i + " has no usable normal");
				return null;
			}
		}
		int[] array4 = new int[indices];
		int num8 = 0;
		while (num8 < indices)
		{
			uint num9 = BitConverter.ToUInt32(bytes, num4);
			if (num9 >= (uint)vertices)
			{
				failure = Bad("index " + num8 + " is " + num9 + ", past the " + vertices + " vertices");
				return null;
			}
			array4[num8] = (int)num9;
			num8++;
			num4 += 4;
		}
		if (!Within(array4, descriptor.Submeshes, 0, descriptor.StillVertices, out failure))
		{
			return null;
		}
		foreach (ImportedFacingPart item in descriptor.Facing)
		{
			if (!Within(array4, item.Submeshes, item.VertexStart, item.VertexStart + item.VertexCount, out failure))
			{
				return null;
			}
		}
		if (num == 0)
		{
			(float[], int[])[] array5 = ReadCollision(bytes, num4, descriptor, out failure);
			if (array5 == null)
			{
				return null;
			}
			return new ImportedMesh(array, array2, array3, array4, null, null, array5);
		}
		int[] array6 = new int[vertices * 4];
		float[] array7 = new float[vertices * 4];
		for (int j = 0; j < vertices; j++)
		{
			int num10 = 0;
			while (num10 < 4)
			{
				if ((array6[j * 4 + num10] = BitConverter.ToUInt16(bytes, num4)) >= num)
				{
					failure = Bad("vertex " + j + " names bone " + array6[j * 4 + num10] + ", past the " + num + " bones");
					return null;
				}
				num10++;
				num4 += 2;
			}
			float num11 = 0f;
			int num12 = 0;
			while (num12 < 4)
			{
				float num13 = (array7[j * 4 + num12] = BitConverter.ToSingle(bytes, num4));
				if (!float.IsFinite(num13) || num13 < 0f)
				{
					failure = Bad("vertex " + j + " has a bad bone weight");
					return null;
				}
				num11 += num13;
				num12++;
				num4 += 4;
			}
			if (Math.Abs(num11 - 1f) > 0.01f)
			{
				failure = Bad("vertex " + j + " has bone weights that sum to " + num11);
				return null;
			}
		}
		return new ImportedMesh(array, array2, array3, array4, array6, array7, Array.Empty<(float[], int[])>());
	}

	private static bool Within(int[] triangles, IReadOnlyList<ImportedSubmesh> runs, int first, int end, out ImportedModelFailure failure)
	{
		failure = default(ImportedModelFailure);
		foreach (ImportedSubmesh run in runs)
		{
			for (int i = run.IndexStart; i < run.IndexStart + run.IndexCount; i++)
			{
				if (triangles[i] < first || triangles[i] >= end)
				{
					failure = Bad("index " + i + " is " + triangles[i] + ", outside its part's vertices " + first + ".." + end);
					return false;
				}
			}
		}
		return true;
	}

	private static (float[] Positions, int[] Indices)[]? ReadCollision(byte[] bytes, int at, ImportedModelDescriptor descriptor, out ImportedModelFailure failure)
	{
		failure = default(ImportedModelFailure);
		(float[], int[])[] array = new(float[], int[])[descriptor.Collision.Count];
		for (int i = 0; i < array.Length; i++)
		{
			ImportedCollisionShape importedCollisionShape = descriptor.Collision[i];
			float[] array2 = new float[importedCollisionShape.Vertices * 3];
			int num = 0;
			while (num < array2.Length)
			{
				if (!float.IsFinite(array2[num] = BitConverter.ToSingle(bytes, at)))
				{
					failure = Bad("collision shape " + i + " holds a number that is not finite");
					return null;
				}
				num++;
				at += 4;
			}
			int[] array3 = new int[importedCollisionShape.Indices];
			int num2 = 0;
			while (num2 < array3.Length)
			{
				uint num3 = BitConverter.ToUInt32(bytes, at);
				if (num3 >= (uint)importedCollisionShape.Vertices)
				{
					failure = Bad("collision shape " + i + " index " + num2 + " is past its " + importedCollisionShape.Vertices + " points");
					return null;
				}
				array3[num2] = (int)num3;
				num2++;
				at += 4;
			}
			array[i] = (array2, array3);
		}
		return array;
	}

	private static ImportedModelFailure Bad(string detail)
	{
		return new ImportedModelFailure("imported-model-mesh-invalid", detail);
	}
}
