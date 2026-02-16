using System;
using System.Collections.Generic;

namespace Omnarium.Models
{
    public class Note
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }
        public List<string> Tags { get; set; }
        public List<string> OutgoingLinks { get; set; }
        public List<string> IncomingLinks { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset ModifiedAt { get; set; }
        public string FolderPath { get; set; }
        public bool IsPinned { get; set; }

        public Note()
        {
            Tags = new List<string>();
            OutgoingLinks = new List<string>();
            IncomingLinks = new List<string>();
            CreatedAt = DateTimeOffset.Now;
            ModifiedAt = DateTimeOffset.Now;
            FolderPath = "";
            Content = "";
            Title = "";
        }

        public string Preview
        {
            get
            {
                if (string.IsNullOrEmpty(Content)) return "";
                var text = Content.Replace("#", "").Trim();
                var idx = text.IndexOf('\n');
                if (idx > 0 && idx < text.Length - 1)
                    text = text.Substring(idx + 1).Trim();
                return text.Length > 100 ? text.Substring(0, 100) + "..." : text;
            }
        }
    }
}
