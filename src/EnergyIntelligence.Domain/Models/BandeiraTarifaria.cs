namespace EnergyIntelligence.Domain.Models;

using System;

public sealed class BandeiraTarifaria
{
    public required int Ano { get; init; }
    public required int Mes { get; init; } // 1..12
    public required string Bandeira { get; init; } // "Verde", "Amarela", "Vermelha P1", etc.
    public required double ValorPorMwh { get; init; } // Ex.: 44.63
    public double ValorPorKwh => Math.Round(ValorPorMwh / 1000.0, 5);
    public required DateOnly VigenciaInicio { get; init; }
    public required DateOnly DataPublicacao { get; init; }
}
