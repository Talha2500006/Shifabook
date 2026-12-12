using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.Entities;
using ShifaBook.Infrastructure.AI;

namespace ShifaBook.Tests;

public class SymptomGuideServiceTests
{
    private static SymptomGuideService CreateSut()
    {
        var dermDept = new Department { Id = Guid.NewGuid(), Name = "Dermatology", Description = "Skin" };
        var genDept = new Department { Id = Guid.NewGuid(), Name = "General Medicine", Description = "General" };

        var docs = new List<KnowledgeDocument>
        {
            new() { Id = Guid.NewGuid(), DepartmentId = dermDept.Id, Department = dermDept, Title = "Dermatology", Content = "Visit Dermatology for skin rashes, acne, eczema." },
            new() { Id = Guid.NewGuid(), DepartmentId = genDept.Id, Department = genDept, Title = "General", Content = "Visit General Medicine for fever and cough." }
        };

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Gemini:ApiKey"] = "" })
            .Build();

        return new SymptomGuideService(
            new FakeKnowledgeRepo(docs),
            new FakeDeptRepo([dermDept, genDept]),
            config,
            NullLogger<SymptomGuideService>.Instance);
    }

    [Fact]
    public async Task Ask_EmergencyKeyword_ReturnsEmergencyWithoutCallingModel()
    {
        var sut = CreateSut();
        var result = await sut.AskAsync(Guid.NewGuid(), "I have sudden chest pain");

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsEmergency);
        Assert.Contains("seek emergency care now", result.Data.Explanation, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("This is not medical advice", result.Data.Explanation);
    }

    [Fact]
    public async Task Ask_WithoutGeminiKey_UsesKeywordFallbackAndAppendsDisclaimer()
    {
        var sut = CreateSut();
        var result = await sut.AskAsync(Guid.NewGuid(), "I have a skin rash and acne");

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsEmergency);
        Assert.True(result.Data.UsedFallback);
        Assert.Equal("Dermatology", result.Data.Department);
        Assert.Contains("This is not medical advice", result.Data.Explanation);
    }

    [Fact]
    public async Task Ask_ExceedingRateLimit_Returns429()
    {
        var sut = CreateSut();
        var userId = Guid.NewGuid();

        for (var i = 0; i < 5; i++)
        {
            var ok = await sut.AskAsync(userId, "fever and cough");
            Assert.True(ok.Succeeded);
        }

        var sixth = await sut.AskAsync(userId, "fever and cough");
        Assert.False(sixth.Succeeded);
        Assert.Equal(429, sixth.StatusCode);
    }

    private class FakeKnowledgeRepo(IReadOnlyList<KnowledgeDocument> docs) : IKnowledgeRepository
    {
        public Task<IReadOnlyList<KnowledgeDocument>> GetAllWithDepartmentAsync(CancellationToken ct = default) => Task.FromResult(docs);
        public Task<KnowledgeDocument?> GetByIdAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<KnowledgeDocument>> GetAllAsync(CancellationToken ct = default) => Task.FromResult(docs);
        public Task<IReadOnlyList<KnowledgeDocument>> FindAsync(System.Linq.Expressions.Expression<Func<KnowledgeDocument, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddAsync(KnowledgeDocument entity, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(KnowledgeDocument entity) => throw new NotImplementedException();
        public void Remove(KnowledgeDocument entity) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeDeptRepo(IReadOnlyList<Department> depts) : IRepository<Department>
    {
        public Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken ct = default) => Task.FromResult(depts);
        public Task<Department?> GetByIdAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Department>> FindAsync(System.Linq.Expressions.Expression<Func<Department, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddAsync(Department entity, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(Department entity) => throw new NotImplementedException();
        public void Remove(Department entity) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
