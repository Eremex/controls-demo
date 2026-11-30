using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using DemoCenter.ProductsData;
using DemoCenter.ViewModels;
using DemoCenter.Views;
using Eremex.AvaloniaUI.Controls.ApplicationServices;
using Eremex.AvaloniaUI.Controls.Common;
using Eremex.AvaloniaUI.Themes.DeltaDesign;
using System.Globalization;
using System.Reflection;
using System.Web;

namespace DemoCenter;

public class App : Application
{
    static string[] embeddedResources;

    ResourceDictionary densityResources;

    public static bool IsWebApp { get; private set; }

    /// <summary>
    /// Query string passed by the web host (for example "?group=Samples&amp;page=Mortgage%20calculator").
    /// Desktop builds leave it empty.
    /// </summary>
    public static string StartupQuery { get; set; }
    public static VersionInfo Version { get; }
    public static string[] EmbeddedResources => embeddedResources ??= Assembly.GetAssembly(typeof(App)).GetManifestResourceNames();

    static App()
    {
        ApplyCulture(CultureInfo.GetCultureInfo("en-US"));
        Version = new VersionInfo(Assembly.GetAssembly(typeof(MxWindow)));
    }
    public static void ApplyCulture(CultureInfo culture)
    {
        // Without the defaults the browser build keeps the navigator locale on continuations.
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        LoadDensityResources();
        AddGraphics3DStyles();
    }

    /// <summary>
    /// Adds the theme and styles of the 3D controls.
    /// </summary>
    /// <remarks>
    /// Done in code rather than in App.axaml because XAML has no conditional compilation:
    /// a single xmlns pointing at Eremex.Avalonia.Controls3D made that assembly mandatory
    /// for every head, including the browser one, where 3D is not shown anyway. Going
    /// through code lets the web build drop it entirely - together with Silk.NET.Vulkan,
    /// SharpDX and Assimp.
    /// </remarks>
    static void AddGraphics3DStyles()
    {
#if !DEMO_WEB
        Current!.Styles.Add(new Eremex.AvaloniaUI.Themes.Controls3D.Controls3DTheme());
        Current.Styles.Add(new Avalonia.Markup.Xaml.Styling.StyleInclude(new Uri("avares://DemoCenter/Resources/"))
        {
            Source = new Uri("avares://DemoCenter/Resources/Graphics3DStyles.axaml"),
        });
#endif
    }
    /// <summary>
    /// Registers the application services used by the Application Services demo pages.
    /// </summary>
    /// <remarks>
    /// The library only describes the service composition; the host chooses the container.
    /// Here the built-in <see cref="SimpleServiceProvider"/> is used so the demo does not
    /// depend on any particular DI container. Nothing is instantiated until first use,
    /// so the call is safe on platforms without desktop windows.
    /// </remarks>
    static void RegisterApplicationServices()
    {
        var serviceProvider = new SimpleServiceProvider();
        ApplicationServicesContext.RegisterApplicationServices(serviceProvider.AddSingleton);
        ApplicationServicesContext.SetCurrent(serviceProvider);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        RegisterApplicationServices();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(RequestedThemeVariant)
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            IsWebApp = true;
            var viewModel = new MainViewModel(RequestedThemeVariant);
            var view = new MainView
            {
                DataContext = viewModel
            };
            singleViewPlatform.MainView = view;

            var startupPage = ResolveStartupPage(viewModel, StartupQuery);
            if (startupPage != null)
                view.SelectProductOnLoad(startupPage);
        }
        
        base.OnFrameworkInitializationCompleted();
    }

    internal static PageInfo ResolveStartupPage(MainViewModel viewModel, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return null;

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            var key = HttpUtility.UrlDecode(parts[0]);
            var value = parts.Length > 1 ? HttpUtility.UrlDecode(parts[1]) : string.Empty;
            if (!string.IsNullOrEmpty(key))
                values[key] = value;
        }

        if (!values.ContainsKey("group") && !values.ContainsKey("page") && !values.ContainsKey("path"))
            return null;

        values.TryGetValue("group", out var groupName);
        values.TryGetValue("page", out var pageName);
        if (string.IsNullOrEmpty(pageName) && values.TryGetValue("path", out var path))
        {
            var parts = path.Split('/', 2);
            if (parts.Length == 2)
            {
                groupName = parts[0];
                pageName = parts[1];
            }
        }

        var groups = viewModel.Products.OfType<GroupInfo>().ToList();
        if (!string.IsNullOrEmpty(groupName))
            groups = groups.Where(g => Matches(g.Name, groupName) || Matches(g.Title, groupName)).ToList();

        if (IsWebApp)
            groups = groups.Where(g => g.ShowInWeb).ToList();

        IEnumerable<(GroupInfo Group, PageInfo Page)> candidates = groups.SelectMany(
            g => g.Pages.Select(p => (Group: g, Page: p)));

        if (!string.IsNullOrEmpty(pageName))
            candidates = candidates.Where(x => Matches(x.Page.Name, pageName) || Matches(x.Page.Title, pageName));

        if (IsWebApp)
            candidates = candidates.Where(x => x.Page.ShowInWeb);

        return candidates.Select(x => x.Page).FirstOrDefault();
    }

    static bool Matches(string value, string pattern) =>
        string.Equals(value?.Trim(), pattern?.Trim(), StringComparison.OrdinalIgnoreCase);

    void DeltaDesignTheme_PropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
    {
        LoadDensityResources();
    }

    void LoadDensityResources()
    {
        var deltaDesignTheme = Styles.OfType<DeltaDesignTheme>().FirstOrDefault();
        if (deltaDesignTheme == null)
            return;
        int index = Resources.MergedDictionaries.IndexOf(densityResources);
        var uri = new Uri(string.Format("avares://DemoCenter/Resources/DensityResources/{0}.axaml", deltaDesignTheme.Density));
        densityResources = (ResourceDictionary)AvaloniaXamlLoader.Load(uri);
        if (index == -1)
            Resources.MergedDictionaries.Insert(0, densityResources);
        else
            Resources.MergedDictionaries[index] = densityResources;
    }
}
