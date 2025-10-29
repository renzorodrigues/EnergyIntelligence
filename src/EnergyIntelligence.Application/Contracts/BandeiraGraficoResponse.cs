namespace EnergyIntelligence.Application.Contracts;

using System.Collections.Generic;

public record BandeiraGraficoResponse(
    IEnumerable<string> Labels,
    IEnumerable<ChartDataset> Datasets
);

public record ChartDataset(string Label, IEnumerable<double> Data);
