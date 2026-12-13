using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace Qhta.WPF.PropertyGrid;

public class PropertiesCollectionViewModel: IPropertiesHostViewModel, INotifyPropertyChanged
{
  private bool isSortable;

  public virtual PropertiesCollection Properties { get; } = new();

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