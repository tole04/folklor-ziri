using System.Globalization;
using FolklorZiri.Api.Models;
using FolklorZiri.Api.Redis;
using StackExchange.Redis;

namespace FolklorZiri.Api.Services;

public class AnsamblService
{
    private readonly IDatabase _db;

    // Sortiranje po srpskoj abecedi (Č, Ć, Š, Ž na pravom mestu)
    private static readonly StringComparer SrpskiRed =
        StringComparer.Create(new CultureInfo("sr-Latn-RS"), ignoreCase: true);

    public AnsamblService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    // CREATE
    public async Task<Ansambl> KreirajAsync(AnsamblUnosDto dto)
    {
        long id = await _db.StringIncrementAsync(Kljucevi.SeqAnsambl);

        // HSETNX ansambli:naziv {naziv} {id} – upiše SAMO ako naziv ne postoji (atomski)
        bool slobodan = await _db.HashSetAsync(Kljucevi.AnsambliPoNazivu, Normalizuj(dto.Naziv), id, When.NotExists);
        if (!slobodan)
            throw new PoslovnaGreska("Ansambl sa tim nazivom već postoji.", 409);

        var a = new Ansambl { Id = id, Naziv = dto.Naziv.Trim(), Grad = dto.Grad.Trim() };

        var tran = _db.CreateTransaction();
        _ = tran.HashSetAsync(Kljucevi.Ansambl(id), UHash(a));   // HSET ansambl:{id}
        _ = tran.SetAddAsync(Kljucevi.Ansambli, id);              // SADD ansambli {id}
        await tran.ExecuteAsync();

        return a;
    }

    // READ – svi, po abecedi
    public async Task<List<Ansambl>> SviAsync()
    {
        RedisValue[] idjevi = await _db.SetMembersAsync(Kljucevi.Ansambli);   // SMEMBERS ansambli
        var zadaci = idjevi.Select(id => _db.HashGetAllAsync(Kljucevi.Ansambl((long)id))).ToArray();
        HashEntry[][] rezultati = await Task.WhenAll(zadaci);

        return rezultati.Where(h => h.Length > 0)
                        .Select(IzHasha)
                        .OrderBy(a => a.Naziv, SrpskiRed)
                        .ToList();
    }

    // READ – jedan
    public async Task<Ansambl?> PoIdAsync(long id)
    {
        HashEntry[] hash = await _db.HashGetAllAsync(Kljucevi.Ansambl(id));
        return hash.Length == 0 ? null : IzHasha(hash);
    }

    // UPDATE
    public async Task<Ansambl?> IzmeniAsync(long id, AnsamblUnosDto dto)
    {
        var a = await PoIdAsync(id);
        if (a is null) return null;

        string stariNaziv = Normalizuj(a.Naziv);
        string noviNaziv = Normalizuj(dto.Naziv);

        // Ako se menja naziv – prvo rezerviši novi (HSETNX), pa tek onda oslobodi stari
        if (noviNaziv != stariNaziv)
        {
            bool slobodan = await _db.HashSetAsync(Kljucevi.AnsambliPoNazivu, noviNaziv, id, When.NotExists);
            if (!slobodan)
                throw new PoslovnaGreska("Ansambl sa tim nazivom već postoji.", 409);
        }

        var tran = _db.CreateTransaction();
        if (noviNaziv != stariNaziv)
            _ = tran.HashDeleteAsync(Kljucevi.AnsambliPoNazivu, stariNaziv);     // HDEL ansambli:naziv {stari}
        _ = tran.HashSetAsync(Kljucevi.Ansambl(id), new HashEntry[]
        {
            new("naziv", dto.Naziv.Trim()),
            new("grad", dto.Grad.Trim())
        });
        await tran.ExecuteAsync();

        return await PoIdAsync(id);
    }

    // DELETE
    public async Task<bool> ObrisiAsync(long id)
    {
        var a = await PoIdAsync(id);
        if (a is null) return false;

        // (kasnije: zabraniti brisanje ako ansambl ima prijavljene nastupe)

        var tran = _db.CreateTransaction();
        _ = tran.KeyDeleteAsync(Kljucevi.Ansambl(id));
        _ = tran.SetRemoveAsync(Kljucevi.Ansambli, id);
        _ = tran.HashDeleteAsync(Kljucevi.AnsambliPoNazivu, Normalizuj(a.Naziv));
        await tran.ExecuteAsync();

        return true;
    }

    // ---------- pomoćne ----------

    // "  Mozaik " i "MOZAIK" su isti naziv
    private static string Normalizuj(string naziv) => naziv.Trim().ToLowerInvariant();

    private static HashEntry[] UHash(Ansambl a) => new HashEntry[]
    {
        new("id", a.Id),
        new("naziv", a.Naziv),
        new("grad", a.Grad)
    };

    private static Ansambl IzHasha(HashEntry[] hash)
    {
        var p = hash.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString());
        return new Ansambl
        {
            Id = long.Parse(p["id"]),
            Naziv = p["naziv"],
            Grad = p["grad"]
        };
    }
}