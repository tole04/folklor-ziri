using System.ComponentModel.DataAnnotations;

namespace FolklorZiri.Api.Models;

public class Ansambl
{
    public long Id { get; set; }
    public string Naziv { get; set; } = "";
    public string Grad { get; set; } = "";
}

public class AnsamblUnosDto
{
    [Required] public string Naziv { get; set; } = "";
    [Required] public string Grad { get; set; } = "";
}
