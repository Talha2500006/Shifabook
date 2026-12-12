using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShifaBook.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReadableViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider != "Npgsql.EntityFrameworkCore.PostgreSQL") return;

            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW v_users AS
                SELECT LEFT("Id"::text, 8) AS short_id, full_name, "Email" AS email, phone, role, created_at
                FROM users;

                CREATE OR REPLACE VIEW v_doctors AS
                SELECT LEFT(d.id::text, 8) AS short_id, u.full_name, dep.name AS department, d.qualification, d.experience_years, d.consultation_fee
                FROM doctors d
                JOIN users u ON u."Id" = d.user_id
                JOIN departments dep ON dep.id = d.department_id;

                CREATE OR REPLACE VIEW v_patients AS
                SELECT LEFT(p.id::text, 8) AS short_id, u.full_name, u."Email" AS email, p.gender, p.date_of_birth
                FROM patients p
                JOIN users u ON u."Id" = p.user_id;

                CREATE OR REPLACE VIEW v_appointments AS
                SELECT LEFT(a.id::text, 8) AS short_id, pu.full_name AS patient, du.full_name AS doctor, dep.name AS department, a.slot_start, a.status, a.reason
                FROM appointments a
                JOIN patients p ON p.id = a.patient_id
                JOIN users pu ON pu."Id" = p.user_id
                JOIN doctors d ON d.id = a.doctor_id
                JOIN users du ON du."Id" = d.user_id
                JOIN departments dep ON dep.id = d.department_id;

                CREATE OR REPLACE VIEW v_notifications AS
                SELECT LEFT(n.id::text, 8) AS short_id, u.full_name AS recipient, n.message, n.status, n.created_at
                FROM notifications n
                JOIN users u ON u."Id" = n.user_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider != "Npgsql.EntityFrameworkCore.PostgreSQL") return;

            migrationBuilder.Sql("""
                DROP VIEW IF EXISTS v_notifications;
                DROP VIEW IF EXISTS v_appointments;
                DROP VIEW IF EXISTS v_patients;
                DROP VIEW IF EXISTS v_doctors;
                DROP VIEW IF EXISTS v_users;
                """);
        }
    }
}
