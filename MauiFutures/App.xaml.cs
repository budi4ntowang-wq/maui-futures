namespace MauiFutures;

public partial class App : Application
{
    private IServiceProvider? _services;
    
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        if (activationState?.Context?.Services is IServiceProvider services)
        {
            _services = services;
            var mainPage = services.GetRequiredService<MainPage>();
            return new Window(mainPage);
        }
        
        return new Window(new MainPage(
            new Services.HttpService(),
            new Services.AiService(new Services.HttpService(), new Services.BinanceService(new Services.HttpService())),
            new Services.HttpService()));
    }
}
