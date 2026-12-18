namespace MlaTools;

/// <summary>Dialogue qui associe un rôle (DPS, Tank, Soutien), une portée et un type de dégâts à chaque classe ; chaque changement est enregistré aussitôt par l'appelant.</summary>
internal sealed class FormRolesClasses : FormDialogue
{
    private const string ColClasse = "Classe";
    private const string ColRole = "Role";
    private const string ColPortee = "Portee";
    private const string ColType = "TypeDegats";

    // Une classe sans caractéristiques enregistrées s'affiche avec MoteurEquipes.CaracteristiquesRepli ; elle n'est écrite en base qu'au premier changement de la ligne.
    private static readonly CaracteristiquesClasse CaracteristiquesParDefaut = MoteurEquipes.CaracteristiquesRepli;

    private readonly DataGridView _grille = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
    };

    private readonly Dictionary<string, string> _roles;
    private readonly Dictionary<string, CaracteristiquesClasse> _caracteristiques;

    // Retourne false quand l'enregistrement a échoué : la grille revient alors aux valeurs précédentes de la ligne.
    private readonly Func<string, string, CaracteristiquesClasse, bool> _enregistrer;

    private bool _chargement;

    public FormRolesClasses(
        IReadOnlyDictionary<string, string> roles,
        IReadOnlyDictionary<string, CaracteristiquesClasse> caracteristiques,
        Func<string, string, CaracteristiquesClasse, bool> enregistrer)
        : base("Rôle, portée et type de dégâts de chaque classe", new Size(520, 480))
    {
        _roles = new Dictionary<string, string>(roles);
        _caracteristiques = new Dictionary<string, CaracteristiquesClasse>(caracteristiques);
        _enregistrer = enregistrer;

        AjouterColonnes();
        Remplir();
        // Une liste déroulante ne valide sa valeur qu'en quittant la cellule : on force la validation au choix.
        _grille.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grille.IsCurrentCellDirty)
            {
                _grille.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };
        _grille.CellValueChanged += ChangerLigne;

        Controls.Add(_grille);
        Controls.Add(ConstruireBoutonFermer());
    }

    /// <summary>Vrai dès qu'une ligne a été changée : l'appelant recalcule alors ce qui en dépend.</summary>
    public bool Modifie { get; private set; }

    private static DataGridViewComboBoxColumn CreerColonneListe(string nom, string titre, string[] valeurs, DataGridViewAutoSizeColumnMode taille) => new()
    {
        Name = nom,
        HeaderText = titre,
        DataSource = valeurs,
        AutoSizeMode = taille,
        FlatStyle = FlatStyle.Flat,
    };

    private void AjouterColonnes()
    {
        _grille.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = ColClasse,
            HeaderText = "Classe",
            ReadOnly = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
        });
        _grille.Columns.Add(CreerColonneListe(ColRole, "Rôle", MoteurEquipes.Roles, DataGridViewAutoSizeColumnMode.Fill));
        _grille.Columns.Add(CreerColonneListe(ColPortee, "Portée", MoteurEquipes.Portees, DataGridViewAutoSizeColumnMode.Fill));
        _grille.Columns.Add(CreerColonneListe(ColType, "Type de dégâts", MoteurEquipes.TypesDegats, DataGridViewAutoSizeColumnMode.Fill));
    }

    private void Remplir()
    {
        _chargement = true;
        try
        {
            foreach (var classe in Referentiel.Classes)
            {
                var caracteristiques = CaracteristiquesDe(classe);
                _grille.Rows.Add(classe, RoleDe(classe), caracteristiques.Portee, caracteristiques.TypeDegats);
            }
        }
        finally
        {
            _chargement = false;
        }
    }

    private string RoleDe(string classe)
    {
        var role = _roles.GetValueOrDefault(classe, MoteurEquipes.RoleDps);
        return MoteurEquipes.Roles.Contains(role) ? role : MoteurEquipes.RoleDps;
    }

    private CaracteristiquesClasse CaracteristiquesDe(string classe)
    {
        var enregistrees = _caracteristiques.GetValueOrDefault(classe, CaracteristiquesParDefaut);
        return MoteurEquipes.Portees.Contains(enregistrees.Portee) && MoteurEquipes.TypesDegats.Contains(enregistrees.TypeDegats)
            ? enregistrees
            : CaracteristiquesParDefaut;
    }

    private void ChangerLigne(object? sender, DataGridViewCellEventArgs e)
    {
        if (_chargement || e.RowIndex < 0)
        {
            return;
        }

        var ligne = _grille.Rows[e.RowIndex];
        var classe = (string)ligne.Cells[ColClasse].Value;
        if (ligne.Cells[ColRole].Value is not string role
            || ligne.Cells[ColPortee].Value is not string portee
            || ligne.Cells[ColType].Value is not string type)
        {
            return;
        }

        var caracteristiques = new CaracteristiquesClasse(portee, type);
        if (_enregistrer(classe, role, caracteristiques))
        {
            _roles[classe] = role;
            _caracteristiques[classe] = caracteristiques;
            Modifie = true;
            return;
        }

        // La base garde les anciennes valeurs : la grille y revient, sans relancer cet événement.
        _chargement = true;
        try
        {
            var precedentes = CaracteristiquesDe(classe);
            ligne.Cells[ColRole].Value = RoleDe(classe);
            ligne.Cells[ColPortee].Value = precedentes.Portee;
            ligne.Cells[ColType].Value = precedentes.TypeDegats;
        }
        finally
        {
            _chargement = false;
        }
    }
}
