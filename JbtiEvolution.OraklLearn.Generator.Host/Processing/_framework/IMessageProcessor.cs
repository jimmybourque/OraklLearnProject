namespace JbtiEvolution.OraklLearn.Generator.Host.Processing
{
    internal interface IMessageProcessor
    {
        public string MessageSchema { get; }
        /// <summary>Processes the message and returns <see langword="true"/> only when it completed successfully.</summary>
        public Task<bool> ProcessAsync(CancellationToken cancellationToken);
    }
}
