namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex
{
    public interface IStatusValidator
    {
        bool CanChangeLockingState(string mutexName);
    }
}
