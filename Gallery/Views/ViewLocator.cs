using Avalonia.Controls;
using Avalonia.Controls.Templates;
using System;
using System.Linq;

namespace AvGallery.Views
{
    public class ViewLocator : IDataTemplate
    {
        public Control? Build(object? data)
        {
            if (data == null)
                return new TextBlock { Text = "No view found." };

            var name = data.GetType().FullName?.Replace("ViewModel", "View");
            var type = Type.GetType(name ?? "");

            if (type != null)
            {
                try
                {
                    var view = (Control)Activator.CreateInstance(type)!;
                    view.DataContext = data; // 自动绑定 DataContext
                    return view;
                }
                catch (Exception ex)
                {
                    return new TextBlock { Text = $"Error creating view: {ex.Message}" };
                }
            }

            // 如果Type.GetType找不到，尝试在当前程序集中查找
            var assembly = typeof(ViewLocator).Assembly;
            var typeName = name?.Split('.').LastOrDefault();
            if (!string.IsNullOrEmpty(typeName))
            {
                var foundType = assembly.GetTypes().FirstOrDefault(t => t.Name == typeName);
                if (foundType != null)
                {
                    try
                    {
                        var view = (Control)Activator.CreateInstance(foundType)!;
                        view.DataContext = data;
                        return view;
                    }
                    catch (Exception ex)
                    {
                        return new TextBlock { Text = $"Error creating view from assembly: {ex.Message}" };
                    }
                }
            }

            return new TextBlock { Text = $"Not found: {name}" };
        }

        public bool Match(object? data)
        {
            return data != null && data.GetType().Name.EndsWith("ViewModel");
        }
    }
}
