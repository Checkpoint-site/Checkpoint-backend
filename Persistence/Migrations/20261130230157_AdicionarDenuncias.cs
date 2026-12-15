using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarDenuncias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Denuncias",
                columns: table => new
                {
                    IdDenuncia = table
                        .Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdUsuarioDenunciante = table.Column<int>(type: "int", nullable: false),
                    TipoAlvo = table.Column<string>(
                        type: "nvarchar(30)",
                        maxLength: 30,
                        nullable: false
                    ),
                    IdPost = table.Column<int>(type: "int", nullable: true),
                    IdComentario = table.Column<int>(type: "int", nullable: true),
                    IdUsuarioAlvo = table.Column<int>(type: "int", nullable: true),
                    Categoria = table.Column<string>(
                        type: "nvarchar(40)",
                        maxLength: 40,
                        nullable: false
                    ),
                    Descricao = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: false
                    ),
                    Status = table.Column<string>(
                        type: "nvarchar(30)",
                        maxLength: 30,
                        nullable: false,
                        defaultValue: "Pendente"
                    ),
                    IdAvaliador = table.Column<int>(type: "int", nullable: true),
                    ObservacaoResolucao = table.Column<string>(
                        type: "nvarchar(500)",
                        maxLength: 500,
                        nullable: true
                    ),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DataResolucao = table.Column<DateTime>(type: "datetime2", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Denuncias", x => x.IdDenuncia);
                    table.ForeignKey(
                        name: "FK_Denuncias_Comentarios_IdComentario",
                        column: x => x.IdComentario,
                        principalTable: "Comentarios",
                        principalColumn: "IdComentario",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_Denuncias_Posts_IdPost",
                        column: x => x.IdPost,
                        principalTable: "Posts",
                        principalColumn: "IdPost",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_Denuncias_Usuarios_IdAvaliador",
                        column: x => x.IdAvaliador,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_Denuncias_Usuarios_IdUsuarioAlvo",
                        column: x => x.IdUsuarioAlvo,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_Denuncias_Usuarios_IdUsuarioDenunciante",
                        column: x => x.IdUsuarioDenunciante,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_Denuncias_IdAvaliador",
                table: "Denuncias",
                column: "IdAvaliador"
            );

            migrationBuilder.CreateIndex(
                name: "IX_Denuncias_IdComentario",
                table: "Denuncias",
                column: "IdComentario"
            );

            migrationBuilder.CreateIndex(
                name: "IX_Denuncias_IdPost",
                table: "Denuncias",
                column: "IdPost"
            );

            migrationBuilder.CreateIndex(
                name: "IX_Denuncias_IdUsuarioAlvo",
                table: "Denuncias",
                column: "IdUsuarioAlvo"
            );

            migrationBuilder.CreateIndex(
                name: "IX_Denuncias_IdUsuarioDenunciante_TipoAlvo_Status",
                table: "Denuncias",
                columns: new[] { "IdUsuarioDenunciante", "TipoAlvo", "Status" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_Denuncias_Status_DataCriacao",
                table: "Denuncias",
                columns: new[] { "Status", "DataCriacao" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Denuncias");
        }
    }
}
