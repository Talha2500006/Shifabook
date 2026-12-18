using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShifaBook.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNamesToAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "doctor_name",
                table: "appointments",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "patient_name",
                table: "appointments",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            if (ActiveProvider == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                migrationBuilder.Sql("""
                    UPDATE appointments a
                    SET patient_name = pu.full_name,
                        doctor_name = du.full_name
                    FROM patients p
                    JOIN users pu ON pu."Id" = p.user_id,
                         doctors d
                    JOIN users du ON du."Id" = d.user_id
                    WHERE a.patient_id = p.id
                      AND a.doctor_id = d.id;
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "doctor_name",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "patient_name",
                table: "appointments");
        }
    }
}
