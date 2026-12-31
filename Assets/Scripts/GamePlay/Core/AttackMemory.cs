using System.Collections.Generic;

namespace IronConquest.Core
{
    // One instance per controller, reset at the beginning of each turn.
    public sealed class AttackMemory
    {
        private readonly Dictionary<(string playerId, string sourceId, string targetId), int> failures = new();

        public void RecordRoll(string playerId, string sourceId, string targetId, int attackerLosses, int defenderLosses)
        {
            if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(sourceId) || string.IsNullOrEmpty(targetId))
                return;
            var key = (playerId, sourceId, targetId);
            // Progress invalidates the previous assessment; only a wholly lost roll is a setback.
            if (defenderLosses > 0)
            {
                failures.Remove(key);
                return;
            }
            if (attackerLosses <= 0)
                return;
            failures.TryGetValue(key, out int count);
            failures[key] = count + 1;
        }

        public int GetPenalty(string playerId, string sourceId, string targetId)
            => failures.TryGetValue((playerId, sourceId, targetId), out int count) ? count * 40 : 0;

        public void Clear() => failures.Clear();
    }
}
