using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using P11.Api.Models.Finance;
using P11.Api.Models.Operations;
using P11.Api.Models.Settlements;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using P11.Api.Models;
using P11.Api.Models.Investments;
using P11.Api.Models.Projects;

namespace P11.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<CodigoOtp> CodigosOtp => Set<CodigoOtp>();
    public DbSet<HistorialVerificacion> HistorialVerificaciones => Set<HistorialVerificacion>();
    public DbSet<DocumentoArchivo> Documentos => Set<DocumentoArchivo>();
    public DbSet<ProyectoGanadero> Proyectos => Set<ProyectoGanadero>();
    public DbSet<HistorialProyecto> HistorialProyectos => Set<HistorialProyecto>();
    public DbSet<Inversion> Inversiones => Set<Inversion>();

    public DbSet<RondaFinanciamiento> Rondas => Set<RondaFinanciamiento>();
    public DbSet<EvaluacionTecnica> EvaluacionesTecnicas => Set<EvaluacionTecnica>();
    public DbSet<LoteGanado> Lotes => Set<LoteGanado>();
    public DbSet<TrasladoGanado> Traslados => Set<TrasladoGanado>();
    public DbSet<AvanceProductivo> Avances => Set<AvanceProductivo>();
    public DbSet<Incidencia> Incidencias => Set<Incidencia>();
    public DbSet<ReclamoSeguro> ReclamosSeguro => Set<ReclamoSeguro>();
    public DbSet<VentaProyecto> Ventas => Set<VentaProyecto>();
    public DbSet<GastoProyecto> Gastos => Set<GastoProyecto>();
    public DbSet<Liquidacion> Liquidaciones => Set<Liquidacion>();
    public DbSet<PagoLiquidacion> PagosLiquidacion => Set<PagoLiquidacion>();
    public DbSet<ReclamoLiquidacion> ReclamosLiquidacion => Set<ReclamoLiquidacion>();
    public DbSet<MovimientoDinero> Movimientos => Set<MovimientoDinero>();

    /// <summary>RNF-03: las bitácoras y el libro de dinero no se modifican, y el dinero tampoco se borra.</summary>
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        foreach (var fila in ChangeTracker.Entries())
        {
            var bitacora = fila.Entity is HistorialProyecto or HistorialVerificacion or MovimientoDinero or EvaluacionTecnica;
            if (bitacora && fila.State == EntityState.Modified || fila is { Entity: MovimientoDinero, State: EntityState.Deleted })
                throw new InvalidOperationException($"{fila.Entity.GetType().Name} no se modifica ni se borra (RNF-03).");
        }
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    /// <summary>Montos en bolivianos, pesos y litros: dos decimales en todas las columnas decimal.</summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder c) =>
        c.Properties<decimal>().HavePrecision(18, 2);

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Usuario>(e =>
        {
            e.Property(u => u.Ci).HasMaxLength(20).IsRequired();
            e.Property(u => u.NombreCompleto).HasMaxLength(120).IsRequired();
            e.HasIndex(u => u.Ci).IsUnique();
            e.Property(u => u.EstadoVerificacion).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<CodigoOtp>(e =>
        {
            e.Property(o => o.Proposito).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(o => new { o.UsuarioId, o.Proposito });
            e.HasOne<Usuario>().WithMany().HasForeignKey(o => o.UsuarioId);
        });

        b.Entity<HistorialVerificacion>(e =>
        {
            e.Property(h => h.EstadoAnterior).HasConversion<string>().HasMaxLength(20);
            e.Property(h => h.EstadoNuevo).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(h => h.UsuarioId);
            e.HasOne<Usuario>().WithMany().HasForeignKey(h => h.UsuarioId);
        });

        b.Entity<DocumentoArchivo>(e =>
        {
            e.Property(d => d.Tipo).HasConversion<string>().HasMaxLength(30);
            e.Property(d => d.Estado).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(d => d.UsuarioId);
            e.HasOne<Usuario>().WithMany().HasForeignKey(d => d.UsuarioId);
            e.HasIndex(d => d.ProyectoId);
            e.HasOne<ProyectoGanadero>().WithMany().HasForeignKey(d => d.ProyectoId).OnDelete(DeleteBehavior.Restrict);
        });

        // Una tabla para las dos líneas (TPH); el discriminador es la línea productiva.
        b.Entity<ProyectoGanadero>(e =>
        {
            e.ToTable("Proyectos");
            e.Ignore(p => p.Linea);
            e.Ignore(p => p.EstadoActual);
            e.Property(p => p.Observaciones).HasMaxLength(1000);
            e.HasDiscriminator<string>("LineaProductiva")
                .HasValue<ProyectoEngorde>(nameof(LineaProductiva.Engorde))
                .HasValue<ProyectoLecheria>(nameof(LineaProductiva.Lecheria));
            e.Property(p => p.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.Nombre).HasMaxLength(150);
            e.Property(p => p.Ubicacion).HasMaxLength(200);
            e.Property(p => p.NivelRiesgo).HasConversion<string>().HasMaxLength(10);
            e.Property(p => p.Riesgos).HasMaxLength(1000);
            e.Property(p => p.ComisionPct).HasPrecision(5, 2);
            e.Property(p => p.ParticipacionProductorPct).HasPrecision(5, 2);
            e.HasOne(p => p.Ronda).WithOne().HasForeignKey<RondaFinanciamiento>(r => r.ProyectoId).OnDelete(DeleteBehavior.Restrict);
            e.Navigation(p => p.Ronda).AutoInclude();
            e.HasIndex(p => p.ProductorId);
            e.HasOne<Usuario>().WithMany().HasForeignKey(p => p.ProductorId);
        });

        b.Entity<HistorialProyecto>(e =>
        {
            e.Property(h => h.EstadoAnterior).HasConversion<string>().HasMaxLength(20);
            e.Property(h => h.EstadoNuevo).HasConversion<string>().HasMaxLength(20);
            e.Property(h => h.Accion).HasMaxLength(40);
            e.Property(h => h.Responsable).HasMaxLength(256);
            e.Property(h => h.Motivo).HasMaxLength(1000);
            e.HasIndex(h => h.ProyectoId);
            // La bitácora no se borra en cascada con el proyecto (RNF-03).
            e.HasOne<ProyectoGanadero>().WithMany().HasForeignKey(h => h.ProyectoId).OnDelete(DeleteBehavior.Restrict);
        });

        // RF-13 a RF-16. Ni el proyecto ni el inversionista se borran en cascada: la inversión y la
        // evidencia de la firma del contrato quedan siempre (RF-14).
        b.Entity<Inversion>(e =>
        {
            e.ToTable("Inversiones");
            e.Property(i => i.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.ParticipacionPct).HasPrecision(9, 4);
            e.Property(i => i.VersionContrato).HasMaxLength(30);
            e.Property(i => i.CorreoFirmante).HasMaxLength(256);
            e.Property(i => i.ReferenciaPago).HasMaxLength(30);
            e.Property(i => i.CodigoConstancia).HasMaxLength(30);
            e.HasIndex(i => i.ProyectoId);
            e.HasIndex(i => i.InversionistaId);
            e.HasOne<ProyectoGanadero>().WithMany().HasForeignKey(i => i.ProyectoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Usuario>().WithMany().HasForeignKey(i => i.InversionistaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RondaFinanciamiento>(e =>
        {
            e.ToTable("RondasFinanciamiento");
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<EvaluacionTecnica>(e =>
        {
            e.ToTable("EvaluacionesTecnicas");
            e.Property(v => v.Resultado).HasConversion<string>().HasMaxLength(20);
            e.Property(v => v.Observaciones).HasMaxLength(1000);
            e.Property(v => v.CorreoAnalista).HasMaxLength(256);
            EnlazarProyecto(e, v => v.ProyectoId);
        });

        b.Entity<MovimientoDinero>(e =>
        {
            e.ToTable("MovimientosDinero");
            e.Property(m => m.Tipo).HasConversion<string>().HasMaxLength(30);
            e.Property(m => m.Descripcion).HasMaxLength(200);
            e.Property(m => m.Referencia).HasMaxLength(60);
            EnlazarProyecto(e, m => m.ProyectoId);
            e.HasOne<Inversion>().WithMany().HasForeignKey(m => m.InversionId).OnDelete(DeleteBehavior.Restrict);
        });

        // Operación: compra, traslado, avance, incidencia y reclamo al seguro (RF-18 a RF-21, RNF-11).
        b.Entity<LoteGanado>(e =>
        {
            e.ToTable("LotesGanado");
            e.Property(l => l.Proveedor).HasMaxLength(150);
            e.Property(l => l.Caravanas).HasMaxLength(300);
            e.Property(l => l.CorreoRegistrador).HasMaxLength(256);
            e.Navigation(l => l.Traslados).AutoInclude();
            EnlazarProyecto(e, l => l.ProyectoId);
            EnlazarDocumento(e, l => l.FacturaId);
        });

        b.Entity<TrasladoGanado>(e =>
        {
            e.ToTable("TrasladosGanado");
            e.Property(t => t.Id).ValueGeneratedNever();
            e.Property(t => t.NumeroGuia).HasMaxLength(40);
            e.HasIndex(t => t.NumeroGuia).IsUnique();
            e.Property(t => t.Origen).HasMaxLength(150);
            e.Property(t => t.Destino).HasMaxLength(150);
            e.Property(t => t.CorreoRegistrador).HasMaxLength(256);
            e.HasOne<LoteGanado>().WithMany(l => l.Traslados).HasForeignKey(t => t.LoteId).OnDelete(DeleteBehavior.Restrict);
            EnlazarDocumento(e, t => t.GuiaDocumentoId);
        });

        b.Entity<AvanceProductivo>(e =>
        {
            e.ToTable("AvancesProductivos");
            e.Property(a => a.Id).ValueGeneratedNever();
            e.Property(a => a.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.Latitud).HasPrecision(9, 6);
            e.Property(a => a.Longitud).HasPrecision(9, 6);
            e.Property(a => a.Observaciones).HasMaxLength(500);
            e.Property(a => a.MotivoObservacion).HasMaxLength(500);
            e.Property(a => a.ComentarioRevision).HasMaxLength(500);
            e.Property(a => a.CorreoRegistrador).HasMaxLength(256);
            e.Property(a => a.CorreoRevisor).HasMaxLength(256);
            EnlazarProyecto(e, a => a.ProyectoId);
            EnlazarDocumento(e, a => a.FotoId);
        });

        b.Entity<Incidencia>(e =>
        {
            e.ToTable("Incidencias");
            e.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Descripcion).HasMaxLength(500);
            e.Property(i => i.PedidoAnalista).HasMaxLength(500);
            e.Property(i => i.Resolucion).HasMaxLength(500);
            e.Property(i => i.CorreoRegistrador).HasMaxLength(256);
            e.Property(i => i.CorreoAnalista).HasMaxLength(256);
            e.Navigation(i => i.Reclamo).AutoInclude();
            EnlazarProyecto(e, i => i.ProyectoId);
            EnlazarDocumento(e, i => i.EvidenciaId);
            e.HasOne<DocumentoArchivo>().WithMany().HasForeignKey(i => i.CertificadoId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ReclamoSeguro>(e =>
        {
            e.ToTable("ReclamosSeguro");
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Aseguradora).HasMaxLength(120);
            e.Property(r => r.NumeroPoliza).HasMaxLength(40);
            e.Property(r => r.Respuesta).HasMaxLength(500);
            e.Property(r => r.CorreoAnalista).HasMaxLength(256);
            e.HasOne<Incidencia>().WithOne(i => i.Reclamo).HasForeignKey<ReclamoSeguro>(r => r.IncidenciaId).OnDelete(DeleteBehavior.Restrict);
        });

        // Cierre: ventas, gastos, liquidación, pagos y reclamos (RF-23 a RF-25).
        b.Entity<VentaProyecto>(e =>
        {
            e.ToTable("VentasProyecto");
            e.Property(v => v.Tipo).HasConversion<string>().HasMaxLength(20);
            e.Property(v => v.Comprador).HasMaxLength(150);
            e.Property(v => v.NumeroFactura).HasMaxLength(40);
            e.Property(v => v.MotivoAnulacion).HasMaxLength(500);
            e.Property(v => v.CorreoRegistrador).HasMaxLength(256);
            EnlazarProyecto(e, v => v.ProyectoId);
            EnlazarDocumento(e, v => v.FacturaId);
        });

        b.Entity<GastoProyecto>(e =>
        {
            e.ToTable("GastosProyecto");
            e.Property(g => g.Categoria).HasConversion<string>().HasMaxLength(20);
            e.Property(g => g.Descripcion).HasMaxLength(200);
            e.Property(g => g.MotivoAnulacion).HasMaxLength(500);
            e.Property(g => g.CorreoRegistrador).HasMaxLength(256);
            EnlazarProyecto(e, g => g.ProyectoId);
            EnlazarDocumento(e, g => g.ComprobanteId);
        });

        b.Entity<Liquidacion>(e =>
        {
            e.ToTable("Liquidaciones");
            e.Property(l => l.Id).ValueGeneratedNever();
            e.Property(l => l.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(l => l.CorreoCalculador).HasMaxLength(256);
            e.Property(l => l.CorreoAprobador).HasMaxLength(256);
            e.HasIndex(l => new { l.ProyectoId, l.Version }).IsUnique();
            e.Navigation(l => l.Pagos).AutoInclude();
            e.HasOne<ProyectoGanadero>().WithMany().HasForeignKey(l => l.ProyectoId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<PagoLiquidacion>(e =>
        {
            e.ToTable("PagosLiquidacion");
            e.Property(p => p.Id).ValueGeneratedNever();
            e.Ignore(p => p.MontoBs);
            e.Property(p => p.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.Banco).HasMaxLength(80);
            e.Property(p => p.NumeroCuenta).HasMaxLength(30);
            e.Property(p => p.MotivoFallo).HasMaxLength(200);
            e.Property(p => p.ReferenciaPago).HasMaxLength(40);
            e.Property(p => p.CodigoConstancia).HasMaxLength(30);
            e.Navigation(p => p.Reclamos).AutoInclude();
            e.HasIndex(p => new { p.LiquidacionId, p.InversionId }).IsUnique();
            e.HasOne<Liquidacion>().WithMany(l => l.Pagos).HasForeignKey(p => p.LiquidacionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Inversion>().WithMany().HasForeignKey(p => p.InversionId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ReclamoLiquidacion>(e =>
        {
            e.ToTable("ReclamosLiquidacion");
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Motivo).HasMaxLength(1000);
            e.Property(r => r.Respuesta).HasMaxLength(1000);
            e.Property(r => r.CorreoAnalista).HasMaxLength(256);
            e.HasOne<PagoLiquidacion>().WithMany(p => p.Reclamos).HasForeignKey(r => r.PagoLiquidacionId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    // Todo lo que pertenece a un proyecto lo referencia con FK y no se borra en cascada: es evidencia (RNF-03).
    private static void EnlazarProyecto<T>(EntityTypeBuilder<T> e, Expression<Func<T, object?>> clave) where T : class
    {
        e.HasIndex(clave);
        e.HasOne<ProyectoGanadero>().WithMany().HasForeignKey(clave).OnDelete(DeleteBehavior.Restrict);
    }

    private static void EnlazarDocumento<T>(EntityTypeBuilder<T> e, Expression<Func<T, object?>> clave) where T : class =>
        e.HasOne<DocumentoArchivo>().WithMany().HasForeignKey(clave).OnDelete(DeleteBehavior.Restrict);
}
