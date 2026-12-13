using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Qhta.WPF.PropertyGrid;

public class PropertiesCollectionViewModel: IPropertiesHostViewModel, INotifyPropertyChanged
{
  public virtual PropertiesCollection Properties { get; } = new();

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

}