namespace MlaTools;

/// <summary>Dialogue en lecture seule qui liste les tags de compétences recensés, avec le nombre de héros qui portent chacun.</summary>
internal sealed class FormTagsCompetences : FormDialogue
{
    private const string TitreFenetre = "Tags de compétences recensés";

    private readonly DataGridView _grille = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
    };

    public FormTagsCompetences(IReadOnlyList<TagRecense> tags)
        : base(TitreFenetre, new Size(360, 480))
    {
        _grille.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Tag",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
        });
        _grille.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Héros",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
        });

        foreach (var tag in tags.OrderBy(t => t.Libelle, StringComparer.CurrentCultureIgnoreCase))
        {
            _grille.Rows.Add(tag.Libelle, tag.NombreHeros);
        }

        Controls.Add(_grille);
        Controls.Add(ConstruireBoutonFermer());
    }
}
