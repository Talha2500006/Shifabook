#pragma warning disable SKEXP0070
using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;

namespace ShifaBook.Infrastructure.AI;

public class SymptomGuideService : ISymptomGuideService
{
    private const string Disclaimer = "This is not medical advice.";
    private static readonly string[] EmergencyKeywords =
    [
        "chest pain",
        "trouble breathing",
        "severe bleeding",
        "unconscious"
    ];

    private static readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> RateLimitWindows = new();

    private readonly IKnowledgeRepository _knowledgeRepo;
    private readonly IRepository<Department> _departmentRepo;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SymptomGuideService> _logger;

    public SymptomGuideService(
        IKnowledgeRepository knowledgeRepo,
        IRepository<Department> departmentRepo,
        IConfiguration configuration,
        ILogger<SymptomGuideService> logger)
    {
        _knowledgeRepo = knowledgeRepo;
        _departmentRepo = departmentRepo;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ServiceResult<SymptomGuideResponse>> AskAsync(Guid userId, string symptoms, CancellationToken ct = default)
    {
        if (IsRateLimited(userId))
        {
            return new ServiceResult<SymptomGuideResponse>(
                false, null, "Rate limit exceeded (max 5 requests per minute).", 429);
        }

        if (EmergencyKeywords.Any(k => symptoms.Contains(k, StringComparison.OrdinalIgnoreCase)))
        {
            return new ServiceResult<SymptomGuideResponse>(
                true,
                new SymptomGuideResponse(
                    "Emergency",
                    $"Your symptoms may indicate a medical emergency. Please seek emergency care now. {Disclaimer}",
                    IsEmergency: true,
                    UsedFallback: false),
                null,
                200);
        }

        var docs = await _knowledgeRepo.GetAllWithDepartmentAsync(ct);
        var departments = (await _departmentRepo.GetAllAsync(ct)).Select(d => d.Name).ToList();
        var apiKey = _configuration["Gemini:ApiKey"];

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            try
            {
                var kernelBuilder = Kernel.CreateBuilder();
                kernelBuilder.AddGoogleAIGeminiChatCompletion("gemini-2.0-flash", apiKey);
                kernelBuilder.AddGoogleAIEmbeddingGenerator("text-embedding-004", apiKey);
                var kernel = kernelBuilder.Build();

                var embedder = kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
                var queryEmbeddingResult = await embedder.GenerateVectorAsync(symptoms, cancellationToken: ct);
                var queryVector = queryEmbeddingResult.ToArray().Select(x => (double)x).ToArray();

                var topDocs = docs
                    .Where(d => d.Embedding is { Length: > 0 })
                    .Select(d => new { Doc = d, Score = CosineSimilarity(queryVector, d.Embedding!) })
                    .OrderByDescending(x => x.Score)
                    .Take(3)
                    .Select(x => x.Doc)
                    .ToList();

                if (topDocs.Count == 0)
                {
                    topDocs = KeywordMatchTop3(symptoms, docs);
                }

                var docsText = string.Join("\n", topDocs.Select(d => $"- {d.Title}: {d.Content}"));
                var deptList = string.Join(", ", departments);

                var chat = kernel.GetRequiredService<IChatCompletionService>();
                var history = new ChatHistory();
                history.AddSystemMessage(
                    $"Suggest ONE department from this list only: [{deptList}], using these clinic documents:\n{docsText}\n" +
                    "Do not diagnose. Reply in JSON {department, explanation}.");
                history.AddUserMessage(symptoms);

                var reply = await chat.GetChatMessageContentAsync(history, cancellationToken: ct);
                var parsed = ParseJsonReply(reply.Content ?? string.Empty, departments);
                if (parsed is not null)
                {
                    var explanation = parsed.Value.Explanation.Contains(Disclaimer, StringComparison.OrdinalIgnoreCase)
                        ? parsed.Value.Explanation
                        : $"{parsed.Value.Explanation.Trim()} {Disclaimer}";

                    return new ServiceResult<SymptomGuideResponse>(
                        true,
                        new SymptomGuideResponse(parsed.Value.Department, explanation, false, false),
                        null,
                        200);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini Semantic Kernel call failed; falling back to keyword matching.");
            }
        }

        // Keyword fallback
        var fallbackResponse = BuildKeywordFallback(symptoms, docs, departments);
        return new ServiceResult<SymptomGuideResponse>(true, fallbackResponse, null, 200);
    }

    public static double CosineSimilarity(double[] a, double[] b)
    {
        if (a.Length == 0 || a.Length != b.Length) return 0;
        double dot = 0, normA = 0, normB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }
        var denom = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denom == 0 ? 0 : dot / denom;
    }

    private static List<KnowledgeDocument> KeywordMatchTop3(string symptoms, IReadOnlyList<KnowledgeDocument> docs)
    {
        var words = symptoms
            .ToLowerInvariant()
            .Split([' ', ',', '.', ';', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3)
            .Distinct()
            .ToArray();

        return docs
            .Select(d => new
            {
                Doc = d,
                Score = words.Count(w =>
                    d.Content.Contains(w, StringComparison.OrdinalIgnoreCase) ||
                    d.Title.Contains(w, StringComparison.OrdinalIgnoreCase))
            })
            .OrderByDescending(x => x.Score)
            .Take(3)
            .Select(x => x.Doc)
            .ToList();
    }

    private static SymptomGuideResponse BuildKeywordFallback(
        string symptoms,
        IReadOnlyList<KnowledgeDocument> docs,
        IReadOnlyList<string> departments)
    {
        var matched = KeywordMatchTop3(symptoms, docs);
        var bestDept = matched
            .Where(d => d.Department is not null)
            .Select(d => d.Department!.Name)
            .FirstOrDefault()
            ?? (departments.Contains("General Medicine") ? "General Medicine" : departments.FirstOrDefault() ?? "General Medicine");

        var snippet = matched.FirstOrDefault()?.Content
            ?? "Our clinic team can evaluate your symptoms and guide your care.";

        return new SymptomGuideResponse(
            bestDept,
            $"Based on our clinic guide, we recommend visiting {bestDept}. ({snippet}) {Disclaimer}",
            IsEmergency: false,
            UsedFallback: true);
    }

    private static (string Department, string Explanation)? ParseJsonReply(string raw, IReadOnlyList<string> allowedDepartments)
    {
        try
        {
            var start = raw.IndexOf('{');
            var end = raw.LastIndexOf('}');
            if (start < 0 || end <= start) return null;

            var json = raw[start..(end + 1)];
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var dept = root.TryGetProperty("department", out var dProp) ? dProp.GetString() : null;
            var expl = root.TryGetProperty("explanation", out var eProp) ? eProp.GetString() : null;

            if (string.IsNullOrWhiteSpace(dept) || string.IsNullOrWhiteSpace(expl)) return null;

            var matchedDept = allowedDepartments.FirstOrDefault(d =>
                d.Equals(dept.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? allowedDepartments.FirstOrDefault(d => dept.Contains(d, StringComparison.OrdinalIgnoreCase))
                ?? allowedDepartments.FirstOrDefault()
                ?? dept.Trim();

            return (matchedDept, expl);
        }
        catch
        {
            return null;
        }
    }

    private static bool IsRateLimited(Guid userId)
    {
        var now = DateTimeOffset.UtcNow;
        var queue = RateLimitWindows.GetOrAdd(userId, _ => new Queue<DateTimeOffset>());
        lock (queue)
        {
            while (queue.Count > 0 && now - queue.Peek() > TimeSpan.FromMinutes(1))
            {
                queue.Dequeue();
            }

            if (queue.Count >= 5)
            {
                return true;
            }

            queue.Enqueue(now);
            return false;
        }
    }
}
