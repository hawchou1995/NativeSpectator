using System;
using System.Collections.Generic;

namespace ForgeUI;

internal sealed class BannerQueue
{
	internal sealed class Request
	{
		public object Owner { get; }

		public string OwnerId { get; }

		public int Priority { get; }

		public string Text { get; }

		public NoticeTone Tone { get; }

		public float Seconds { get; }

		public string Sub { get; }

		public float Asked { get; }

		public long Order { get; }

		internal Request(object owner, string ownerId, int priority, string text, NoticeTone tone, float seconds, string sub, float asked, long order)
		{
			Owner = owner;
			OwnerId = ownerId;
			Priority = priority;
			Text = text;
			Tone = tone;
			Seconds = seconds;
			Sub = sub;
			Asked = asked;
			Order = order;
		}
	}

	public const int Capacity = 4;

	public const float MaxWait = 6f;

	public const float FadeSeconds = 0.5f;

	private readonly List<Request> _waiting = new List<Request>();

	private long _order;

	public Request? Current { get; private set; }

	public float Started { get; private set; }

	public int Version { get; private set; }

	public int Waiting => _waiting.Count;

	public Request? Displaced { get; private set; }

	public BannerOutcome Show(object owner, string ownerId, int priority, string text, NoticeTone tone, float seconds, string sub, float now)
	{
		Displaced = null;
		Request request = new Request(owner, ownerId, priority, text ?? "", tone, Math.Max(0.3f, seconds), sub ?? "", now, ++_order);
		for (int num = _waiting.Count - 1; num >= 0; num--)
		{
			if (_waiting[num].Owner == owner)
			{
				_waiting.RemoveAt(num);
			}
		}
		if (Current == null || Current.Owner == owner)
		{
			Start(request, now);
			return BannerOutcome.Shown;
		}
		if (priority > Current.Priority)
		{
			Displaced = Current;
			Start(request, now);
			return BannerOutcome.Preempted;
		}
		if (_waiting.Count == 4)
		{
			int index = Weakest();
			if (Outranks(_waiting[index], request))
			{
				Displaced = request;
				return BannerOutcome.Dropped;
			}
			Displaced = _waiting[index];
			_waiting.RemoveAt(index);
		}
		_waiting.Add(request);
		return BannerOutcome.Queued;
	}

	public void Hide(object owner, float now)
	{
		for (int num = _waiting.Count - 1; num >= 0; num--)
		{
			if (_waiting[num].Owner == owner)
			{
				_waiting.RemoveAt(num);
			}
		}
		if (Current != null && Current.Owner == owner)
		{
			Next(now);
		}
	}

	public void Tick(float now, List<Request>? expired = null)
	{
		for (int num = _waiting.Count - 1; num >= 0; num--)
		{
			if (!(now - _waiting[num].Asked <= 6f))
			{
				expired?.Add(_waiting[num]);
				_waiting.RemoveAt(num);
			}
		}
		if (Current != null && now - Started >= Current.Seconds + 0.5f)
		{
			Next(now);
		}
	}

	private void Next(float now)
	{
		Current = null;
		Version++;
		if (_waiting.Count == 0)
		{
			return;
		}
		int index = 0;
		for (int i = 1; i < _waiting.Count; i++)
		{
			if (Outranks(_waiting[i], _waiting[index]))
			{
				index = i;
			}
		}
		Request request = _waiting[index];
		_waiting.RemoveAt(index);
		Start(request, now);
	}

	private void Start(Request request, float now)
	{
		Current = request;
		Started = now;
		Version++;
	}

	private int Weakest()
	{
		int num = 0;
		for (int i = 1; i < _waiting.Count; i++)
		{
			if (Outranks(_waiting[num], _waiting[i]))
			{
				num = i;
			}
		}
		return num;
	}

	private static bool Outranks(Request a, Request b)
	{
		if (a.Priority == b.Priority)
		{
			return a.Order < b.Order;
		}
		return a.Priority > b.Priority;
	}
}
