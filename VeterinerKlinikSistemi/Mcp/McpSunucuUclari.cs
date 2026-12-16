using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeterinerKlinikSistemi.Mcp;

public static class McpSunucuUclari
{
    private static readonly JsonSerializerOptions RpcJsonAyarlari = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public static IServiceCollection AddKlinikMcpSunucusu(this IServiceCollection services)
    {
        var kayitDefteri = new McpAracKayitDefteri()
            .AracSinifiKaydet<KlinikYapayZekaAraclari>();

        services.AddSingleton(kayitDefteri);
        return services;
    }

    public static IEndpointRouteBuilder MapKlinikMcpSunucusu(this IEndpointRouteBuilder app)
    {
        var mcpGrup = app.MapGroup("/mcp")
            .WithTags("Şefkat Vet MCP Sunucusu")
            .RequireAuthorization();

        mcpGrup.MapGet("/", async (
            McpAracKayitDefteri kayitDefteri,
            IServiceProvider hizmetSaglayici,
            CancellationToken ct) =>
        {
            var aracListesiIstegi = new McpJsonRpcIstek("2.0", null, "tools/list", null);
            var yanit = await kayitDefteri.MesajIsleAsync(aracListesiIstegi, hizmetSaglayici, ct);

            return Results.Ok(new
            {
                sunucu = "sefkat-vet-mcp-sunucusu",
                protokol = "2024-11-05",
                tasimaModlari = new[] { "HTTP POST /mcp (JSON-RPC 2.0)", "STDIO (--mcp-stdio)" },
                araclar = yanit?.Result
            });
        });

        mcpGrup.MapPost("/", async (
            HttpContext httpContext,
            McpAracKayitDefteri kayitDefteri,
            IServiceProvider hizmetSaglayici,
            CancellationToken ct) =>
        {
            McpJsonRpcIstek? istek;
            try
            {
                istek = await JsonSerializer.DeserializeAsync<McpJsonRpcIstek>(
                    httpContext.Request.Body,
                    RpcJsonAyarlari,
                    ct);
            }
            catch (JsonException ex)
            {
                var parseHatasi = new McpJsonRpcYanit(
                    "2.0",
                    null,
                    Error: new McpJsonRpcHata(-32700, "Geçersiz JSON-RPC gövdesi.", ex.Message));

                return Results.Json(parseHatasi, RpcJsonAyarlari, statusCode: StatusCodes.Status400BadRequest);
            }

            if (istek is null || string.IsNullOrWhiteSpace(istek.Method))
            {
                var gecersizIstek = new McpJsonRpcYanit(
                    "2.0",
                    istek?.Id,
                    Error: new McpJsonRpcHata(-32600, "Geçersiz JSON-RPC 2.0 isteği."));

                return Results.Json(gecersizIstek, RpcJsonAyarlari, statusCode: StatusCodes.Status400BadRequest);
            }

            McpJsonRpcYanit? yanit = await kayitDefteri.MesajIsleAsync(istek, hizmetSaglayici, ct);

            if (yanit is null)
                return Results.Accepted();

            return Results.Json(yanit, RpcJsonAyarlari);
        });

        return app;
    }

    public static async Task CalistirStdioMcpSunucusuAsync(
        this WebApplication app,
        CancellationToken ct = default)
    {
        var utf8Bomsuz = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        Console.InputEncoding = utf8Bomsuz;
        Console.OutputEncoding = utf8Bomsuz;

        var kayitDefteri = app.Services.GetRequiredService<McpAracKayitDefteri>();

        while (!ct.IsCancellationRequested)
        {
            string? satir = await Console.In.ReadLineAsync(ct);
            if (satir is null)
                break;

            if (string.IsNullOrWhiteSpace(satir))
                continue;

            McpJsonRpcIstek? istek;
            try
            {
                istek = JsonSerializer.Deserialize<McpJsonRpcIstek>(satir, RpcJsonAyarlari);
            }
            catch (JsonException ex)
            {
                var hataYaniti = new McpJsonRpcYanit(
                    "2.0",
                    null,
                    Error: new McpJsonRpcHata(-32700, "JSON ayrıştırma hatası.", ex.Message));

                await Console.Out.WriteLineAsync(JsonSerializer.Serialize(hataYaniti, RpcJsonAyarlari));
                await Console.Out.FlushAsync(ct);
                continue;
            }

            if (istek is null || string.IsNullOrWhiteSpace(istek.Method))
                continue;

            McpJsonRpcYanit? yanit = await kayitDefteri.MesajIsleAsync(istek, app.Services, ct);
            if (yanit is not null)
            {
                string jsonCikti = JsonSerializer.Serialize(yanit, RpcJsonAyarlari);
                await Console.Out.WriteLineAsync(jsonCikti);
                await Console.Out.FlushAsync(ct);
            }
        }
    }
}