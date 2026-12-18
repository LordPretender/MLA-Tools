using System.Reflection;
using Xunit;

namespace MlaTools.Tests;

public class FormReglageEquipeTests
{
    private const int Equipe = 0;
    private const string LibelleOk = "OK";
    private const string LibelleReinitialiser = "Réinitialiser";
    private const string LibelleAucune = "(aucune contrainte)";
    private const string MethodeClic = "OnClick";

    [Fact]
    public void Les_listes_degats_reprennent_les_reglages_de_l_equipe()
    {
        var reglages = ReglagesAvecDegats();

        using var form = new FormReglageEquipe(Equipe, null, reglages, []);

        Assert.Equal(MoteurEquipes.PorteeDistance, Liste(form, MoteurEquipes.PorteeMelee).SelectedItem);
        Assert.Equal(MoteurEquipes.TypeMagique, Liste(form, MoteurEquipes.TypePhysique).SelectedItem);
        Assert.Equal(MoteurEquipes.ZoneDeZone, Liste(form, MoteurEquipes.ZoneMonocible).SelectedItem);
    }

    [Fact]
    public void Une_equipe_sans_critere_de_degats_affiche_aucune_contrainte()
    {
        using var form = new FormReglageEquipe(Equipe, null, new ReglagesEquipes(), []);

        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.PorteeMelee).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.TypePhysique).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.ZoneMonocible).SelectedItem);
    }

    [Fact]
    public void La_validation_reporte_les_choix_et_traduit_aucune_contrainte_en_null()
    {
        using var form = new FormReglageEquipe(Equipe, null, ReglagesAvecDegats(), []);
        Liste(form, MoteurEquipes.PorteeMelee).SelectedItem = MoteurEquipes.PorteeMelee;
        Liste(form, MoteurEquipes.TypePhysique).SelectedItem = LibelleAucune;

        Cliquer(form, LibelleOk);

        Assert.Equal(MoteurEquipes.PorteeMelee, form.Reglages.Portee(Equipe));
        Assert.Null(form.Reglages.TypeDegats(Equipe));
        Assert.Equal(MoteurEquipes.ZoneDeZone, form.Reglages.Zone(Equipe));
    }

    [Fact]
    public void Reinitialiser_remet_les_listes_a_aucune_contrainte()
    {
        using var form = new FormReglageEquipe(Equipe, null, ReglagesAvecDegats(), []);

        Cliquer(form, LibelleReinitialiser);

        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.PorteeMelee).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.TypePhysique).SelectedItem);
        Assert.Equal(LibelleAucune, Liste(form, MoteurEquipes.ZoneMonocible).SelectedItem);
    }

    private static ReglagesEquipes ReglagesAvecDegats()
    {
        var reglages = new ReglagesEquipes();
        reglages.FixerPortee(Equipe, MoteurEquipes.PorteeDistance);
        reglages.FixerTypeDegats(Equipe, MoteurEquipes.TypeMagique);
        reglages.FixerZone(Equipe, MoteurEquipes.ZoneDeZone);
        return reglages;
    }

    // Les listes se reconnaissent à une valeur qu'elles proposent : l'ordre des contrôles n'est pas un contrat.
    private static ComboBox Liste(Control racine, string valeurProposee) =>
        Descendants(racine).OfType<ComboBox>().Single(c => c.Items.Contains(valeurProposee));

    // Un formulaire jamais affiché n'est pas visible : PerformClick resterait sans effet, on déclenche donc le clic directement.
    private static void Cliquer(Control racine, string texte)
    {
        var bouton = Descendants(racine).OfType<Button>().Single(b => b.Text == texte);
        typeof(Button).GetMethod(MethodeClic, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(bouton, [EventArgs.Empty]);
    }

    private static IEnumerable<Control> Descendants(Control racine) =>
        racine.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));
}
