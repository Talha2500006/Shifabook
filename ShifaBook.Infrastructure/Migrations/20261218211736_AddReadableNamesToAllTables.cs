using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShifaBook.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReadableNamesToAllTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "full_name",
                table: "patients",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "recipient_name",
                table: "notifications",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "department_name",
                table: "doctors",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "full_name",
                table: "doctors",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "doctor_name",
                table: "doctor_schedules",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "doctor_name",
                table: "consultation_notes",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "patient_name",
                table: "consultation_notes",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            if (ActiveProvider == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                migrationBuilder.Sql("""
                    UPDATE patients p
                    SET full_name = u.full_name
                    FROM users u
                    WHERE p.user_id = u."Id";

                    UPDATE doctors d
                    SET full_name = u.full_name,
                        department_name = dep.name
                    FROM users u, departments dep
                    WHERE d.user_id = u."Id"
                      AND d.department_id = dep.id;

                    UPDATE doctor_schedules s
                    SET doctor_name = d.full_name
                    FROM doctors d
                    WHERE s.doctor_id = d.id;

                    UPDATE consultation_notes c
                    SET patient_name = a.patient_name,
                        doctor_name = a.doctor_name
                    FROM appointments a
                    WHERE c.appointment_id = a.id;

                    UPDATE notifications n
                    SET recipient_name = u.full_name
                    FROM users u
                    WHERE n.user_id = u."Id";
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "full_name",
                table: "patients");

            migrationBuilder.DropColumn(
                name: "recipient_name",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "department_name",
                table: "doctors");

            migrationBuilder.DropColumn(
                name: "full_name",
                table: "doctors");

            migrationBuilder.DropColumn(
                name: "doctor_name",
                table: "doctor_schedules");

            migrationBuilder.DropColumn(
                name: "doctor_name",
                table: "consultation_notes");

            migrationBuilder.DropColumn(
                name: "patient_name",
                table: "consultation_notes");
        }
    }
}
