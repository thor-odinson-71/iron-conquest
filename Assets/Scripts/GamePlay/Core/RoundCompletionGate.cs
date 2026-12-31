namespace IronConquest.Core
{
    // Do not store a Coroutine handle: an iterator may finish before StartCoroutine returns.
    public sealed class RoundCompletionGate
    {
        private bool isActive;
        public bool IsActive => isActive;

        public bool TryEnter()
        {
            if (isActive)
                return false;
            isActive = true;
            return true;
        }

        public void Exit() => isActive = false;
    }
}
