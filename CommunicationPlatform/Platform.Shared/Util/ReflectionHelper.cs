namespace Platform.Shared.Util
{
    public class ReflectionHelper
    {
        public static Dictionary<Type, Type> GetViewType(string assemblyName)
        {
            Dictionary<Type, Type> types = new();
            var assembly = AppDomain.CurrentDomain.Load(assemblyName);
            var viewTypes = assembly.GetTypes().Where(x => x.Namespace != null && x.Namespace.Contains("Views")).ToList();
            foreach (var viewType in viewTypes)
            {
                //找到对应的model类
                var viewModelTTypeName = viewType.Name + "ViewModel";
                var viewModelNamespace = viewType.Namespace != null ? viewType.Namespace.Replace("Views", "ViewsModels") : null;
                var viewModelType = assembly.GetType($"{viewModelNamespace}.{viewModelTTypeName}");
                if (viewModelType != null)
                {
                    types.Add(viewType, viewModelType);
                }
            }
            return types;
        }
    }
}