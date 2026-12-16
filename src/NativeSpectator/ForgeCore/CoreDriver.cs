using System;
using ForgeAudio;
using ForgeUI;
using ForgeVisual;
using UnityEngine;

namespace ForgeCore;

internal sealed class CoreDriver : MonoBehaviour
{
	public CoreDriver(IntPtr pointer)
		: base(pointer)
	{
	}

	private void Update()
	{
		Frame.Stamp();
		StartPlayingCatchUp.Update();
		try
		{
			Net.Node.Tick(Frame.UnscaledTime);
			SoloDrop.Tick();
			Enemies.TickZones(Frame.GameTime);
			LandingWork.Tick();
		}
		catch (Exception error)
		{
			Failed("core", error);
		}
		try
		{
			UIKitFrame.Update();
		}
		catch (Exception error2)
		{
			Failed("ui", error2);
		}
		try
		{
			AudioDriver.Update();
		}
		catch (Exception error3)
		{
			Failed("audio", error3);
		}
		try
		{
			VisualFrame.Update();
		}
		catch (Exception error4)
		{
			Failed("visual", error4);
		}
		Frame.Updates.Run();
	}

	private void LateUpdate()
	{
		try
		{
			UIKitFrame.LateUpdate();
		}
		catch (Exception error)
		{
			Failed("ui late", error);
		}
		try
		{
			VisualFrame.LateUpdate();
		}
		catch (Exception error2)
		{
			Failed("visual late", error2);
		}
		Frame.LateUpdates.Run();
	}

	private void FixedUpdate()
	{
		Frame.FixedUpdates.Run();
	}

	private void OnDestroy()
	{
		try
		{
			AudioDriver.Shutdown();
		}
		catch (Exception error)
		{
			Failed("audio quit", error);
		}
		Frame.Quits.Run();
		try
		{
			Store.Flush();
		}
		catch (Exception error2)
		{
			Failed("store flush", error2);
		}
	}

	private static void Failed(string part, Exception error)
	{
		Plugin.Logger.ErrorOnce("core-frame-update-failed", "ForgeCore frame update (" + part + ") failed: " + error);
	}
}
