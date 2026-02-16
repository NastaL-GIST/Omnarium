using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Omnarium.Services
{
    public static class MarkdownParser
    {
        private const string CSS = @"
<style>
*{margin:0;padding:0;box-sizing:border-box}
body{font-family:'Segoe UI',sans-serif;font-size:16px;line-height:1.6;color:#fff;background:#000;padding:14px;word-wrap:break-word}
h1{font-size:26px;margin:14px 0 6px;border-bottom:2px solid #333;padding-bottom:4px}
h2{font-size:22px;margin:12px 0 6px}
h3{font-size:19px;color:#ccc;margin:10px 0 4px}
h4,h5,h6{font-size:17px;color:#aaa;margin:8px 0 4px}
p{margin:5px 0}
code{background:#1a1a1a;color:#0cf;padding:2px 5px;border-radius:3px;font-family:Consolas,monospace;font-size:14px}
pre{background:#111;border:1px solid #333;border-radius:4px;padding:10px;margin:8px 0;overflow-x:auto}
pre code{background:none;padding:0;color:#ddd}
blockquote{border-left:3px solid #0cf;margin:8px 0;padding:4px 12px;background:#111;color:#aaa}
ul,ol{margin:5px 0;padding-left:22px}
li{margin:2px 0}
a,.wiki-link{color:#0cf;text-decoration:none}
.tag{background:#1a1a1a;color:#0cf;padding:1px 6px;border-radius:2px;font-size:13px;border:1px solid #333}
.broken-link{color:#f44}
hr{border:none;border-top:1px solid #333;margin:10px 0}
table{border-collapse:collapse;margin:8px 0;width:100%}
th,td{border:1px solid #333;padding:5px 8px;text-align:left}
th{background:#1a1a1a}
img{max-width:100%;margin:6px 0;border-radius:4px}
.task-done{text-decoration:line-through;color:#666}
</style>";

        private static string _vaultBase = "ms-appdata:///local/Vault/";

        public static void SetVaultPath(string path) { _vaultBase = "ms-appdata:///local/Vault/"; }

        public static string ToHtml(string markdown, string[] existingNotes = null, string noteFolder = "")
        {
            if (string.IsNullOrEmpty(markdown)) return WrapHtml("<p style='color:#666'>...</p>");
            return WrapHtml(ProcessMarkdown(markdown, existingNotes, noteFolder));
        }

        private static string WrapHtml(string body)
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'/><meta name='viewport' content='width=device-width,initial-scale=1'/>"
                + CSS + "</head><body>" + body + "</body></html>";
        }

        private static string ResolveImage(string name, string noteFolder)
        {
            string baseUri = _vaultBase;
            if (!string.IsNullOrEmpty(noteFolder))
                baseUri = _vaultBase + noteFolder.Replace("\\", "/") + "/";
            return baseUri + Uri.EscapeDataString(name);
        }

        private static string ProcessMarkdown(string md, string[] notes, string noteFolder)
        {
            var sb = new StringBuilder();
            var lines = md.Replace("\r\n", "\n").Split('\n');
            bool inCode = false, inUl = false, inOl = false, inTable = false;

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.TrimStart().StartsWith("```"))
                {
                    if (!inCode) { inCode = true; CloseLists(sb, ref inUl, ref inOl); sb.Append("<pre><code>"); }
                    else { inCode = false; sb.Append("</code></pre>"); }
                    continue;
                }
                if (inCode) { sb.Append(Esc(line)).Append("\n"); continue; }
                if (line.TrimStart().StartsWith("|") && line.TrimEnd().EndsWith("|"))
                {
                    if (!inTable) { CloseLists(sb, ref inUl, ref inOl); inTable = true; sb.Append("<table>"); }
                    if (Regex.IsMatch(line, @"^\|[\s\-:|]+\|$")) continue;
                    var cells = line.Trim('|').Split('|');
                    bool hdr = (i + 1 < lines.Length && Regex.IsMatch(lines[i + 1], @"^\|[\s\-:|]+\|$"));
                    sb.Append("<tr>"); foreach (var c in cells) sb.AppendFormat("<{0}>{1}</{0}>", hdr ? "th" : "td", Inline(c.Trim(), notes, noteFolder)); sb.Append("</tr>");
                    continue;
                }
                else if (inTable) { inTable = false; sb.Append("</table>"); }
                if (string.IsNullOrWhiteSpace(line)) { CloseLists(sb, ref inUl, ref inOl); sb.Append("<br/>"); continue; }
                if (Regex.IsMatch(line.Trim(), @"^[-*_]{3,}$")) { CloseLists(sb, ref inUl, ref inOl); sb.Append("<hr/>"); continue; }
                var hm = Regex.Match(line, @"^(#{1,6})\s+(.+)$");
                if (hm.Success) { CloseLists(sb, ref inUl, ref inOl); int lv = hm.Groups[1].Value.Length; sb.AppendFormat("<h{0}>{1}</h{0}>", lv, Inline(hm.Groups[2].Value, notes, noteFolder)); continue; }
                if (line.TrimStart().StartsWith(">")) { CloseLists(sb, ref inUl, ref inOl); sb.AppendFormat("<blockquote>{0}</blockquote>", Inline(line.TrimStart().Substring(1).Trim(), notes, noteFolder)); continue; }
                var cbm = Regex.Match(line, @"^[-*]\s+\[([ xX])\]\s+(.+)$");
                if (cbm.Success) { bool chk = cbm.Groups[1].Value.Trim().ToLower() == "x"; sb.AppendFormat("<p>{0} <span{1}>{2}</span></p>", chk ? "&#x2611;" : "&#x2610;", chk ? " class='task-done'" : "", Inline(cbm.Groups[2].Value, notes, noteFolder)); continue; }
                var ulm = Regex.Match(line, @"^[-*+]\s+(.+)$");
                if (ulm.Success) { if (inOl) { sb.Append("</ol>"); inOl = false; } if (!inUl) { sb.Append("<ul>"); inUl = true; } sb.AppendFormat("<li>{0}</li>", Inline(ulm.Groups[1].Value, notes, noteFolder)); continue; }
                var olm = Regex.Match(line, @"^\d+\.\s+(.+)$");
                if (olm.Success) { if (inUl) { sb.Append("</ul>"); inUl = false; } if (!inOl) { sb.Append("<ol>"); inOl = true; } sb.AppendFormat("<li>{0}</li>", Inline(olm.Groups[1].Value, notes, noteFolder)); continue; }
                CloseLists(sb, ref inUl, ref inOl);
                sb.AppendFormat("<p>{0}</p>", Inline(line, notes, noteFolder));
            }
            CloseLists(sb, ref inUl, ref inOl);
            if (inCode) sb.Append("</code></pre>");
            if (inTable) sb.Append("</table>");
            return sb.ToString();
        }

        private static void CloseLists(StringBuilder sb, ref bool ul, ref bool ol) { if (ul) { sb.Append("</ul>"); ul = false; } if (ol) { sb.Append("</ol>"); ol = false; } }

        private static string Inline(string text, string[] notes, string nf)
        {
            text = Regex.Replace(text, @"`([^`]+)`", "<code>$1</code>");
            text = Regex.Replace(text, @"\*\*\*(.+?)\*\*\*", "<strong><em>$1</em></strong>");
            text = Regex.Replace(text, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
            text = Regex.Replace(text, @"\*(.+?)\*", "<em>$1</em>");
            text = Regex.Replace(text, @"~~(.+?)~~", "<s>$1</s>");

            text = Regex.Replace(text, @"!\[\[([^\]]+?)\]\]", m =>
            {
                string img = m.Groups[1].Value.Trim();
                string src = ResolveImage(img, nf);
                return "<img src='" + src + "' alt='" + Esc(img) + "'/>";
            });

            text = Regex.Replace(text, @"!\[([^\]]*)\]\(([^)]+)\)", "<img src='$2' alt='$1'/>");
            text = Regex.Replace(text, @"\[([^\]]+)\]\(([^)]+)\)", "<a href='$2' onclick='window.external.notify(\"url:$2\");return false;'>$1</a>");

            text = Regex.Replace(text, @"\[\[([^\]|]+?)(?:\|([^\]]+?))?\]\]", m =>
            {
                string tgt = m.Groups[1].Value.Trim();
                string disp = m.Groups[2].Success ? m.Groups[2].Value.Trim() : tgt;
                bool exists = false;
                if (notes != null) foreach (var n in notes) if (string.Equals(n, tgt, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                return string.Format("<a class='{0}' href='#' onclick='window.external.notify(\"note:{1}\");return false;'>{2}</a>", exists ? "wiki-link" : "wiki-link broken-link", Esc(tgt), Esc(disp));
            });

            text = Regex.Replace(text, @"(?<!\w)#([a-zA-Zа-яА-ЯёЁ0-9_/]+)", m => "<span class='tag'>#" + Esc(m.Groups[1].Value) + "</span>");
            return text;
        }

        private static string Esc(string t) { return t.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;"); }
    }
}
