using EnergyIntelligence.Application.Contracts;
using EnergyIntelligence.Application.Interfaces;
using EnergyIntelligence.Application.Services;
using EnergyIntelligence.Domain.Models;
using EnergyIntelligence.Infrastructure;
using EnergyIntelligence.Infrastructure.Clients;
using EnergyIntelligence.Infrastructure.Options;
using EnergyIntelligence.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Config
builder.Services.Configure<AneelOptions>(builder.Configuration.GetSection("Aneel"));

builder.Services.AddMemoryCache();

builder.Services.AddScoped<HistoricoAnalyzerService>();
builder.Services.AddScoped<PrevisaoService>();

builder.Services.Configure<HuggingFaceOptions>(builder.Configuration.GetSection("HuggingFace"));
builder.Services.AddHttpClient<HuggingFaceChatClient>();
builder.Services.AddScoped<IIAInsightsService, HuggingFaceIAInsightsService>();

// HttpClient tipado para ANEEL
builder.Services.AddHttpClient<IBandeiraProvider, AneelBandeiraProvider>();

// IA (stub por enquanto)
builder.Services.AddSingleton<IInsightsEngine, InsightsEngineRuleBased>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

// Endpoints
app.MapGet(
    "/v1/energia/bandeira",
    async (IBandeiraProvider prov, CancellationToken ct) =>
    {
        var agora = DateTime.UtcNow; // ou Europe/Lisbon se preferir zona
        var b = await prov.ObterBandeiraVigenteAsync(agora, ct);
        return b is null ? Results.NotFound() : Results.Ok(b);
    }
);

app.MapGet(
    "/v1/energia/bandeira/{ano:int}/{mes:int}",
    async (int ano, int mes, IBandeiraProvider prov, CancellationToken ct) =>
    {
        var b = await prov.ObterBandeiraAsync(ano, mes, ct);
        return b is null ? Results.NotFound() : Results.Ok(b);
    }
);

app.MapGet(
        "/v1/energia/bandeiras/historico",
        async (int meses, IBandeiraProvider prov, CancellationToken ct) =>
        {
            if (meses <= 0 || meses > 24)
                return Results.BadRequest(new { message = "Informe um valor entre 1 e 24 meses." });

            var historico = await prov.ObterHistoricoAsync(meses, ct);
            return Results.Ok(historico);
        }
    )
    .WithSummary("Retorna o histórico das bandeiras tarifárias dos últimos N meses.")
    .Produces<IEnumerable<BandeiraTarifaria>>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest);

app.MapGet(
        "/v1/energia/bandeiras/projecoes",
        async (int meses, IBandeiraProvider prov, CancellationToken ct) =>
        {
            if (meses <= 0 || meses > 24)
                return Results.BadRequest(new { message = "Informe um valor entre 1 e 24 meses." });

            var historico = (await prov.ObterHistoricoAsync(meses, ct)).ToList();
            if (historico.Count == 0)
                return Results.NotFound(new { message = "Nenhum dado encontrado." });

            var frequencia = historico
                .GroupBy(h => h.Bandeira)
                .Select(g => new { Bandeira = g.Key, Ocorrencias = g.Count() })
                .OrderByDescending(x => x.Ocorrencias);

            var mediaValor = historico.Average(h => h.ValorPorKwh);

            var projecao = new
            {
                Periodo = $"{historico.Last().Mes}/{historico.Last().Ano} - {historico.First().Mes}/{historico.First().Ano}",
                TotalMeses = historico.Count,
                MediaValorKwh = Math.Round(mediaValor, 5),
                BandeirasMaisFrequentes = frequencia
            };

            return Results.Ok(projecao);
        }
    )
    .WithSummary("Retorna uma projeção simples baseada no histórico de bandeiras.")
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound)
    .Produces(StatusCodes.Status400BadRequest);

app.MapGet(
        "/v1/energia/historico",
        async (int? meses, HistoricoAnalyzerService analyzer, CancellationToken ct) =>
        {
            var periodo = meses is > 0 ? meses.Value : 6;
            var resumo = await analyzer.GerarResumoAsync(periodo, ct);
            return Results.Ok(resumo);
        }
    )
    .WithSummary("Retorna um resumo analítico das bandeiras dos últimos N meses.")
    .Produces<BandeiraHistoricoResumoResponse>(StatusCodes.Status200OK);

app.MapGet(
        "/v1/energia/historico/grafico",
        async (int? meses, HistoricoAnalyzerService analyzer, CancellationToken ct) =>
        {
            var periodo = meses is > 0 ? meses.Value : 6;
            var grafico = await analyzer.GerarGraficoAsync(periodo, ct);
            return Results.Ok(grafico);
        }
    )
    .WithSummary(
        "Retorna dados formatados para gráficos de bandeiras tarifárias dos últimos N meses."
    )
    .Produces<BandeiraGraficoResponse>(StatusCodes.Status200OK);

app.MapGet(
        "/v1/energia/previsao",
        async (int? meses, PrevisaoService previsao, CancellationToken ct) =>
        {
            var periodo = meses is > 0 ? meses.Value : 12;
            var texto = await previsao.GerarPrevisaoAsync(periodo, ct);
            return Results.Ok(new { periodoMeses = periodo, previsao = texto });
        }
    )
    .WithSummary("Gera uma previsão textual simples da próxima bandeira tarifária.")
    .Produces(StatusCodes.Status200OK);

app.MapGet(
        $"/v1/energia/insights",
        async (
            IInsightsEngine ia,
            IBandeiraProvider prov,
            double? consumoMensalKwh, // opcional: estimar impacto
            CancellationToken ct
        ) =>
        {
            var b = await prov.ObterBandeiraVigenteAsync(DateTime.UtcNow, ct);
            if (b is null)
                return Results.NotFound(new { message = "Bandeira vigente não encontrada." });

            var (texto, _) = await ia.ExplicarBandeiraAsync(b, ct);

            ImpactoDto? impacto = null;
            string? dica = null;

            if (consumoMensalKwh is > 0)
            {
                var (custoAdicional, dicaCalc) = await ia.EstimarImpactoAsync(
                    b,
                    consumoMensalKwh.Value,
                    ct
                );
                impacto = new ImpactoDto(consumoMensalKwh.Value, b.ValorPorKwh, custoAdicional);
                dica = dicaCalc;
            }

            var resp = new InsightsResponse(
                Ano: b.Ano,
                Mes: b.Mes,
                VigenciaInicio: b.VigenciaInicio,
                Bandeira: b.Bandeira,
                ValorPorMwh: Math.Round(b.ValorPorMwh, 2),
                ValorPorKwh: Math.Round(b.ValorPorKwh, 5),
                Explicacao: texto,
                Impacto: impacto,
                Dica: dica
            );

            return Results.Ok(resp);
        }
    )
    .WithSummary(
        "Retorna explicação da bandeira e, opcionalmente, o impacto financeiro para um consumo estimado."
    )
    .Produces<InsightsResponse>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

app.MapGet("/v1/energia/insights/ia",
    async (IIAInsightsService ia, CancellationToken ct) =>
    {
        var texto = await ia.ExplicarBandeiraAtualAsync(ct);
        return Results.Ok(new { explicacao = texto });
    });

app.MapGet("/v1/energia/insights/previsao-ia",
    async (int? meses, IIAInsightsService ia, CancellationToken ct) =>
    {
        var texto = await ia.PreverProximaBandeiraAsync(meses ?? 12, ct);
        return Results.Ok(new { meses = meses ?? 12, previsao = texto });
    });

app.Run();
