using System;
using System.Collections.Generic;
using System.IO;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class IconPack
{
	private readonly UIKitMod _owner;

	public string Name { get; }

	internal IconPack(UIKitMod owner, string name)
	{
		_owner = owner;
		Name = name;
	}

	public bool Register(string name, string pngPath)
	{
		if (string.IsNullOrEmpty(pngPath))
		{
			throw new ArgumentException("An icon needs a file path.", "pngPath");
		}
		return UIKitIcons.Book.Register(_owner.Id, Name, name, pngPath);
	}

	public void RegisterFolder(string folder, params string[] names)
	{
		if (string.IsNullOrEmpty(folder))
		{
			throw new ArgumentException("An icon folder needs a path.", "folder");
		}
		List<string> list = new List<string>();
		if (Directory.Exists(folder))
		{
			string[] files = Directory.GetFiles(folder, "*.png");
			foreach (string path in files)
			{
				list.Add(Path.GetFileName(path));
			}
		}
		bool wantDouble = IconFolder.UseDouble(Frame.ScreenHeight);
		List<string> list2 = new List<string>();
		foreach (string item in IconFolder.Names(list, names ?? Array.Empty<string>()))
		{
			string text = IconFolder.Pick(list, item, wantDouble);
			if (text == null)
			{
				list2.Add(item);
			}
			else if (!Register(item, Path.Combine(folder, text)))
			{
				list2.Add(item);
			}
		}
		if (list2.Count > 0)
		{
			Plugin.Error("ui-icon-folder-pack-not-registered", "Icon folder " + folder + " (pack " + Name + "): not registered " + string.Join(", ", list2) + ".");
		}
	}

	public Sprite? Icon(string name)
	{
		return UIKit.Icon(IconNames.Join(Name, name ?? ""));
	}
}
