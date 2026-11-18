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
    [NotifyPropertyChangedFor(nameof(SaveButtonText), nameof(FormTitle), nameof(FormSubtitle))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand), nameof(EditSelectedCommand))]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    public partial int PendingCount { get; set; }

    public string SaveButtonText => IsEditing ? "Update work order" : "Add work order";
    public string FormTitle => IsEditing ? "Edit work order" : "New work order";
    public string FormSubtitle => IsEditing ? "Change the details, then save." : "Add the details, then assign the job.";

    private const string FormRoute = "WorkOrderForm";
    private bool _reselecting;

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
        if (value is null || _reselecting)
            return;

        LoadFields(value);
        IsEditing = true;
    }

    private void LoadFields(WorkOrder order)
    {
        EditTitle = order.Title;
        EditDescription = order.Description;
        EditAssignedTo = order.AssignedTo;
        EditStatus = order.Status;
    }

    [RelayCommand]
    private async Task NewOrderAsync()
    {
        ClearForm();
        await Shell.Current.GoToAsync(FormRoute);
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task EditSelectedAsync()
    {
        if (SelectedOrder is null)
            return;

        // Reload in case an earlier edit was abandoned with Back.
        LoadFields(SelectedOrder);
        await Shell.Current.GoToAsync(FormRoute);
    }

    [RelayCommand]
    private async Task BackAsync() => await Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task LoadAsync()
    {
        var selectedId = IsEditing ? SelectedOrder?.Id : null;
        var items = await _database.GetActiveAsync();
        WorkOrders.Clear();
        foreach (var item in items)
            WorkOrders.Add(item);

        // Keep the selection on the reloaded copy of the same order so the card stays checked.
        if (selectedId is not null)
        {
            var match = WorkOrders.FirstOrDefault(w => w.Id == selectedId);
            if (match is null)
            {
                ClearForm();
            }
            else
            {
                // Don't reload the fields: an auto sync can run while the form is open.
                _reselecting = true;
                SelectedOrder = match;
                _reselecting = false;
            }
        }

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
        await Shell.Current.GoToAsync("..");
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

    // Clears the form fields; when editing, the order stays selected so Save still updates it.
    [RelayCommand]
    private void Clear() => ClearFields();

    private void ClearFields()
    {
        EditTitle = string.Empty;
        EditDescription = string.Empty;
        EditAssignedTo = string.Empty;
        EditStatus = "Open";
    }

    private void ClearForm()
    {
        SelectedOrder = null;
        ClearFields();
        IsEditing = false;
    }
}