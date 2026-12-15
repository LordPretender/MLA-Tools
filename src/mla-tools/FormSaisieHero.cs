using static MlaTools.Constantes;

namespace MlaTools;

/// <summary>Formulaire d'ajout ou de modification d'un héros ; le nom est vérifié par l'appelant, seul à connaître la base.</summary>
internal sealed class FormSaisieHero : FormDialogue
{
    // La ligne « Dernière mise à jour » de la modification ajoute environ 30 px.
    private const int HauteurAjout = 470;
    private const int HauteurModification = 500;
    private const int LargeurListeTags = 290;
    private const int HauteurListeTags = 90;
    private const int LargeurSaisieTag = 190;
    private const string MessageTagInvalide = "Le tag doit contenir au moins une lettre ou un chiffre.";
    private const string LibelleAjouterTag = "Ajouter";

    private readonly TextBox _nom = new() { Dock = DockStyle.Fill };

    private readonly ComboBox _etoiles = Liste();

    private readonly ComboBox _classe = Liste();

    private readonly ComboBox _equipement = Liste();

    private readonly List<CheckBox> _factions = [.. Referentiel.Factions.Select(f => new CheckBox { Text = f, AutoSize = true })];

    private readonly FlowLayoutPanel _listeTags = new()
    {
        Size = new Size(LargeurListeTags, HauteurListeTags),
        AutoScroll = true,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        BorderStyle = BorderStyle.FixedSingle,
    };

    private readonly TextBox _nouveauTag = new() { Width = LargeurSaisieTag };

    private readonly Predicate<string> _nomPris;

    private readonly bool _modification;

    private readonly DateTime? _dateMaj;

    /// <param name="dateMaj">Affichée en lecture seule en modification ; sans objet à l'ajout.</param>
    /// <param name="tagsProposes">Tags déjà connus de la base (recensés et manuels), offerts en cases à cocher.</param>
    /// <param name="tagsHero">Tags manuels actuels du héros modifié, précochés.</param>
    public FormSaisieHero(Hero? hero, Predicate<string> nomPris, IReadOnlyList<string> tagsProposes, IReadOnlyList<string> tagsHero, DateTime? dateMaj = null)
        : base(hero is null ? "Ajouter un héros" : "Modifier un héros", new Size(420, hero is null ? HauteurAjout : HauteurModification))
    {
        _nomPris = nomPris;
        _modification = hero is not null;
        _dateMaj = dateMaj;

        foreach (var tag in tagsProposes)
        {
            AjouterCaseTag(tag, false);
        }
        foreach (var tag in tagsHero)
        {
            AjouterCaseTag(tag, true);
        }

        // DisplayMember et ValueMember doivent précéder DataSource, sans quoi la liste affiche le type de l'objet.
        _etoiles.DisplayMember = nameof(Palier.Libelle);
        _etoiles.ValueMember = nameof(Palier.Valeur);
        _etoiles.DataSource = LecteurEtoiles.Paliers;
        _classe.DataSource = Referentiel.Classes;
        _equipement.DataSource = Referentiel.Equipements;

        Remplir(hero);
        Controls.Add(ConstruireChamps());
        Controls.Add(ConstruireBoutons(Valider));
    }

    public Hero? Resultat { get; private set; }

    /// <summary>Tags manuels cochés à la validation ; remplacent ceux déjà enregistrés pour le héros.</summary>
    public IReadOnlyList<string> TagsChoisis { get; private set; } = [];

    // Une case existante pour la même clé normalisée est réutilisée : « Soigner » et « soigner » ne font qu'un tag.
    private void AjouterCaseTag(string libelle, bool coche)
    {
        var cle = Referentiel.NormaliserTag(libelle);
        var existante = _listeTags.Controls.OfType<CheckBox>().FirstOrDefault(c => Referentiel.NormaliserTag(c.Text) == cle);
        if (existante is not null)
        {
            existante.Checked |= coche;
            return;
        }
        _listeTags.Controls.Add(new CheckBox { Text = libelle.Trim(), AutoSize = true, Checked = coche });
    }

    private void AjouterTagSaisi()
    {
        var libelle = _nouveauTag.Text.Trim();
        if (Referentiel.NormaliserTag(libelle).Length == 0)
        {
            MessageBox.Show(this, MessageTagInvalide, TitreApplication, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        AjouterCaseTag(libelle, true);
        _nouveauTag.Clear();
    }

    private static ComboBox Liste() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

    private void Remplir(Hero? hero)
    {
        if (hero is null)
        {
            return;
        }
        _nom.Text = hero.Nom;
        _etoiles.SelectedValue = hero.Etoiles;
        _classe.SelectedItem = hero.Classe;
        _equipement.SelectedItem = hero.Equipement;
        foreach (var faction in _factions)
        {
            faction.Checked = hero.Factions.Contains(faction.Text);
        }
    }

    private TableLayoutPanel ConstruireChamps()
    {
        var table = OutilsDialogue.TableChamps(10);


        var cases = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        cases.Controls.AddRange([.. _factions]);

        OutilsDialogue.AjouterLigne(table, "Nom", _nom);
        OutilsDialogue.AjouterLigne(table, "Étoiles", _etoiles);
        OutilsDialogue.AjouterLigne(table, "Classe", _classe);
        OutilsDialogue.AjouterLigne(table, "Équipement", _equipement);
        OutilsDialogue.AjouterLigne(table, "Factions", cases);

        var ajouter = new Button { Text = LibelleAjouterTag, AutoSize = true };
        ajouter.Click += (_, _) => AjouterTagSaisi();
        var saisie = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) };
        saisie.Controls.AddRange([_nouveauTag, ajouter]);
        OutilsDialogue.AjouterLigne(table, "Tags", OutilsDialogue.Pile(_listeTags, saisie));
        if (_modification)
        {
            OutilsDialogue.AjouterLigne(table, "Dernière mise à jour",
                new Label { Text = OutilsDialogue.LibelleDate(_dateMaj), AutoSize = true, Margin = new Padding(3, 6, 3, 3) });
        }
        return table;
    }

    private void Valider()
    {
        var nom = _nom.Text.Trim();
        var factions = _factions.Where(c => c.Checked).Select(c => c.Text).ToList();
        var erreur = nom.Length == 0 ? "Le nom est obligatoire."
            : factions.Count == 0 ? "Au moins une faction est obligatoire."
            : _nomPris(nom) ? "Un héros porte déjà ce nom."
            : null;
        if (erreur is not null)
        {
            MessageBox.Show(this, erreur, TitreApplication, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Un tag saisi mais pas encore ajouté par le bouton n'est pas perdu en silence.
        if (_nouveauTag.Text.Trim().Length > 0)
        {
            AjouterTagSaisi();
            if (_nouveauTag.Text.Length > 0)
            {
                return;
            }
        }
        TagsChoisis = [.. _listeTags.Controls.OfType<CheckBox>().Where(c => c.Checked).Select(c => c.Text)];
        Resultat = new Hero(nom, (int)_etoiles.SelectedValue!, factions, (string)_classe.SelectedItem!, (string)_equipement.SelectedItem!);
        DialogResult = DialogResult.OK;
    }
}
