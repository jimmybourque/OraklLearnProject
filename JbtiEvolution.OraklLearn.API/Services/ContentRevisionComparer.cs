using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.ContentRevisionComparing;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Collections;
using System.Reflection;
using System.Resources;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Services
{
    internal static class ContentRevisionComparer
    {
        public static ContentRevisionComparison Compare<T>(T from, T to)
            where T : ContentRevision
        {
            List<ContentRevisionDifference> differences = [];
            CompareProperties(differences, string.Empty, from, to);

            return new ContentRevisionComparison
            {
                FromVersion = from.Version,
                ToVersion = to.Version,
                Differences = differences
            };
        }

        private static Dictionary<Type, ResourceManager> _resources = [];

        private static string GetNodeName(Type resource, string name)
        {
            if (!_resources.TryGetValue(resource, out ResourceManager? manager))
            {
                manager = new ResourceManager(resource);
                _resources.Add(resource, manager);
            }

            return manager.GetString(name);
        }


        private static void CompareProperties(List<ContentRevisionDifference> differences, string path, object? from, object? to)
        {
            if (from is null || to is null)
            {
                AddModifiedValue(differences, path, from, to);
                return;
            }

            foreach (PropertyInfo property in from.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!property.CanRead || property.GetIndexParameters().Length != 0 ||
                    property.GetCustomAttribute<JsonIgnoreAttribute>() is not null ||
                    property.GetCustomAttribute<ComparingIgnoreAttribute>() is not null)
                    continue;

                var displaying = property.GetCustomAttribute<ComparingDisplayNameAttribute>();

                string propertyPath = displaying == null
                    ? $"{path}.{property.Name}"
                    : $"{path}.{GetNodeName(displaying.Resource, displaying.Name)}";

                object? fromValue = property.GetValue(from);

                object? toValue = property.DeclaringType?.IsAssignableFrom(to.GetType()) == true
                    ? property.GetValue(to)
                    : null;

                if (fromValue == null && toValue == null)
                    continue;

                if (from is Exam && property.Name == nameof(Exam.Questions) &&
                    fromValue is IList fromQuestions && toValue is IList toQuestions)
                {
                    ExamQuestionListComparer.Compare(differences, propertyPath, fromQuestions, toQuestions, CompareProperties);
                    continue;
                }

                if (fromValue is IList fromList && toValue is IList toList)
                {
                    int commonCount = Math.Min(fromList.Count, toList.Count);

                    for (int index = 0; index < commonCount; index++)
                    {
                        object? fromItem = fromList[index];
                        int toIndex = -1;

                        // Prefer matching list elements by ETag when available.
                        if (TryGetETag(fromItem, out string? fromETag))
                        {
                            for (int candidateIndex = 0; candidateIndex < toList.Count; candidateIndex++)
                            {
                                if (TryGetETag(toList[candidateIndex], out string? toETag) &&
                                    string.Equals(fromETag, toETag, StringComparison.Ordinal))
                                {
                                    toIndex = candidateIndex;
                                    break;
                                }
                            }
                        }

                        // Fall back to the corresponding index when no ETag match exists.
                        if (toIndex < 0)
                            toIndex = index;

                        CompareProperties(differences, $"{propertyPath}[{index + 1}]", fromItem, toList[toIndex]);
                    }

                    for (int index = commonCount; index < fromList.Count; index++)
                        differences.Add(new ContentRevisionDifference
                        {
                            Path = $"{propertyPath}[{index + 1}]",
                            Change = ContentRevisionChangeType.Removed
                        });

                    for (int index = commonCount; index < toList.Count; index++)
                        differences.Add(new ContentRevisionDifference
                        {
                            Path = $"{propertyPath}[{index + 1}]",
                            Change = ContentRevisionChangeType.Added
                        });
                }
                else if (IsComplexObject(fromValue))
                    CompareProperties(differences, propertyPath, fromValue, toValue);
                else if (property.PropertyType == typeof(int?) && IsExamModel(from))
                    AddNullableIntDifference(differences, propertyPath, fromValue, toValue);
                else
                    AddModifiedValue(differences, propertyPath, fromValue, toValue);
            }
        }

        private static bool IsComplexObject(object? value) =>
            value is not null && value is not string &&
            !value.GetType().IsPrimitive && !value.GetType().IsEnum &&
            value is not decimal && value is not DateTime && value is not Guid;

        private static bool TryGetETag(object? value, out string? etag)
        {
            etag = null;

            if (value is null)
                return false;

            PropertyInfo? property = value.GetType().GetProperty("ETag", BindingFlags.Instance | BindingFlags.Public);

            if (property is null || property.GetIndexParameters().Length != 0)
                return false;

            object? propertyValue = property.GetValue(value);

            if (propertyValue is not string stringValue || string.IsNullOrWhiteSpace(stringValue))
                return false;

            etag = stringValue;
            return true;
        }

        private static bool IsExamModel(object value) =>
            value is Exam or ExamQuestion or ExamQuestionAnswer;

        private static void AddNullableIntDifference(List<ContentRevisionDifference> differences,
            string path, object? from, object? to)
        {
            int fromValue = from is int valueFrom ? valueFrom : 0;
            int toValue = to is int valueTo ? valueTo : 0;

            if (fromValue != toValue)
                differences.Add(new ContentRevisionDifference
                {
                    Path = path,
                    Change = ContentRevisionChangeType.Modified
                });
        }

        private static void AddModifiedValue<T>(List<ContentRevisionDifference> differences, string path, T from, T to)
        {
            // Treat a missing optional text value and an explicitly empty text
            // value as equivalent in revision comparisons.
            if ((from is null && to is string toText && toText.Length == 0) ||
                (to is null && from is string fromText && fromText.Length == 0))
                return;

            if (from?.Equals(to) != true)
                differences.Add(new ContentRevisionDifference
                {
                    Path = path,
                    Change = ContentRevisionChangeType.Modified
                });
        }
    }
}
