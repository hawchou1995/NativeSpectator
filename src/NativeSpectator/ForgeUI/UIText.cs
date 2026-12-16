using System;

namespace ForgeUI;

public sealed class UIText
{
	private readonly string? _plain;

	private readonly string? _key;

	private readonly object?[] _args;

	private UITexts? _cachedFor;

	private int _cachedVersion = -1;

	private string _cached = "";

	public static readonly UIText Empty = new UIText("", null, Array.Empty<object>());

	public bool IsKey => _key != null;

	private UIText(string? plain, string? key, object?[] args)
	{
		_plain = plain;
		_key = key;
		_args = args;
	}

	public static UIText Key(string key, params object?[] args)
	{
		if (string.IsNullOrEmpty(key))
		{
			throw new ArgumentException("A text key must not be empty.", "key");
		}
		return new UIText(null, key, args ?? Array.Empty<object>());
	}

	public static UIText Plain(string? text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			return new UIText(text, null, Array.Empty<object>());
		}
		return Empty;
	}

	public static implicit operator UIText(string? text)
	{
		return Plain(text);
	}

	public override string ToString()
	{
		return _key ?? _plain;
	}

	internal string In(UITexts? texts)
	{
		if (_plain != null)
		{
			return _plain;
		}
		if (texts == null)
		{
			return _key;
		}
		if (texts == _cachedFor && _cachedVersion == UITexts.Version)
		{
			return _cached;
		}
		_cached = ((_args.Length == 0) ? texts.Text(_key) : texts.Text(_key, _args));
		_cachedFor = texts;
		_cachedVersion = UITexts.Version;
		return _cached;
	}
}
