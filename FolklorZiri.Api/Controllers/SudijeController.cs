using FolklorZiri.Api.Models;
using FolklorZiri.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FolklorZiri.Api.Controllers;

[ApiController]
[Route("api")]
public class SudijeController : ControllerBase
{
    private readonly SudijaService _servis;

    public SudijeController(SudijaService servis)
    {
        _servis = servis;
    }

    [HttpGet("festivali/{festivalId:long}/sudije")]
    public async Task<ActionResult<List<Sudija>>> ZaFestival(long festivalId)
        => await _servis.ZaFestivalAsync(festivalId);

    [HttpPost("festivali/{festivalId:long}/sudije")]
    public async Task<ActionResult<Sudija>> Kreiraj(long festivalId, SudijaUnosDto dto)
    {
        var s = await _servis.KreirajAsync(festivalId, dto);
        return CreatedAtAction(nameof(PoId), new { id = s.Id }, s);
    }

    [HttpGet("sudije/{id:long}")]
    public async Task<ActionResult<Sudija>> PoId(long id)
    {
        var s = await _servis.PoIdAsync(id);
        return s is null ? NotFound() : s;
    }

    [HttpPut("sudije/{id:long}")]
    public async Task<ActionResult<Sudija>> Izmeni(long id, SudijaUnosDto dto)
    {
        var s = await _servis.IzmeniAsync(id, dto);
        return s is null ? NotFound() : s;
    }

    [HttpDelete("sudije/{id:long}")]
    public async Task<IActionResult> Obrisi(long id)
        => await _servis.ObrisiAsync(id) ? NoContent() : NotFound();

    // ---- pristupni kodovi ----

    [HttpPost("sudije/{id:long}/kod")]
    public async Task<ActionResult<PristupniKod>> GenerisiKod(long id, int trajanjeSati = 12)
        => await _servis.GenerisiKodAsync(id, trajanjeSati);

    [HttpGet("sudije/{id:long}/kod")]
    public async Task<ActionResult<PristupniKod>> TrenutniKod(long id)
    {
        var k = await _servis.TrenutniKodAsync(id);
        return k is null ? NotFound() : k;
    }

    [HttpPost("sudije/prijava")]
    public async Task<ActionResult<Sudija>> Prijava(PrijavaSudijeDto dto)
        => await _servis.PrijavaAsync(dto.Kod);
}
