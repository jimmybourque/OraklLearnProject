namespace JbtiEvolution.OraklLearn.OpenAI
{

	[Serializable]
	public class RetryHttpException : Exception
	{
		public RetryHttpException() { }
		public RetryHttpException(string message) : base(message) { }
		public RetryHttpException(string message, Exception inner) : base(message, inner) { }
	}
}
