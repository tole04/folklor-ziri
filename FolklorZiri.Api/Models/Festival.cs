using System.ComponentModel.DataAnnotations;

namespace FolklorZiri.Api.Models;

public enum FazaFestivala
{
    Priprema,    // unos kategorija, sudija, prijave ansambala
    Nastupi,     // traje takmičenje, sudije ocenjuju
    Vecanje,     // nastupi gotovi, ocene se još mogu menjati
    Zakljucano,  // ocene zaključane, svaki ansambl vidi svoje poene
    Proglaseno   // svi vide celu rang listu
}

public class Festival
{
    public long Id { get; set; }
    public string Naziv { get; set; } = "";
    public string Grad { get; set; } = "";
    public DateOnly Datum { get; set; }
    public FazaFestivala Faza { get; set; }
}

// Ono što korisnik šalje pri kreiranju i izmeni (bez Id i Faze)
public class FestivalUnosDto
{
    [Required] public string Naziv { get; set; } = "";
    [Required] public string Grad { get; set; } = "";
    [Required] public DateOnly Datum { get; set; }
}
