namespace EnergyIntelligence.Application.Interfaces;

using System;
using System.Threading.Tasks;
using EnergyIntelligence.Domain.Models;

public interface IBandeiraProvider
{
    Task<BandeiraTarifaria?> ObterBandeiraAsync(int ano, int mes, CancellationToken ct = default);
    Task<BandeiraTarifaria?> ObterBandeiraVigenteAsync(
        DateTime hoje,
        CancellationToken ct = default
    );
    Task<IEnumerable<BandeiraTarifaria>> ObterHistoricoAsync(
        int meses,
        CancellationToken ct = default
    );
}
