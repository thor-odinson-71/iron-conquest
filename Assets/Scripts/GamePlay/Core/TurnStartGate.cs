namespace IronConquest.Core
{
    // One confirmation per actual turn; stale UI callbacks cannot start another turn.
    public sealed class TurnStartGate
    {
        private long generation;
        public bool IsPending { get; private set; }

        public long Begin()
        {
            IsPending = true;
            return ++generation;
        }

        public bool TryConfirm(long ticket)
        {
            if (!IsPending || ticket != generation)
                return false;

            IsPending = false;
            return true;
        }

        public void Cancel() => IsPending = false;
    }
}
