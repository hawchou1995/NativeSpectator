using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

internal static class ShaderWarm
{
	private const int Layer = 31;

	internal static void Queue()
	{
		LandingWork.Add("HawChow.NativeSpectator.Core", "decal-marks", Decals.Prepare);
		LandingWork.Add("HawChow.NativeSpectator.Core", "forge-effects", EffectBundle.Load);
		LandingWork.Add("HawChow.NativeSpectator.Core", "shaders", Draw);
	}

	private static void Draw()
	{
		RenderTexture renderTexture = null;
		Material additive = null;
		Material alpha = null;
		Material procedural = null;
		Material proceduralHeld = null;
		try
		{
			Material marker = Shaders.Marker();
			additive = Shaders.Make(SolidTextures.White, FxBlend.Additive, "ForgeVisual warm additive");
			alpha = Shaders.Make(SolidTextures.White, FxBlend.Alpha, "ForgeVisual warm alpha");
			procedural = Procedural.CreateMaterial(FxBlend.Additive, firstPerson: false, "ForgeVisual warm procedural");
			proceduralHeld = Procedural.CreateMaterial(FxBlend.Additive, firstPerson: true, "ForgeVisual warm procedural (first person)");
			if (marker == null || additive == null || alpha == null || procedural == null || proceduralHeld == null)
			{
				return;
			}
			renderTexture = RenderTexture.GetTemporary(16, 16, 16);
			Mesh quad = Shaders.Quad();
			OffscreenCamera.Render(renderTexture, delegate(Camera camera)
			{
				camera.orthographic = true;
				camera.orthographicSize = 1f;
				camera.nearClipPlane = 0.1f;
				camera.farClipPlane = 10f;
				camera.cullingMask = int.MinValue;
				Vector3 vector = new Vector3(0f, -10000f, 0f);
				camera.transform.SetPositionAndRotation(vector, Quaternion.identity);
				Matrix4x4 matrix = Matrix4x4.TRS(vector + new Vector3(0f, 0f, 2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
				Material[] array = new Material[5] { marker, additive, alpha, procedural, proceduralHeld };
				foreach (Material material in array)
				{
					Graphics.DrawMesh(quad, matrix, material, 31, camera);
				}
			});
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("visual-shaders-could-not-be-drawn-ahead", "ForgeVisual shaders could not be drawn ahead of use (their first real draw pays for it): " + ex);
		}
		finally
		{
			if (renderTexture != null)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
			if (additive != null)
			{
				UnityEngine.Object.Destroy(additive);
			}
			if (alpha != null)
			{
				UnityEngine.Object.Destroy(alpha);
			}
			if (procedural != null)
			{
				UnityEngine.Object.Destroy(procedural);
			}
			if (proceduralHeld != null)
			{
				UnityEngine.Object.Destroy(proceduralHeld);
			}
		}
	}
}
