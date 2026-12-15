using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarNotificacoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Notificacoes",
                columns: table => new
                {
                    IdNotificacao = table
                        .Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdUsuarioDestino = table.Column<int>(type: "int", nullable: false),
                    IdUsuarioOrigem = table.Column<int>(type: "int", nullable: true),
                    Tipo = table.Column<string>(
                        type: "nvarchar(50)",
                        maxLength: 50,
                        nullable: false
                    ),
                    Titulo = table.Column<string>(
                        type: "nvarchar(140)",
                        maxLength: 140,
                        nullable: false
                    ),
                    Mensagem = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    LinkDestino = table.Column<string>(
                        type: "nvarchar(250)",
                        maxLength: 250,
                        nullable: true
                    ),
                    IdReferencia = table.Column<int>(type: "int", nullable: true),
                    Lida = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataLeitura = table.Column<DateTime>(type: "datetime2", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificacoes", x => x.IdNotificacao);
                    table.ForeignKey(
                        name: "FK_Notificacoes_Usuarios_IdUsuarioDestino",
                        column: x => x.IdUsuarioDestino,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_Notificacoes_Usuarios_IdUsuarioOrigem",
                        column: x => x.IdUsuarioOrigem,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_Notificacoes_IdUsuarioDestino_Lida_DataCriacao",
                table: "Notificacoes",
                columns: new[] { "IdUsuarioDestino", "Lida", "DataCriacao" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_Notificacoes_IdUsuarioOrigem",
                table: "Notificacoes",
                column: "IdUsuarioOrigem"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Notificacoes");
        }
    }
}
