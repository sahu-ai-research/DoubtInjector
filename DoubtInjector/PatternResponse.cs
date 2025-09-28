using System.Text.RegularExpressions;

namespace DoubtInjector
{
    internal class PatternResponse
    {
        private readonly Regex _pattern;
        private readonly string[] _responses;
        private readonly Random _random = new();

        public PatternResponse(string pattern, string[] responses)
        {
            _pattern = new Regex(pattern, RegexOptions.IgnoreCase);
            _responses = responses;
        }

        public bool Matches(string input) => _pattern.IsMatch(input);

        public string GetResponse(string? input = null)
        {
            var template = _responses[_random.Next(_responses.Length)];

            if (input != null)
            {
                var match = _pattern.Match(input);
                if (match.Success)
                {
                    // Replace {0} with the matched word
                    return template.Replace("{0}", match.Groups[0].Value.ToLower());
                }
            }

            return template.Replace("{0}", "that");
        }
    }
}
