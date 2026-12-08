using System.ComponentModel.DataAnnotations;

namespace FolklorZiri.Api.Models;

public enum Oblast
{
    Igra,     // igra i koreografija – max 35
    Muzika,   // muzika i aranžman – max 30
    Nosnja    // nošnja – max 35
}

public static class Bodovanje
{
    public static int Maksimum(Oblast oblast) => oblast switch
    {
        Oblast.Igra => 35,
        Oblast.Muzika => 30,
        Oblast.Nosnja => 35,
        _ => 0
    };
}

public class Sudija
{
    public long Id { get; set; }
    public long FestivalId { get; set; }
    public string Ime { get; set; } = "";
    public string Prezime { get; set; } = "";
    public Oblast Oblast { get; set; }
    public bool Predsednik { get; set; }
}

public class SudijaUnosDto
{
    [Required] public string Ime { get; set; } = "";
    [Required] public string Prezime { get; set; } = "";
    public Oblast Oblast { get; set; }
    public bool Predsednik { get; set; }
}

public record PristupniKod(string Kod, long SudijaId, int PreostaloMinuta);

public class PrijavaSudijeDto
{
    [Required] public string Kod { get; set; } = "";
}