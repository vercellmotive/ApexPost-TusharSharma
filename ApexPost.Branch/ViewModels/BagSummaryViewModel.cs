using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>What was in the closed bag. It gets the whole <see cref="DispatchBag"/>, because nothing else keeps it.</summary>
public sealed partial class BagSummaryViewModel : ViewModelBase, IQueryAttributable
{
    [ObservableProperty]
    public partial DispatchBag? Bag { get; private set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Routes.Bag, out var bag))
        {
            Bag = (DispatchBag)bag;
        }
    }

    [RelayCommand]
    private Task DoneAsync() => GuardAsync(() => Routes.GoToAsync(".."));

    [RelayCommand]
    private Task NextBagAsync() => GuardAsync(() => Routes.GoToAsync($"../{Routes.DispatchBag}"));
}
