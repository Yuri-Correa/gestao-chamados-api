namespace GestaoChamados.Domain.Entities;

public class PrivacyPolicy
{
    public int Id { get; set; } = 1;
    public string Content { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
