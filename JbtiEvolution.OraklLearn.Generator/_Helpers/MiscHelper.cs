namespace JbtiEvolution.OraklLearn.Generator
{
    internal static class MiscHelper
    {
        /// <summary>
        /// Estimate the reading time of a text considering that an adult reads on average between 200 
        /// and 250 words per minute. The reference calculation value is 225 words.
        /// </summary>
        public static TimeSpan EstimateReadingTime(this string text)
        {
            const int READING_AVG_COUNT = 160; // Words read per minute

            int words = text.Split(" ").Length;
            double ratio = (double)words / READING_AVG_COUNT;

            int heures = (int)Math.Floor(ratio / 60);
            int minutes = (int)Math.Floor(ratio % 60);
            int seconds = (int)Math.Floor(ratio * 60 % 60);

            return new TimeSpan(heures, minutes, seconds);
        }
    }
}
