using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Renderers.Pdf.Models
{
    public class ExternalReference
    {
        public List<string> Authors { get; set; } = [];
        public string? Title { get; set; }
        public string? ParutionDate { get; set; }
        public string? Publisher { get; set; }
        public string? Kind { get; set; }

        public string FriendlyDisplay()
        {

            StringBuilder sb = new();

            void Append(string? text)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return;

                if (sb.Length == 0)
                    sb.Append(text);
                else
                    sb.Append($", {text}");
            }

            Authors.ForEach(author => Append(author));

            Append(ParutionDate);
            Append(Title);
            Append(Publisher);

            return sb.ToString();
        }

        public static List<ExternalReference> ParseList(string input)
        {
            var references = new Dictionary<int, ExternalReference>();
            var regex = new Regex(@"(\d+)_(\w+)=(.+)");
            foreach (var line in input.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var match = regex.Match(line);
                if (match.Success)
                {
                    int idx = int.Parse(match.Groups[1].Value);
                    string key = match.Groups[2].Value.ToLower();
                    string value = match.Groups[3].Value.Trim();

                    if (!references.ContainsKey(idx))
                        references[idx] = new ExternalReference();

                    var reference = references[idx];
                    switch (key)
                    {
                        case "author":
                            reference.Authors.Add(value);
                            break;
                        case "title":
                            reference.Title = value;
                            break;
                        case "parutiondate":
                            reference.ParutionDate = value;
                            break;
                        case "publisher":
                            reference.Publisher = value;
                            break;
                        case "kind":
                            reference.Kind = value;
                            break;
                    }
                }
            }
            return [.. references.Values];
        }
    }
}
