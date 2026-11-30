namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex
{
    public static class StorageMutexAccessor
    {
        public static StorageMutex Instance { get; private set; } = default!;

        public static void Initialize(StorageMutex storageMutex)
        {
            Instance = storageMutex;
        }
    }
}
