using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid;

public class PropertiesCollectionViewModel: IPropertiesHostViewModel, INotifyPropertyChanged
{
  private bool isSortable;
  private string? categoryFilter;

  public virtual PropertiesCollection Properties { get; } = new();

  /// <summary>Filters by one category name; null or whitespace shows all properties.</summary>
  public virtual string? CategoryFilter
  {
    get => categoryFilter;
    set
    {
      var filter = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
      if (categoryFilter != filter)
      {
        var view = CollectionViewSource.GetDefaultView(Properties);
        if (view is ICollectionViewLiveShaping liveView && liveView.CanChangeLiveFiltering)
        {
          if (!liveView.LiveFilteringProperties.Contains(nameof(IPropertyViewModel.Category)))
            liveView.LiveFilteringProperties.Add(nameof(IPropertyViewModel.Category));
          liveView.IsLiveFiltering = true;
        }
        categoryFilter = filter;
        view.Filter = filter == null ? null : item => item is IPropertyViewModel property &&
          property.Category.Split(',').Any(category => string.Equals(category.Trim(), filter, StringComparison.OrdinalIgnoreCase));
        OnPropertyChanged();
      }
    }
  }

  public virtual bool IsSortable
  {
    get => isSortable;
    set
    {
      if (isSortable != value)
      {
        isSortable = value;
        ApplySorting(Properties, value);
        OnPropertyChanged();
      }
    }
  }

  public ObservableCollection<string> Log { get; } = new();


  public event PropertyChangedEventHandler? PropertyChanged;

  public virtual void Reset()
  {
    Properties.Clear();
  }



  public virtual void WriteLog(string message)
  {
    Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
    if (Log.Count > 300)
      Log.RemoveAt(Log.Count - 1);
  }

  public virtual void OnPropertyChanged([CallerMemberName] string? name = null) =>
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

  internal static void ApplySorting(IEnumerable properties, bool sortable)
  {
    var view = CollectionViewSource.GetDefaultView(properties);
    using (view.DeferRefresh())
    {
      view.SortDescriptions.Clear();
      if (sortable)
        view.SortDescriptions.Add(new SortDescription(nameof(IPropertyViewModel.DisplayName), ListSortDirection.Ascending));
    }
  }

}