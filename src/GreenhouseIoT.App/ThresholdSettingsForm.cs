using GreenhouseIoT.Domain;

namespace GreenhouseIoT.App;

/// <summary>Экран управления пороговыми правилами — полный CRUD поверх IRepository&lt;ThresholdSetting&gt;.</summary>
public class ThresholdSettingsForm : Form
{
    private readonly IRepository<ThresholdSetting> _repo;
    private readonly DataGridView _grid = new();

    public ThresholdSettingsForm(IRepository<ThresholdSetting> repo)
    {
        _repo = repo;

        Text = "Пороговые настройки (CRUD)";
        Width = 680;
        Height = 420;
        StartPosition = FormStartPosition.CenterParent;

        _grid.Dock = DockStyle.Fill;
        _grid.AllowUserToAddRows = false;
        _grid.ReadOnly = true;
        _grid.AutoGenerateColumns = true;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        Controls.Add(_grid);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(8) };
        var addBtn = new Button { Text = "Добавить", AutoSize = true };
        var editBtn = new Button { Text = "Изменить", AutoSize = true };
        var delBtn = new Button { Text = "Удалить", AutoSize = true };

        addBtn.Click += (_, _) => AddOrEdit(null);
        editBtn.Click += (_, _) =>
        {
            if (SelectedItem() is { } item) AddOrEdit(item);
        };
        delBtn.Click += (_, _) =>
        {
            if (SelectedItem() is not { } item) return;
            var confirm = MessageBox.Show(this, $"Удалить правило «{item}»?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                _repo.Delete(item.Id);
                Reload();
            }
            catch (RepositoryException ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        buttons.Controls.Add(addBtn);
        buttons.Controls.Add(editBtn);
        buttons.Controls.Add(delBtn);
        Controls.Add(buttons);

        Reload();
    }

    private ThresholdSetting? SelectedItem() => _grid.CurrentRow?.DataBoundItem as ThresholdSetting;

    private void Reload()
    {
        _grid.DataSource = null;
        _grid.DataSource = _repo.GetAll().ToList();
    }

    private void AddOrEdit(ThresholdSetting? existing)
    {
        using var dialog = new ThresholdEditDialog(existing);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result is null) return;

        try
        {
            if (existing is null) _repo.Add(dialog.Result);
            else _repo.Update(dialog.Result);
            Reload();
        }
        catch (RepositoryException ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
