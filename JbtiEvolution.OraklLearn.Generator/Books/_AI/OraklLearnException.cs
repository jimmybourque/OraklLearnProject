namespace JbtiEvolution.OraklLearn.Generator
{
    [Serializable]
	public class OraklLearnException : Exception
	{
		public OraklLearnException() { }
		public OraklLearnException(string message) : base(message) { }
		public OraklLearnException(string message, Exception inner) : base(message, inner) { }
	}
}	
