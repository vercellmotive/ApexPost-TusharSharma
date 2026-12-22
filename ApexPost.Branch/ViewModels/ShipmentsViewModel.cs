using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Mvvm;
using ApexPost.Branch.Services;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>The shipments list: search, status filter and paging. The API does all three; the app only asks.</summary>
public sealed class ShipmentsViewModel : ViewModelBase
{
    private const int PageSize = 10;

    private readonly IShipmentDataService _data;
    private int _page = 1;
    private int _totalPages;

    public ShipmentsViewModel(IShipmentDataService data)
    {
        _data = data;
        LoadCommand = BusyCommand(() => LoadAsync(_page));
        SearchCommand = BusyCommand(() => LoadAsync(1));
        SelectStatusCommand = BusyCommand(chip =>
        {
            Filter(((StatusFilter)chip!).Status);
            return LoadAsync(1);
        });
        ClearCommand = BusyCommand(() =>
        {
            SearchText = null;
            Filter(null);
            return LoadAsync(1);
        });
        PreviousPageCommand = BusyCommand(() => LoadAsync(_page - 1), () => _page > 1);
        NextPageCommand = BusyCommand(() => LoadAsync(_page + 1), () => _page < _totalPages);
        OpenShipmentCommand = new AsyncRelayCommand(OpenShipmentAsync);
        NewShipmentCommand = new AsyncRelayCommand(() => Routes.GoToAsync(Routes.NewShipment));
        Filter(null);
    }

    public ObservableCollection<ShipmentResponse> Shipments { get; } = [];

    public ObservableCollection<StatusFilter> StatusFilters { get; } =
        [new(null), .. Enum.GetValues<ShipmentStatus>().Select(status => new StatusFilter(status))];

    /// <summary>A city or a tracking number, bound two-way to the search box.</summary>
    public string? SearchText
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Bound two-way to the list. It is cleared after each tap, so the same shipment can be opened again.</summary>
    public ShipmentResponse? SelectedShipment
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>For example "Page 2 of 3 · 24 shipments".</summary>
    public string? PageText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    public AsyncRelayCommand LoadCommand { get; }

    public AsyncRelayCommand SearchCommand { get; }

    public AsyncRelayCommand SelectStatusCommand { get; }

    public AsyncRelayCommand ClearCommand { get; }

    public AsyncRelayCommand PreviousPageCommand { get; }

    public AsyncRelayCommand NextPageCommand { get; }

    public AsyncRelayCommand OpenShipmentCommand { get; }

    public AsyncRelayCommand NewShipmentCommand { get; }

    /// <summary>Selects a status chip and goes back to the first page. The next load uses it.</summary>
    public void Filter(ShipmentStatus? status)
    {
        _page = 1;
        foreach (var filter in StatusFilters)
        {
            filter.IsSelected = filter.Status == status;
        }
    }

    private Task LoadAsync(int page) => RunAsync(async () =>
    {
        var status = StatusFilters.First(filter => filter.IsSelected).Status;
        var answer = await _data.GetShipmentsAsync(new ShipmentQuery(SearchText, status, page, PageSize));

        // After a delete the page asked for may no longer exist. Show the last one that does.
        if (answer.Items.Count == 0 && answer.TotalPages > 0)
        {
            answer = await _data.GetShipmentsAsync(new ShipmentQuery(SearchText, status, answer.TotalPages, PageSize));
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
    });

    private async Task OpenShipmentAsync(object? selected)
    {
        // Clearing the selection below raises the command again with nothing selected.
        if (selected is not ShipmentResponse shipment)
        {
            return;
        }

        SelectedShipment = null;
        await Shell.Current.Navigation.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(_data, shipment)));
    }
}
