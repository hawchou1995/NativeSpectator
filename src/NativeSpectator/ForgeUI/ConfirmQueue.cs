using System;
using System.Collections.Generic;

namespace ForgeUI;

internal sealed class ConfirmQueue<T>
{
	private readonly struct Entry
	{
		internal readonly int Ticket;

		internal readonly string Owner;

		internal readonly T Question;

		internal Entry(int ticket, string owner, T question)
		{
			Ticket = ticket;
			Owner = owner;
			Question = question;
		}
	}

	public const int Pending = 4;

	private readonly Action<T, ConfirmAnswer> _answered;

	private readonly List<Entry> _entries = new List<Entry>(5);

	private int _nextTicket;

	public bool Showing => _entries.Count > 0;

	public T Current
	{
		get
		{
			if (_entries.Count <= 0)
			{
				throw new InvalidOperationException("no question is showing");
			}
			return _entries[0].Question;
		}
	}

	public int Count => _entries.Count;

	public int Version { get; private set; }

	public ConfirmQueue(Action<T, ConfirmAnswer> answered)
	{
		_answered = answered ?? throw new ArgumentNullException("answered");
	}

	public int Ask(string owner, T question)
	{
		if (_entries.Count > 4)
		{
			_answered(question, ConfirmAnswer.Dismissed);
			return 0;
		}
		_nextTicket = ((_nextTicket == int.MaxValue) ? 1 : (_nextTicket + 1));
		_entries.Add(new Entry(_nextTicket, owner, question));
		if (_entries.Count == 1)
		{
			Version++;
		}
		return _nextTicket;
	}

	public bool Answer(ConfirmAnswer answer)
	{
		if (_entries.Count == 0)
		{
			return false;
		}
		End(0, answer);
		return true;
	}

	public bool Withdraw(int ticket)
	{
		for (int i = 0; i < _entries.Count; i++)
		{
			if (_entries[i].Ticket == ticket)
			{
				End(i, ConfirmAnswer.Dismissed);
				return true;
			}
		}
		return false;
	}

	public void WithdrawOwner(string owner)
	{
		for (int num = _entries.Count - 1; num >= 0; num--)
		{
			if (string.Equals(_entries[num].Owner, owner, StringComparison.Ordinal))
			{
				End(num, ConfirmAnswer.Dismissed);
			}
		}
	}

	private void End(int index, ConfirmAnswer answer)
	{
		Entry entry = _entries[index];
		_entries.RemoveAt(index);
		if (index == 0)
		{
			Version++;
		}
		_answered(entry.Question, answer);
	}
}
