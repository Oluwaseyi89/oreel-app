namespace Oreel.Catalog.Application;

public sealed class ListDepartments(ICatalogReader reader)
{
    public async Task<IReadOnlyList<DepartmentDto>> HandleAsync(CancellationToken cancellationToken)
    {
        var departments = await reader.GetDepartmentsAsync(cancellationToken);
        return departments
            .Select(view => new DepartmentDto(
                view.Department.Slug,
                view.Department.Label,
                view.Department.Tagline,
                view.Department.Silhouette,
                view.Department.Tone,
                view.Department.Labels.Color,
                view.Department.Labels.Size,
                view.Department.Labels.Details,
                view.Department.Returns.Note,
                view.Department.Returns.WindowDays,
                view.Categories.Select(c => new CategoryDto(c.Slug, c.Label, c.Silhouette, c.Tone)).ToList()))
            .ToList();
    }
}
