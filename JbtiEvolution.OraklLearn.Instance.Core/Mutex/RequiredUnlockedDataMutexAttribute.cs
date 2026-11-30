namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public sealed class RequiredUnlockedDataMutexAttribute(string name) : Attribute
{
    public string Name { get; set; } = name;
}
