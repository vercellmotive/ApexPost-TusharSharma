using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC3: the bag being filled. Scanning happens on the scanner page, which gets the bag object and gives it back.</summary>
public sealed partial class DispatchBagViewModel(OpenBag open) : ViewModelBase, IQueryAttributable
{
    [ObservableProperty]
    public partial DispatchBag Bag { get; private set; } = open.Current;

    /// <summary>In the bag, and rejected. Empty while the bag is, so the list shows its EmptyView.</summary>
    public ObservableCollection<BagGroup> Groups { get; } = [];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Routes.Bag, out var bag))
        {
            Bag = (DispatchBag)bag;
        }
    }

    [RelayCommand]
    private void Appearing()
    {
        Bag = open.Current; // The same bag as before, with the limit as it is in Settings now.
        Groups.Clear();
        foreach (var group in Bag.Groups())
        {
            Groups.Add(group);
        }

        CloseBagCommand.NotifyCanExecuteChanged();
        EmptyBagCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private Task ScanAsync() => GuardAsync(() => Routes.GoToAsync(Routes.For(Routes.Scanner, Routes.Purpose, "bag"), (Routes.Bag, Bag)));

    [RelayCommand]
    private void Remove(BagLine line)
    {
        Bag.Remove(line);
        Appearing();
    }

    private bool HasItems() => Bag.Items.Count > 0;

    /// <summary>The closed bag goes to the summary as an object. <c>../</c> puts the summary in place of this page: a closed bag cannot be reopened.</summary>
    [RelayCommand(CanExecute = nameof(HasItems))]
    private Task CloseBagAsync() => GuardAsync(async () =>
    {
        Bag.Close();
        open.Forget();
        await Routes.GoToAsync($"../{Routes.BagSummary}", (Routes.Bag, Bag));
    });

    private bool HasLines() => Groups.Count > 0;

    [RelayCommand(CanExecute = nameof(HasLines))]
    private Task EmptyBagAsync() => GuardAsync(async () =>
    {
        if (await Shell.Current.DisplayAlertAsync("Start again?", "The scans of this bag are forgotten. The shipments do not change.", "Start again", "Keep the bag"))
        {
            open.Forget();
            Bag = open.Current;
            Appearing();
        }
    });
}
