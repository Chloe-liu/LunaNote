using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LunaNote.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddNotesFontSizeSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "NotesEditorFontSize",
                table: "AppSettings",
                type: "float",
                nullable: false,
                defaultValue: 14.0);

            migrationBuilder.AddColumn<double>(
                name: "NotesFileManagerFontSize",
                table: "AppSettings",
                type: "float",
                nullable: false,
                defaultValue: 14.0);

            migrationBuilder.AddColumn<double>(
                name: "NotesPreviewFontSize",
                table: "AppSettings",
                type: "float",
                nullable: false,
                defaultValue: 14.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotesEditorFontSize",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "NotesFileManagerFontSize",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "NotesPreviewFontSize",
                table: "AppSettings");
        }
    }
}
