using System.Text.RegularExpressions;

namespace Dataverse.SchemaSync.Util
{
    public static class Naming
    {
        public static string ToValidSchemaName(string input, int max = 40)
        {
            var cleaned = Regex.Replace(input ?? string.Empty, @"[^A-Za-z0-9_]", "_");
            cleaned = Regex.Replace(cleaned, @"_+", "_").Trim('_');
            if (string.IsNullOrEmpty(cleaned)) cleaned = "Column";
            if (char.IsDigit(cleaned[0])) cleaned = "C_" + cleaned;
            return cleaned.Length <= max ? cleaned : cleaned[..max];
        }

        public static string StripSuffixes(string name, IEnumerable<string> suffixes)
        {
            foreach (var s in suffixes)
                if (name.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                    return name[..^s.Length];
            return name;
        }

        public static string StripPrefixes(string name, IEnumerable<string> prefixes)
        {
            foreach (var p in prefixes)
                if (name.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                    return name[p.Length..];
            return name;
        }
    }
}
