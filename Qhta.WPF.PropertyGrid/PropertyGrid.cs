using Qhta.WPF.Converters;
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
  public class PropertyGrid : DataGrid
  {
    public static readonly DependencyProperty IsSortableProperty = DependencyProperty.Register(
      nameof(IsSortable), typeof(bool), typeof(PropertyGrid), new PropertyMetadata(false, OnIsSortableChanged));

    public bool IsSortable
    {
      get => (bool)GetValue(IsSortableProperty);
      set => SetValue(IsSortableProperty, value);
    }

    private static void OnIsSortableChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
    {
      if (dependencyObject is PropertyGrid grid && grid.ItemsSource != null)
        PropertiesCollectionViewModel.ApplySorting(grid.ItemsSource, (bool)args.NewValue);
    }

    public DataGridTextColumn? NameColumn { get; private set; }

    public DataGridTemplateColumn? ValueColumn { get; private set; }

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
    public PropertyTemplateSelector? _TemplateSelector;

    public PropertyGrid()
    {
      SetColumns();
    }

    private void SetColumns()
    {
      Columns.Clear();
      NameColumn = new DataGridTextColumn();
      NameColumn.Header = "Name";
      var nameBinding = new Binding("DisplayName");
      nameBinding.Converter = DisplayNameConverter = new CamelStringConverter();
      NameColumn.Binding = nameBinding;
      NameColumn.IsReadOnly = true;
      NameColumn.Width = 0;

      ValueColumn = new DataGridTemplateColumn();
      ValueColumn.Header = "Value";
      ValueColumn.Width = new DataGridLength(1, DataGridLengthUnitType.Star);

      TemplateSelector = new PropertyTemplateSelector(this);
      Columns.Add(NameColumn);
      Columns.Add(ValueColumn);
    }
    private IValueConverter? DisplayNameConverter;

    public override void OnApplyTemplate()
    {
      base.OnApplyTemplate();
      SetBinding(ItemsSourceProperty, new Binding());
      if (NameColumn != null)
        NameColumn.CellStyle = FindResource("PropertyGrid.NameCellStyle") as Style;
      if (ValueColumn != null)
        ValueColumn.CellStyle = FindResource("PropertyGrid.ValueCellStyle") as Style;
    }

    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
      base.OnItemsSourceChanged(oldValue, newValue);
      if (newValue != null && IsSortable)
        PropertiesCollectionViewModel.ApplySorting(newValue, true);
    }

    private const double TreeIndent = 20;
    private double nameColumnWidth = 0;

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

      var viewModel = args.Row.DataContext as IPropertyViewModel;
      if (viewModel != null)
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
