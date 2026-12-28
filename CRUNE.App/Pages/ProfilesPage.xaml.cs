using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace CRUNE.App.Pages;

public sealed partial class ProfilesPage : Page
{
    private MainViewModel? _viewModel;

    public ProfilesPage() => InitializeComponent();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void CreateProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel?.CreateProfile(ProfileName.Text) == true)
            ProfileName.Text = "";
    }

    private async void RemoveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null || sender is not Button { Tag: int index } ||
            _viewModel.ProfileSlots[index].IsEmpty)
            return;

        var dialog = new ContentDialog
        {
            Title = "Remove profile?",
            Content = $"This clears all bindings in “{_viewModel.ProfileSlots[index].Name}”.",
            PrimaryButtonText = "Remove profile",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            RequestedTheme = ActualTheme,
            XamlRoot = XamlRoot
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            _viewModel.RemoveProfile(index);
    }

    private void OpenKreo_Click(object sender, RoutedEventArgs e) => _viewModel?.OpenKreoSoftware();
}
