namespace EnergyIntelligence.Application.Interfaces;

using EnergyIntelligence.Domain.Models;

public interface IInsightsEngine
{
    Task<(string texto, double? confianca)> ExplicarBandeiraAsync(
        BandeiraTarifaria b,
        CancellationToken ct = default
    );

    Task<(string texto, double? confianca)> PreverProximaBandeiraAsync(
        IEnumerable<BandeiraTarifaria> historico,
        CancellationToken ct = default
    );

    Task<(double custoAdicional, string dica)> EstimarImpactoAsync(
        BandeiraTarifaria b,
        double consumoKwh,
        CancellationToken ct = default
    );
}
