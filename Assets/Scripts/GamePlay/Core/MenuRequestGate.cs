namespace IronConquest.Core
{
    // One queued menu request; never interrupt pending gameplay callbacks.
    public sealed class MenuRequestGate
    {
        public bool IsRequested { get; private set; }

        public void Request() => IsRequested = true;
        public void Cancel() => IsRequested = false;

        public bool TryConsume(bool gameRunning, bool safeBoundary)
        {
            if (!gameRunning)
            {
                Cancel();
                return false;
            }
            if (!IsRequested || !safeBoundary)
                return false;

            Cancel();
            return true;
        }
    }
}
