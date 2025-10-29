namespace EnergyIntelligence.Application.Contracts;

using System;

public sealed record InsightDto(string Bandeira, double ValorPorKwh, string Texto);

public sealed record ImpactoDto(
    double ConsumoKwh,
    double AdicionalPorKwh,
    double CustoAdicionalEstimado // em R$
);

public sealed record InsightsResponse(
    int Ano,
    int Mes,
    DateOnly VigenciaInicio,
    string Bandeira,
    double ValorPorMwh,
    double ValorPorKwh,
    string Explicacao, // texto “humano”
    ImpactoDto? Impacto = null, // quando informado consumo
    string? Dica = null // recomendação simples
);
