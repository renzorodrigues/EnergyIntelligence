using EnergyIntelligence.Application.Interfaces;
using EnergyIntelligence.Domain.Models;

namespace EnergyIntelligence.Infrastructure;

public sealed class InsightsEngineRuleBased : IInsightsEngine
{
    public Task<(string texto, double? confianca)> ExplicarBandeiraAsync(
        BandeiraTarifaria b,
        CancellationToken ct = default
    )
    {
        var explic = b.Bandeira.ToLower() switch
        {
            var x when x.Contains("verde")
                => $"A bandeira é **Verde**: sem cobrança adicional por kWh. Condições favoráveis de geração. Valor adicional: R$ {b.ValorPorKwh:F5}/kWh.",
            var x when x.Contains("amarela")
                => $"A bandeira é **Amarela**: condições menos favoráveis. Há adicional de R$ {b.ValorPorKwh:F5} por kWh consumido.",
            var x when x.Contains("vermelha") && x.Contains("p1")
                => $"A bandeira é **Vermelha P1**: condições mais custosas de geração. Adicional de R$ {b.ValorPorKwh:F5}/kWh.",
            var x when x.Contains("vermelha") && x.Contains("p2")
                => $"A bandeira é **Vermelha P2**: cenário crítico. Adicional de R$ {b.ValorPorKwh:F5}/kWh (o mais alto patamar).",
            _ => $"Bandeira **{b.Bandeira}**. Adicional de R$ {b.ValorPorKwh:F5}/kWh."
        };

        return Task.FromResult((explic, (double?)null));
    }

    public Task<(string texto, double? confianca)> PreverProximaBandeiraAsync(
        IEnumerable<BandeiraTarifaria> historico,
        CancellationToken ct = default
    )
    {
        // Stub: devolve informação neutra
        return Task.FromResult(
            (
                "Previsão indisponível neste modo. (Ative o provedor LLM para previsão.)",
                (double?)null
            )
        );
    }

    public Task<(double custoAdicional, string dica)> EstimarImpactoAsync(
        BandeiraTarifaria b,
        double consumoKwh,
        CancellationToken ct = default
    )
    {
        var adicional = Math.Round(consumoKwh * b.ValorPorKwh, 2);
        var dica = b.Bandeira.ToLower() switch
        {
            var x when x.Contains("verde")
                => "Mantenha hábitos eficientes; aproveite para revisar equipamentos antigos.",
            var x when x.Contains("amarela")
                => "Evite usar aparelhos de alto consumo no horário de pico (18h–21h).",
            var x when x.Contains("p1")
                => "Reduza o uso de chuveiro elétrico e ar-condicionado; programe máquina de lavar fora do pico.",
            var x when x.Contains("p2")
                => "Priorize apenas o essencial; verifique vedação de geladeira e modo econômico de AC.",
            _ => "Hábitos eficientes reduzem custos e a pegada ambiental."
        };

        return Task.FromResult((adicional, dica));
    }
}
