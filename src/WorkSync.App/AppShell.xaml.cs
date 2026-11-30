namespace WorkSync.App;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute("WorkOrderForm", typeof(WorkOrderFormPage));
	}
}
