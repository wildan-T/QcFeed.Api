using System.ComponentModel.DataAnnotations;
using QcFeed.Api.Entities;
using QcFeed.Api.Services;

namespace QcFeed.Api.Dtos;

// ---------- Auth ----------
public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}
public record LoginResponse(string Token, DateTime ExpiresAt, int PicId, string PicName, string? Roles);

// ---------- Input ----------
public class PdiInput
{
    [Range(0.01, 100000)] public decimal InitialWeightG { get; set; } = 500;
    [Range(0, 100000)] public decimal RetainedWeightG { get; set; }
}
public class WholeBagInput
{
    [Range(0.01, 1000)] public decimal SampleWeightKg { get; set; } = 50;
    [Range(0, 1000)] public decimal Kg335 { get; set; }
    [Range(0, 1000)] public decimal Kg200 { get; set; }
    [Range(0, 1000)] public decimal Kg100 { get; set; }
    [Range(0, 1000)] public decimal KgFines { get; set; }
}
public class HardnessInput
{
    [Required, MinLength(1), MaxLength(10)] public List<decimal> Readings { get; set; } = new();
}
public class LengthInput
{
    [Range(0.01, 1000)] public decimal SampleWeightG { get; set; } = 10;
    [Range(0, 1000)] public decimal GLt1 { get; set; }
    [Range(0, 1000)] public decimal G1to4 { get; set; }
    [Range(0, 1000)] public decimal G4to6 { get; set; }
    [Range(0, 1000)] public decimal G6to8 { get; set; }
    [Range(0, 100000)] public int NLt1 { get; set; }
    [Range(0, 100000)] public int N1to4 { get; set; }
    [Range(0, 100000)] public int N4to6 { get; set; }
    [Range(0, 100000)] public int N6to8 { get; set; }
}
public class CreateFeedPerformanceRequest
{
    [Required] public DateOnly? ProductionDate { get; set; }
    [Range(1, 3)] public byte Shift { get; set; }
    [MaxLength(20)] public string? MixerNumber { get; set; }
    [MaxLength(20)] public string? PelletNumber { get; set; }
    [MaxLength(20)] public string? PackingNumber { get; set; }
    [Required, MaxLength(30)] public string FeedCode { get; set; } = "";
    [MaxLength(30)] public string? Po { get; set; }
    [Required, RegularExpression("^(REGULER|EXTERNAL)$")] public string GroupingType { get; set; } = "REGULER";
    [RegularExpression("^(RELEASE|BLOKIR|OUTSPEC)$")] public string Status { get; set; } = "RELEASE";
    [MaxLength(500)] public string? Notes { get; set; }
    public PdiInput? Pdi { get; set; }
    public WholeBagInput? WholeBag { get; set; }
    public HardnessInput? Hardness { get; set; }
    public LengthInput? Length { get; set; }
}
public class UpdateStatusRequest
{
    [Required, RegularExpression("^(RELEASE|BLOKIR|OUTSPEC)$")] public string Status { get; set; } = "";
    [MaxLength(500)] public string? Notes { get; set; }
}

// ---------- Output ----------
public record EvalCheck(string Test, string Result, string Detail);
public record Evaluation(bool NeedsReview, List<EvalCheck> Checks);

public record PdiResult(decimal InitialWeightG, decimal RetainedWeightG, decimal PdiPct);
public record WholeBagResult(decimal SampleWeightKg, decimal Kg335, decimal Kg200, decimal Kg100, decimal KgFines,
                             decimal Pct335, decimal Pct200, decimal Pct100, decimal PctFines);
public record HardnessResult(decimal MinStd, decimal MaxStd, List<decimal> Readings, decimal Average, decimal Min, decimal Max);
public record LengthResult(decimal SampleWeightG,
                           decimal GLt1, decimal G1to4, decimal G4to6, decimal G6to8,
                           int NLt1, int N1to4, int N4to6, int N6to8, int TotalPelletCount,
                           decimal PctGLt1, decimal PctG1to4, decimal PctG4to6, decimal PctG6to8,
                           decimal PctNLt1, decimal PctN1to4, decimal PctN4to6, decimal PctN6to8);

public record FeedPerformanceDetail(
    long Id, DateOnly ProductionDate, byte Shift, int PicId, string? PicName,
    string? MixerNumber, string? PelletNumber, string? PackingNumber, string FeedCode, string? Po,
    string GroupingType, string Status, string? Notes, DateTime CreatedAt, string? CreatedBy,
    PdiResult? Pdi, WholeBagResult? WholeBag, HardnessResult? Hardness, LengthResult? Length,
    Evaluation Evaluation);

public record FeedPerformanceSummary(
    long Id, DateOnly ProductionDate, byte Shift, string? PicName, string FeedCode, string? Po,
    string? MixerNumber, string? PelletNumber, string? PackingNumber,
    string GroupingType, string Status, decimal? PdiPct, decimal? Wb335Pct, decimal? HardnessAvg, bool NeedsReview);

public record PagedResult<T>(int Page, int PageSize, int Total, List<T> Items);

public static class Mapper
{
    public static FeedPerformanceDetail ToDetail(FeedPerformance f, QualityEvaluator ev)
    {
        var h = f.Hardness is { Readings.Count: > 0 } ht
            ? new HardnessResult(ht.MinStd, ht.MaxStd,
                ht.Readings.OrderBy(r => r.RepNo).Select(r => r.HardnessValue).ToList(),
                Math.Round(ht.Readings.Average(r => r.HardnessValue), 2),
                ht.Readings.Min(r => r.HardnessValue), ht.Readings.Max(r => r.HardnessValue))
            : null;
        var l = f.Length;
        return new FeedPerformanceDetail(
            f.FeedPerformanceId, f.ProductionDate, f.Shift, f.PicId, f.Pic?.PicName,
            f.MixerNumber, f.PelletNumber, f.PackingNumber, f.FeedCode, f.Po,
            f.GroupingType, f.Status, f.Notes, f.CreatedAt, f.CreatedBy,
            f.Pdi is null ? null : new PdiResult(f.Pdi.InitialWeightG, f.Pdi.RetainedWeightG, f.Pdi.PdiPct),
            f.WholeBag is null ? null : new WholeBagResult(f.WholeBag.SampleWeightKg, f.WholeBag.Kg335, f.WholeBag.Kg200,
                f.WholeBag.Kg100, f.WholeBag.KgFines, f.WholeBag.Pct335, f.WholeBag.Pct200, f.WholeBag.Pct100, f.WholeBag.PctFines),
            h,
            l is null ? null : new LengthResult(l.SampleWeightG, l.GLt1, l.G1to4, l.G4to6, l.G6to8,
                l.NLt1, l.N1to4, l.N4to6, l.N6to8, l.TotalPelletCount,
                l.PctGLt1, l.PctG1to4, l.PctG4to6, l.PctG6to8, l.PctNLt1, l.PctN1to4, l.PctN4to6, l.PctN6to8),
            ev.Evaluate(f));
    }

    public static FeedPerformanceSummary ToSummary(FeedPerformance f, QualityEvaluator ev) => new(
        f.FeedPerformanceId, f.ProductionDate, f.Shift, f.Pic?.PicName, f.FeedCode, f.Po,
        f.MixerNumber, f.PelletNumber, f.PackingNumber, f.GroupingType, f.Status,
        f.Pdi?.PdiPct, f.WholeBag?.Pct335,
        f.Hardness is { Readings.Count: > 0 } ht ? Math.Round(ht.Readings.Average(r => r.HardnessValue), 2) : null,
        ev.Evaluate(f).NeedsReview);
}
