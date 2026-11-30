using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Core
{
#pragma warning disable CS0693 // Type parameter has the same name as the type parameter from outer type
    /// <typeparam name="Key">The object type for key-data.</typeparam>
    /// <typeparam name="Data">The object type of indexed values.</typeparam>
    public sealed class BucketCollection<Key, Data>
        where Key : notnull
        where Data : BagItemBase
    {
        private class BucketKeyBagEntry<Data> : List<Data>
            where Data : BagItemBase;

        private class BucketKeyCollection<Key, Data> : Dictionary<Key, BucketKeyBagEntry<Data>>
            where Key : notnull
            where Data : BagItemBase;

        private readonly List<BucketKeyCollection<Key, Data>> _buckets;

        private readonly int _lockingMaxDuration;
        private readonly ReaderWriterLock _lock = new();

        public BucketCollection(int bucketSize, int lockingMaxDuration)
        {
            if (bucketSize < 2)
                throw new ArgumentOutOfRangeException(nameof(bucketSize), CodeMessages.BucketCollectionMinimumTwoBucket);

            _lockingMaxDuration = lockingMaxDuration;
            _buckets = InitializeBuckets(bucketSize);
        }


        /// <summary>
        /// Create the initial key-bag in the bucket or use the existing 
        /// one for that key. Then add the key’s data.
        /// </summary>
        public void Add(Key key, Data data)
        {
            _lock.AcquireWriterLock(_lockingMaxDuration);

            try
            {
                int index = ResolveBucket(key);

                if (!_buckets[index].TryGetValue(key, out BucketKeyBagEntry<Data>? keyBag))
                {
                    keyBag = new() { data };
                    _buckets[index].Add(key, keyBag);
                }

                // Important: Even if it’s a new key-bag, run the LINQ query
                // to force the BagHash calculation on the first read.

                if (!keyBag.All(kb => kb.BagHash.Equals(data.BagHash)))
                {
                    // Append the existing one if it is not already present
                    keyBag.Add(data);
                }
            }
            finally
            {
                _lock.ReleaseWriterLock();
            }
        }

        /// <summary>
        /// Remove the data from the key-bag. If the key-bag becomes empty, 
        /// it is released from the bucket.
        /// </summary>
        public void Remove(Key key, Data data)
        {
            _lock.AcquireWriterLock(_lockingMaxDuration);

            try
            {
                int index = ResolveBucket(key);

                if (_buckets[index].TryGetValue(key, out BucketKeyBagEntry<Data>? keyBag))
                {
                    int bagIndex = keyBag.FindIndex((kb) => kb.BagHash.Equals(data.BagHash));

                    if (bagIndex != -1) // Not existing
                        keyBag.RemoveAt(bagIndex);

                    if (keyBag.Count == 0)
                        _buckets[index].Remove(key);
                }
            }
            finally
            {
                _lock.ReleaseWriterLock();
            }
        }

        /// <summary>
        /// Determine the bucket index value where the key is or should be stored.
        /// </summary>
        private int ResolveBucket(Key key)
        {
            uint hash = unchecked((uint)key.GetHashCode());
            return (int)(hash % (uint)_buckets.Count);
        }

        /// <summary>
        /// Return the list of data associated with the key.
        /// </summary>
        public Data[] Lookup(Key key)
        {
            _lock.AcquireReaderLock(_lockingMaxDuration);

            try
            {

                int index = ResolveBucket(key);

                if (_buckets[index].TryGetValue(key, out BucketKeyBagEntry<Data>? keyBag))
                    return [.. keyBag];

                return []; // Not found
            }
            finally
            {
                _lock.ReleaseReaderLock();
            }
        }

        /// <summary>
        /// Initialize all buckets with empty collections.
        /// </summary>
        private static List<BucketKeyCollection<Key, Data>> InitializeBuckets(int bucketSize)
        {
            List<BucketKeyCollection<Key, Data>> buckets = new(Math.Max(50, bucketSize / 4));

            for (int i = 0; i < bucketSize; i++)
            {
                buckets.Add([]);
            }

            return buckets;
        }
    }
}
#pragma warning restore CS0693 // Type parameter has the same name as the type parameter from outer type
