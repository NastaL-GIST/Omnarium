using System;
using Windows.UI.Xaml.Data;
using Omnarium.Services;

namespace Omnarium.Converters
{
    public sealed class DateFormatter : IValueConverter
    {
        public object Convert(object value, Type t, object p, string l)
        {
            if (!(value is DateTimeOffset)) return "";
            var d = (DateTimeOffset)value;
            var diff = DateTimeOffset.Now - d;
            if (diff.TotalMinutes < 1) return Loc.Now;
            if (diff.TotalHours < 1) return (int)diff.TotalMinutes + Loc.MinAgo;
            if (diff.TotalDays < 1) return (int)diff.TotalHours + Loc.HoursAgo;
            if (diff.TotalDays < 7) return (int)diff.TotalDays + Loc.DaysAgo;
            return d.ToString("dd.MM.yyyy");
        }
        public object ConvertBack(object value, Type t, object p, string l) { throw new NotImplementedException(); }
    }
}
