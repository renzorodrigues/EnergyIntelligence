namespace EnergyIntelligence.Application.Services;

using System.Globalization;
using EnergyIntelligence.Application.Contracts;
using EnergyIntelligence.Application.Interfaces;

public class HistoricoAnalyzerService(IBandeiraProvider provider)
{
    public async Task<BandeiraHistoricoResumoResponse> GerarResumoAsync(
        int meses,
        CancellationToken ct = default
    )
    {
        var historico = await provider.ObterHistoricoAsync(meses, ct);
        if (!historico.Any())
            return new BandeiraHistoricoResumoResponse(
                meses,
                0,
                "Indefinida",
                0,
                0,
                0,
                "Nenhum dado disponível no período informado.",
                []
            );

        var media = historico.Average(x => x.ValorPorMwh);

        int totalVerde = historico.Count(x =>
            x.Bandeira.Contains("Verde", StringComparison.OrdinalIgnoreCase)
        );
        int totalAmarela = historico.Count(x =>
            x.Bandeira.Contains("Amarela", StringComparison.OrdinalIgnoreCase)
        );
        int totalVermelha = historico.Count(x =>
            x.Bandeira.Contains("Vermelha", StringComparison.OrdinalIgnoreCase)
        );

        string maisFrequente = new[]
        {
            (Nome: "Verde", Qtde: totalVerde),
            (Nome: "Amarela", Qtde: totalAmarela),
            (Nome: "Vermelha", Qtde: totalVermelha)
        }
            .OrderByDescending(x => x.Qtde)
            .First()
            .Nome;

        string observacao =
            $"Nos últimos {meses} meses, a bandeira mais comum foi {maisFrequente}, "
            + $"com média de custo adicional de R$ {media:F2}/MWh.";

        return new BandeiraHistoricoResumoResponse(
            meses,
            Math.Round(media, 2),
            maisFrequente,
            totalVerde,
            totalAmarela,
            totalVermelha,
            observacao,
            historico
        );
    }

    public async Task<BandeiraGraficoResponse> GerarGraficoAsync(
        int meses,
        CancellationToken ct = default
    )
    {
        var historico = (await provider.ObterHistoricoAsync(meses, ct))
            .OrderBy(x => new DateTime(x.Ano, x.Mes, 1))
            .ToList();

        if (historico.Count == 0)
        {
            return new BandeiraGraficoResponse(
                Labels: ["Sem dados"],
                Datasets: [new ChartDataset("Valor por MWh (R$)", [0])]
            );
        }

        var labels = historico
            .Select(x =>
                new DateTime(x.Ano, x.Mes, 1).ToString("MMM/yyyy", new CultureInfo("pt-BR"))
            )
            .ToList();

        var valores = historico.Select(x => Math.Round(x.ValorPorMwh, 2)).ToList();

        var dataset = new ChartDataset("Valor por MWh (R$)", valores);

        return new BandeiraGraficoResponse(labels, [dataset]);
    }
}
