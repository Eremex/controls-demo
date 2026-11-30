using Avalonia.Styling;

using DemoCenter.ProductsData;
using DemoCenter.ViewModels;
using DemoCenter.Views;

using Eremex.AvaloniaUI.Controls.TreeList;

namespace DemoCenter.Wasm.Tests;

/// <summary>
/// Deep links: <c>?group=...&amp;page=...</c> (and the <c>?path=Group/Page</c> form) must open the
/// requested module in the web demo and reveal it in the tree.
/// </summary>
public class StartupDeepLinkTests
{
	private static MainViewModel NewViewModel() => new(ThemeVariant.Light);

	private static PageInfo Resolve(string query) => App.ResolveStartupPage(NewViewModel(), query);

	[Fact]
	public void ResolvesGroupAndPageByName()
	{
		var page = Resolve("?group=Samples&page=Mortgage%20calculator");

		Assert.NotNull(page);
		Assert.Equal("Mortgage calculator", page!.Name);
	}

	[Fact]
	public void MatchesNamesAndTitlesCaseInsensitively()
	{
		var byName = Resolve("?group=samples&page=MORTGAGE%20CALCULATOR");
		var byTitle = Resolve("?group=SAMPLES&page=Mortgage%20Calculator");

		Assert.NotNull(byName);
		Assert.NotNull(byTitle);
		Assert.Equal(byName!.Name, byTitle!.Name);
	}

	[Fact]
	public void ResolvesPathForm()
	{
		var page = Resolve("?path=Data%20Grid%2FGrouping");

		Assert.NotNull(page);
		Assert.Equal("Grouping", page!.Name);
	}

	[Fact]
	public void DecodesAmpersandInPageName()
	{
		var page = Resolve("?group=Data%20Grid&page=Filter%20%26%20Search");

		Assert.NotNull(page);
		Assert.Equal("Filter & Search", page!.Name);
	}

	[Fact]
	public void ResolvesFirstPageWhenOnlyGroupIsGiven()
	{
		var page = Resolve("?group=Data%20Grid");
		var group = Products.GetOrCreate().OfType<GroupInfo>().First(x => x.Title == "Data Grid");

		Assert.NotNull(page);
		Assert.Equal(group.Pages.First(x => x.ShowInWeb).Name, page!.Name);
	}

	[Fact]
	public void UnknownGroupOrPageResolvesToNull()
	{
		Assert.Null(Resolve("?group=No%20Such%20Group&page=Grouping"));
		Assert.Null(Resolve("?group=Data%20Grid&page=No%20Such%20Page"));
	}

	[Fact]
	public void DesktopOnlyPageDoesNotResolveInWeb()
	{
		Assert.True(App.IsWebApp, "The application must be running on the browser backend.");

		Assert.Null(Resolve("?group=Bars%20and%20Docking&page=IDE%20Layout"));
		Assert.Null(Resolve("?group=Data%20Grid&page=Drag%20%26%20Drop"));
	}

	[Fact]
	public void EmptyQueryResolvesToNull()
	{
		Assert.Null(Resolve(""));
		Assert.Null(Resolve("?"));
		Assert.Null(Resolve("?foo=bar"));
	}

	[Fact]
	public void EmptyParameterValuesFallBackToTheDefaultPage()
	{
		// Same as opening the demo without a link: the first available page is selected.
		var page = Resolve("?group=&page=");
		var first = Products.GetOrCreate().OfType<GroupInfo>()
			.SelectMany(x => x.Pages)
			.First(x => x.ShowInWeb);

		Assert.NotNull(page);
		Assert.Equal(first.Name, page!.Name);
	}

	/// <summary>
	/// End-to-end within the running app: the selection happens, the page view appears and
	/// its group is expanded in the tree, as if the browser had been opened with the link.
	/// </summary>
	[Fact]
	public async Task SelectProductOnLoadOpensPageAndExpandsGroup()
	{
		var page = Resolve("?group=Samples&page=Mortgage%20calculator");
		Assert.NotNull(page);

		var viewModel = DemoApp.MainViewModel();
		var view = Assert.IsType<MainView>(DemoApp.MainView());
		view.SelectProductOnLoad(page!);

		await DemoApp.Settle();

		Assert.Same(page, viewModel.CurrentProductItem);
		Assert.NotNull(viewModel.CurrentProductItemViewModel);
		Assert.Contains(
			"MortgageCalculator",
			viewModel.CurrentProductItemViewModel!.GetType().Name,
			StringComparison.Ordinal);

		var group = viewModel.Products.OfType<GroupInfo>().First(x => x.Pages.Contains(page!));
		var groupIndex = viewModel.Products.IndexOf(group);
		var tree = DemoApp.Descendants(view).OfType<TreeViewControl>().First();
		Assert.InRange(groupIndex, 0, tree.Nodes.Count - 1);
		Assert.True(tree.Nodes[groupIndex].IsExpanded, "The group of the requested page must be expanded.");
	}
}
