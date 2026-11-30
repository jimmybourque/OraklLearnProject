using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core
{
    internal static class SerializationHelper
    {
        internal static bool Serialize<T>(T project, out string? json, out ValidationMessage? error)
        {
            try
            {
                json = JsonTool.From(project);

                error = null;
                return true;
            }
            catch (JsonException ex)
            {
                error = new ValidationMessage(RevisionProjectCodes.SerializeFailed,
                    string.Format(RevisionProjectMessages.SerializeFailed, project!.GetType().FullName) + ex.Message);

                Console.WriteLine(ex.Message);
                json = null;
                return false;
            }
        }

        internal static bool Deserialize<T>(string json, out T? instance, out ValidationMessage? error)
        {
            try
            {
                instance = JsonTool.To<T>(json);

                error = null;
                return true;
            }
            catch (JsonException ex)
            {
                error = new ValidationMessage(RevisionProjectCodes.DeserializeFailed,
                    string.Format(RevisionProjectMessages.DeserializeFailed, typeof(T).FullName) + ex.Message);

                Console.WriteLine(ex.Message);
                instance = default;
                return false;
            }
        }
    }
}
