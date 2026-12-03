using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agenda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkPrivadoReserva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TokenHash",
                table: "Agendamentos",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            // Reservas antigas têm '' (string vazia). Vários '' quebrariam o índice único;
            // vários NULL não quebram. Então antiga = NULL = "sem link".
            migrationBuilder.Sql("UPDATE \"Agendamentos\" SET \"TokenHash\" = NULL WHERE \"TokenHash\" = '';");

            migrationBuilder.CreateIndex(
                name: "IX_Agendamentos_TokenHash",
                table: "Agendamentos",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Agendamentos_TokenHash",
                table: "Agendamentos");

            migrationBuilder.Sql("UPDATE \"Agendamentos\" SET \"TokenHash\" = '' WHERE \"TokenHash\" IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "TokenHash",
                table: "Agendamentos",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
