#pragma warning disable SKEXP0070
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Infrastructure.Data;

public static class DbSeeder
{
    public const string DemoPassword = "ShifaBook123!";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        // Ensure roles exist
        foreach (var role in Enum.GetNames<UserRole>())
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        // 1. Departments (5)
        var departments = await SeedDepartmentsAsync(db, cancellationToken);

        // 2. Admin (1)
        await EnsureUserAsync(
            userManager,
            "admin@shifabook.test",
            "Clinic Administrator",
            "+92-300-0000001",
            UserRole.Admin);

        // 3. Doctors (8) + Mon-Fri 30-min schedules
        await SeedDoctorsAsync(db, userManager, departments, cancellationToken);

        // 4. Demo Patients (3)
        await SeedPatientsAsync(db, userManager, cancellationToken);

        // 5. Knowledge Documents (~10, with embeddings generated when Gemini:ApiKey is present)
        await SeedKnowledgeDocumentsAsync(db, departments, sp.GetService<IConfiguration>(), logger, cancellationToken);

        logger.LogInformation("Database seeding completed.");
    }

    private static async Task<Dictionary<string, Department>> SeedDepartmentsAsync(
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var specs = new (string Name, string Description)[]
        {
            ("General Medicine", "Primary care, fever, infections, fatigue, headaches, and routine health checkups."),
            ("Cardiology", "Heart health, blood pressure, palpitations, cholesterol, and cardiovascular care."),
            ("Dermatology", "Skin rashes, acne, eczema, allergies, hair, and nail conditions."),
            ("Pediatrics", "Infant, child, and adolescent health, vaccinations, growth, and childhood illnesses."),
            ("ENT", "Ear, nose, throat, sinusitis, hearing issues, tonsillitis, and allergies.")
        };

        var existing = await db.Departments.ToDictionaryAsync(d => d.Name, cancellationToken);
        foreach (var (name, desc) in specs)
        {
            if (!existing.ContainsKey(name))
            {
                var dept = new Department { Id = Guid.NewGuid(), Name = name, Description = desc };
                db.Departments.Add(dept);
                existing[name] = dept;
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        return existing;
    }

    private static async Task SeedDoctorsAsync(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        Dictionary<string, Department> departments,
        CancellationToken cancellationToken)
    {
        var specs = new (string Email, string Name, string Dept, string Qual, int Exp, decimal Fee)[]
        {
            ("doctor1@shifabook.test", "Dr. Ayesha Khan", "General Medicine", "MBBS, FCPS (Internal Medicine)", 9, 1500m),
            ("doctor2@shifabook.test", "Dr. Bilal Ahmed", "General Medicine", "MBBS, MRCGP (Family Medicine)", 6, 1200m),
            ("doctor3@shifabook.test", "Dr. Tariq Mahmood", "Cardiology", "MBBS, FCPS (Interventional Cardiology)", 14, 3000m),
            ("doctor4@shifabook.test", "Dr. Sana Farooq", "Cardiology", "MBBS, MD (Cardiac Electrophysiology)", 8, 2500m),
            ("doctor5@shifabook.test", "Dr. Hina Malik", "Dermatology", "MBBS, FCPS (Clinical & Laser Dermatology)", 7, 2000m),
            ("doctor6@shifabook.test", "Dr. Usman Raza", "Pediatrics", "MBBS, DCH, FCPS (Pediatric Neonatology)", 11, 1800m),
            ("doctor7@shifabook.test", "Dr. Zara Siddiqui", "Pediatrics", "MBBS, FCPS (Pediatric Pulmonology)", 5, 1600m),
            ("doctor8@shifabook.test", "Dr. Kamran Qureshi", "ENT", "MBBS, FCPS (Rhinology & Sinus Surgery)", 10, 2200m),
            ("doctor9@shifabook.test", "Dr. Nadia Javed", "Dermatology", "MBBS, DDV, FCPS (Pediatric Dermatology)", 9, 2200m),
            ("doctor10@shifabook.test", "Dr. Faisal Mehmood", "Cardiology", "MBBS, MRCP, FCPS (Heart Failure Specialist)", 12, 2800m),
            ("doctor11@shifabook.test", "Dr. Mariam Tariq", "ENT", "MBBS, MS (Otology & Head-Neck Surgery)", 8, 2400m),
            ("doctor12@shifabook.test", "Dr. Hamza Butt", "General Medicine", "MBBS, FCPS (Infectious Diseases & Diabetes)", 10, 1800m),
            ("doctor13@shifabook.test", "Dr. Saima Nawaz", "Pediatrics", "MBBS, FCPS (Pediatric Allergy & Nutrition)", 7, 1700m),
            ("doctor14@shifabook.test", "Dr. Salman Qadir", "Cardiology", "MBBS, FCPS (Preventive Cardiology & Echo)", 11, 2700m),
            ("doctor15@shifabook.test", "Dr. Amna Rehman", "Dermatology", "MBBS, FCPS (Cosmetic & Clinical Dermatology)", 6, 2100m),
            ("doctor16@shifabook.test", "Dr. Zainab Hassan", "ENT", "MBBS, FCPS (Pediatric ENT & Audiology)", 9, 2300m),
            ("doctor17@shifabook.test", "Dr. Omar Farooq", "General Medicine", "MBBS, MRCP (Internal & Geriatric Medicine)", 13, 1900m),
            ("doctor18@shifabook.test", "Dr. Hira Yousuf", "Pediatrics", "MBBS, FCPS (Developmental Pediatrics)", 8, 1750m)
        };

        var weekdays = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        };

        for (var i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            var user = await EnsureUserAsync(
                userManager,
                s.Email,
                s.Name,
                $"+92-300-1000{i + 1:D2}",
                UserRole.Doctor);

            var doctor = await db.Doctors
                .Include(d => d.Schedules)
                .FirstOrDefaultAsync(d => d.UserId == user.Id, cancellationToken);

            if (doctor is null)
            {
                doctor = new Doctor
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    FullName = s.Name,
                    DepartmentId = departments[s.Dept].Id,
                    DepartmentName = s.Dept,
                    Qualification = s.Qual,
                    ExperienceYears = s.Exp,
                    ConsultationFee = s.Fee
                };
                db.Doctors.Add(doctor);

                foreach (var day in weekdays)
                {
                    db.DoctorSchedules.Add(new DoctorSchedule
                    {
                        Id = Guid.NewGuid(),
                        DoctorId = doctor.Id,
                        DoctorName = s.Name,
                        DayOfWeek = day,
                        StartTime = new TimeOnly(9, 0),
                        EndTime = new TimeOnly(17, 0),
                        SlotMinutes = 30
                    });
                }
            }
            else if (doctor.Qualification != s.Qual)
            {
                doctor.Qualification = s.Qual;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedPatientsAsync(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        CancellationToken cancellationToken)
    {
        var specs = new (string Email, string Name, string Phone, DateOnly Dob, string Gender)[]
        {
            ("patient1@shifabook.test", "Talha Anwar", "+92-300-2000001", new DateOnly(2002, 4, 15), "Male"),
            ("patient2@shifabook.test", "Umar Saifal", "+92-300-2000002", new DateOnly(2001, 9, 22), "Male"),
            ("patient3@shifabook.test", "Nayab Maitla", "+92-300-2000003", new DateOnly(2002, 11, 5), "Female")
        };

        foreach (var s in specs)
        {
            var user = await EnsureUserAsync(userManager, s.Email, s.Name, s.Phone, UserRole.Patient);
            var exists = await db.Patients.AnyAsync(p => p.UserId == user.Id, cancellationToken);
            if (!exists)
            {
                db.Patients.Add(new Patient
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    FullName = s.Name,
                    DateOfBirth = s.Dob,
                    Gender = s.Gender
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedKnowledgeDocumentsAsync(
        AppDbContext db,
        Dictionary<string, Department> departments,
        IConfiguration? config,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (!await db.KnowledgeDocuments.AnyAsync(cancellationToken))
        {
            var docs = new (string? Dept, string Title, string Content)[]
            {
                ("General Medicine", "General Medicine Symptoms", "Visit General Medicine for fever, cough, cold, body aches, fatigue, mild headaches, stomach upset, or general health checkups."),
                ("General Medicine", "Preventive Checkups", "General Medicine doctors handle routine blood pressure checks, diabetes follow-ups, and general lab test reviews."),
                ("Cardiology", "Cardiology Symptoms", "Visit Cardiology for palpitations, high blood pressure, dizziness on exertion, ankle swelling, or a history of heart disease."),
                ("Cardiology", "Heart Care Guidelines", "Patients with chest pain or trouble breathing must seek immediate emergency care rather than booking a routine appointment."),
                ("Dermatology", "Dermatology Symptoms", "Visit Dermatology for skin rashes, itching, acne, eczema, fungal infections, hair loss, or unusual moles."),
                ("Dermatology", "Allergy Skin Reactions", "Mild localized skin allergies and hives can be evaluated by Dermatology. Severe swelling of the face or throat requires emergency care."),
                ("Pediatrics", "Pediatrics Care", "Visit Pediatrics for infants, children, and teenagers under 18 with fever, earache, vaccinations, growth checks, or childhood rashes."),
                ("ENT", "ENT Symptoms", "Visit ENT for ear pain, hearing loss, sore throat, tonsillitis, sinus congestion, nosebleeds, or persistent hoarseness."),
                (null, "Clinic Opening Hours", "ShifaBook Clinic is open Monday through Friday from 09:00 AM to 05:00 PM. All consultations are in 30-minute slots."),
                (null, "Appointment Booking Rules", "Appointments must be booked for future time slots. Patients can cancel an existing appointment anytime before the visit to free the slot.")
            };

            foreach (var (deptName, title, content) in docs)
            {
                db.KnowledgeDocuments.Add(new KnowledgeDocument
                {
                    Id = Guid.NewGuid(),
                    DepartmentId = deptName is not null ? departments[deptName].Id : null,
                    Title = title,
                    Content = content
                });
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        var apiKey = config?["Gemini:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return;
        }

        var docsWithoutEmbeddings = await db.KnowledgeDocuments
            .Where(k => k.Embedding == null)
            .ToListAsync(cancellationToken);

        if (docsWithoutEmbeddings.Count == 0)
        {
            return;
        }

        try
        {
            var kb = Kernel.CreateBuilder();
            kb.AddGoogleAIEmbeddingGenerator("text-embedding-004", apiKey);
            var kernel = kb.Build();
            var embedder = kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

            foreach (var doc in docsWithoutEmbeddings)
            {
                var vec = await embedder.GenerateVectorAsync($"{doc.Title}: {doc.Content}", cancellationToken: cancellationToken);
                doc.Embedding = vec.ToArray().Select(x => (double)x).ToArray();
            }

            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Generated embeddings for {Count} knowledge documents.", docsWithoutEmbeddings.Count);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not generate embeddings during seeding; keyword fallback remains available.");
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string phone,
        UserRole role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            return user;
        }

        user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            FullName = fullName,
            Phone = phone,
            PhoneNumber = phone,
            Role = role,
            EmailConfirmed = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var result = await userManager.CreateAsync(user, DemoPassword);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Failed to seed user {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, role.ToString());
        return user;
    }
}
