using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>
/// The shipments list: search, status filter and paging. The API does all three; the app only asks. A dashboard card opens it
/// with <c>//shipments?status=Failed</c>.
/// </summary>
public sealed partial class ShipmentsViewModel : ViewModelBase, IQueryAttributable
{
    /// <summary>The status parameter for the whole list.</summary>
    public const string EveryStatus = "All";

    private const int PageSize = 10;

    private readonly IShipmentDataService _data;

    /// <summary>The search the list shows: the text when Search was last pressed, not what is being typed now.</summary>
    private string? _search;
    private int _page = 1;
    private int _totalPages;

    /// <summary>Counts the calls to <see cref="Show"/>, so an answer that was asked for before the last one is known.</summary>
    private int _shown;

    public ShipmentsViewModel(IShipmentDataService data)
    {
        _data = data;
        Filter(null);
    }

    public ObservableCollection<ShipmentResponse> Shipments { get; } = [];

    public ObservableCollection<StatusFilter> StatusFilters { get; } =
        [new(null), .. Enum.GetValues<ShipmentStatus>().Select(status => new StatusFilter(status))];

    /// <summary>A city or a tracking number, bound two-way to the search box. It counts once Search is pressed.</summary>
    [ObservableProperty]
    public partial string? SearchText { get; set; }

    /// <summary>Bound two-way to the list. It is cleared after each tap, so the same shipment can be opened again.</summary>
    [ObservableProperty]
    public partial ShipmentResponse? SelectedShipment { get; set; }

    /// <summary>For example "Page 2 of 3 · 24 shipments".</summary>
    [ObservableProperty]
    public partial string? PageText { get; private set; }

    protected override IEnumerable<IRelayCommand> BusyCommands =>
        [LoadCommand, SearchCommand, SelectStatusCommand, ClearCommand, PreviousPageCommand, NextPageCommand];

    /// <summary>
    /// Shell calls this before the page appears. The query is emptied afterwards, because Shell keeps it and would give it
    /// again on the way back from a shipment, which would undo a search made since.
    /// </summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (Routes.Text(query, Routes.Status) is { } status)
        {
            Show(Enum.TryParse<ShipmentStatus>(status, out var chosen) ? chosen : null);
            query.Clear();
        }
    }

    [RelayCommand]
    private Task AppearingAsync() => LoadOnAppearingAsync(() => FetchAsync(_page));

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task LoadAsync() => LoadPageAsync(_page);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task SearchAsync()
    {
        _search = SearchText;
        _page = 1;
        return LoadPageAsync(1);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task SelectStatusAsync(StatusFilter chip)
    {
        Filter(chip.Status);
        return LoadPageAsync(1);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task ClearAsync()
    {
        Show(null);
        return LoadPageAsync(1);
    }

    private bool HasPreviousPage() => IsIdle && _page > 1;

    [RelayCommand(CanExecute = nameof(HasPreviousPage))]
    private Task PreviousPageAsync() => LoadPageAsync(_page - 1);

    private bool HasNextPage() => IsIdle && _page < _totalPages;

    [RelayCommand(CanExecute = nameof(HasNextPage))]
    private Task NextPageAsync() => LoadPageAsync(_page + 1);

    [RelayCommand]
    private Task NewShipmentAsync() => GuardAsync(() => Routes.GoToAsync($"//{Routes.NewShipment}"));

    /// <summary>From the list's SelectionChanged event, which also comes when the selection is cleared here.</summary>
    [RelayCommand]
    private Task OpenSelectedAsync() => GuardAsync(async () =>
    {
        if (SelectedShipment is { } shipment)
        {
            SelectedShipment = null;
            await Routes.GoToAsync(Routes.For(Routes.ShipmentDetails, Routes.TrackingNumber, shipment.TrackingNumber));
        }
    });

    /// <summary>Starts again with one status, or all of them, and no search. The next load uses it.</summary>
    private void Show(ShipmentStatus? status)
    {
        _shown++;
        SearchText = null;
        _search = null;
        Filter(status);
    }

    /// <summary>Selects a status chip and goes back to the first page. The search stays.</summary>
    private void Filter(ShipmentStatus? status)
    {
        _page = 1;
        foreach (var filter in StatusFilters)
        {
            filter.IsSelected = filter.Status == status;
        }
    }

    private Task LoadPageAsync(int page) => RunAsync(() => FetchAsync(page));

    private async Task FetchAsync(int page)
    {
        var shown = _shown;
        var status = StatusFilters.First(filter => filter.IsSelected).Status;
        var answer = await _data.GetShipmentsAsync(new ShipmentQuery(_search, status, page, PageSize));

        // After a delete the page asked for may no longer exist. Show the last one that does.
        if (answer.Items.Count == 0 && answer.TotalPages > 0)
        {
            answer = await _data.GetShipmentsAsync(new ShipmentQuery(_search, status, answer.TotalPages, PageSize));
        }

        // A dashboard card chose another list while this answer was on its way. AppearingCommand loads that one next.
        if (shown != _shown)
        {
            return;
        }

        Shipments.Clear();
        foreach (var shipment in answer.Items)
        {
            Shipments.Add(shipment);
        }

        _page = answer.Page;
        _totalPages = answer.TotalPages;
        PageText = answer.TotalCount == 0
            ? "No shipments"
            : $"Page {_page} of {_totalPages} · {answer.TotalCount} {(answer.TotalCount == 1 ? "shipment" : "shipments")}";
    }
}
