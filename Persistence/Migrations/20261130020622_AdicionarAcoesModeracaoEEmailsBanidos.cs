using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarAcoesModeracaoEEmailsBanidos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcoesModeracao",
                columns: table => new
                {
                    Id = table
                        .Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdModerador = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(
                        type: "nvarchar(40)",
                        maxLength: 40,
                        nullable: false
                    ),
                    IdUsuarioAlvo = table.Column<int>(type: "int", nullable: true),
                    IdPost = table.Column<int>(type: "int", nullable: true),
                    IdComentario = table.Column<int>(type: "int", nullable: true),
                    Motivo = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    Descricao = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcoesModeracao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcoesModeracao_Usuarios_IdModerador",
                        column: x => x.IdModerador,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_AcoesModeracao_Usuarios_IdUsuarioAlvo",
                        column: x => x.IdUsuarioAlvo,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "EmailsBanidos",
                columns: table => new
                {
                    Id = table
                        .Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(
                        type: "nvarchar(254)",
                        maxLength: 254,
                        nullable: false
                    ),
                    IdUsuarioBanido = table.Column<int>(type: "int", nullable: true),
                    IdAdmin = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailsBanidos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmailsBanidos_Usuarios_IdAdmin",
                        column: x => x.IdAdmin,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_AcoesModeracao_DataCriacao",
                table: "AcoesModeracao",
                column: "DataCriacao"
            );

            migrationBuilder.CreateIndex(
                name: "IX_AcoesModeracao_IdModerador",
                table: "AcoesModeracao",
                column: "IdModerador"
            );

            migrationBuilder.CreateIndex(
                name: "IX_AcoesModeracao_IdUsuarioAlvo",
                table: "AcoesModeracao",
                column: "IdUsuarioAlvo"
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailsBanidos_Email",
                table: "EmailsBanidos",
                column: "Email",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_EmailsBanidos_IdAdmin",
                table: "EmailsBanidos",
                column: "IdAdmin"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AcoesModeracao");

            migrationBuilder.DropTable(name: "EmailsBanidos");
        }
    }
}
