namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex
{
    public static class MutexRegistry
    {
        public static readonly List<StorageMutex> _entries = [];

        public static StorageMutex GetMutex(string name) =>
            // Either the consumer function is an instance mutex, or it is the mutex owner.
            _entries.FirstOrDefault(e => e.Name.Equals(name) || e.Name.StartsWith($"{name}/"));

        public static void Register(StorageMutex mutex)
        {
            _ = mutex ?? throw new ArgumentNullException(nameof(mutex));
            _entries.Add(mutex);
        }
    }
}
