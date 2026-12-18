using Xunit;
using static MlaTools.Tests.OutilsMoteurEquipes;

namespace MlaTools.Tests;

public class MoteurEquipesTagsTests
{
    private const int NombreVariantes = 3;
    private const int PremiereEquipe = 0;
    private const int HeroPorteur = 7;
    private const int HeroSansTag = 1;
    private const string TagRare = "Rare";
    private const string TagAbsent = "Absent";

    public static IEnumerable<object[]> Modes => Enum.GetNames<ModeGeneration>().Select(nom => new object[] { nom });

    // Dix héros : le seul porteur du tag « Rare » est le DPS le plus faible (7, deux étoiles), que ni le score ni les étoiles ne feraient entrer dans la meilleure équipe.
    private static HeroMoteur[] Jeu() =>
    [
        Hero(1, ClasseTank, [FactionX], 5), Hero(2, ClasseTank, [FactionY], 4), Hero(3, ClasseTank, [FactionX], 3),
        Hero(4, ClasseDps, [FactionX], 5), Hero(5, ClasseDps, [FactionY], 4),
        Hero(6, ClasseDps, [FactionX], 3), Hero(HeroPorteur, ClasseDps, [FactionY], 2) with { Tags = [TagRare] },
        Hero(8, ClasseSoutien, [FactionX], 4), Hero(9, ClasseSoutien, [FactionY], 3), Hero(10, ClasseSoutien, [FactionX], 2),
    ];

    private static MoteurEquipes MoteurDuJeu() => new(Jeu(), Roles);

    private static CriteresEquipe Criteres(params string[] tags) =>
        new(new HashSet<int>(), new HashSet<int>()) { TagsAuMoinsUn = tags.Select(Referentiel.NormaliserTag).ToHashSet() };

    private static Func<int, IReadOnlySet<string>> Tags(params (int Id, string Tag)[] tags) =>
        id => tags.Where(t => t.Id == id).Select(t => Referentiel.NormaliserTag(t.Tag)).ToHashSet();

    [Fact]
    public void UnTagRequisPorteParAuMoinsUnHerosNEstPasManquant()
    {
        var criteres = Criteres(TagRare);

        Assert.Equal(0, criteres.TagsManquants([1, 2, HeroPorteur], Tags((HeroPorteur, TagRare))));
        Assert.Equal(1, criteres.TagsManquants([1, 2], Tags((HeroPorteur, TagRare))));
    }

    [Fact]
    public void ChaqueTagRequisAbsentCompteUnEcart()
    {
        var criteres = Criteres(TagRare, TagAbsent);

        Assert.Equal(2, criteres.TagsManquants([1], Tags((HeroPorteur, TagRare))));
        Assert.Equal(1, criteres.TagsManquants([HeroPorteur], Tags((HeroPorteur, TagRare))));
    }

    [Fact]
    public void LesEcartsComptentLesTagsManquantsSeulementQuandLesTagsSontFournis()
    {
        var criteres = Criteres(TagRare);

        Assert.Equal(1, criteres.Ecarts([1, 2], tagsDe: Tags((HeroPorteur, TagRare))));
        Assert.Equal(0, criteres.Ecarts([1, 2]));
    }

    [Fact]
    public void UnTagRequisNeRendAucunHerosInterdit()
    {
        Assert.False(Criteres(TagRare).Interdit(HeroSansTag, _ => 0, _ => []));
    }

    [Fact]
    public void UnTagQueNulHerosNePorteDesactiveLEquipe()
    {
        Assert.NotNull(MoteurDuJeu().RaisonInactive(Criteres(TagAbsent)));
    }

    [Fact]
    public void UnTagQueSeulsLesHerosBannisPortentDesactiveLEquipe()
    {
        var criteres = Criteres(TagRare) with { Bannis = new HashSet<int> { HeroPorteur } };

        Assert.NotNull(MoteurDuJeu().RaisonInactive(criteres));
    }

    [Fact]
    public void UnTagPorteParUnHerosAutoriseNeDesactivePasLEquipe()
    {
        Assert.Null(MoteurDuJeu().RaisonInactive(Criteres(TagRare)));
    }

    [Fact]
    public void LeTagRequisSeComparePareilQuelleQueSoitLaCasse()
    {
        Assert.Null(MoteurDuJeu().RaisonInactive(Criteres("rare")));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public void UneEquipeAvecUnTagRequisContientUnHerosQuiLePorte(string nomMode)
    {
        var moteur = MoteurDuJeu();

        var variantes = moteur.GenererVariantes(1, PoidsEquipes.ParDefaut, Enum.Parse<ModeGeneration>(nomMode), [], NombreVariantes, [Criteres(TagRare)]);

        Assert.NotEmpty(variantes);
        Assert.All(variantes, v => Assert.Contains(HeroPorteur, v.Equipes[PremiereEquipe]));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public void UneEquipeDesactiveeParUnTagIntrouvableResteVideEtLesAutresSontGenerees(string nomMode)
    {
        var moteur = MoteurDuJeu();

        var variantes = moteur.GenererVariantes(2, PoidsEquipes.ParDefaut, Enum.Parse<ModeGeneration>(nomMode), [], NombreVariantes, [Criteres(TagAbsent), CriteresEquipe.Aucun]);

        Assert.All(variantes, v =>
        {
            Assert.Empty(v.Equipes[PremiereEquipe]);
            Assert.Equal(MoteurEquipes.TailleEquipe, v.Equipes[1].Count);
        });
    }
}
