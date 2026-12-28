using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>UC6: the branches, nearest first. Without a location they are in the order of their cities.</summary>
public sealed partial class BranchFinderViewModel(BranchDirectory directory, LocationService location) : ViewModelBase
{
    public ObservableCollection<BranchDistance> Branches { get; } = [];

    /// <summary>Bound two-way to the list. The card at the bottom shows it.</summary>
    [ObservableProperty]
    public partial BranchDistance? Selected { get; set; }

    [ObservableProperty]
    public partial LocationFix? Here { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands => [LocateCommand];

    /// <summary>The list first, so there is something to see while the device looks for its place, or when it finds none.</summary>
    [RelayCommand]
    private async Task AppearingAsync()
    {
        if (Branches.Count == 0)
        {
            await GuardAsync(async () => Show((await directory.GetAsync()).OrderBy(branch => branch.City).Select(branch => new BranchDistance(branch, null))));
            await LocateAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task LocateAsync() => RunAsync(async () =>
    {
        Here = await location.GetAsync();
        var place = Here.Place;
        Show((await directory.GetAsync())
            .Select(branch => new BranchDistance(branch, BranchDirectory.MetresBetween(place, branch.Place)))
            .OrderBy(branch => branch.Metres));
    });

    [RelayCommand]
    private void CloseDetails() => Selected = null;

    private void Show(IEnumerable<BranchDistance> branches)
    {
        Selected = null;
        Branches.Clear();
        foreach (var branch in branches)
        {
            Branches.Add(branch);
        }
    }
}
