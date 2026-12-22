using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace ApexPost.Branch.Controls;

/// <summary>One button of the <see cref="BottomBar"/>: an icon, a word, and a highlight while its page is the open one.</summary>
public partial class BottomBarItem : ContentView
{
    public static readonly BindableProperty RouteProperty = BindableProperty.Create(nameof(Route), typeof(string), typeof(BottomBarItem));
    public static readonly BindableProperty TextProperty = BindableProperty.Create(nameof(Text), typeof(string), typeof(BottomBarItem));
    public static readonly BindableProperty IconDataProperty = BindableProperty.Create(nameof(IconData), typeof(Geometry), typeof(BottomBarItem));
    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(BottomBarItem), false);
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(BottomBarItem));

    public BottomBarItem() => InitializeComponent();

    public string? Route
    {
        get => (string?)GetValue(RouteProperty);
        set => SetValue(RouteProperty, value);
    }

    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    [System.ComponentModel.TypeConverter(typeof(PathGeometryConverter))]
    public Geometry? IconData
    {
        get => (Geometry?)GetValue(IconDataProperty);
        set => SetValue(IconDataProperty, value);
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }
}
