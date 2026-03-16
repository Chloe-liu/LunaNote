using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LunaNote.Converters
{
    public class BooleanToTextDecorationConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isCompleted = false;

            if (value is bool b)
            {
                isCompleted = b;
            }
            else if (value is bool?)
            {
                isCompleted = (bool?)value ?? false;
            }

            return isCompleted ? TextDecorations.Strikethrough : new TextDecorationCollection();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
