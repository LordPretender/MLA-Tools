using Xunit;
using static MlaTools.Tests.OutilsMoteurEquipes;

namespace MlaTools.Tests;

public class MoteurEquipesDegatsTests
{
    private const int NombreVariantes = 3;
    private const int PremiereEquipe = 0;
    private const string TagZoneLu = "AoE";
    private static readonly ProfilDegats MeleePhysiqueMonocible = new(MoteurEquipes.PorteeMelee, MoteurEquipes.TypePhysique, false);
    private static readonly ProfilDegats DistanceMagiqueDeZone = new(MoteurEquipes.PorteeDistance, MoteurEquipes.TypeMagique, true);

    // Les tanks (Gardien) sont en mêlée physique, les DPS (Mage) et les soutiens (Soigneur) à distance magique.
    private static readonly IReadOnlyDictionary<string, CaracteristiquesClasse> ParClasse = new Dictionary<string, CaracteristiquesClasse>
    {
        [ClasseTank] = new(MoteurEquipes.PorteeMelee, MoteurEquipes.TypePhysique),
        [ClasseDps] = new(MoteurEquipes.PorteeDistance, MoteurEquipes.TypeMagique),
        [ClasseSoutien] = new(MoteurEquipes.PorteeDistance, MoteurEquipes.TypeMagique),
    };

    public static IEnumerable<object[]> Modes => Enum.GetNames<ModeGeneration>().Select(nom => new object[] { nom });

    // Dix héros : trois tanks (1 à 3), quatre DPS (4 à 7) dont 4 et 5 porteurs du tag AoE, trois soutiens (8 à 10).
    private static HeroMoteur[] Jeu() =>
    [
        Hero(1, ClasseTank, [FactionX], 5), Hero(2, ClasseTank, [FactionY], 4), Hero(3, ClasseTank, [FactionX], 3),
        Hero(4, ClasseDps, [FactionX], 5) with { Tags = [TagZoneLu] }, Hero(5, ClasseDps, [FactionY], 4) with { Tags = [TagZoneLu] },
        Hero(6, ClasseDps, [FactionX], 3), Hero(7, ClasseDps, [FactionY], 2),
        Hero(8, ClasseSoutien, [FactionX], 4), Hero(9, ClasseSoutien, [FactionY], 3), Hero(10, ClasseSoutien, [FactionX], 2),
    ];

    private static MoteurEquipes MoteurDuJeu() => new(Jeu(), Roles, caracteristiques: ParClasse);

    private static CriteresEquipe Criteres(string? portee = null, string? typeDegats = null, string? zone = null) =>
        new(new HashSet<int>(), new HashSet<int>()) { Portee = portee, TypeDegats = typeDegats, Zone = zone };

    private static Func<int, ProfilDegats> Profils(params (int Id, ProfilDegats Profil)[] profils) =>
        id => profils.First(p => p.Id == id).Profil;

    [Fact]
    public void SansCritereDeDegatsAucunHeroNEstInterdit()
    {
        Assert.False(Criteres().DegatsInterdits(1, Profils((1, MeleePhysiqueMonocible))));
    }

    [Fact]
    public void SansProfilLesCriteresDeDegatsNExigentRien()
    {
        Assert.False(Criteres(portee: MoteurEquipes.PorteeDistance).DegatsInterdits(1, null));
    }

    [Theory]
    [InlineData(MoteurEquipes.PorteeDistance, null, null, true)]
    [InlineData(MoteurEquipes.PorteeMelee, null, null, false)]
    [InlineData(null, MoteurEquipes.TypeMagique, null, true)]
    [InlineData(null, MoteurEquipes.TypePhysique, null, false)]
    [InlineData(null, null, MoteurEquipes.ZoneDeZone, true)]
    [InlineData(null, null, MoteurEquipes.ZoneMonocible, false)]
    public void UnCritereInterditLeHerosQuiNeLaPasPorte(string? portee, string? type, string? zone, bool interdit)
    {
        var profils = Profils((1, MeleePhysiqueMonocible));

        Assert.Equal(interdit, Criteres(portee, type, zone).DegatsInterdits(1, profils));
    }

    [Fact]
    public void LesCriteresDeDegatsSeCumulent()
    {
        var criteres = Criteres(MoteurEquipes.PorteeDistance, MoteurEquipes.TypeMagique, MoteurEquipes.ZoneDeZone);
        var profils = Profils((1, DistanceMagiqueDeZone), (2, DistanceMagiqueDeZone with { DeZone = false }), (3, DistanceMagiqueDeZone with { TypeDegats = MoteurEquipes.TypePhysique }));

        Assert.False(criteres.DegatsInterdits(1, profils));
        Assert.True(criteres.DegatsInterdits(2, profils));
        Assert.True(criteres.DegatsInterdits(3, profils));
    }

    [Fact]
    public void InterditEtEcartsCompterLesHerosHorsCriteres()
    {
        var criteres = Criteres(MoteurEquipes.PorteeDistance);
        var profils = Profils((1, MeleePhysiqueMonocible), (2, DistanceMagiqueDeZone));

        Assert.True(criteres.Interdit(1, _ => 0, _ => [], profils));
        Assert.False(criteres.Interdit(2, _ => 0, _ => [], profils));
        Assert.Equal(1, criteres.Ecarts([1, 2], degatsDe: profils));
        Assert.Equal(0, criteres.Ecarts([1, 2]));
    }

    [Fact]
    public void LeMoteurExposeLeProfilDeDegatsDUnHero()
    {
        var moteur = MoteurDuJeu();

        Assert.Equal(MeleePhysiqueMonocible, moteur.DegatsDe(1));
        Assert.Equal(DistanceMagiqueDeZone, moteur.DegatsDe(4));
    }

    [Fact]
    public void UnHerosImposeHorsPorteeDesactiveLEquipe()
    {
        var criteres = Criteres(portee: MoteurEquipes.PorteeDistance) with { Imposes = new HashSet<int> { 1 } };

        Assert.NotNull(MoteurDuJeu().RaisonInactive(criteres));
    }

    [Fact]
    public void UneFactionImposeeQueSeulsLesHerosHorsPorteePortentDesactiveLEquipe()
    {
        var moteur = new MoteurEquipes([Hero(1, ClasseTank, [FactionX]), Hero(2, ClasseDps, [FactionY])], Roles, caracteristiques: ParClasse);
        var criteres = Criteres(portee: MoteurEquipes.PorteeDistance) with { FactionsImposees = new HashSet<string> { FactionX } };

        Assert.NotNull(moteur.RaisonInactive(criteres));
    }

    [Fact]
    public void SansAucunHeroAutoriseParLesCriteresDeDegatsLEquipeEstDesactivee()
    {
        var moteur = new MoteurEquipes([Hero(1, ClasseTank), Hero(2, ClasseTank)], Roles, caracteristiques: ParClasse);

        Assert.NotNull(moteur.RaisonInactive(Criteres(portee: MoteurEquipes.PorteeDistance)));
    }

    [Fact]
    public void UnImposeQuiRespecteLesCriteresNeDesactivePasLEquipe()
    {
        var criteres = Criteres(portee: MoteurEquipes.PorteeDistance) with { Imposes = new HashSet<int> { 4 } };

        Assert.Null(MoteurDuJeu().RaisonInactive(criteres));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public void UneEquipeADistanceNeContientQueDesHerosADistance(string nomMode)
    {
        var moteur = MoteurDuJeu();

        var variantes = moteur.GenererVariantes(
            2, PoidsEquipes.ParDefaut, Enum.Parse<ModeGeneration>(nomMode), [], NombreVariantes, [Criteres(portee: MoteurEquipes.PorteeDistance), CriteresEquipe.Aucun]);

        Assert.NotEmpty(variantes);
        Assert.All(variantes, v => Assert.All(v.Equipes[PremiereEquipe], id => Assert.Equal(MoteurEquipes.PorteeDistance, moteur.PorteeDe(id))));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public void UneEquipeDeZoneResteIncompleteQuandPeuDeHerosPortentLeTag(string nomMode)
    {
        var moteur = MoteurDuJeu();

        var variantes = moteur.GenererVariantes(
            2, PoidsEquipes.ParDefaut, Enum.Parse<ModeGeneration>(nomMode), [], NombreVariantes, [Criteres(zone: MoteurEquipes.ZoneDeZone), CriteresEquipe.Aucun]);

        Assert.All(variantes, v =>
        {
            Assert.All(v.Equipes[PremiereEquipe], id => Assert.True(moteur.EstDeZone(id)));
            Assert.True(v.Equipes[PremiereEquipe].Count < MoteurEquipes.TailleEquipe);
        });
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public void UneEquipeDesactiveeParLesDegatsResteVideEtLesAutresSontGenerees(string nomMode)
    {
        var moteur = MoteurDuJeu();
        var impossible = Criteres(portee: MoteurEquipes.PorteeMelee, typeDegats: MoteurEquipes.TypeMagique);

        var variantes = moteur.GenererVariantes(2, PoidsEquipes.ParDefaut, Enum.Parse<ModeGeneration>(nomMode), [], NombreVariantes, [impossible, CriteresEquipe.Aucun]);

        Assert.All(variantes, v =>
        {
            Assert.Empty(v.Equipes[PremiereEquipe]);
            Assert.Equal(MoteurEquipes.TailleEquipe, v.Equipes[1].Count);
        });
    }

    [Fact]
    public void LEquipeSansCritereDeDegatsEstInchangee()
    {
        var moteur = MoteurDuJeu();

        var sans = moteur.GenererVariantes(2, PoidsEquipes.ParDefaut, ModeGeneration.SommeMaximale, [], NombreVariantes);
        var avecVide = moteur.GenererVariantes(2, PoidsEquipes.ParDefaut, ModeGeneration.SommeMaximale, [], NombreVariantes, [Criteres(), Criteres()]);

        Assert.Equal(
            sans.Select(v => string.Join('|', v.Equipes.Select(e => string.Join(',', e)))),
            avecVide.Select(v => string.Join('|', v.Equipes.Select(e => string.Join(',', e)))));
    }
}
