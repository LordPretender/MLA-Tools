using Xunit;
using static MlaTools.Tests.OutilsMoteurEquipes;

namespace MlaTools.Tests;

public class MoteurEquipesCaracteristiquesTests
{
    private const int IdHero = 1;
    private const string TagZoneLu = "AoE";
    private const string TagZoneVariante = "aoe";
    private const string TagSoin = "Soigner";
    private const string TagComposeLu = "Se Déplacer";
    private const string TagComposeNormalise = "sedeplacer";

    private static MoteurEquipes MoteurAvec(HeroMoteur hero, IReadOnlyDictionary<string, CaracteristiquesClasse>? caracteristiques = null) =>
        new([hero], Roles, caracteristiques: caracteristiques);

    [Fact]
    public void PorteeEtTypeVientDeLaClasseDuHero()
    {
        var caracteristiques = new Dictionary<string, CaracteristiquesClasse>
        {
            [ClasseDps] = new(MoteurEquipes.PorteeDistance, MoteurEquipes.TypeMagique),
        };

        var moteur = MoteurAvec(Hero(IdHero, ClasseDps), caracteristiques);

        Assert.Equal(MoteurEquipes.PorteeDistance, moteur.PorteeDe(IdHero));
        Assert.Equal(MoteurEquipes.TypeMagique, moteur.TypeDegatsDe(IdHero));
    }

    [Fact]
    public void ClasseSansCaracteristiquesPrendLeReplisMeleePhysique()
    {
        var moteur = MoteurAvec(Hero(IdHero, ClasseDps));

        Assert.Equal(MoteurEquipes.PorteeMelee, moteur.PorteeDe(IdHero));
        Assert.Equal(MoteurEquipes.TypePhysique, moteur.TypeDegatsDe(IdHero));
    }

    [Fact]
    public void HeroSansTagNEstPasDeZone()
    {
        var moteur = MoteurAvec(Hero(IdHero, ClasseDps));

        Assert.False(moteur.EstDeZone(IdHero));
        Assert.Empty(moteur.TagsDe(IdHero));
    }

    [Theory]
    [InlineData(TagZoneLu)]
    [InlineData(TagZoneVariante)]
    public void HeroAvecUnTagAoEEstDeZone(string tag)
    {
        var moteur = MoteurAvec(Hero(IdHero, ClasseDps) with { Tags = [TagSoin, tag] });

        Assert.True(moteur.EstDeZone(IdHero));
    }

    [Fact]
    public void HeroSansAoEMaisAvecDAutresTagsNEstPasDeZone()
    {
        var moteur = MoteurAvec(Hero(IdHero, ClasseDps) with { Tags = [TagSoin] });

        Assert.False(moteur.EstDeZone(IdHero));
    }

    [Fact]
    public void LesTagsSontExposesNormalises()
    {
        var moteur = MoteurAvec(Hero(IdHero, ClasseDps) with { Tags = [TagComposeLu, TagComposeLu, " "] });

        Assert.Equal([TagComposeNormalise], moteur.TagsDe(IdHero));
    }

    [Fact]
    public void LesCaracteristiquesDUnHeroChaosPurSontAussiExposees()
    {
        var caracteristiques = new Dictionary<string, CaracteristiquesClasse>
        {
            [ClasseDps] = new(MoteurEquipes.PorteeDistance, MoteurEquipes.TypePhysique),
        };

        var moteur = MoteurAvec(HeroChaosPur(IdHero) with { Tags = [TagZoneLu] }, caracteristiques);

        Assert.Equal(MoteurEquipes.PorteeDistance, moteur.PorteeDe(IdHero));
        Assert.True(moteur.EstDeZone(IdHero));
    }
}
