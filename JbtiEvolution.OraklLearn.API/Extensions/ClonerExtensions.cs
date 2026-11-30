using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Reflection;

namespace JbtiEvolution.OraklLearn.API.Extensions
{
    public static class ClonerExtensions
    {
        public static void CopyMatchingProperties(this object source, object destination)
        {
            if (source == null || destination == null)
                throw new ArgumentNullException("Source or Destination is null");

            var sourceType = source.GetType();
            var destType = destination.GetType();

            foreach (var sourceProp in sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!sourceProp.CanRead)
                    continue;

                var targetProp = destType.GetProperty(sourceProp.Name);
                if (targetProp == null)
                    continue;

                if (!targetProp.CanWrite)
                    continue;

                if (targetProp.PropertyType != sourceProp.PropertyType)
                    continue;

                var value = sourceProp.GetValue(source, null);
                targetProp.SetValue(destination, value, null);
            }
        }

        public static T Clone<T>(this object source)
        {            
            var json = JsonConvert.SerializeObject((T)source);
            return JsonConvert.DeserializeObject<T>(json);
        }

        public static T CloneWithoutProperty<T>(this object source, string propertyToIgnore)
        {
            var settings = new JsonSerializerSettings
            {
                ContractResolver = new IgnorePropertyResolver(propertyToIgnore)
            };

            var json = JsonConvert.SerializeObject((T)source, settings);
            return JsonConvert.DeserializeObject<T>(json);
        }

        private class IgnorePropertyResolver : DefaultContractResolver
        {
            private readonly string _propertyToIgnore;

            public IgnorePropertyResolver(string propertyToIgnore)
            {
                _propertyToIgnore = propertyToIgnore;
            }

            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
            {
                var property = base.CreateProperty(member, memberSerialization);

                if (property.PropertyName == _propertyToIgnore)
                {
                    property.ShouldSerialize = _ => false;
                }

                return property;
            }
        }
    }
}
