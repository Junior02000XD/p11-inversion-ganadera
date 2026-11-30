namespace P11.Api.Models.Operations;

/// <summary>
/// Cuántos animales hay en el predio. No se guarda: se calcula con los traslados, las incidencias y las ventas,
/// así nunca contradice a los registros. Todo animal recibido termina vivo, perdido o vendido.
/// </summary>
public record ExistenciasGanado(int Recibidas, int Perdidas, int Vendidas)
{
    public int Vivas => Recibidas - Perdidas - Vendidas;
}
