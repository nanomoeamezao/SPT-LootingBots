using System.Reflection;
using System.Text.Json;
using LootingBots.Models;
using Microsoft.Extensions.DependencyInjection;
using SPTarkov.Server.Core.DI;

namespace LootingBots;

public class OnDIConstruct : IOnDIConstruct
{
    private static readonly JsonSerializerOptions _options = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
    };

    public static async Task OnDIConstructAsync(IServiceCollection serviceCollection, CancellationToken cancellationToken)
    {
        var modPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        var configPath = Path.Combine(modPath, "Config", "config.json");

        var config = await LoadAsync(configPath, cancellationToken);

        serviceCollection.AddSingleton(config);
    }

    private static async Task<ConfigModel> LoadAsync(string filePath, CancellationToken token = default)
    {
        await using FileStream fs = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
        return await JsonSerializer.DeserializeAsync<ConfigModel>(fs, _options, token)
            ?? throw new JsonException($"Expected a Looting Bots settings object in {filePath}");
    }
}
