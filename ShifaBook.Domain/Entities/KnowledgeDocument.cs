namespace ShifaBook.Domain.Entities;

public class KnowledgeDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? DepartmentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public double[]? Embedding { get; set; }

    public Department? Department { get; set; }
}
