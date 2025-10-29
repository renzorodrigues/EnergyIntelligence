namespace EnergyIntelligence.Infrastructure.Options;

public sealed class AneelOptions
{
    public string SqlApiBase { get; set; } =
        "https://dadosabertos.aneel.gov.br/api/3/action/datastore_search_sql";

    // ID fixo do recurso "Bandeira Tarifária – Acionamento"
    public string ResourceId { get; set; } = "0591b8f6-fe54-437b-b72b-1aa2efd46e42";
}
