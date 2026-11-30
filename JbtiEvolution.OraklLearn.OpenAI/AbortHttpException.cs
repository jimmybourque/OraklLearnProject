namespace JbtiEvolution.OraklLearn.OpenAI
{

	[Serializable]
	public class AbortHttpException : Exception
	{
		public AbortHttpException() { }
		public AbortHttpException(string message) : base(message) { }
		public AbortHttpException(string message, Exception inner) : base(message, inner) { }
	}
}
