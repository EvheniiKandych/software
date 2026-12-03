using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using TradingCompany.DAL.Enums;

namespace TradingCompany.Wpf.Infrastructure;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is bool b && b;
        if (Invert)
        {
            flag = !flag;
        }

        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility v && v == Visibility.Visible;
}

public sealed class StatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush PendingBrush = CreateFrozenBrush("#D97706");
    private static readonly SolidColorBrush AcceptedBrush = CreateFrozenBrush("#2563EB");
    private static readonly SolidColorBrush PaidBrush = CreateFrozenBrush("#059669");
    private static readonly SolidColorBrush ShippedBrush = CreateFrozenBrush("#4F46E5");
    private static readonly SolidColorBrush DefaultBrush = CreateFrozenBrush("#64748B");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is OrderStatus status
            ? status switch
            {
                OrderStatus.PendingProcessing => PendingBrush,
                OrderStatus.Accepted => AcceptedBrush,
                OrderStatus.Paid => PaidBrush,
                OrderStatus.Shipped => ShippedBrush,
                _ => DefaultBrush
            }
            : DefaultBrush;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush CreateFrozenBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}
