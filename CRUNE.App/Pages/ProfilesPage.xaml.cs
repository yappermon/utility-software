using CRUNE.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace CRUNE.App.Pages;

public sealed partial class ProfilesPage : Page
{
    private MainViewModel? _viewModel;

    public ProfilesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateResponsiveLayout(ProfilesRoot.ActualWidth);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _viewModel = (MainViewModel)e.Parameter;
        DataContext = _viewModel;
        base.OnNavigatedTo(e);
    }

    private void ProfilesRoot_SizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void UpdateResponsiveLayout(double width)
    {
        var stacked = width < 560;
        if (stacked)
        {
            Grid.SetColumn(CreateCard, 0);
            Grid.SetColumnSpan(CreateCard, 2);
            Grid.SetRow(CreateCard, 0);
            Grid.SetColumn(ResetCard, 0);
            Grid.SetColumnSpan(ResetCard, 2);
            Grid.SetRow(ResetCard, 1);
        }
        else
        {
            Grid.SetColumn(CreateCard, 0);
            Grid.SetColumnSpan(CreateCard, 1);
            Grid.SetRow(CreateCard, 0);
            Grid.SetColumn(ResetCard, 1);
            Grid.SetColumnSpan(ResetCard, 1);
            Grid.SetRow(ResetCard, 0);
        }

        SavedProfilesHeaderGrid.RowSpacing = stacked ? 8 : 0;
        Grid.SetRow(SavedProfilesHeaderText, 0);
        Grid.SetColumn(SavedProfilesHeaderText, 0);
        Grid.SetColumnSpan(SavedProfilesHeaderText, stacked ? 2 : 1);
        Grid.SetRow(SavedProfilesCountBadge, stacked ? 1 : 0);
        Grid.SetColumn(SavedProfilesCountBadge, stacked ? 0 : 1);
        SavedProfilesCountBadge.HorizontalAlignment = stacked ? HorizontalAlignment.Left : HorizontalAlignment.Right;
    }

    private void CreateProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel?.CreateProfile(ProfileName.Text) == true)
            ProfileName.Text = "";
    }

    private void ProfileName_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
            return;
        e.Handled = true;
        CreateProfile_Click(sender, e);
    }

    private async void RemoveProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel is null || sender is not Button { Tag: int index } ||
            index is < 0 or >= 4 || _viewModel.ProfileSlots[index].IsEmpty)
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
}
