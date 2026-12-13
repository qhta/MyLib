using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Qhta.WPF.PropertyGrid
{
  /// <summary>Provides an attached behavior for sizing a data grid's columns when it loads.</summary>
  public class DataGridExtensions
  {
    /// <summary>Identifies the LastColumnFill attached dependency property.</summary>
    public static readonly DependencyProperty LastColumnFillProperty = DependencyProperty.RegisterAttached("LastColumnFill", typeof(bool), typeof(DataGridExtensions), new PropertyMetadata(default(bool), OnLastColumnFillChanged));

    /// <summary>Sets the LastColumnFill attached property for a data grid.</summary>
    /// <param name="element">The data grid.</param>
    /// <param name="value">The attached property value.</param>
    public static void SetLastColumnFill(DataGrid element, bool value)
    {
      element.SetValue(LastColumnFillProperty, value);
    }

    /// <summary>Gets the LastColumnFill attached property for a data grid.</summary>
    /// <param name="element">The data grid.</param>
    /// <returns>The attached property value.</returns>
    public static bool GetLastColumnFill(DataGrid element)
    {
      return (bool)element.GetValue(LastColumnFillProperty);
    }

    private static void OnLastColumnFillChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
      var dataGrid = d as DataGrid;
      if (dataGrid == null) return;

      dataGrid.Loaded -= OnDataGridLoaded;
      dataGrid.Loaded += OnDataGridLoaded;
    }

    private static void OnDataGridLoaded(object sender, RoutedEventArgs e)
    {
      var dataGrid = sender as DataGrid;
      if (dataGrid == null) return;

      var lastColumn = dataGrid.Columns.LastOrDefault();
      if (lastColumn != null)
        lastColumn.Width = new DataGridLength(1, DataGridLengthUnitType.Star);

      // Autofit all other columns
      foreach (var column in dataGrid.Columns)
      {
        if (column == lastColumn) break;

        double beforeWidth = column.ActualWidth;
        column.Width = new DataGridLength(1, DataGridLengthUnitType.SizeToCells);
        double sizeCellsWidth = column.ActualWidth;
        column.Width = new DataGridLength(1, DataGridLengthUnitType.SizeToHeader);
        double sizeHeaderWidth = column.ActualWidth;
        column.MinWidth = Math.Max(beforeWidth, Math.Max(sizeCellsWidth, sizeHeaderWidth));
      }
    }
  }
}
