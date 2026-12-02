namespace P11.Api.Services.Settlements;

public record ResultadoTransferencia(bool Exitosa, string? Referencia, string? Motivo);

/// <summary>Envía dinero a la cuenta de un inversionista (RF-25). No hay convenio con un banco: hoy es simulada.</summary>
public interface IPasarelaPagos
{
    Task<ResultadoTransferencia> TransferirAsync(string banco, string numeroCuenta, decimal montoBs, CancellationToken ct);
}

/// <summary>Simulación: una cuenta que termina en «0000» falla, para mostrar el camino del reintento.</summary>
public class PasarelaSimulada : IPasarelaPagos
{
    public Task<ResultadoTransferencia> TransferirAsync(string banco, string numeroCuenta, decimal montoBs, CancellationToken ct) =>
        Task.FromResult(numeroCuenta.EndsWith("0000", StringComparison.Ordinal)
            ? new ResultadoTransferencia(false, null, "el banco no reconoce el número de cuenta.")
            : new ResultadoTransferencia(true, $"TRF-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}", null));
}
