using Microsoft.Extensions.Options;
using QcFeed.Api.Dtos;
using QcFeed.Api.Entities;

namespace QcFeed.Api.Services;

public class StandardsOptions
{
    public decimal? PdiMin { get; set; }          // null = standar PDI belum diatur (dilewati)
    public decimal Wb335Min { get; set; } = 80;
    public decimal HardnessMin { get; set; } = 1;
    public decimal HardnessMax { get; set; } = 3;
}

public class QualityEvaluator(IOptions<StandardsOptions> options)
{
    readonly StandardsOptions _s = options.Value;
    public StandardsOptions Standards => _s;

    public Evaluation Evaluate(FeedPerformance f)
    {
        var checks = new List<EvalCheck>();

        if (f.Pdi is { } p)
        {
            var pct = p.InitialWeightG > 0 ? Math.Round(p.RetainedWeightG * 100 / p.InitialWeightG, 2) : 0;
            checks.Add(_s.PdiMin is null
                ? new("PDI", "SKIPPED", $"{pct}% (standar PDI belum diatur)")
                : new("PDI", pct >= _s.PdiMin ? "PASS" : "FAIL", $"{pct}% (min {_s.PdiMin}%)"));
        }

        if (f.WholeBag is { } w)
        {
            var pct = w.SampleWeightKg > 0 ? Math.Round(w.Kg335 * 100 / w.SampleWeightKg, 2) : 0;
            checks.Add(new("WB", pct >= _s.Wb335Min ? "PASS" : "HOLD", $"3.35 mm {pct}% (min {_s.Wb335Min}%)"));
        }

        if (f.Hardness is { Readings.Count: > 0 } h)
        {
            var vals = h.Readings.Select(r => r.HardnessValue).ToList();
            var avg = Math.Round(vals.Average(), 2);
            var outc = vals.Count(v => v < h.MinStd || v > h.MaxStd);
            var ok = avg >= h.MinStd && avg <= h.MaxStd;
            checks.Add(new("HARDNESS", ok ? "PASS" : "FAIL",
                $"rata-rata {avg} dari {vals.Count} pelet, {outc} di luar {h.MinStd}-{h.MaxStd}"));
        }

        return new Evaluation(checks.Any(c => c.Result is "FAIL" or "HOLD"), checks);
    }
}
