namespace JbtiEvolution.OraklLearn.Types.ContentRevisionComparing
{
    [AttributeUsage(AttributeTargets.Property)]
    public class ComparingDisplayNameAttribute(string name, Type resource) : Attribute
    {
        public string Name { get; } = name;
        public Type Resource { get; } = resource;
    }
}
