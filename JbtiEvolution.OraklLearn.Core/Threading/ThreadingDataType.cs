namespace JbtiEvolution.OraklLearn.Core.Threading
{
    public sealed class ThreadingDataType<T>(T value) : IDisposable
    {
        private readonly ReaderWriterLockSlim _locker = new();

        private T _value = value;
        public T Value
        {
            get
            {
                _locker.EnterReadLock();

                try
                {
                    return _value;
                }
                finally
                {
                    _locker.ExitReadLock();
                }
            }

            set
            {
                _locker.EnterWriteLock();

                try
                {
                    _value = value;
                }
                finally
                {
                    _locker.ExitWriteLock();
                }
            }
        }

        public void Dispose()
        {
            _locker.Dispose();
        }
    }
}
