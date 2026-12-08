using FolklorZiri.Api.Models;
using FolklorZiri.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FolklorZiri.Api.Controllers;

[ApiController]
[Route("api/festivali")]
public class FestivaliController : ControllerBase
{
    private readonly FestivalService _servis;

    public FestivaliController(FestivalService servis)
    {
        _servis = servis;
    }

    [HttpGet]
    public async Task<ActionResult<List<Festival>>> Svi()
        => await _servis.SviAsync();

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Festival>> PoId(long id)
    {
        var f = await _servis.PoIdAsync(id);
        return f is null ? NotFound() : f;
    }

    [HttpPost]
    public async Task<ActionResult<Festival>> Kreiraj(FestivalUnosDto dto)
    {
        var f = await _servis.KreirajAsync(dto);
        return CreatedAtAction(nameof(PoId), new { id = f.Id }, f);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Festival>> Izmeni(long id, FestivalUnosDto dto)
    {
        var f = await _servis.IzmeniAsync(id, dto);
        return f is null ? NotFound() : f;
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Obrisi(long id)
        => await _servis.ObrisiAsync(id) ? NoContent() : NotFound();
}
