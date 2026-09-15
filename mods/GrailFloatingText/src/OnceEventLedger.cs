using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GrailFloatingText
{
    // Contextual candidates stay in memory; only actual display receipts survive a restart.
    internal sealed class OnceEventLedger
    {
        internal sealed class Candidate
        {
            internal string Source;
            internal string Key;
            internal string Text;
            internal string Icon;
            internal float Expires;
        }

        internal const float LifetimeSeconds = 30.0f;
        internal const float StartIntervalSeconds = 10.0f;
        private const int MaximumReceipts = 16384;
        private readonly string _path;
        private readonly HashSet<string> _shown = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Candidate> _pending = new List<Candidate>();
        private readonly Dictionary<string, float> _lastStart = new Dictionary<string, float>(StringComparer.Ordinal);
        private bool _writable = true;

        internal OnceEventLedger(string path)
        {
            _path = path;
            if (!File.Exists(path)) return;
            try
            {
                if (new FileInfo(path).Length > 8 * 1024 * 1024) throw new InvalidDataException("Once-event history is oversized.");
                string[] lines = File.ReadAllLines(path);
                if (lines.Length > MaximumReceipts) throw new InvalidDataException("Once-event receipt limit exceeded.");
                foreach (string line in lines)
                {
                    string[] parts = line.Split('|');
                    int revision;
                    if (parts.Length != 3 || !ValidId(parts[0]) || !ValidId(parts[1])
                        || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out revision)
                        || revision < 1) throw new InvalidDataException("Invalid once-event receipt.");
                    _shown.Add(line);
                }
            }
            catch
            {
                // Preserve an unreadable ledger instead of replacing history and repeating lessons.
                _writable = false;
            }
        }

        internal static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 120) return false;
            foreach (char c in id)
            {
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9')
                    && c != '-' && c != '_' && c != '.') return false;
            }
            return true;
        }

        internal string State(string source, string lesson, int revision, float now)
        {
            Expire(now);
            if (!_writable || !ValidId(source) || !ValidId(lesson) || revision < 1) return "Unavailable";
            string key = MakeKey(source, lesson, revision);
            if (_shown.Contains(key)) return "Shown";
            foreach (Candidate candidate in _pending) if (candidate.Key == key) return "Pending";
            return _shown.Count >= MaximumReceipts ? "Unavailable" : "Unseen";
        }

        internal bool Enqueue(string source, string lesson, int revision, string text, string icon, float now)
        {
            string state = State(source, lesson, revision, now);
            if (state == "Shown" || state == "Pending") return true;
            if (state != "Unseen" || string.IsNullOrWhiteSpace(text) || text.Length > 300) return false;
            int count = 0;
            foreach (Candidate entry in _pending) if (entry.Source == source) count++;
            if (count >= 3)
            {
                int oldest = _pending.FindIndex(delegate(Candidate entry) { return entry.Source == source; });
                _pending.RemoveAt(oldest);
            }
            // Bound callers as well as each source; reject excess rather than evict shown history.
            if (_pending.Count >= 96) return false;
            _pending.Add(new Candidate { Source = source, Key = MakeKey(source, lesson, revision),
                Text = text, Icon = icon, Expires = now + LifetimeSeconds });
            return true;
        }

        internal Candidate Next(float now)
        {
            Expire(now);
            if (!_writable || _shown.Count >= MaximumReceipts) return null;
            foreach (Candidate candidate in _pending)
            {
                float last;
                if (!_lastStart.TryGetValue(candidate.Source, out last) || now - last >= StartIntervalSeconds)
                    return candidate;
            }
            return null;
        }

        internal bool Contains(Candidate candidate, float now)
        {
            Expire(now);
            return candidate != null && _pending.Contains(candidate);
        }

        internal bool MarkShown(Candidate candidate, float now)
        {
            if (!Contains(candidate, now) || !_writable || _shown.Count >= MaximumReceipts) return false;
            _shown.Add(candidate.Key);
            _pending.Remove(candidate);
            _lastStart[candidate.Source] = now;
            // A failed disk write retains the in-session receipt and disables new lessons.
            // The caller can log the failure without spamming retries or erasing prior history.
            if (!Save()) { _writable = false; return false; }
            return true;
        }

        internal bool ResetSource(string source)
        {
            if (!_writable || !ValidId(source)) return false;
            List<string> removed = new List<string>();
            foreach (string key in _shown) if (key.StartsWith(source + "|", StringComparison.Ordinal)) removed.Add(key);
            foreach (string key in removed) _shown.Remove(key);
            if (!Save())
            {
                foreach (string key in removed) _shown.Add(key);
                return false;
            }
            _pending.RemoveAll(delegate(Candidate entry) { return entry.Source == source; });
            _lastStart.Remove(source);
            return true;
        }

        internal void CancelPending(string source)
        {
            _pending.RemoveAll(delegate(Candidate entry) { return entry.Source == source; });
        }

        private void Expire(float now)
        {
            _pending.RemoveAll(delegate(Candidate candidate) { return now >= candidate.Expires; });
        }

        private static string MakeKey(string source, string lesson, int revision)
        {
            return source + "|" + lesson + "|" + revision.ToString(CultureInfo.InvariantCulture);
        }

        private bool Save()
        {
            string temporary = _path + ".tmp";
            try
            {
                List<string> lines = new List<string>(_shown);
                lines.Sort(StringComparer.Ordinal);
                File.WriteAllLines(temporary, lines.ToArray(), new UTF8Encoding(false));
                if (File.Exists(_path)) File.Replace(temporary, _path, null);
                else File.Move(temporary, _path);
                return true;
            }
            catch { return false; }
        }
    }
}
