using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarCodigoPublicoUsuario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoPublico",
                table: "Usuarios",
                type: "varchar(12)",
                unicode: false,
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            // Backfill: gera um código público aleatório (base62) para cada usuário existente.
            migrationBuilder.Sql(@"
DECLARE @alfabeto varchar(62) = '0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz';
DECLARE @id int;
DECLARE @codigo varchar(12);
DECLARE @i int;

DECLARE cursor_usuarios CURSOR LOCAL STATIC FORWARD_ONLY FOR
    SELECT Id FROM Usuarios WHERE CodigoPublico = '';

OPEN cursor_usuarios;
FETCH NEXT FROM cursor_usuarios INTO @id;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @codigo = '';
    SET @i = 0;
    WHILE @i < 12
    BEGIN
        SET @codigo = @codigo + SUBSTRING(@alfabeto, (CAST(CRYPT_GEN_RANDOM(1) AS int) % 62) + 1, 1);
        SET @i = @i + 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM Usuarios WHERE CodigoPublico = @codigo)
    BEGIN
        UPDATE Usuarios SET CodigoPublico = @codigo WHERE Id = @id;
        FETCH NEXT FROM cursor_usuarios INTO @id;
    END;
END;

CLOSE cursor_usuarios;
DEALLOCATE cursor_usuarios;
");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_CodigoPublico",
                table: "Usuarios",
                column: "CodigoPublico",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Usuarios_CodigoPublico",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "CodigoPublico",
                table: "Usuarios");
        }
    }
}
