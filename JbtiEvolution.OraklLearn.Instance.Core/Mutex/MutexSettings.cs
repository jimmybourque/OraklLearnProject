namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex
{
    public class MutexSettings
    {
        private string _name;
        public string Name
        {
            get
            {
                return _name;
            }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentNullException(nameof(Name));

                _name = value;
            }
        }

        private int _heartBeatSecondsInterval;
        public int HeartBeatSecondsInterval
        {
            get
            {
                return _heartBeatSecondsInterval;
            }
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(value, 1, nameof(HeartBeatSecondsInterval));
                _heartBeatSecondsInterval = value;
            }
        }

        private int _leaseMinutesExpiration;
        public int LeaseMinutesExpiration
        {
            get
            {
                return _leaseMinutesExpiration;
            }
            set
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(value, 1, nameof(LeaseMinutesExpiration));
                _leaseMinutesExpiration = value;
            }
        }
    }
}
