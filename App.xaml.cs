namespace AdvancedAccounting;

public partial class App : Application
{
	private readonly AdvancedAccounting.Modules.Core.Services.IWindowService
		_windowService;
	private readonly AdvancedAccounting.Modules.Core.Services.StartupState
		_startupState;
	private readonly AdvancedAccounting.Modules.Core.Services.LanguageService
		_languageService;
	private readonly AdvancedAccounting.Modules.Core.Services.IAuthenticationService
		_authenticationService;

	public App(
		AdvancedAccounting.Modules.Core.Services.IWindowService windowService,
		AdvancedAccounting.Modules.Core.Services.StartupState startupState,
		AdvancedAccounting.Modules.Core.Services.LanguageService languageService,
		AdvancedAccounting.Modules.Core.Services.IAuthenticationService
			authenticationService)
	{
		InitializeComponent();
		_windowService = windowService;
		_startupState = startupState;
		_languageService = languageService;
		_authenticationService = authenticationService;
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

		window.Created += async (_, _) =>
		{
			if (!_startupState.HasDatabaseError)
			{
				return;
			}

			try
			{
				var page = window.Page;

				if (page is null)
				{
					return;
				}

				var diagnosticSuffix =
					string.IsNullOrWhiteSpace(
						_startupState.DiagnosticLogPath)
						? string.Empty
						: $"{Environment.NewLine}{Environment.NewLine}" +
						  $"{_languageService.T("DiagnosticLog")}: " +
						  _startupState.DiagnosticLogPath;

				await page.DisplayAlert(
					_languageService.T("StartupRecoveryTitle"),
					_languageService.T("StartupRecoveryMessage") +
					diagnosticSuffix,
					_languageService.T("Close"));
			}
			catch (Exception exception)
			{
				System.Diagnostics.Debug.WriteLine(
					$"Recovery alert failed: {exception}");
			}
		};

		window.Destroying += (_, _) =>
		{
			try
			{
				Task.Run(() =>
						_authenticationService.LogoutAsync())
					.GetAwaiter()
					.GetResult();
			}
			catch (Exception exception)
			{
				System.Diagnostics.Debug.WriteLine(
					$"Attendance logout failed: {exception}");
			}
		};

		return window;
	}
}
