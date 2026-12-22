namespace LmsLinq.Models;

public sealed class AttendanceSession
{
    public long Id { get; set; }
    public long SectionId { get; set; }
    public DateOnly SessionDate { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string? Topic { get; set; }
    public long CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    // Navigations
    public Section Section { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public List<AttendanceRecord> Records { get; set; } = [];
}
