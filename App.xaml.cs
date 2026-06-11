namespace AdvancedAccounting;

public partial class App : Application
{
	private readonly AdvancedAccounting.Modules.Core.Services.IWindowService
		_windowService;

	public App(
		AdvancedAccounting.Modules.Core.Services.IWindowService windowService)
	{
		InitializeComponent();
		_windowService = windowService;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage())
		{
			Title = "AdvancedAccounting",
			Width = 1280,
			Height = 800,
			MinimumWidth = 1280,
			MinimumHeight = 800
		};

		_windowService.Attach(window);
		return window;
	}
}
