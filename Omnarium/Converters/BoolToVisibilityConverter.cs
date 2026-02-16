using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;

namespace Omnarium.Converters
{
    public sealed class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type t, object p, string l) { return (value is bool && (bool)value) ? Visibility.Visible : Visibility.Collapsed; }
        public object ConvertBack(object value, Type t, object p, string l) { return (value is Visibility) && ((Visibility)value == Visibility.Visible); }
    }
}
