using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkSync.App.Models;
using WorkSync.App.Services;

namespace WorkSync.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly WorkOrderDatabase _database;
    private readonly SyncService _sync;

    public ObservableCollection<WorkOrder> WorkOrders { get; } = new();
    public List<string> Statuses { get; } = ["Open", "In Progress", "Completed"];

    [ObservableProperty]
    public partial WorkOrder? SelectedOrder { get; set; }

    [ObservableProperty]
    public partial string? EditTitle { get; set; }

    [ObservableProperty]
    public partial string? EditDescription { get; set; }

    [ObservableProperty]
    public partial string? EditAssignedTo { get; set; }

    [ObservableProperty]
    public partial string? EditStatus { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveButtonText))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    public partial int PendingCount { get; set; }

    public string SaveButtonText => IsEditing ? "Update" : "Add";

    public MainViewModel(WorkOrderDatabase database, SyncService sync)
    {
        _database = database;
        _sync = sync;
        EditStatus = "Open";
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () => await AutoSyncAsync("connection changed"));
    }

    public async Task AutoSyncAsync(string reason)
    {
        SyncStatus = $"Auto sync ({reason})...";
        var result = await _sync.SyncAllAsync();
        SyncStatus = $"Auto sync ({reason}) at {DateTime.Now:h:mm:ss tt}: {result}";
        await LoadAsync();
    }

    [ObservableProperty]
    public partial string? SyncStatus { get; set; }

    [RelayCommand]
    private async Task SyncNowAsync()
    {
        SyncStatus = "Syncing...";
        SyncStatus = await _sync.SyncAllAsync();
        await LoadAsync();
    }

    partial void OnSelectedOrderChanged(WorkOrder? value)
    {
        if (value is null)
            return;

        EditTitle = value.Title;
        EditDescription = value.Description;
        EditAssignedTo = value.AssignedTo;
        EditStatus = value.Status;
        IsEditing = true;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        var items = await _database.GetActiveAsync();
        WorkOrders.Clear();
        foreach (var item in items)
            WorkOrders.Add(item);

        PendingCount = await _database.GetPendingCountAsync();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(EditTitle))
            return;

        if (IsEditing && SelectedOrder is not null)
        {
            var order = SelectedOrder;
            order.Title = EditTitle.Trim();
            order.Description = EditDescription?.Trim() ?? string.Empty;
            order.AssignedTo = EditAssignedTo?.Trim() ?? string.Empty;
            order.Status = EditStatus ?? "Open";
            await _database.UpdateAsync(order);
        }
        else
        {
            await _database.CreateAsync(new WorkOrder
            {
                Title = EditTitle.Trim(),
                Description = EditDescription?.Trim() ?? string.Empty,
                AssignedTo = EditAssignedTo?.Trim() ?? string.Empty,
                Status = EditStatus ?? "Open"
            });
        }

        ClearForm();
        await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task DeleteAsync()
    {
        if (SelectedOrder is null)
            return;

        await _database.DeleteAsync(SelectedOrder);
        ClearForm();
        await LoadAsync();
    }

    private bool CanDelete() => IsEditing;

    [RelayCommand]
    private void Clear() => ClearForm();

    private void ClearForm()
    {
        SelectedOrder = null;
        EditTitle = string.Empty;
        EditDescription = string.Empty;
        EditAssignedTo = string.Empty;
        EditStatus = "Open";
        IsEditing = false;
    }
}