using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElmoSimulator.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddGunSpTalentLevel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "Exp",
                table: "Guns",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: 120L);

            migrationBuilder.AddColumn<long>(
                name: "SpTalentLevel",
                table: "Guns",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SpTalentLevel",
                table: "Guns");

            migrationBuilder.AlterColumn<long>(
                name: "Exp",
                table: "Guns",
                type: "bigint",
                nullable: false,
                defaultValue: 120L,
                oldClrType: typeof(long),
                oldType: "bigint");
        }
    }
}
