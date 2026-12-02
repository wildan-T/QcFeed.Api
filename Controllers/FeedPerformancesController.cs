using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QcFeed.Api.Data;
using QcFeed.Api.Dtos;
using QcFeed.Api.Entities;
using QcFeed.Api.Services;

namespace QcFeed.Api.Controllers;

[ApiController, Authorize, Route("feed-performances")]
public class FeedPerformancesController(AppDbContext db, QualityEvaluator ev) : ControllerBase
{
    IQueryable<FeedPerformance> Full() => db.FeedPerformances.AsNoTracking()
        .Include(x => x.Pic).Include(x => x.Pdi).Include(x => x.WholeBag)
        .Include(x => x.Hardness!).ThenInclude(h => h.Readings).Include(x => x.Length);

    [HttpGet]
    public async Task<ActionResult<PagedResult<FeedPerformanceSummary>>> List(
        DateOnly? from, DateOnly? to, string? feedCode, string? po, string? status,
        byte? shift, string? groupingType, int page = 1, int pageSize = 50)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = Full();
        if (from is { } f) q = q.Where(x => x.ProductionDate >= f);
        if (to is { } t) q = q.Where(x => x.ProductionDate <= t);
        if (!string.IsNullOrWhiteSpace(feedCode)) q = q.Where(x => x.FeedCode.Contains(feedCode));
        if (!string.IsNullOrWhiteSpace(po)) q = q.Where(x => x.Po != null && x.Po.Contains(po));
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(x => x.Status == status.ToUpper());
        if (shift is { } sh) q = q.Where(x => x.Shift == sh);
        if (!string.IsNullOrWhiteSpace(groupingType)) q = q.Where(x => x.GroupingType == groupingType.ToUpper());

        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.ProductionDate).ThenByDescending(x => x.FeedPerformanceId)
                          .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<FeedPerformanceSummary>(page, pageSize, total, rows.Select(r => Mapper.ToSummary(r, ev)).ToList());
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<FeedPerformanceDetail>> Get(long id)
    {
        var f = await Full().FirstOrDefaultAsync(x => x.FeedPerformanceId == id);
        return f is null ? NotFound() : Mapper.ToDetail(f, ev);
    }

    [HttpPost]
    public async Task<ActionResult<FeedPerformanceDetail>> Create(CreateFeedPerformanceRequest r)
    {
        if (Validate(r) is { } error) return BadRequest(new { message = error });

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var picId)) return Unauthorized();

        var f = new FeedPerformance
        {
            ProductionDate = r.ProductionDate!.Value, Shift = r.Shift, PicId = picId,
            MixerNumber = r.MixerNumber, PelletNumber = r.PelletNumber, PackingNumber = r.PackingNumber,
            FeedCode = r.FeedCode.Trim(), Po = r.Po, GroupingType = r.GroupingType, Status = r.Status,
            Notes = r.Notes, CreatedBy = User.Identity?.Name,
        };
        if (r.Pdi is { } pi)
            f.Pdi = new PdiTest { InitialWeightG = pi.InitialWeightG, RetainedWeightG = pi.RetainedWeightG };
        if (r.WholeBag is { } w)
            f.WholeBag = new WholeBagTest { SampleWeightKg = w.SampleWeightKg, Kg335 = w.Kg335, Kg200 = w.Kg200, Kg100 = w.Kg100, KgFines = w.KgFines };
        if (r.Hardness is { } h)
        {
            var s = ev.Standards;
            f.Hardness = new HardnessTest
            {
                MinStd = s.HardnessMin, MaxStd = s.HardnessMax,
                Readings = h.Readings.Select((v, i) => new HardnessReading { RepNo = (byte)(i + 1), HardnessValue = v }).ToList(),
            };
        }
        if (r.Length is { } l)
            f.Length = new LengthTest
            {
                SampleWeightG = l.SampleWeightG, GLt1 = l.GLt1, G1to4 = l.G1to4, G4to6 = l.G4to6, G6to8 = l.G6to8,
                NLt1 = l.NLt1, N1to4 = l.N1to4, N4to6 = l.N4to6, N6to8 = l.N6to8,
            };

        db.FeedPerformances.Add(f);
        await db.SaveChangesAsync();                 // satu transaksi untuk header + semua tes

        var saved = await Full().FirstAsync(x => x.FeedPerformanceId == f.FeedPerformanceId);
        return CreatedAtAction(nameof(Get), new { id = f.FeedPerformanceId }, Mapper.ToDetail(saved, ev));
    }

    static string? Validate(CreateFeedPerformanceRequest r)
    {
        if (r.Pdi is { } p && p.RetainedWeightG > p.InitialWeightG)
            return "Berat setelah thumbler tidak boleh melebihi berat awal.";
        if (r.Hardness is { } h && h.Readings.Any(v => v < 0))
            return "Nilai hardness tidak boleh negatif.";
        return null;
    }

    /// <summary>
    /// Ganti seluruh isi sampel. Bagian tes yang dikirim akan ditimpa/ditambahkan,
    /// bagian tes yang tidak dikirim (null) akan dihapus. Pembuat dan waktu pembuatan tidak berubah.
    /// </summary>
    [HttpPut("{id:long}")]
    public async Task<ActionResult<FeedPerformanceDetail>> Update(long id, CreateFeedPerformanceRequest r)
    {
        if (Validate(r) is { } error) return BadRequest(new { message = error });

        var f = await db.FeedPerformances
            .Include(x => x.Pdi).Include(x => x.WholeBag)
            .Include(x => x.Hardness!).ThenInclude(h => h.Readings)
            .Include(x => x.Length)
            .FirstOrDefaultAsync(x => x.FeedPerformanceId == id);
        if (f is null) return NotFound();

        f.ProductionDate = r.ProductionDate!.Value;
        f.Shift = r.Shift;
        f.MixerNumber = r.MixerNumber;
        f.PelletNumber = r.PelletNumber;
        f.PackingNumber = r.PackingNumber;
        f.FeedCode = r.FeedCode.Trim();
        f.Po = r.Po;
        f.GroupingType = r.GroupingType;
        f.Status = r.Status;
        f.Notes = r.Notes;
        f.UpdatedAt = DateTime.UtcNow;
        f.UpdatedBy = User.Identity?.Name;

        // PDI
        if (r.Pdi is { } pi)
        {
            f.Pdi ??= new PdiTest();
            f.Pdi.InitialWeightG = pi.InitialWeightG;
            f.Pdi.RetainedWeightG = pi.RetainedWeightG;
        }
        else if (f.Pdi is not null) { db.Remove(f.Pdi); f.Pdi = null; }

        // Whole bag
        if (r.WholeBag is { } w)
        {
            f.WholeBag ??= new WholeBagTest();
            f.WholeBag.SampleWeightKg = w.SampleWeightKg;
            f.WholeBag.Kg335 = w.Kg335; f.WholeBag.Kg200 = w.Kg200;
            f.WholeBag.Kg100 = w.Kg100; f.WholeBag.KgFines = w.KgFines;
        }
        else if (f.WholeBag is not null) { db.Remove(f.WholeBag); f.WholeBag = null; }

        // Hardness: baris pembacaan diperbarui per nomor ulangan, kelebihannya dihapus
        if (r.Hardness is { } h)
        {
            var s = ev.Standards;
            f.Hardness ??= new HardnessTest { MinStd = s.HardnessMin, MaxStd = s.HardnessMax };
            for (int i = 0; i < h.Readings.Count; i++)
            {
                var rep = (byte)(i + 1);
                var row = f.Hardness.Readings.FirstOrDefault(x => x.RepNo == rep);
                if (row is null) f.Hardness.Readings.Add(new HardnessReading { RepNo = rep, HardnessValue = h.Readings[i] });
                else row.HardnessValue = h.Readings[i];
            }
            foreach (var extra in f.Hardness.Readings.Where(x => x.RepNo > h.Readings.Count).ToList())
                db.Remove(extra);
        }
        else if (f.Hardness is not null) { db.Remove(f.Hardness); f.Hardness = null; }

        // Length
        if (r.Length is { } l)
        {
            f.Length ??= new LengthTest();
            f.Length.SampleWeightG = l.SampleWeightG;
            f.Length.GLt1 = l.GLt1; f.Length.G1to4 = l.G1to4; f.Length.G4to6 = l.G4to6; f.Length.G6to8 = l.G6to8;
            f.Length.NLt1 = l.NLt1; f.Length.N1to4 = l.N1to4; f.Length.N4to6 = l.N4to6; f.Length.N6to8 = l.N6to8;
        }
        else if (f.Length is not null) { db.Remove(f.Length); f.Length = null; }

        await db.SaveChangesAsync();
        return Mapper.ToDetail(await Full().FirstAsync(x => x.FeedPerformanceId == id), ev);
    }

    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<FeedPerformanceDetail>> UpdateStatus(long id, UpdateStatusRequest r)
    {
        var f = await db.FeedPerformances.FirstOrDefaultAsync(x => x.FeedPerformanceId == id);
        if (f is null) return NotFound();
        f.Status = r.Status;
        if (r.Notes is not null) f.Notes = r.Notes;
        f.UpdatedAt = DateTime.UtcNow;
        f.UpdatedBy = User.Identity?.Name;
        await db.SaveChangesAsync();
        return Mapper.ToDetail(await Full().FirstAsync(x => x.FeedPerformanceId == id), ev);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var f = await db.FeedPerformances.FirstOrDefaultAsync(x => x.FeedPerformanceId == id);
        if (f is null) return NotFound();
        db.FeedPerformances.Remove(f);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
