namespace FolklorZiri.Api.Models;

// Greška koju bacamo kada se prekrši pravilo (npr. festival ne postoji, pogrešna faza)
public class PoslovnaGreska : Exception
{
    public int StatusKod { get; }

    public PoslovnaGreska(string poruka, int statusKod = 400) : base(poruka)
    {
        StatusKod = statusKod;
    }
}