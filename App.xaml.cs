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
	private readonly AdvancedAccounting.Modules.Core.Services.ApplicationStartupService
		_applicationStartupService;

	public App(
		AdvancedAccounting.Modules.Core.Services.IWindowService windowService,
		AdvancedAccounting.Modules.Core.Services.StartupState startupState,
		AdvancedAccounting.Modules.Core.Services.LanguageService languageService,
		AdvancedAccounting.Modules.Core.Services.IAuthenticationService
			authenticationService,
		AdvancedAccounting.Modules.Core.Services.ApplicationStartupService
			applicationStartupService)
	{
		InitializeComponent();
		_windowService = windowService;
		_startupState = startupState;
		_languageService = languageService;
		_authenticationService = authenticationService;
		_applicationStartupService = applicationStartupService;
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

		window.Created += (_, _) =>
		{
			_windowService.Attach(window);
			_ = InitializeApplicationAsync(window);
		};

		window.Destroying += (_, _) =>
		{
			_ = CloseSessionOnShutdownAsync();
		};

		return window;
	}

	private async Task InitializeApplicationAsync(Window window)
	{
		try
		{
			await _applicationStartupService.StartAsync();

			if (!_startupState.HasDatabaseError)
			{
				return;
			}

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
				$"Application initialization failed: {exception}");
		}
	}

	private async Task CloseSessionOnShutdownAsync()
	{
		try
		{
			if (_authenticationService.IsAuthenticated)
			{
				await _authenticationService.LogoutAsync();
			}
		}
		catch (Exception exception)
		{
			System.Diagnostics.Debug.WriteLine(
				$"Attendance logout failed: {exception}");
		}
	}
}
