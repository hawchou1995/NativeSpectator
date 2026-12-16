using System;
using System.Collections.Generic;
using Enemies;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public static class Outlines
{
	private static readonly Dictionary<string, EnemyOutline> Registered = new Dictionary<string, EnemyOutline>(StringComparer.Ordinal);

	public static bool Enabled => Plugin.Outlines.Value;

	internal static bool Any => Registered.Count > 0;

	public static OutlineHandle? Add(string modId, GameObject target, OutlineColor color, int priority = 0, float seconds = 0f, bool xRay = false)
	{
		if (NativeObjects.Gone(target))
		{
			Plugin.Logger.ErrorOnce("visual-outline-not-added-target-object-missing", modId + ": outline not added: the target object is missing.");
			return null;
		}
		string text = OutlineRules.Problem(color, seconds);
		if (text != null)
		{
			Plugin.Logger.ErrorOnce("visual-outline-not-added", modId + ": outline not added to " + target.name + ": " + text + ".");
			return null;
		}
		return OutlineDraw.Claim(target, color, priority, seconds, xRay);
	}

	public static OutlineHandle? Add(string modId, EnemyAgent enemy, OutlineColor color, int priority = 0, float seconds = 0f, bool xRay = false)
	{
		if (NativeObjects.Gone(enemy))
		{
			Plugin.Logger.ErrorOnce("visual-outline-not-added-enemy-missing", modId + ": outline not added: the enemy is missing.");
			return null;
		}
		return Add(modId, enemy.gameObject, color, priority, seconds, xRay);
	}

	public static EnemyOutline? AddEnemyOutline(string modId, string name, EnemyOutlineStyle? style = null)
	{
		string text = modId + "/" + name;
		if (string.IsNullOrWhiteSpace(modId) || string.IsNullOrWhiteSpace(name))
		{
			Plugin.Logger.ErrorOnce("visual-enemy-outline-not-added-give-your", "Enemy outline '" + text + "' not added: give your plugin ID and a name.");
			return null;
		}
		if (style == null)
		{
			style = new EnemyOutlineStyle();
		}
		string text2 = style.Problem();
		if (text2 != null)
		{
			Plugin.Logger.ErrorOnce("visual-enemy-outline-not-added", text + ": enemy outline not added: " + text2 + ".");
			return null;
		}
		if (Registered.ContainsKey(text))
		{
			Plugin.Logger.ErrorOnce("visual-enemy-outline-not-added-name-already", text + ": enemy outline not added: the name is already taken.");
			return null;
		}
		EnemyOutline enemyOutline = new EnemyOutline(text, style);
		Registered.Add(text, enemyOutline);
		OutlineDraw.Used();
		return enemyOutline;
	}

	internal static void Forget(EnemyOutline outline)
	{
		if (Registered.TryGetValue(outline.Id, out EnemyOutline value) && value == outline)
		{
			Registered.Remove(outline.Id);
		}
	}
}
