using System.Net;

namespace JbtiEvolution.OraklLearn.OpenAI;

/// <summary>
/// Indicates that a remote service remained unavailable after all retry attempts.
/// </summary>
[Serializable]
public sealed class RemoteServiceException : Exception
{
    public string MethodName { get; }
    public int ErrorCode { get; }
    public HttpStatusCode? RemoteStatusCode { get; }

    public RemoteServiceException(
        string methodName,
        int errorCode,
        HttpStatusCode? remoteStatusCode,
        Exception innerException)
        : base($"Remote service failed after all retries in {methodName}.", innerException)
    {
        MethodName = methodName;
        ErrorCode = errorCode;
        RemoteStatusCode = remoteStatusCode;
    }
}
