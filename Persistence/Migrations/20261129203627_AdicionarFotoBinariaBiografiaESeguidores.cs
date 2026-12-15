using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarFotoBinariaBiografiaESeguidores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BiografiaGamer",
                table: "Usuarios",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "FotosPerfilUsuarios",
                columns: table => new
                {
                    IdUsuario = table.Column<int>(type: "int", nullable: false),
                    Dados = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    ContentType = table.Column<string>(
                        type: "nvarchar(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    TamanhoBytes = table.Column<int>(type: "int", nullable: false),
                    DataAtualizacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FotosPerfilUsuarios", x => x.IdUsuario);
                    table.ForeignKey(
                        name: "FK_FotosPerfilUsuarios_Usuarios_IdUsuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "UsuariosSeguidores",
                columns: table => new
                {
                    IdSeguidor = table.Column<int>(type: "int", nullable: false),
                    IdSeguido = table.Column<int>(type: "int", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuariosSeguidores", x => new
                    {
                        x.IdSeguidor,
                        x.IdSeguido,
                    });
                    table.ForeignKey(
                        name: "FK_UsuariosSeguidores_Usuarios_IdSeguido",
                        column: x => x.IdSeguido,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                    table.ForeignKey(
                        name: "FK_UsuariosSeguidores_Usuarios_IdSeguidor",
                        column: x => x.IdSeguidor,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosSeguidores_IdSeguido",
                table: "UsuariosSeguidores",
                column: "IdSeguido"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "FotosPerfilUsuarios");

            migrationBuilder.DropTable(name: "UsuariosSeguidores");

            migrationBuilder.DropColumn(name: "BiografiaGamer", table: "Usuarios");
        }
    }
}
