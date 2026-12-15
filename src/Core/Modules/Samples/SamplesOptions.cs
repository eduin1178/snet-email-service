namespace Core.Modules.Samples;

// Activa los endpoints del módulo temporal Samples (dev, CI y despliegue local). Apagado por defecto.
public sealed class SamplesOptions
{
    public const string SectionName = "Samples";

    public bool Enabled { get; init; }
}
