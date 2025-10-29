namespace EnergyIntelligence.Infrastructure.Options;

public sealed class HuggingFaceOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://router.huggingface.co/v1";
    public string Model { get; set; } = "meta-llama/Llama-3.1-8B-Instruct:novita";
    public int MaxTokens { get; set; } = 350;
    public double Temperature { get; set; } = 0.2;
    public int TimeoutSeconds { get; set; } = 25;
}
