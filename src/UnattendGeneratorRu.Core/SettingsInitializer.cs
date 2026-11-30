namespace UnattendGeneratorRu.Core;

/// <summary>
/// Приводит модель к рабочему виду: заполняет списки значков, эффектов, bloatware
/// и учётных записей, чтобы интерфейс не показывал пустые разделы.
/// </summary>
public static class SettingsInitializer
{
    public static void Apply(SettingsModel model, Catalog catalog)
    {
        if (model.Accounts.Count == 0)
        {
            model.Accounts.Add(new AccountModel());
        }

        if (model.Effects.Count == 0)
        {
            model.Effects = SettingsModel.CreateDefaultEffects();
        }

        foreach (var effect in model.Effects)
        {
            effect.Title = catalog.EffectName(effect.Name);
        }
        foreach (var name in catalog.Effects)
        {
            if (model.Effects.All(e => e.Name != name))
            {
                model.Effects.Add(new EffectModel(name, true) { Title = catalog.EffectName(name) });
            }
        }

        FillIcons(model.DesktopIcons, catalog.DesktopIcons);
        FillIcons(model.StartFolders, catalog.StartFolders);

        foreach (var sticky in model.StickyKeys)
        {
            sticky.Name = catalog.StickyKeyFlags.FirstOrDefault(x => x.Id == sticky.Id)?.Name ?? sticky.Id;
        }
        foreach (var choice in catalog.StickyKeyFlags)
        {
            if (model.StickyKeys.All(s => s.Id != choice.Id))
            {
                model.StickyKeys.Add(new StickyKeyModel { Id = choice.Id, Name = choice.Name });
            }
        }

        foreach (var bloatware in model.Bloatwares)
        {
            bloatware.Name = catalog.BloatwareName(bloatware.Id);
        }
        foreach (var choice in catalog.Bloatwares)
        {
            if (model.Bloatwares.All(b => b.Id != choice.Id))
            {
                model.Bloatwares.Add(new BloatwareModel { Id = choice.Id, Name = choice.Name });
            }
        }
    }

    private static void FillIcons(IList<IconModel> target, IReadOnlyList<Choice> source)
    {
        foreach (var choice in source)
        {
            var existing = target.FirstOrDefault(x => x.Id == choice.Id);
            if (existing is null)
            {
                target.Add(new IconModel { Id = choice.Id, Name = choice.Name });
            }
            else
            {
                existing.Name = choice.Name;
            }
        }
    }
}
