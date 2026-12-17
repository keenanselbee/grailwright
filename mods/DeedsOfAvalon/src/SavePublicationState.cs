using System;
using System.Collections.Generic;

namespace DeedsOfAvalon
{
    internal sealed class SavePublicationState
    {
        internal sealed class Ticket
        {
            internal readonly string SlotId;
            internal readonly Action Publish;
            internal bool Failed;
            internal bool Completed;

            internal Ticket(string slotId, Action publish)
            {
                SlotId = slotId;
                Publish = publish;
            }
        }

        private readonly object _gate = new object();
        private readonly Dictionary<string, Ticket> _active = new Dictionary<string, Ticket>();
        private readonly Queue<Action> _completed = new Queue<Action>();

        internal Ticket Begin(string slotId, Action publish)
        {
            lock (_gate)
            {
                Ticket previous;
                if (_active.TryGetValue(slotId, out previous))
                {
                    previous.Failed = true;
                }
                Ticket ticket = new Ticket(slotId, publish);
                _active[slotId] = ticket;
                return ticket;
            }
        }

        internal void Fail(string slotId)
        {
            lock (_gate)
            {
                Ticket ticket;
                if (slotId != null && _active.TryGetValue(slotId, out ticket))
                {
                    ticket.Failed = true;
                }
            }
        }

        internal void Complete(Ticket ticket, bool succeeded)
        {
            if (ticket == null) return;
            lock (_gate)
            {
                Ticket active;
                if (ticket.Completed) return;
                ticket.Completed = true;
                if (_active.TryGetValue(ticket.SlotId, out active) && ReferenceEquals(active, ticket))
                {
                    _active.Remove(ticket.SlotId);
                    if (succeeded && !ticket.Failed)
                    {
                        _completed.Enqueue(ticket.Publish);
                    }
                }
            }
        }

        // Only the plugin's Update drains callbacks. Save completion may occur
        // on another thread, but Unity serialization/UI publication never does.
        internal void Drain()
        {
            while (true)
            {
                Action publish;
                lock (_gate)
                {
                    if (_completed.Count == 0) return;
                    publish = _completed.Dequeue();
                }
                publish();
            }
        }

        internal void Clear()
        {
            lock (_gate)
            {
                foreach (Ticket ticket in _active.Values) ticket.Failed = true;
                _active.Clear();
                _completed.Clear();
            }
        }
    }
}
