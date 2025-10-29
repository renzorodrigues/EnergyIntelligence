namespace EnergyIntelligence.Application.Interfaces;

using System.Threading.Tasks;

public interface IIAInsightsService
{
    Task<string> ExplicarBandeiraAtualAsync(CancellationToken ct = default);
    Task<string> PreverProximaBandeiraAsync(
        int mesesHistorico = 12,
        CancellationToken ct = default
    );
}
