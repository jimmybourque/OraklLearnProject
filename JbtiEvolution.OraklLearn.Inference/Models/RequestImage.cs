using JbtiEvolution.OraklLearn.Inference;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    [DebuggerDisplay("Model={Model}, Quality={Quality}, Size={Size}, ResponseFormat={ResponseFormat}")]
    public class RequestImage(string model, string prompt)
    {
        private string _prompt = prompt;
        [JsonPropertyName("prompt")]
        public string Prompt
        {
            get { return _prompt; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new NullReferenceException(
                        string.Format(InferenceMessages.RequestImageEmptyPromptPolicy, nameof(Prompt)));

                _prompt = value;
            }
        }

        //private int _number = 1;
        //[JsonPropertyName("n")]
        //public int Number
        //{
        //    get { return _number; }
        //    set
        //    {
        //        if (_number <= 0)
        //            throw new InvalidDataException(
        //                string.Format(InferenceMessages.RequestImageInvalidNumberPolicy, nameof(Number)));

        //        _number = value;
        //    }
        //}


        private string _quality = "medium";
        [JsonPropertyName("quality")]
        public string Quality
        {
            get { return _quality; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new InvalidDataException(
                        string.Format(InferenceMessages.RequestImageInvalidQuality, nameof(value)));

                _quality = value;
            }
        }

        private string _model = model;
        [JsonPropertyName("model")]
        public string Model
        {
            get { return _model; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new NullReferenceException(
                        string.Format(InferenceMessages.RequestImageNullModelPolicy, nameof(Model)));

                _model = value;
            }
        }

        [JsonIgnore]
        public ImageSize ImageSize { get; set; } = ImageSize.Sku1536x1024;

        [JsonPropertyName("size")]
        public string Size
        {
            get
            {
                return ImageSize switch
                {
                    ImageSize.Sku1536x1024 => "1536x1024",
                    _ => throw new ApplicationException(
                            string.Format(InferenceMessages.RequestImageUnsupportedImageSizePolicy, ImageSize, nameof(ImageSize)))
                };
            }
        }
    }

    public enum ImageSize
    {
        Sku1536x1024
    }
}
