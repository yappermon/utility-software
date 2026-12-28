using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class KeyboardPage : Page
{
    private MainViewModel? _viewModel;

    public KeyboardPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void AddKey_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (_viewModel is null) return;
        _viewModel.IsCapturingKey = true;
        Focus(FocusState.Programmatic);
    }

    private void Page_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_viewModel?.IsCapturingKey != true)
            return;
        e.Handled = true;
        _viewModel.HandleKeyCapture(e.Key);
    }
}
