using WorkSync.App.ViewModels;

namespace WorkSync.App;

// Shares the MainViewModel singleton with MainPage, so edits made here show up in the list.
public partial class WorkOrderFormPage : ContentPage
{
    public WorkOrderFormPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
