using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace VeterinerKlinikSistemi.Mcp;

[AttributeUsage(AttributeTargets.Method)]
public sealed class KlinikMcpAraciAttribute(string ad, string aciklama) : Attribute
{
    public string Ad { get; } = ad;
    public string Aciklama { get; } = aciklama;
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class AracParametreAttribute(string aciklama) : Attribute
{
    public string Aciklama { get; } = aciklama;
}

public sealed record McpJsonRpcIstek(
    [property: JsonPropertyName("jsonrpc")] string JsonRpc,
    [property: JsonPropertyName("id")] JsonElement? Id,
    [property: JsonPropertyName("method")] string Method,
    [property: JsonPropertyName("params")] JsonElement? Params);

public sealed record McpJsonRpcHata(
    [property: JsonPropertyName("code")] int Code,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("data")] object? Data = null);

public sealed record McpJsonRpcYanit(
    [property: JsonPropertyName("jsonrpc")] string JsonRpc,
    [property: JsonPropertyName("id")] JsonElement? Id,
    [property: JsonPropertyName("result")] object? Result = null,
    [property: JsonPropertyName("error")] McpJsonRpcHata? Error = null);

public sealed class McpAracKayitDefteri
{
    private sealed record KayitliArac(
        string Ad,
        string Aciklama,
        Type HedefSinif,
        MethodInfo Metot,
        Type? GirdiTipi,
        JsonObject GirisSemasi);

    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly Dictionary<string, KayitliArac> _araclar = new(StringComparer.OrdinalIgnoreCase);

    public McpAracKayitDefteri AracSinifiKaydet<TAraclar>() where TAraclar : class
    {
        Type sinifTipi = typeof(TAraclar);
        var metotlar = sinifTipi.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(m => (Metot: m, Etiket: m.GetCustomAttribute<KlinikMcpAraciAttribute>()))
            .Where(x => x.Etiket is not null);

        foreach (var (metot, etiket) in metotlar)
        {
            ParameterInfo[] parametreler = metot.GetParameters();
            if (parametreler.Length > 1)
                throw new InvalidOperationException($"'{metot.Name}' aracı en fazla 1 giriş modeli alabilir.");

            Type? girdiTipi = parametreler.Length == 1 ? parametreler[0].ParameterType : null;
            JsonObject sema = SemaOlustur(girdiTipi);

            _araclar[etiket!.Ad] = new KayitliArac(
                etiket.Ad,
                etiket.Aciklama,
                sinifTipi,
                metot,
                girdiTipi,
                sema);
        }

        return this;
    }

    public async Task<McpJsonRpcYanit?> MesajIsleAsync(
        McpJsonRpcIstek istek,
        IServiceProvider hizmetSaglayici,
        CancellationToken ct = default)
    {
        if (istek.Id is null && istek.Method.StartsWith("notifications/", StringComparison.Ordinal))
            return null;

        try
        {
            object? sonuc = istek.Method switch
            {
                "initialize" => new
                {
                    protocolVersion = "2024-11-05",
                    capabilities = new { tools = new { listChanged = false } },
                    serverInfo = new { name = "sefkat-vet-mcp-sunucusu", version = "1.0.0" }
                },
                "ping" => new { },
                "tools/list" => new
                {
                    tools = _araclar.Values.Select(a => new
                    {
                        name = a.Ad,
                        description = a.Aciklama,
                        inputSchema = a.GirisSemasi
                    })
                },
                "tools/call" => await AracCagirAsync(istek.Params, hizmetSaglayici, ct),
                _ => null
            };

            if (sonuc is null && istek.Method is not ("initialize" or "ping" or "tools/list" or "tools/call"))
            {
                return new McpJsonRpcYanit(
                    "2.0",
                    istek.Id,
                    Error: new McpJsonRpcHata(-32601, $"Bilinmeyen MCP metodu: {istek.Method}"));
            }

            return new McpJsonRpcYanit("2.0", istek.Id, Result: sonuc);
        }
        catch (ArgumentException ex)
        {
            return new McpJsonRpcYanit(
                "2.0",
                istek.Id,
                Error: new McpJsonRpcHata(-32602, ex.Message));
        }
        catch (Exception ex)
        {
            return new McpJsonRpcYanit(
                "2.0",
                istek.Id,
                Error: new McpJsonRpcHata(-32603, "MCP aracı yürütülürken hata oluştu.", ex.Message));
        }
    }

    private async Task<object> AracCagirAsync(
        JsonElement? parametreler,
        IServiceProvider hizmetSaglayici,
        CancellationToken ct)
    {
        if (parametreler is null || !parametreler.Value.TryGetProperty("name", out var adElementi))
            throw new ArgumentException("Çağrılacak araç adı ('name') belirtilmelidir.");

        string aracAdi = adElementi.GetString() ?? string.Empty;
        if (!_araclar.TryGetValue(aracAdi, out var kayitliArac))
            throw new ArgumentException($"'{aracAdi}' adında kayıtlı bir MCP aracı bulunamadı.");

        object?[] cagriArgumanlari;
        if (kayitliArac.GirdiTipi is null)
        {
            cagriArgumanlari = [];
        }
        else
        {
            object? model = parametreler.Value.TryGetProperty("arguments", out var argsElementi)
                ? argsElementi.Deserialize(kayitliArac.GirdiTipi, JsonAyarlari)
                : Activator.CreateInstance(kayitliArac.GirdiTipi);

            if (model is null)
                throw new ArgumentException($"'{aracAdi}' için geçerli argümanlar çözümlenemedi.");

            cagriArgumanlari = [model];
        }

        await using var kapsam = hizmetSaglayici.CreateAsyncScope();
        object aracOrnegi = ActivatorUtilities.CreateInstance(kapsam.ServiceProvider, kayitliArac.HedefSinif);

        object? donusDegeri = kayitliArac.Metot.Invoke(aracOrnegi, cagriArgumanlari);
        if (donusDegeri is Task gorev)
        {
            await gorev.ConfigureAwait(false);
            donusDegeri = gorev.GetType().IsGenericType
                ? gorev.GetType().GetProperty("Result")?.GetValue(gorev)
                : null;
        }

        string metinCiktisi = JsonSerializer.Serialize(donusDegeri, JsonAyarlari);

        return new
        {
            content = new[]
            {
                new { type = "text", text = metinCiktisi }
            },
            structuredContent = donusDegeri,
            isError = false
        };
    }

    private static JsonObject SemaOlustur(Type? girdiTipi)
    {
        var ozellikler = new JsonObject();
        var zorunlular = new JsonArray();

        if (girdiTipi is not null)
        {
            var nullKontrol = new NullabilityInfoContext();
            var kurucuParametreleri = girdiTipi.GetConstructors()
                .FirstOrDefault()?
                .GetParameters()
                .ToDictionary(p => p.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                ?? new Dictionary<string, ParameterInfo>(StringComparer.OrdinalIgnoreCase);

            foreach (PropertyInfo ozellik in girdiTipi.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                string jsonAdi = JsonNamingPolicy.CamelCase.ConvertName(ozellik.Name);
                Type temelTip = Nullable.GetUnderlyingType(ozellik.PropertyType) ?? ozellik.PropertyType;

                string jsonTip = temelTip switch
                {
                    Type t when t == typeof(int) || t == typeof(long) => "integer",
                    Type t when t == typeof(double) || t == typeof(decimal) || t == typeof(float) => "number",
                    Type t when t == typeof(bool) => "boolean",
                    _ => "string"
                };

                kurucuParametreleri.TryGetValue(ozellik.Name, out ParameterInfo? kurucuParam);
                string? aciklama = ozellik.GetCustomAttribute<AracParametreAttribute>()?.Aciklama
                    ?? kurucuParam?.GetCustomAttribute<AracParametreAttribute>()?.Aciklama;

                var alanTanimi = new JsonObject { ["type"] = jsonTip };
                if (!string.IsNullOrWhiteSpace(aciklama))
                    alanTanimi["description"] = aciklama;

                if (temelTip == typeof(DateTime))
                    alanTanimi["format"] = "date";

                ozellikler[jsonAdi] = alanTanimi;

                bool nullableMi = Nullable.GetUnderlyingType(ozellik.PropertyType) is not null
                    || nullKontrol.Create(ozellik).ReadState == NullabilityState.Nullable;
                bool varsayilanDegeriVarMi = kurucuParam?.HasDefaultValue == true;

                if (!nullableMi && !varsayilanDegeriVarMi)
                    zorunlular.Add(jsonAdi);
            }
        }

        var sema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = ozellikler
        };

        if (zorunlular.Count > 0)
            sema["required"] = zorunlular;

        return sema;
    }
}