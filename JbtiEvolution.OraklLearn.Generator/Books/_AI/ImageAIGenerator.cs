using JbtiEvolution.OraklLearn.Inference;
using JbtiEvolution.OraklLearn.OpenAI.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Generator.Books
{
    internal class ImageAIGenerator
    {
        private readonly ITracable _tracer;
        private readonly IInferenceScopes _inference;
        private readonly IStorage _catalogBookStore;
        private readonly CancellationToken _cancellationToken;

        public ImageAIGenerator(ITracable tracer, IStorage catalogBookStore, 
            IInferenceScopes inference, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(catalogBookStore);
            ArgumentNullException.ThrowIfNull(inference);
            ArgumentNullException.ThrowIfNull(cancellationToken);

            _tracer = tracer;
            _inference = inference;
            _catalogBookStore = catalogBookStore;
            _cancellationToken = cancellationToken;
        }

        /// <summary>
        /// Generate the chapter image based on the chapter summary.
        /// </summary>
        public bool GenerateChapterImage(Guid jobId, Chapter chapter, string extension)
        {
            _tracer.TraceEvent(Severity.Information, SystemCodes.GeneratingChapterImage,
                SystemCodesMessages.GeneratingChapterImage, chapter.TaskId);

            string base64 = GetVisual(chapter.Summary!, ImageSize.Sku1536x1024);

            if (string.IsNullOrEmpty(base64))
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.GeneratingImageFailedMissingData,
                    SystemCodesMessages.GeneratingImageFailedMissingData, chapter.TaskId);
                return false;
            }

            if (CanImageFromBast64(jobId, base64, chapter.TaskId, "", 0.25f, extension, out StorageUri? uri))
            {
                chapter.ImageUri = uri!;
                return true;
            }

            return false;
        }


        /// <summary>
        /// Generate the main image of the book based on its summary.
        /// </summary>
        public bool CanGenerateBookImage(Guid jobId, Book book, string extension)
        {
            const string taskId = "BK0000";

            string base64 = GetVisual(book.Title!, ImageSize.Sku1536x1024);

            if (string.IsNullOrEmpty(base64))
                return false;

            if (!CanImageFromBast64(jobId, base64, taskId, "book", 0.40f, extension, out StorageUri? uri))
                return false;

            book.ImageUri = uri!;
            return true;
        }


        /// <summary>
        /// Generate an image representing the description in parameters.
        /// The description contains the keywords that summarize the chapter.
        /// </summary>
        private string GetVisual(string description, ImageSize size)
        {
            var request = new RequestImage(_inference.Image.Model, PromptBuilder.GenerateVisual(description))
            {
                Quality = "high",
                ImageSize = size
            };

            var response = _inference.Image.GenerateImage(request, _cancellationToken).Result;

            if (string.IsNullOrWhiteSpace(response?.Data?[0]?.Base64))
                throw new NullReferenceException(SystemCodesMessages.MissingImageFromDallE);

            return response.Data[0].Base64;
        }


        /// <summary>
        /// Download the image from a base64 representation, resize it and upload it to the storage. 
        /// If the process is successful, the uri of the image in the storage is returned in the out parameter.
        /// </summary>
        private bool CanImageFromBast64(Guid jobId, string base64, string? taskId, string? prefix, float ratio, string extension, out StorageUri? uri)
        {
            try
            {
                uri = null;

                _tracer.TraceEvent(Severity.Information, SystemCodes.CanDownloadImage,
                    SystemCodesMessages.CanDownloadImage, taskId);

                byte[] buffer = ImageResizerHelper.DownloadAndResize(base64, ratio).Result;

                if (buffer == null)
                    return false;

                string objectId = taskId != null ? $"{taskId.ToLower()}.{extension}" : "jpeg";
                var reference = _catalogBookStore.Write(_tracer, jobId.ToString(), buffer, objectId, "image/jpeg", taskId);

                if (string.IsNullOrWhiteSpace(reference?.Id))
                    return false;

                uri = new(reference.Id, StorageScopes.Public);
                return true;
            }
            catch (Exception ex)
            {
                _tracer.TraceEvent(Severity.Error, SystemCodes.ImageDownloadingException, ex.Message, taskId);
                uri = null;
                return false;
            }
        }
    }
}
