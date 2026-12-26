namespace MiniSupermarket.WinForms;

public sealed class FormCategoryManagement : ManagementForm<CategoryDto>
{
    public FormCategoryManagement() : base("Quản lý nhóm hàng", "categories", "Tên nhóm hàng", "Mô tả",
        nameof(CategoryDto.CategoryId), nameof(CategoryDto.CategoryName), nameof(CategoryDto.Description),
        canEdit: SessionManager.HasRole("Admin", "Warehouse"))
    {
    }

    protected override CategoryDto CreateItem(string name, string extra)
    {
        return new CategoryDto { CategoryName = name, Description = extra };
    }

    protected override (int Id, string Name, string Extra) ReadItem(CategoryDto item)
    {
        return (item.CategoryId, item.CategoryName, item.Description ?? "");
    }
}

public sealed class CategoryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string? Description { get; set; }
}