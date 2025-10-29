namespace EnergyIntelligence.Application.Services;

using System;
using System.Linq;
using System.Threading.Tasks;
using EnergyIntelligence.Application.Interfaces;

public class PrevisaoService(IBandeiraProvider provider)
{
    public async Task<string> GerarPrevisaoAsync(int meses, CancellationToken ct = default)
    {
        var historico = (await provider.ObterHistoricoAsync(meses, ct)).ToList();
        if (historico.Count == 0)
            return "Não há dados suficientes para gerar uma previsão.";

        // Conta frequências
        var freq = historico
            .GroupBy(x => x.Bandeira)
            .Select(g => new
            {
                Bandeira = g.Key,
                Qtde = g.Count(),
                Media = g.Average(b => b.ValorPorMwh)
            })
            .OrderByDescending(g => g.Qtde)
            .ToList();

        var maisFrequente = freq.First();
        var tendencia =
            historico.Take(3).Average(x => x.ValorPorMwh)
            > historico.Skip(3).Take(3).Average(x => x.ValorPorMwh)
                ? "alta"
                : "baixa";

        var chance = (double)maisFrequente.Qtde / historico.Count * 100;
        var proximoMes = DateTime
            .UtcNow.AddMonths(1)
            .ToString("MMMM yyyy", new System.Globalization.CultureInfo("pt-BR"));

        return $"Com base nos últimos {meses} meses, a bandeira mais provável para {proximoMes} é **{maisFrequente.Bandeira}**, "
            + $"com probabilidade estimada de {chance:F0}% e tendência de {tendencia} nos custos de geração.";
    }
}
