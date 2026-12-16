using System;

namespace ForgeVisual;

internal static class VisualFrame
{
	internal static void Update()
	{
		try
		{
			GunMount.TickAll();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-gun-model-update-failed", "ForgeVisual gun model update failed: " + ex);
		}
		try
		{
			Scene.Tick();
		}
		catch (Exception ex2)
		{
			Plugin.Logger.ErrorOnce("visual-frame-update-failed", "ForgeVisual frame update failed: " + ex2);
		}
	}

	internal static void LateUpdate()
	{
		try
		{
			PoseCopy.WakeAll();
		}
		catch (Exception error)
		{
			Scene.StepFailed("pose copies by sight", error);
		}
		try
		{
			JointPlayer.TickAll();
		}
		catch (Exception error2)
		{
			Scene.StepFailed("joint clips", error2);
		}
		try
		{
			PoseCopy.TickAll();
		}
		catch (Exception error3)
		{
			Scene.StepFailed("pose copies", error3);
		}
		try
		{
			Chains.TickAll();
		}
		catch (Exception error4)
		{
			Scene.StepFailed("chain physics", error4);
		}
		try
		{
			FirstPersonArms.TickAll();
		}
		catch (Exception error5)
		{
			Scene.StepFailed("first-person arms", error5);
		}
		try
		{
			FirstPersonWear.TickAll();
		}
		catch (Exception error6)
		{
			Scene.StepFailed("first-person wear", error6);
		}
		CameraFacing.NewFrame();
		try
		{
			OutlineDraw.Tick();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-outline-update-failed", "ForgeVisual outline update failed: " + ex);
		}
	}
}
