namespace EnergyIntelligence.Infrastructure.Services;

using System;
using System.Linq;
using System.Threading.Tasks;
using EnergyIntelligence.Application.Interfaces;
using EnergyIntelligence.Infrastructure.Clients;

public sealed class HuggingFaceIAInsightsService(
    IBandeiraProvider provider,
    HuggingFaceChatClient chat
) : IIAInsightsService
{
    public async Task<string> ExplicarBandeiraAtualAsync(CancellationToken ct = default)
    {
        var b = await provider.ObterBandeiraVigenteAsync(DateTime.UtcNow, ct);
        if (b is null)
            return "Não encontrei a bandeira vigente na ANEEL.";

        var prompt = $"""
            Explique a bandeira tarifária vigente do mês {b.Mes:D2}/{b.Ano}.
            Bandeira: {b.Bandeira}.
            Adicional: R$ {b.ValorPorKwh:F5}/kWh (R$ {b.ValorPorMwh:F2}/MWh).
            Inclua: contexto de acionamento, impacto ao consumidor e 2 dicas práticas de economia.
            Máximo 3 parágrafos. Evite informações desatualizadas.
            """;

        return await chat.ChatAsync(prompt, ct);
    }

    public async Task<string> PreverProximaBandeiraAsync(
        int mesesHistorico = 12,
        CancellationToken ct = default
    )
    {
        var hist = (await provider.ObterHistoricoAsync(mesesHistorico, ct))
            .OrderBy(x => new DateTime(x.Ano, x.Mes, 1))
            .ToList();

        if (hist.Count == 0)
            return "Sem histórico suficiente para projeção.";

        var linhas = hist.Select(h =>
            $"{h.Mes:D2}/{h.Ano} - {h.Bandeira} - {h.ValorPorMwh:F2} R$/MWh"
        );

        var prompt = $"""
Com base no seguinte histórico mensal (mais antigo → mais recente):
{string.Join("\n", linhas)}

Gere uma previsão textual para o próximo mês de bandeira tarifária no Brasil.

Instruções:
- Forneça uma previsão probabilística, somando 100%, entre as bandeiras:
  - Verde
  - Amarela
  - Vermelha P1
  - Vermelha P2
- Apresente os valores no formato: "Verde – xx%, Amarela – xx%, Vermelha P1 – xx%, Vermelha P2 – xx%".
- Justifique brevemente o raciocínio com base em:
  - Tendência recente dos custos de geração e do PLD (Preço de Liquidação das Diferenças),
  - Sazonalidade (período seco ou chuvoso, histórico de bandeiras em meses equivalentes de anos anteriores),
  - Possíveis impactos climáticos ou operacionais (nível dos reservatórios, consumo elétrico, etc.).
- Mantenha tom técnico e cauteloso, evitando afirmações absolutas.
- Limite a resposta a no máximo 1 parágrafo.
- Escreva em português claro e objetivo.
""";

        return await chat.ChatAsync(prompt, ct);
    }
}
