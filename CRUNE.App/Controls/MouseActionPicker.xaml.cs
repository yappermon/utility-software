using System.ComponentModel;
using CRUNE.App.Services;
using CRUNE.App.ViewModels;
using CRUNE.Core.Configuration;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace CRUNE.App.Controls;

/// <summary>
/// Fixed, always-visible action picker for the Mouse page trial. It shares the active profile
/// binding view model with the page and never touches the input engine or profile storage.
/// </summary>
public sealed partial class MouseActionPicker : UserControl
{
    public static readonly DependencyProperty SelectedBindingProperty = DependencyProperty.Register(
        nameof(SelectedBinding),
        typeof(MouseBindingViewModel),
        typeof(MouseActionPicker),
        new PropertyMetadata(null, OnSelectedBindingChanged));

    private readonly string _categoryGroupName = "MouseCategory_" + Guid.NewGuid().ToString("N");
    private readonly string _optionGroupName = "MouseOption_" + Guid.NewGuid().ToString("N");
    private readonly IReadOnlyList<string> _categories = ActionCatalog.All
        .Select(action => action.Category)
        .Distinct()
        .ToList();
    private Style? _categoryStyle;
    private Style? _optionStyle;
    private DataTemplate? _optionTemplate;
    private bool _buildingCategories;
    private bool _buildingOptions;
    private bool _isLoaded;
    private string _displayedCategory = "";
    private MouseBindingViewModel? _subscribedBinding;

    public MouseActionPicker()
    {
        InitializeComponent();
        Loaded += (_, _) => _isLoaded = true;
        Unloaded += (_, _) => _isLoaded = false;
        BuildCategories();
    }

    public MouseBindingViewModel? SelectedBinding
    {
        get => (MouseBindingViewModel?)GetValue(SelectedBindingProperty);
        set => SetValue(SelectedBindingProperty, value);
    }

    private static void OnSelectedBindingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (MouseActionPicker)d;
        if (picker._subscribedBinding is not null)
            picker._subscribedBinding.PropertyChanged -= picker.Binding_PropertyChanged;

        picker._subscribedBinding = e.NewValue as MouseBindingViewModel;
        if (picker._subscribedBinding is null)
        {
            picker.ClearSelectionDisplay();
            return;
        }

        picker._subscribedBinding.PropertyChanged += picker.Binding_PropertyChanged;
        picker.UpdateHeader();
        picker.SyncCategoryAndOptions(animate: true);
    }

    private void BuildCategories()
    {
        _categoryStyle ??= Application.Current.Resources["MouseLiquidCategoryRadioStyle"] as Style;
        if (_categoryStyle is null)
            return;

        for (var index = 0; index < _categories.Count; index++)
        {
            var category = _categories[index];
            CategoryHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var radio = new RadioButton
            {
                Content = category,
                Style = _categoryStyle,
                GroupName = _categoryGroupName,
                Tag = category,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                MinWidth = 0
            };
            AutomationProperties.SetName(radio, category + " actions");
            radio.Checked += Category_Checked;
            radio.PointerEntered += Category_PointerEntered;
            radio.PointerExited += Category_PointerExited;
            Grid.SetColumn(radio, index);
            CategoryHost.Children.Add(radio);
        }
    }

    private void Binding_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateHeader();
        if (e.PropertyName == nameof(MouseBindingViewModel.Action))
            SyncCategoryAndOptions(animate: true);
    }

    private void UpdateHeader()
    {
        var binding = _subscribedBinding;
        if (binding is null)
        {
            BadgeText.Text = "?";
            NameText.Text = "Select a mouse button";
            ActionText.Text = "No button selected";
            ActionMetaText.Text = "";
            return;
        }

        BadgeText.Text = binding.BadgeText;
        NameText.Text = binding.Name;
        ActionText.Text = binding.ActionTitle;
        ActionMetaText.Text = binding.ActionMeta;
        AutomationProperties.SetName(HeaderRoot, $"{binding.Name}: {binding.ActionTitle}");
    }

    private void ClearSelectionDisplay()
    {
        _displayedCategory = "";
        _buildingCategories = true;
        try
        {
            foreach (var radio in CategoryHost.Children.OfType<RadioButton>())
                radio.IsChecked = false;
        }
        finally
        {
            _buildingCategories = false;
        }

        _buildingOptions = true;
        try
        {
            OptionsHost.Children.Clear();
            OptionsHost.RowDefinitions.Clear();
        }
        finally
        {
            _buildingOptions = false;
        }

        UpdateHeader();
    }

    private void SyncCategoryAndOptions(bool animate)
    {
        var binding = _subscribedBinding;
        if (binding is null)
            return;

        var category = ActionCatalog.Get(binding.Action).Category;
        if (!string.Equals(_displayedCategory, category, StringComparison.Ordinal))
        {
            _displayedCategory = category;
            SelectCategory(category);
            BuildOptions(category, animate);
        }
        else
        {
            UpdateOptionSelection();
        }
    }

    private void SelectCategory(string category)
    {
        _buildingCategories = true;
        try
        {
            foreach (var radio in CategoryHost.Children.OfType<RadioButton>())
                radio.IsChecked = string.Equals(radio.Tag as string, category, StringComparison.Ordinal);
        }
        finally
        {
            _buildingCategories = false;
        }
    }

    private void BuildOptions(string category, bool animate)
    {
        _optionTemplate ??= Resources["MouseActionOptionTemplate"] as DataTemplate;
        _optionStyle ??= Application.Current.Resources["MouseLiquidActionChipStyle"] as Style;
        if (_optionTemplate is null || _optionStyle is null)
            return;

        _buildingOptions = true;
        try
        {
            OptionsHost.Children.Clear();
            OptionsHost.RowDefinitions.Clear();
            OptionsHost.ColumnDefinitions.Clear();
            OptionsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            OptionsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var items = ActionCatalog.All.Where(action => action.Category == category).ToList();
            var rowCount = (items.Count + 1) / 2;
            for (var row = 0; row < rowCount; row++)
                OptionsHost.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (var index = 0; index < items.Count; index++)
            {
                var info = items[index];
                var radio = new RadioButton
                {
                    Content = info,
                    ContentTemplate = _optionTemplate,
                    Style = _optionStyle,
                    GroupName = _optionGroupName + "_" + category,
                    Tag = info,
                    IsChecked = _subscribedBinding?.Action == info.Action,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    MinWidth = 0
                };
                AutomationProperties.SetName(radio, info.Title);
                AutomationProperties.SetHelpText(radio, info.Description);
                ToolTipService.SetToolTip(radio, info.Description);
                radio.Checked += Option_Checked;
                radio.PointerEntered += Option_PointerEntered;
                radio.PointerExited += Option_PointerExited;
                Grid.SetRow(radio, index / 2);
                Grid.SetColumn(radio, index % 2);
                OptionsHost.Children.Add(radio);
            }
        }
        finally
        {
            _buildingOptions = false;
        }

        if (animate && _isLoaded && MotionHelper.AnimationsEnabled)
        {
            OptionsHost.Opacity = 0;
            OptionsTranslate.Y = 6;
            LiquidMotion.AnimateOpacity(OptionsHost, 1, 170);
            LiquidMotion.AnimateTranslateY(OptionsTranslate, 0, 170);
        }
        else
        {
            OptionsHost.Opacity = 1;
            OptionsTranslate.Y = 0;
        }
    }

    private void UpdateOptionSelection()
    {
        _buildingOptions = true;
        try
        {
            foreach (var radio in OptionsHost.Children.OfType<RadioButton>())
            {
                if (radio.Tag is ActionInfo info)
                    radio.IsChecked = info.Action == _subscribedBinding?.Action;
            }
        }
        finally
        {
            _buildingOptions = false;
        }
    }

    private void Category_Checked(object sender, RoutedEventArgs e)
    {
        if (_buildingCategories || sender is not RadioButton { Tag: string category } radio || radio.IsChecked != true)
            return;
        if (string.Equals(_displayedCategory, category, StringComparison.Ordinal))
            return;

        _displayedCategory = category;
        BuildOptions(category, animate: true);
    }

    private void Option_Checked(object sender, RoutedEventArgs e)
    {
        if (_buildingOptions || _subscribedBinding is null ||
            sender is not RadioButton { Tag: ActionInfo info } radio || radio.IsChecked != true)
            return;
        if (_subscribedBinding.Action != info.Action)
            _subscribedBinding.Action = info.Action;
    }

    private void Category_PointerEntered(object sender, PointerRoutedEventArgs e) =>
        SetHover(sender as FrameworkElement, hovered: true, scale: 1.025);

    private void Category_PointerExited(object sender, PointerRoutedEventArgs e) =>
        SetHover(sender as FrameworkElement, hovered: false, scale: 1.0);

    private void Option_PointerEntered(object sender, PointerRoutedEventArgs e) =>
        SetHover(sender as FrameworkElement, hovered: true, scale: 1.012);

    private void Option_PointerExited(object sender, PointerRoutedEventArgs e) =>
        SetHover(sender as FrameworkElement, hovered: false, scale: 1.0);

    private static void SetHover(FrameworkElement? element, bool hovered, double scale)
    {
        if (element is null)
            return;

        if (element.RenderTransform is not ScaleTransform transform)
        {
            transform = new ScaleTransform();
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = transform;
        }

        LiquidMotion.AnimateScale(transform, hovered ? scale : 1.0, hovered ? 180 : 150);
        if (LiquidMotion.FindDescendant<Border>(element, "HoverOverlay") is { } overlay)
            LiquidMotion.AnimateOpacity(overlay, hovered ? 1 : 0, hovered ? 180 : 150);
    }
}
