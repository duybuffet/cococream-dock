namespace CococreamDock.Core.Pets;

/// <param name="Sprite">Tên tệp trong assets/fluent, không đuôi.</param>
/// <param name="FacesRight">Hình gốc quay mặt sang phải (đa số Fluent Emoji quay trái).</param>
public sealed record PetKind(string Id, string Title, string Sprite, bool FacesRight = false);

public static class PetKinds
{
    public static readonly IReadOnlyList<PetKind> All =
    [
        new("cat", "Mèo mướp", "cat"),
        new("black-cat", "Mèo mun", "black-cat"),
        new("dog", "Cún vàng", "dog"),
        new("poodle", "Poodle", "poodle"),
        new("rabbit", "Thỏ trắng", "rabbit"),
        new("penguin", "Cánh cụt", "penguin"),
        new("hedgehog", "Nhím", "hedgehog"),
        new("chick", "Gà con", "baby-chick", FacesRight: true),
    ];

    public static PetKind Find(string id) => All.FirstOrDefault(k => k.Id == id) ?? All[0];
}

public sealed class PetState
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Kind { get; set; } = "cat";
    public string Name { get; set; } = "";
    public double Food { get; set; } = 80;
    public double Joy { get; set; } = 80;
    public double Rest { get; set; } = 80;
    public bool Asleep { get; set; }
    public DateTimeOffset Adopted { get; set; } = DateTimeOffset.Now;
    public DateTimeOffset Updated { get; set; } = DateTimeOffset.Now;
}
