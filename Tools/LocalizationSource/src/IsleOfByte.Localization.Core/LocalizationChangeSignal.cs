using System.ComponentModel;
using System.Threading;

namespace IsleOfByte.Localization
{
    public sealed class LocalizationChangeSignal : INotifyPropertyChanged
    {
        private long _revision;
        public long Revision => Interlocked.Read(ref _revision);
        public event PropertyChangedEventHandler? PropertyChanged;
        internal void Increment()
        {
            Interlocked.Increment(ref _revision);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Revision)));
        }
    }
}
