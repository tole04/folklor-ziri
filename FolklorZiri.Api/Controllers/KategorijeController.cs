using FolklorZiri.Api.Models;
using FolklorZiri.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FolklorZiri.Api.Controllers;

[ApiController]
[Route("api")]
public class KategorijeController : ControllerBase
{
    private readonly KategorijaService _servis;

    public KategorijeController(KategorijaService servis)
    {
        _servis = servis;
    }

    [HttpGet("festivali/{festivalId:long}/kategorije")]
    public async Task<ActionResult<List<Kategorija>>> ZaFestival(long festivalId)
        => await _servis.ZaFestivalAsync(festivalId);

    [HttpPost("festivali/{festivalId:long}/kategorije")]
    public async Task<ActionResult<Kategorija>> Kreiraj(long festivalId, KategorijaUnosDto dto)
    {
        var k = await _servis.KreirajAsync(festivalId, dto);
        return CreatedAtAction(nameof(PoId), new { id = k.Id }, k);
    }

    [HttpGet("kategorije/{id:long}")]
    public async Task<ActionResult<Kategorija>> PoId(long id)
    {
        var k = await _servis.PoIdAsync(id);
        return k is null ? NotFound() : k;
    }

    [HttpPut("kategorije/{id:long}")]
    public async Task<ActionResult<Kategorija>> Izmeni(long id, KategorijaUnosDto dto)
    {
        var k = await _servis.IzmeniAsync(id, dto);
        return k is null ? NotFound() : k;
    }

    [HttpDelete("kategorije/{id:long}")]
    public async Task<IActionResult> Obrisi(long id)
        => await _servis.ObrisiAsync(id) ? NoContent() : NotFound();
}