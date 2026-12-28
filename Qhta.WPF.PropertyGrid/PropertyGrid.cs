using Qhta.WPF.Converters;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Qhta.TextUtils;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>A data grid for displaying and editing property view models, including nested properties.</summary>
  public class PropertyGrid : DataGrid
  {
    /// <summary>Identifies the command used by an <see cref="ActionButton"/> to perform its <see cref="PropertyAction"/>.</summary>
    public static readonly RoutedUICommand ActionCommand = new RoutedUICommand(
      PropertyGridStrings.ResetToDefault, nameof(ActionCommand), typeof(PropertyGrid));

    /// <summary>Identifies the command that toggles alphabetic sorting of properties (<see cref="IsSortable"/>).</summary>
    /// <remarks>Use a button with this command and set its CommandTarget to the grid.</remarks>
    public static readonly RoutedUICommand SortCommand = new RoutedUICommand(
      PropertyGridStrings.SortAlphabetically, nameof(SortCommand), typeof(PropertyGrid));

    /// <summary>Identifies the command that toggles grouping of properties by category (<see cref="IsCategoryView"/>).</summary>
    /// <remarks>Use a button with this command and set its CommandTarget to the grid.</remarks>
    public static readonly RoutedUICommand CategoryViewCommand = new RoutedUICommand(
      PropertyGridStrings.CategoryView, nameof(CategoryViewCommand), typeof(PropertyGrid));

    /// <summary>Identifies the <see cref="EnableDefaultValue"/> dependency property.</summary>
    public static readonly DependencyProperty EnableDefaultValueProperty = DependencyProperty.Register(
      nameof(EnableDefaultValue), typeof(bool), typeof(PropertyGrid),
      new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits, OnEnableDefaultValueChanged));

    /// <summary>Gets or sets whether to show the reset-to-default column.</summary>
    /// <remarks>The value is inherited by nested property grids.</remarks>
    public bool EnableDefaultValue
    {
      get => (bool)GetValue(EnableDefaultValueProperty);
      set => SetValue(EnableDefaultValueProperty, value);
    }

    private static void OnEnableDefaultValueChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
      var grid = (PropertyGrid)dependencyObject;
      if (grid.DefaultValueColumn != null)
        grid.DefaultValueColumn.Visibility = (bool)args.NewValue ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Identifies the <see cref="IsSortable"/> dependency property.</summary>
    public static readonly DependencyProperty IsSortableProperty = DependencyProperty.Register(
      nameof(IsSortable), typeof(bool), typeof(PropertyGrid), new PropertyMetadata(false, OnIsSortableChanged));

    /// <summary>Gets or sets whether the items view is sorted by property display name.</summary>
    public bool IsSortable
    {
      get => (bool)GetValue(IsSortableProperty);
      set => SetValue(IsSortableProperty, value);
    }

    private static void OnIsSortableChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
      if (dependencyObject is PropertyGrid grid)
        grid.ApplyView();
    }

    /// <summary>Identifies the <see cref="IsCategoryView"/> dependency property.</summary>
    public static readonly DependencyProperty IsCategoryViewProperty = DependencyProperty.Register(
      nameof(IsCategoryView), typeof(bool), typeof(PropertyGrid), new PropertyMetadata(false, OnIsCategoryViewChanged));

    /// <summary>Gets or sets whether properties are grouped into collapsible categories.</summary>
    public bool IsCategoryView
    {
      get => (bool)GetValue(IsCategoryViewProperty);
      set => SetValue(IsCategoryViewProperty, value);
    }

    private static void OnIsCategoryViewChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
      if (dependencyObject is PropertyGrid grid)
        grid.ApplyView();
    }

    private static readonly DependencyPropertyKey HasCategoriesPropertyKey = DependencyProperty.RegisterReadOnly(
      nameof(HasCategories), typeof(bool), typeof(PropertyGrid), new PropertyMetadata(false));

    /// <summary>Identifies the <see cref="HasCategories"/> dependency property.</summary>
    public static readonly DependencyProperty HasCategoriesProperty = HasCategoriesPropertyKey.DependencyProperty;

    /// <summary>Gets whether any displayed property has a category.</summary>
    public bool HasCategories => (bool)GetValue(HasCategoriesProperty);

    private void ApplyView()
    {
      if (ItemsSource != null)
        PropertiesCollectionViewModel.ApplyView(ItemsSource, IsSortable, IsCategoryView);
    }

    private void UpdateHasCategories()
    {
      var has = ItemsSource != null && ItemsSource.OfType<IPropertyViewModel>().Any(p => !string.IsNullOrWhiteSpace(p.Category));
      SetValue(HasCategoriesPropertyKey, has);
    }

    private void OnItemsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => UpdateHasCategories();

    /// <summary>Gets the column displaying property names.</summary>
    public DataGridTextColumn? NameColumn { get; private set; }

    /// <summary>Gets the column displaying property values and editors.</summary>
    public DataGridTemplateColumn? ValueColumn { get; private set; }

    /// <summary>Gets the optional reset-to-default column.</summary>
    public DataGridTemplateColumn? DefaultValueColumn { get; private set; }

    /// <summary>Gets or sets the selector used to choose value templates.</summary>
    public PropertyTemplateSelector? TemplateSelector
    {
      get => _TemplateSelector;
      set
      {
        if (_TemplateSelector != value)
        {
          _TemplateSelector = value;
          if (ValueColumn != null)
          {
            ValueColumn.CellTemplateSelector = _TemplateSelector;
          }
        }
      }
    }
    /// <summary>Stores the value of <see cref="TemplateSelector"/>.</summary>
    /// <remarks>Set <see cref="TemplateSelector"/> rather than this field to update the value column.</remarks>
    public PropertyTemplateSelector? _TemplateSelector;

    /// <summary>Initializes the grid columns and reset command binding.</summary>
    public PropertyGrid()
    {
      SetColumns();
      CommandBindings.Add(new CommandBinding(ActionCommand, ExecuteAction));
      CommandBindings.Add(new CommandBinding(SortCommand, ExecuteSort));
      CommandBindings.Add(new CommandBinding(CategoryViewCommand, ExecuteCategoryView));
    }

    private void ExecuteCategoryView(object sender, ExecutedRoutedEventArgs args)
    {
      IsCategoryView = !IsCategoryView;
      args.Handled = true;
    }

    private void ExecuteSort(object sender, ExecutedRoutedEventArgs args)
    {
      IsSortable = !IsSortable;
      args.Handled = true;
    }

    private void ExecuteAction(object sender, ExecutedRoutedEventArgs args)
    {
      if (args.OriginalSource is not ActionButton { DataContext: IPropertyViewModel property } button)
        return;
      if (button.Action == PropertyAction.Edit)
      {
        new PropertyEditorWindow(property, this).ShowDialog();
        // Collections are edited in place, so the glyph (empty or not) must be refreshed explicitly.
        if (button.Template?.FindName("EditGlyph", button) is TextBlock glyph)
          BindingOperations.GetBindingExpression(glyph, TextBlock.TextProperty)?.UpdateTarget();
        args.Handled = true;
        return;
      }
      ResetToDefaultValue(button, property, args);
    }

    private void ResetToDefaultValue(ActionButton button, IPropertyViewModel property, ExecutedRoutedEventArgs args)
    {
      if (property.HasDefaultValue && !property.Readonly)
      {
        var binding = button.GetBindingExpression(TagProperty);
        if (binding == null)
          throw new InvalidOperationException(PropertyGridStrings.MissingResetBinding);
        button.SetCurrentValue(TagProperty, property.DefaultValue);
        binding.UpdateSource();
        args.Handled = true;
      }
    }

    private void SetColumns()
    {
      Columns.Clear();
      NameColumn = new DataGridTextColumn();
      NameColumn.Header = PropertyGridStrings.NameHeader;
      var nameBinding = new Binding("DisplayName");
      nameBinding.Converter = DisplayNameConverter = new CamelStringConverter();
      NameColumn.Binding = nameBinding;
      NameColumn.IsReadOnly = true;
      NameColumn.Width = 0;

      ValueColumn = new DataGridTemplateColumn();
      ValueColumn.Header = PropertyGridStrings.ValueHeader;
      ValueColumn.Width = new DataGridLength(1, DataGridLengthUnitType.Star);

      DefaultValueColumn = new DataGridTemplateColumn
      {
        Header = PropertyGridStrings.DefaultHeader,
        Width = DataGridLength.SizeToCells,
        MinWidth = 0,
        IsReadOnly = true,
        Visibility = EnableDefaultValue ? Visibility.Visible : Visibility.Collapsed
      };
      TemplateSelector = new PropertyTemplateSelector(this);
      Columns.Add(NameColumn);
      Columns.Add(ValueColumn);
      Columns.Add(DefaultValueColumn);
    }
    private IValueConverter? DisplayNameConverter;

    /// <summary>Applies the grid template, binds the items source, and assigns column styles and templates.</summary>
    public override void OnApplyTemplate()
    {
      base.OnApplyTemplate();
      SetBinding(ItemsSourceProperty, new Binding());
      if (GroupStyle.Count == 0 && TryFindResource("PropertyGrid.CategoryGroupStyle") is Style groupStyle)
        GroupStyle.Add(new GroupStyle { ContainerStyle = groupStyle });
      if (NameColumn != null)
        NameColumn.CellStyle = FindResource("PropertyGrid.NameCellStyle") as Style;
      if (ValueColumn != null)
        ValueColumn.CellStyle = FindResource("PropertyGrid.ValueCellStyle") as Style;
      if (DefaultValueColumn != null)
      {
        DefaultValueColumn.CellStyle = (Style)FindResource("PropertyGrid.DefaultValueCellStyle");
        DefaultValueColumn.CellTemplate = (DataTemplate)FindResource("PropertyGrid.DefaultValueTemplate");
      }
    }

    /// <summary>Applies the current sorting setting when the items source changes.</summary>
    /// <param name="oldValue">The previous items source.</param>
    /// <param name="newValue">The new items source.</param>
    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
      base.OnItemsSourceChanged(oldValue, newValue);
      if (oldValue is INotifyCollectionChanged oldCollection)
        oldCollection.CollectionChanged -= OnItemsSourceCollectionChanged;
      if (newValue is INotifyCollectionChanged newCollection)
        newCollection.CollectionChanged += OnItemsSourceCollectionChanged;
      UpdateHasCategories();
      if (newValue != null && (IsSortable || IsCategoryView))
        PropertiesCollectionViewModel.ApplyView(newValue, IsSortable, IsCategoryView);
    }

    private const double TreeIndent = 20;
    private double nameColumnWidth = 0;

    /// <summary>Handles left and right arrow keys for composite property rows.</summary>
    /// <param name="e">The keyboard event data.</param>
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
      if ((e.Key == Key.Left || e.Key == Key.Right) &&
          (e.OriginalSource is DataGridCell || e.OriginalSource is System.Windows.Controls.Primitives.ToggleButton { Name: "Expander" }))
      {
        var element = e.OriginalSource as DependencyObject;
        DataGridCell? cell = null;
        DataGridRow? row = null;
        while (element != null && element != this)
        {
          if (element is DataGridCell parentCell)
            cell = parentCell;
          if (element is DataGridRow parentRow)
          {
            row = parentRow;
            break;
          }
          element = VisualTreeHelper.GetParent(element);
        }
        if (row != null && ItemsControl.ItemsControlFromItemContainer(row) == this &&
            cell?.Column == NameColumn && row.Item is IPropertyViewModel { IsComposite: true })
        {
          var expanded = row.DetailsVisibility == Visibility.Visible;
          if (e.Key == Key.Right && !expanded || e.Key == Key.Left && expanded)
          {
            row.DetailsVisibility = expanded ? Visibility.Collapsed : Visibility.Visible;
            e.Handled = true;
            return;
          }
        }
      }
      base.OnPreviewKeyDown(e);
    }

    /// <summary>Aligns nested columns and updates the root name-column width when a row loads.</summary>
    /// <param name="args">The row-loading event data.</param>
    protected override void OnLoadingRow(DataGridRowEventArgs args)
    {
      base.OnLoadingRow(args);
      var root = this;
      var depth = 0;
      for (DependencyObject? parent = VisualTreeHelper.GetParent(this); parent != null; parent = VisualTreeHelper.GetParent(parent))
      {
        if (parent is PropertyGrid ancestor)
        {
          root = ancestor;
          depth++;
        }
      }

      if (depth > 0 && NameColumn != null && root.NameColumn != null &&
          !BindingOperations.IsDataBound(NameColumn, DataGridColumn.WidthProperty))
      {
        BindingOperations.SetBinding(NameColumn, DataGridColumn.WidthProperty, new Binding(nameof(DataGridColumn.Width))
        {
          Source = root.NameColumn,
          Converter = new IndentedColumnWidthConverter(),
          ConverterParameter = depth * TreeIndent,
          Mode = BindingMode.OneWay
        });
      }

      if (depth > 0 && ValueColumn != null && root.ValueColumn != null &&
          !BindingOperations.IsDataBound(ValueColumn, DataGridColumn.WidthProperty))
      {
        BindingOperations.SetBinding(ValueColumn, DataGridColumn.WidthProperty, new Binding(nameof(DataGridColumn.Width))
        {
          Source = root.ValueColumn,
          Converter = new IndentedColumnWidthConverter(),
          ConverterParameter = 0d,
          Mode = BindingMode.OneWay
        });
      }

      if (args.Row.DataContext is IPropertyViewModel viewModel)
      {
        var name = viewModel.DisplayName;
        if (DisplayNameConverter != null)
          name = (string?)DisplayNameConverter.Convert(name, typeof(string), null, CultureInfo.InvariantCulture);
        if (name != null)
        {
          var width = name.TextWidth() + 30 + depth * TreeIndent;
          if (width > root.nameColumnWidth)
          {
            root.nameColumnWidth = width;
            if (root.NameColumn != null)
              root.NameColumn.Width = new DataGridLength(width, DataGridLengthUnitType.Pixel);
          }
        }
      }
    }

  }
}
