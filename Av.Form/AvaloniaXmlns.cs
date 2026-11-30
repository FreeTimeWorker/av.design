using Avalonia.Metadata;

// Unified XAML namespace: consumers declare xmlns:av="https://av.design/ui" once
// and get every control of this assembly. UI namespaces only (no
// Events/Models/Services) to avoid short-name ambiguity across assemblies.
[assembly: XmlnsDefinition("https://av.design/ui", "Av.Form.Controls")]
[assembly: XmlnsDefinition("https://av.design/ui", "Av.Form.Extensions")]
