using FolklorZiri.Api.Models;
using FolklorZiri.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FolklorZiri.Api.Controllers;

[ApiController]
[Route("api/ansambli")]
public class AnsambliController : ControllerBase
{
    private readonly AnsamblService _servis;

    public AnsambliController(AnsamblService servis)
    {
        _servis = servis;
    }

    [HttpGet]
    public async Task<ActionResult<List<Ansambl>>> Svi()
        => await _servis.SviAsync();

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Ansambl>> PoId(long id)
    {
        var a = await _servis.PoIdAsync(id);
        return a is null ? NotFound() : a;
    }

    [HttpPost]
    public async Task<ActionResult<Ansambl>> Kreiraj(AnsamblUnosDto dto)
    {
        var a = await _servis.KreirajAsync(dto);
        return CreatedAtAction(nameof(PoId), new { id = a.Id }, a);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<Ansambl>> Izmeni(long id, AnsamblUnosDto dto)
    {
        var a = await _servis.IzmeniAsync(id, dto);
        return a is null ? NotFound() : a;
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Obrisi(long id)
        => await _servis.ObrisiAsync(id) ? NoContent() : NotFound();
}