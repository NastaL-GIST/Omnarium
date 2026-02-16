using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Omnarium.Services
{
    public static class LinkExtractor
    {
        public static List<string> ExtractWikiLinks(string markdown)
        {
            var links = new List<string>();
            if (string.IsNullOrEmpty(markdown)) return links;
            foreach (Match m in Regex.Matches(markdown, @"\[\[([^\]|]+?)(?:\|[^\]]+?)?\]\]"))
            {
                var target = m.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(target) && !links.Contains(target))
                    links.Add(target);
            }
            return links;
        }

        public static List<string> ExtractTags(string markdown)
        {
            var tags = new List<string>();
            if (string.IsNullOrEmpty(markdown)) return tags;
            var cleaned = Regex.Replace(markdown, @"```[\s\S]*?```", "");
            cleaned = Regex.Replace(cleaned, @"`[^`]+`", "");
            foreach (Match m in Regex.Matches(cleaned, @"(?<!\w)#([a-zA-Zа-яА-ЯёЁ0-9_/]+)"))
            {
                var tag = m.Groups[1].Value;
                if (!tags.Contains(tag)) tags.Add(tag);
            }
            return tags;
        }
    }
}
