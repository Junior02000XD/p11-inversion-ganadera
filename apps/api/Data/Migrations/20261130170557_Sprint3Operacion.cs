using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace P11.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Sprint3Operacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ComisionPct",
                table: "Proyectos",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FinanciamientoMinimoBs",
                table: "Proyectos",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ParticipacionProductorPct",
                table: "Proyectos",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "ParticipacionDefinitiva",
                table: "Inversiones",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TextoContrato",
                table: "Inversiones",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProyectoId",
                table: "Documentos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AvancesProductivos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaMedicion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CabezasVivas = table.Column<int>(type: "int", nullable: false),
                    PesoPromedioKg = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    LitrosPorDia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Latitud = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitud = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    FotoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CorreoRegistrador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MotivoObservacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CorreoRevisor = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FechaRevision = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ComentarioRevision = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvancesProductivos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AvancesProductivos_Documentos_FotoId",
                        column: x => x.FotoId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AvancesProductivos_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EvaluacionesTecnicas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaVisita = table.Column<DateOnly>(type: "date", nullable: true),
                    PredioCoincide = table.Column<bool>(type: "bit", nullable: false),
                    AguaSuficiente = table.Column<bool>(type: "bit", nullable: false),
                    PasturaSuficiente = table.Column<bool>(type: "bit", nullable: false),
                    InfraestructuraAdecuada = table.Column<bool>(type: "bit", nullable: false),
                    SanidadVigente = table.Column<bool>(type: "bit", nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CorreoAnalista = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluacionesTecnicas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvaluacionesTecnicas_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GastosProyecto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MontoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ComprobanteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoRegistrador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaAnulacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GastosProyecto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GastosProyecto_Documentos_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GastosProyecto_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Incidencias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaOcurrencia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaReporte = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CabezasAfectadas = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    GastoExtraordinarioBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EvidenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoRegistrador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PedidoAnalista = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CertificadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Resolucion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CorreoAnalista = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FechaCierre = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Incidencias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Incidencias_Documentos_CertificadoId",
                        column: x => x.CertificadoId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Incidencias_Documentos_EvidenciaId",
                        column: x => x.EvidenciaId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Incidencias_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Liquidaciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CapitalAportadoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IngresosBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostosBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PerdidasBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ComisionBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UtilidadNetaBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ParteProductorBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalInversionistasBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCalculo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CorreoCalculador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FechaAprobacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CorreoAprobador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FechaLimiteReclamo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaFirme = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaPago = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Liquidaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Liquidaciones_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LotesGanado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCompra = table.Column<DateOnly>(type: "date", nullable: false),
                    Proveedor = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CantidadCabezas = table.Column<int>(type: "int", nullable: false),
                    PesoPromedioKg = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoTotalBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Caravanas = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    FacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoRegistrador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotesGanado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LotesGanado_Documentos_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LotesGanado_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosDinero",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InversionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MontoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosDinero", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosDinero_Inversiones_InversionId",
                        column: x => x.InversionId,
                        principalTable: "Inversiones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosDinero_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RondasFinanciamiento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaApertura = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaCierrePrevista = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaCierreReal = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MontoRecaudadoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RondasFinanciamiento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RondasFinanciamiento_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VentasProyecto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProyectoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Comprador = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MontoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NumeroFactura = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoRegistrador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaAnulacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentasProyecto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VentasProyecto_Documentos_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentasProyecto_Proyectos_ProyectoId",
                        column: x => x.ProyectoId,
                        principalTable: "Proyectos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReclamosSeguro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IncidenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Aseguradora = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NumeroPoliza = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MontoReclamadoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaPresentacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CorreoAnalista = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MontoIndemnizadoBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Respuesta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaResolucion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReclamosSeguro", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReclamosSeguro_Incidencias_IncidenciaId",
                        column: x => x.IncidenciaId,
                        principalTable: "Incidencias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagosLiquidacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LiquidacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InversionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CapitalBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UtilidadBs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaConformidad = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Banco = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MotivoFallo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ReferenciaPago = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CodigoConstancia = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FechaPago = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosLiquidacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagosLiquidacion_Inversiones_InversionId",
                        column: x => x.InversionId,
                        principalTable: "Inversiones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagosLiquidacion_Liquidaciones_LiquidacionId",
                        column: x => x.LiquidacionId,
                        principalTable: "Liquidaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TrasladosGanado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroGuia = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FechaEmisionGuia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaVencimientoGuia = table.Column<DateOnly>(type: "date", nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Destino = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FechaSalida = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaLlegada = table.Column<DateOnly>(type: "date", nullable: false),
                    CabezasEnviadas = table.Column<int>(type: "int", nullable: false),
                    CabezasRecibidas = table.Column<int>(type: "int", nullable: false),
                    GuiaDocumentoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoRegistrador = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrasladosGanado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrasladosGanado_Documentos_GuiaDocumentoId",
                        column: x => x.GuiaDocumentoId,
                        principalTable: "Documentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TrasladosGanado_LotesGanado_LoteId",
                        column: x => x.LoteId,
                        principalTable: "LotesGanado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReclamosLiquidacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PagoLiquidacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    FechaReclamo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Respuesta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CorreoAnalista = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    FechaRespuesta = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReclamosLiquidacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReclamosLiquidacion_PagosLiquidacion_PagoLiquidacionId",
                        column: x => x.PagoLiquidacionId,
                        principalTable: "PagosLiquidacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_ProyectoId",
                table: "Documentos",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_AvancesProductivos_FotoId",
                table: "AvancesProductivos",
                column: "FotoId");

            migrationBuilder.CreateIndex(
                name: "IX_AvancesProductivos_ProyectoId",
                table: "AvancesProductivos",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesTecnicas_ProyectoId",
                table: "EvaluacionesTecnicas",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_GastosProyecto_ComprobanteId",
                table: "GastosProyecto",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_GastosProyecto_ProyectoId",
                table: "GastosProyecto",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidencias_CertificadoId",
                table: "Incidencias",
                column: "CertificadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidencias_EvidenciaId",
                table: "Incidencias",
                column: "EvidenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidencias_ProyectoId",
                table: "Incidencias",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_Liquidaciones_ProyectoId_Version",
                table: "Liquidaciones",
                columns: new[] { "ProyectoId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LotesGanado_FacturaId",
                table: "LotesGanado",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_LotesGanado_ProyectoId",
                table: "LotesGanado",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosDinero_InversionId",
                table: "MovimientosDinero",
                column: "InversionId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosDinero_ProyectoId",
                table: "MovimientosDinero",
                column: "ProyectoId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosLiquidacion_InversionId",
                table: "PagosLiquidacion",
                column: "InversionId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosLiquidacion_LiquidacionId_InversionId",
                table: "PagosLiquidacion",
                columns: new[] { "LiquidacionId", "InversionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReclamosLiquidacion_PagoLiquidacionId",
                table: "ReclamosLiquidacion",
                column: "PagoLiquidacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReclamosSeguro_IncidenciaId",
                table: "ReclamosSeguro",
                column: "IncidenciaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RondasFinanciamiento_ProyectoId",
                table: "RondasFinanciamiento",
                column: "ProyectoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TrasladosGanado_GuiaDocumentoId",
                table: "TrasladosGanado",
                column: "GuiaDocumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_TrasladosGanado_LoteId",
                table: "TrasladosGanado",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_TrasladosGanado_NumeroGuia",
                table: "TrasladosGanado",
                column: "NumeroGuia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VentasProyecto_FacturaId",
                table: "VentasProyecto",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_VentasProyecto_ProyectoId",
                table: "VentasProyecto",
                column: "ProyectoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Documentos_Proyectos_ProyectoId",
                table: "Documentos",
                column: "ProyectoId",
                principalTable: "Proyectos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Datos que ya existían: la ronda sale de las columnas del proyecto y los aportes pagados pasan al libro de dinero.
            migrationBuilder.Sql("""
                UPDATE Proyectos SET FinanciamientoMinimoBs = ROUND(MontoRequeridoBs * 0.7, 0), ParticipacionProductorPct = 30;
                UPDATE Proyectos SET ComisionPct = 5 WHERE FechaPublicacion IS NOT NULL;
                INSERT INTO RondasFinanciamiento (Id, ProyectoId, FechaApertura, FechaCierrePrevista, Estado)
                    SELECT NEWID(), Id, FechaPublicacion, FechaCierrePrevista, 'Abierta' FROM Proyectos WHERE FechaCierrePrevista IS NOT NULL;
                INSERT INTO MovimientosDinero (Id, ProyectoId, InversionId, Tipo, MontoBs, Fecha, Descripcion, Referencia)
                    SELECT NEWID(), ProyectoId, Id, 'Aporte', MontoBs, FechaPago, N'Aporte por QR', ReferenciaPago FROM Inversiones WHERE Estado = 'Pagada';
                """);

            migrationBuilder.DropColumn(
                name: "FechaCierrePrevista",
                table: "Proyectos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Documentos_Proyectos_ProyectoId",
                table: "Documentos");

            migrationBuilder.DropTable(
                name: "AvancesProductivos");

            migrationBuilder.DropTable(
                name: "EvaluacionesTecnicas");

            migrationBuilder.DropTable(
                name: "GastosProyecto");

            migrationBuilder.DropTable(
                name: "MovimientosDinero");

            migrationBuilder.DropTable(
                name: "ReclamosLiquidacion");

            migrationBuilder.DropTable(
                name: "ReclamosSeguro");

            migrationBuilder.DropTable(
                name: "RondasFinanciamiento");

            migrationBuilder.DropTable(
                name: "TrasladosGanado");

            migrationBuilder.DropTable(
                name: "VentasProyecto");

            migrationBuilder.DropTable(
                name: "PagosLiquidacion");

            migrationBuilder.DropTable(
                name: "Incidencias");

            migrationBuilder.DropTable(
                name: "LotesGanado");

            migrationBuilder.DropTable(
                name: "Liquidaciones");

            migrationBuilder.DropIndex(
                name: "IX_Documentos_ProyectoId",
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "ComisionPct",
                table: "Proyectos");

            migrationBuilder.DropColumn(
                name: "FinanciamientoMinimoBs",
                table: "Proyectos");

            migrationBuilder.DropColumn(
                name: "ParticipacionProductorPct",
                table: "Proyectos");

            migrationBuilder.DropColumn(
                name: "ParticipacionDefinitiva",
                table: "Inversiones");

            migrationBuilder.DropColumn(
                name: "TextoContrato",
                table: "Inversiones");

            migrationBuilder.DropColumn(
                name: "ProyectoId",
                table: "Documentos");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaCierrePrevista",
                table: "Proyectos",
                type: "datetimeoffset",
                nullable: true);
        }
    }
}
