using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.Extensions.Configuration;

namespace JbtiEvolution.OraklLearn.Generator.Host
{
    public static class Settings
    {
        public static ContainerStorageSettings WorkingStorage { get; private set; } = null!;
        public static ContainerStorageSettings CatalogStorage { get; private set; } = null!;
        public static ContainerStorageSettings TracingStorage { get; private set; } = null!;
        public static ContainerStorageSettings ProfileStorage { get; private set; } = null!;
        public static ServiceBusSettings ServiceBus { get; private set; } = new();
        public static SystemSettings System { get; private set; } = new();
        public static InferenceSettings Inference { get; private set; } = new();
        public static ModelPolicies ModelPolicies { get; private set; } = new();
        public static PdfConverterSettings PdfConverter { get; private set; } = new();

        public static void Initialize(IConfiguration configuration)
        {
            // Prepare Azure Storage Account configuration for each container.
            StorageSettings storage = new();
            configuration.GetSection("Storage").Bind(storage);

            WorkingStorage = new ContainerStorageSettings(storage.AccountName, storage.WorkingBlobContainer, storage.AccountKey);
            CatalogStorage = new ContainerStorageSettings(storage.AccountName, storage.CatalogContainer, storage.AccountKey);
            TracingStorage = new ContainerStorageSettings(storage.AccountName, storage.TracingContainer, storage.AccountKey);
            ProfileStorage = new ContainerStorageSettings(storage.AccountName, storage.ProfileContainer, storage.AccountKey);


            configuration.GetSection("ServiceBus").Bind(ServiceBus);
            configuration.GetSection("Generator").Bind(System);
            configuration.GetSection("Inference").Bind(Inference);
            configuration.GetSection("ModelPolicies").Bind(ModelPolicies);
            configuration.GetSection("PdfConverter").Bind(PdfConverter);

            ValidInference();
        }

        private static void ValidInference()
        {
            if (Inference.Apis?.Length == 0 || Inference.Scopes == null)
            {
                string error = "Missing configuration for 'Inference'";
                Console.WriteLine(error);
                throw new Exception(error);
            }

            var hasDuplicateApi = Inference.Apis!.GroupBy(api => api.Id).Any(g => g.Count() > 1);
            if (hasDuplicateApi)
            {
                string error = "'Inference.Apis' contains a duplicate API definition";
                Console.WriteLine(error);
                throw new Exception(error);
            }

            List<string> apis = [.. Inference.Apis!.Select(api => api.Id)];

            if (!apis.Contains(Inference.Scopes.DefaultChat.Api) ||
                !apis.Contains(Inference.Scopes.FinetuneChat.Api) ||
                !apis.Contains(Inference.Scopes.LongContentChat.Api) ||
                !apis.Contains(Inference.Scopes.TextReviewChat.Api) ||
                !apis.Contains(Inference.Scopes.Image.Api) ||
                !apis.Contains(Inference.Scopes.Audio.Api) ||
                !apis.Contains(Inference.Scopes.TranscribeAudio.Api) ||
                !apis.Contains(Inference.Scopes.SpellingCheck.Api))
            {
                string error = "At least one 'Inference.Scopes' configuration refers to a non-existing API definition";
                Console.WriteLine(error);
                throw new Exception(error);
            }
        }
    }
}
