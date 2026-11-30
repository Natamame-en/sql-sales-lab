using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SalesLab.Models;

[Table("measurements")]
public class Measurement
{
    [Key]
    [Column("measurement_id")]
    public int MeasurementId { get; set; }

    [Column("measured_at")]
    public DateTime MeasuredAt { get; set; }

    [Column("page")]
    public string Page { get; set; } = string.Empty;

    [Column("label")]
    public string? Label { get; set; }

    [Column("sql_text")]
    public string SqlText { get; set; } = string.Empty;

    [Column("exec_time_ms")]
    public decimal? ExecTimeMs { get; set; }

    [Column("plan")]
    public string? Plan { get; set; }

    [Column("note")]
    public string? Note { get; set; }
}