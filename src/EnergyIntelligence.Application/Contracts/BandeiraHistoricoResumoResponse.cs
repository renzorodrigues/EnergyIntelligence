namespace EnergyIntelligence.Application.Contracts;

using EnergyIntelligence.Domain.Models;

public record BandeiraHistoricoResumoResponse(
    int PeriodoMeses,
    double MediaValorPorMwh,
    string BandeiraMaisFrequente,
    int TotalVerde,
    int TotalAmarela,
    int TotalVermelha,
    string Observacao,
    IEnumerable<BandeiraTarifaria> Historico
);
