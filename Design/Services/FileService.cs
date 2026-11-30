using System.IO;
using System.Threading.Tasks;

namespace Design.Services;

public class FileService
{
    public async Task<string> ReadTextAsync(string path)
    {
        using var reader = new StreamReader(path);
        return await reader.ReadToEndAsync();
    }

    public async Task WriteTextAsync(string path, string content)
    {
        using var writer = new StreamWriter(path);
        await writer.WriteAsync(content);
    }

    public bool FileExists(string path) => File.Exists(path);
}
