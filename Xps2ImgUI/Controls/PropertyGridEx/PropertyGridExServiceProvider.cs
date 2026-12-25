using System;
using System.ComponentModel;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace Xps2ImgUI.Controls.PropertyGridEx;

// .NET 11 WinForms gets the service for the error dialog from the grid view site and ignores its service provider, so this class is used as both.
internal sealed class PropertyGridExServiceProvider : ISite
{
    private readonly PropertyGridExUIService _service;

    public PropertyGridExServiceProvider(PropertyGridEx grid, Control gridView)
    {
        _service = new PropertyGridExUIService(grid);
        Component = gridView;
    }

    public IComponent Component { get; }
    public IContainer? Container => null;
    public bool DesignMode => false;
    public string? Name { get; set; }

    public object? GetService(Type serviceType) =>
        serviceType == typeof(IUIService)
            ? _service
            : null;
}
