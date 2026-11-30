using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace P11.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class NombresDescriptivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PublicadoEn",
                table: "Proyectos",
                newName: "FechaPublicacion");

            migrationBuilder.RenameColumn(
                name: "MontoMinimoBs",
                table: "Proyectos",
                newName: "InversionMinimaBs");

            migrationBuilder.RenameColumn(
                name: "CreadoEn",
                table: "Proyectos",
                newName: "FechaCreacion");

            migrationBuilder.RenameColumn(
                name: "CierreRondaEn",
                table: "Proyectos",
                newName: "FechaCierrePrevista");

            migrationBuilder.RenameColumn(
                name: "ReservadaHasta",
                table: "Inversiones",
                newName: "FechaLimiteReserva");

            migrationBuilder.RenameColumn(
                name: "PagadaEn",
                table: "Inversiones",
                newName: "FechaPago");

            migrationBuilder.RenameColumn(
                name: "CreadaEn",
                table: "Inversiones",
                newName: "FechaCreacion");

            migrationBuilder.RenameColumn(
                name: "ContratoVersion",
                table: "Inversiones",
                newName: "VersionContrato");

            migrationBuilder.RenameColumn(
                name: "ContratoAceptadoPor",
                table: "Inversiones",
                newName: "CorreoFirmante");

            migrationBuilder.RenameColumn(
                name: "ContratoAceptadoEn",
                table: "Inversiones",
                newName: "FechaFirmaContrato");

            migrationBuilder.RenameColumn(
                name: "SubidoEn",
                table: "Documentos",
                newName: "FechaCarga");

            migrationBuilder.RenameColumn(
                name: "RevisadoPor",
                table: "Documentos",
                newName: "CorreoRevisor");

            migrationBuilder.RenameColumn(
                name: "RevisadoEn",
                table: "Documentos",
                newName: "FechaRevision");

            migrationBuilder.RenameColumn(
                name: "UsadoEn",
                table: "CodigosOtp",
                newName: "FechaUso");

            migrationBuilder.RenameColumn(
                name: "ExpiraEn",
                table: "CodigosOtp",
                newName: "FechaExpiracion");

            migrationBuilder.RenameColumn(
                name: "CreadoEn",
                table: "AspNetUsers",
                newName: "FechaCreacion");

            migrationBuilder.RenameColumn(
                name: "ConsentimientoDatosEn",
                table: "AspNetUsers",
                newName: "FechaConsentimiento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "InversionMinimaBs",
                table: "Proyectos",
                newName: "MontoMinimoBs");

            migrationBuilder.RenameColumn(
                name: "FechaPublicacion",
                table: "Proyectos",
                newName: "PublicadoEn");

            migrationBuilder.RenameColumn(
                name: "FechaCreacion",
                table: "Proyectos",
                newName: "CreadoEn");

            migrationBuilder.RenameColumn(
                name: "FechaCierrePrevista",
                table: "Proyectos",
                newName: "CierreRondaEn");

            migrationBuilder.RenameColumn(
                name: "VersionContrato",
                table: "Inversiones",
                newName: "ContratoVersion");

            migrationBuilder.RenameColumn(
                name: "FechaPago",
                table: "Inversiones",
                newName: "PagadaEn");

            migrationBuilder.RenameColumn(
                name: "FechaLimiteReserva",
                table: "Inversiones",
                newName: "ReservadaHasta");

            migrationBuilder.RenameColumn(
                name: "FechaFirmaContrato",
                table: "Inversiones",
                newName: "ContratoAceptadoEn");

            migrationBuilder.RenameColumn(
                name: "FechaCreacion",
                table: "Inversiones",
                newName: "CreadaEn");

            migrationBuilder.RenameColumn(
                name: "CorreoFirmante",
                table: "Inversiones",
                newName: "ContratoAceptadoPor");

            migrationBuilder.RenameColumn(
                name: "FechaRevision",
                table: "Documentos",
                newName: "RevisadoEn");

            migrationBuilder.RenameColumn(
                name: "FechaCarga",
                table: "Documentos",
                newName: "SubidoEn");

            migrationBuilder.RenameColumn(
                name: "CorreoRevisor",
                table: "Documentos",
                newName: "RevisadoPor");

            migrationBuilder.RenameColumn(
                name: "FechaUso",
                table: "CodigosOtp",
                newName: "UsadoEn");

            migrationBuilder.RenameColumn(
                name: "FechaExpiracion",
                table: "CodigosOtp",
                newName: "ExpiraEn");

            migrationBuilder.RenameColumn(
                name: "FechaCreacion",
                table: "AspNetUsers",
                newName: "CreadoEn");

            migrationBuilder.RenameColumn(
                name: "FechaConsentimiento",
                table: "AspNetUsers",
                newName: "ConsentimientoDatosEn");
        }
    }
}
