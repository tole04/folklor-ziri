using System.ComponentModel.DataAnnotations;

namespace FolklorZiri.Api.Models;

public class Kategorija
{
    public long Id { get; set; }
    public long FestivalId { get; set; }
    public string Naziv { get; set; } = "";
    public int UzrastOd { get; set; }
    public int UzrastDo { get; set; }
}

public class KategorijaUnosDto
{
    [Required] public string Naziv { get; set; } = "";
    [Range(3, 99)] public int UzrastOd { get; set; }
    [Range(3, 99)] public int UzrastDo { get; set; }
}
