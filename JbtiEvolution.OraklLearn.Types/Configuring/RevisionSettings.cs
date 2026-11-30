using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.Types.Configuring
{
    public class RevisionSettings
    {
        private int _blockSize;
        public int BlockSize
        {
            get { return _blockSize; }
            set
            {
                if (value < 2)
                {
                    string text = $"The value of {nameof(BlockSize)} cannot be less than 2.";
                    Console.Error.WriteLine(text);
                    throw new ArgumentException(text);
                }

                _blockSize = value;
            }
        }

        public RevisionEffortLevel[] EffortLevels { get; set; }
    }

    [DebuggerDisplay("Max={Max}, Ratio={Ratio}")]
    public class RevisionEffortLevel
    {
        private int _max;
        public int Max
        {
            get { return _max; }
            set
            {
                if (value < 5)
                {
                    string text = $"The value of {nameof(Max)} cannot be less than 5.";
                    Console.Error.WriteLine(text);
                    throw new ArgumentException(text);
                }

                _max = value;
            }
        }

        private double _ratio;
        public double Ratio
        {
            get { return _ratio; }
            set
            {
                if (value < 0.1 || value > 1)
                {
                    string text = $"The value of {nameof(Ratio)} must be between [0.1:1].";
                    Console.Error.WriteLine(text);
                    throw new ArgumentException(text);
                }

                _ratio = value;
            }
        }
    }
}
