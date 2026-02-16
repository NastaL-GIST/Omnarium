using System;
using Windows.UI.Xaml.Data;

namespace Omnarium.Converters
{
    public sealed class LinkCountFormatter : IValueConverter
    {
        public object Convert(object value, Type t, object p, string l)
        {
            if (value is int) { int c = (int)value; if (c > 0) return c + " links"; }
            return "";
        }
        public object ConvertBack(object value, Type t, object p, string l) { throw new NotImplementedException(); }
    }
}
