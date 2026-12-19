using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace Platform.Shared.Extension
{
    public static class ListExtension
    {
        public static ObservableCollection<T> ToObservableCollection<T>(this IEnumerable<T> source)
        {
            return new ObservableCollection<T>(source);
        }
    }
}