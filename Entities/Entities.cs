namespace QcFeed.Api.Entities;

public class MasterUser
{
    public int PicId { get; set; }
    public string PicName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime? LastLogin { get; set; }
    public DateTime DateJoined { get; set; }
    public bool IsSuperuser { get; set; }
    public bool IsStaff { get; set; }
    public bool IsActive { get; set; }
    public string? UserType { get; set; }
    public int? PlantId { get; set; }
    public string? Roles { get; set; }
}

public class FeedPerformance
{
    public long FeedPerformanceId { get; set; }
    public DateOnly ProductionDate { get; set; }
    public byte Shift { get; set; }
    public int PicId { get; set; }
    public string? MixerNumber { get; set; }
    public string? PelletNumber { get; set; }
    public string? PackingNumber { get; set; }
    public string FeedCode { get; set; } = "";
    public string? Po { get; set; }
    public string GroupingType { get; set; } = "REGULER";
    public string Status { get; set; } = "RELEASE";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    public MasterUser? Pic { get; set; }
    public PdiTest? Pdi { get; set; }
    public WholeBagTest? WholeBag { get; set; }
    public HardnessTest? Hardness { get; set; }
    public LengthTest? Length { get; set; }
}

public class PdiTest
{
    public long FeedPerformanceId { get; set; }
    public decimal InitialWeightG { get; set; }
    public decimal RetainedWeightG { get; set; }
    public decimal PdiPct { get; set; }                 // computed di DB
}

public class WholeBagTest
{
    public long FeedPerformanceId { get; set; }
    public decimal SampleWeightKg { get; set; }
    public decimal Kg335 { get; set; }
    public decimal Kg200 { get; set; }
    public decimal Kg100 { get; set; }
    public decimal KgFines { get; set; }
    public decimal Pct335 { get; set; }                 // computed
    public decimal Pct200 { get; set; }
    public decimal Pct100 { get; set; }
    public decimal PctFines { get; set; }
}

public class HardnessTest
{
    public long FeedPerformanceId { get; set; }
    public decimal MinStd { get; set; }
    public decimal MaxStd { get; set; }
    public List<HardnessReading> Readings { get; set; } = new();
}

public class HardnessReading
{
    public long FeedPerformanceId { get; set; }
    public byte RepNo { get; set; }
    public decimal HardnessValue { get; set; }
}

public class LengthTest
{
    public long FeedPerformanceId { get; set; }
    public decimal SampleWeightG { get; set; }
    public decimal GLt1 { get; set; }
    public decimal G1to4 { get; set; }
    public decimal G4to6 { get; set; }
    public decimal G6to8 { get; set; }
    public int NLt1 { get; set; }
    public int N1to4 { get; set; }
    public int N4to6 { get; set; }
    public int N6to8 { get; set; }
    public int TotalPelletCount { get; set; }           // computed
    public decimal PctGLt1 { get; set; }                // computed
    public decimal PctG1to4 { get; set; }
    public decimal PctG4to6 { get; set; }
    public decimal PctG6to8 { get; set; }
    public decimal PctNLt1 { get; set; }
    public decimal PctN1to4 { get; set; }
    public decimal PctN4to6 { get; set; }
    public decimal PctN6to8 { get; set; }
}
