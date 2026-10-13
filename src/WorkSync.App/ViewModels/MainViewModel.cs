using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WorkSync.App.Models;
using WorkSync.App.Services;

namespace WorkSync.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly WorkOrderDatabase _database;

    public ObservableCollection<WorkOrder> WorkOrders { get; } = new();

    [ObservableProperty]
    public partial string? NewTitle { get; set; }

    public MainViewModel(WorkOrderDatabase database)
    {
        _database = database;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        var items = await _database.GetActiveAsync();
        WorkOrders.Clear();
        foreach (var item in items)
            WorkOrders.Add(item);
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTitle))
            return;

        await _database.SaveAsync(new WorkOrder { Title = NewTitle.Trim() });
        NewTitle = string.Empty;
        await LoadAsync();
    }
}