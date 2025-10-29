namespace EnergyIntelligence.Infrastructure;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnergyIntelligence.Application.Interfaces;
using EnergyIntelligence.Domain.Models;
using EnergyIntelligence.Infrastructure.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public sealed class AneelBandeiraProvider(
    HttpClient http,
    IOptions<AneelOptions> opt,
    IMemoryCache cache,
    ILogger<AneelBandeiraProvider> logger
) : IBandeiraProvider
{
    private readonly AneelOptions _opt = opt.Value;

    public async Task<BandeiraTarifaria?> ObterBandeiraAsync(
        int ano,
        int mes,
        CancellationToken ct = default
    )
    {
        var cacheKey = $"bandeira-{ano}-{mes}";

        if (cache.TryGetValue(cacheKey, out BandeiraTarifaria? cached) && cached is not null)
        {
            logger.LogInformation("Bandeira {Ano}/{Mes} obtida do cache.", ano, mes);
            return cached;
        }

        var competencia = new DateTime(ano, mes, 1).ToString("yyyy-MM-dd");
        var sql = $"SELECT * FROM \"{_opt.ResourceId}\" WHERE \"DatCompetencia\" = '{competencia}'";

        var url = $"{_opt.SqlApiBase}?sql={Uri.EscapeDataString(sql)}";

        using var resp = await http.GetAsync(url, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var error = await resp.Content.ReadAsStringAsync(ct);
            Console.WriteLine($"Erro ANEEL: {(int)resp.StatusCode} {resp.StatusCode} - {error}");
            return null;
        }

        var json = await resp.Content.ReadFromJsonAsync<CkanResponse>(
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            },
            ct
        );

        var row = json?.Result?.Records?.FirstOrDefault();
        if (row is null)
            return null;

        var valorMwh = ParseBrNumber(row.VlrAdicionalBandeira);
        var competenciaDate = DateTime.Parse(row.DatCompetencia);
        var dataGeracao = DateTime.Parse(row.DatGeracaoConjuntoDados);

        var bandeira = new BandeiraTarifaria
        {
            Ano = competenciaDate.Year,
            Mes = competenciaDate.Month,
            Bandeira = row.NomBandeiraAcionada,
            ValorPorMwh = valorMwh,
            VigenciaInicio = DateOnly.FromDateTime(competenciaDate),
            DataPublicacao = DateOnly.FromDateTime(dataGeracao)
        };

        if (bandeira is not null)
            cache.Set(cacheKey, bandeira, TimeSpan.FromHours(24));

        return bandeira;
    }

    public Task<BandeiraTarifaria?> ObterBandeiraVigenteAsync(
        DateTime hoje,
        CancellationToken ct = default
    ) => ObterBandeiraAsync(hoje.Year, hoje.Month, ct);

    private static double ParseBrNumber(string br)
    {
        // Remove espaços e substitui separador decimal corretamente
        var clean = br.Trim().Replace(".", "").Replace(",", ".");
        return double.Parse(clean, System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task<IEnumerable<BandeiraTarifaria>> ObterHistoricoAsync(
        int meses,
        CancellationToken ct = default
    )
    {
        var hoje = DateTime.UtcNow;
        var historico = new List<BandeiraTarifaria>();

        for (int i = 0; i < meses; i++)
        {
            var data = hoje.AddMonths(-i);
            var b = await ObterBandeiraAsync(data.Year, data.Month, ct);
            if (b is not null)
                historico.Add(b);
        }

        // ordena do mais recente para o mais antigo
        return historico.OrderByDescending(x => new DateTime(x.Ano, x.Mes, 1));
    }

    // Tipos mínimos para desserializar a resposta CKAN
    private sealed class CkanResponse
    {
        public CkanResult? Result { get; set; }
    }

    private sealed class CkanResult
    {
        public List<CkanRecord> Records { get; set; } = [];
    }

    private sealed class CkanRecord
    {
        public string DatGeracaoConjuntoDados { get; set; } = "";
        public string DatCompetencia { get; set; } = "";
        public string NomBandeiraAcionada { get; set; } = "";
        public string VlrAdicionalBandeira { get; set; } = "";
    }
}
