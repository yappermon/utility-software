using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class OverviewPage : Page
{
    public OverviewPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        DataContext = (MainViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
