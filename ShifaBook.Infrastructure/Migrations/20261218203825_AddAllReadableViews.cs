using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShifaBook.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAllReadableViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider != "Npgsql.EntityFrameworkCore.PostgreSQL") return;

            migrationBuilder.Sql("""
                DROP VIEW IF EXISTS v_knowledge;
                DROP VIEW IF EXISTS v_consultation_notes;
                DROP VIEW IF EXISTS v_schedules;
                DROP VIEW IF EXISTS v_departments;
                DROP VIEW IF EXISTS v_notifications;
                DROP VIEW IF EXISTS v_appointments;
                DROP VIEW IF EXISTS v_patients;
                DROP VIEW IF EXISTS v_doctors;
                DROP VIEW IF EXISTS v_users;

                CREATE VIEW v_users AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY created_at, "Email") AS id,
                    LEFT("Id"::text, 8) AS short_id,
                    full_name,
                    "Email" AS email,
                    phone,
                    role,
                    TO_CHAR(created_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI') AS created
                FROM users;

                CREATE OR REPLACE VIEW v_departments AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY name) AS id,
                    LEFT(id::text, 8) AS short_id,
                    name,
                    description
                FROM departments;

                CREATE OR REPLACE VIEW v_doctors AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY dep.name, u.full_name) AS id,
                    LEFT(d.id::text, 8) AS short_id,
                    u.full_name AS doctor,
                    u."Email" AS email,
                    dep.name AS department,
                    d.qualification,
                    d.experience_years AS yrs_exp,
                    d.consultation_fee AS fee_pkr
                FROM doctors d
                JOIN users u ON u."Id" = d.user_id
                JOIN departments dep ON dep.id = d.department_id;

                CREATE OR REPLACE VIEW v_patients AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY u.full_name) AS id,
                    LEFT(p.id::text, 8) AS short_id,
                    u.full_name AS patient,
                    u."Email" AS email,
                    u.phone,
                    p.gender,
                    p.date_of_birth AS dob
                FROM patients p
                JOIN users u ON u."Id" = p.user_id;

                CREATE OR REPLACE VIEW v_schedules AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY u.full_name, s.day_of_week) AS id,
                    u.full_name AS doctor,
                    dep.name AS department,
                    s.day_of_week AS day,
                    TO_CHAR(s.start_time, 'HH24:MI') AS starts,
                    TO_CHAR(s.end_time, 'HH24:MI') AS ends,
                    s.slot_minutes AS slot_min
                FROM doctor_schedules s
                JOIN doctors d ON d.id = s.doctor_id
                JOIN users u ON u."Id" = d.user_id
                JOIN departments dep ON dep.id = d.department_id;

                CREATE OR REPLACE VIEW v_appointments AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY a.slot_start DESC) AS id,
                    LEFT(a.id::text, 8) AS short_id,
                    pu.full_name AS patient,
                    du.full_name AS doctor,
                    dep.name AS department,
                    TO_CHAR(a.slot_start AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI') AS slot_time,
                    a.status,
                    COALESCE(a.reason, '-') AS reason
                FROM appointments a
                JOIN patients p ON p.id = a.patient_id
                JOIN users pu ON pu."Id" = p.user_id
                JOIN doctors d ON d.id = a.doctor_id
                JOIN users du ON du."Id" = d.user_id
                JOIN departments dep ON dep.id = d.department_id;

                CREATE OR REPLACE VIEW v_consultation_notes AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY c.created_at DESC) AS id,
                    LEFT(c.id::text, 8) AS short_id,
                    pu.full_name AS patient,
                    du.full_name AS doctor,
                    TO_CHAR(a.slot_start AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI') AS visit_date,
                    c.diagnosis,
                    c.notes
                FROM consultation_notes c
                JOIN appointments a ON a.id = c.appointment_id
                JOIN patients p ON p.id = a.patient_id
                JOIN users pu ON pu."Id" = p.user_id
                JOIN doctors d ON d.id = a.doctor_id
                JOIN users du ON du."Id" = d.user_id;

                CREATE OR REPLACE VIEW v_notifications AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY n.created_at DESC) AS id,
                    LEFT(n.id::text, 8) AS short_id,
                    u.full_name AS recipient,
                    n.message,
                    n.status,
                    TO_CHAR(n.created_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI') AS created
                FROM notifications n
                JOIN users u ON u."Id" = n.user_id;

                CREATE OR REPLACE VIEW v_knowledge AS
                SELECT
                    ROW_NUMBER() OVER (ORDER BY k.title) AS id,
                    LEFT(k.id::text, 8) AS short_id,
                    COALESCE(dep.name, 'General') AS department,
                    k.title,
                    k.content,
                    CASE WHEN k.embedding IS NOT NULL THEN 'Yes' ELSE 'No' END AS has_embedding
                FROM knowledge_documents k
                LEFT JOIN departments dep ON dep.id = k.department_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider != "Npgsql.EntityFrameworkCore.PostgreSQL") return;

            migrationBuilder.Sql("""
                DROP VIEW IF EXISTS v_knowledge;
                DROP VIEW IF EXISTS v_consultation_notes;
                DROP VIEW IF EXISTS v_schedules;
                DROP VIEW IF EXISTS v_departments;
                DROP VIEW IF EXISTS v_notifications;
                DROP VIEW IF EXISTS v_appointments;
                DROP VIEW IF EXISTS v_patients;
                DROP VIEW IF EXISTS v_doctors;
                DROP VIEW IF EXISTS v_users;
                """);
        }
    }
}
