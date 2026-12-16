using System;

namespace ForgeAudio;

internal readonly struct Result<T>
{
	private readonly T _value;

	private readonly AudioFailure _error;

	public bool Success { get; }

	public AudioFailure Error
	{
		get
		{
			if (Success || _error.Code != 0)
			{
				return _error;
			}
			return new AudioFailure(AudioError.NotReady, "Uninitialized result.");
		}
	}

	public T Value
	{
		get
		{
			if (!Success)
			{
				throw new InvalidOperationException(Error.ToString());
			}
			return _value;
		}
	}

	private Result(T value)
	{
		_value = value;
		Success = true;
		_error = default(AudioFailure);
	}

	private Result(AudioFailure error)
	{
		_value = default(T);
		Success = false;
		_error = error;
	}

	internal static Result<T> Ok(T value)
	{
		return new Result<T>(value);
	}

	internal static Result<T> Fail(AudioError code, string detail)
	{
		return new Result<T>(new AudioFailure(code, detail));
	}

	internal static Result<T> Fail(AudioFailure failure)
	{
		return new Result<T>(failure);
	}
}
