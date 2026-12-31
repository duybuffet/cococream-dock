namespace CococreamDock.Core.Pets;

/// <summary>Chỉ số thú giảm dần theo thời gian thực, kể cả lúc tắt app. Thú không bao giờ chết.</summary>
public static class PetCare
{
    public const int MaxPets = 3;
    private const double FoodPerHour = 5, JoyPerHour = 7, TiredPerHour = 4, SleepPerHour = 25;

    public static PetState Adopt(PetKind kind, string? name = null, DateTimeOffset? now = null)
    {
        var t = now ?? DateTimeOffset.Now;
        return new PetState { Kind = kind.Id, Name = string.IsNullOrWhiteSpace(name) ? kind.Title : name.Trim(), Adopted = t, Updated = t };
    }

    /// <summary>Cập nhật chỉ số theo thời gian đã trôi qua kể từ lần trước.</summary>
    public static void Tick(PetState p, DateTimeOffset now)
    {
        double hours = (now - p.Updated).TotalHours;
        if (hours <= 0) return;
        p.Updated = now;
        p.Food = Clamp(p.Food - FoodPerHour * hours);
        p.Joy = Clamp(p.Joy - JoyPerHour * hours);
        if (p.Asleep)
        {
            p.Rest = Clamp(p.Rest + SleepPerHour * hours);
            if (p.Rest >= 100) p.Asleep = false;
        }
        else
        {
            p.Rest = Clamp(p.Rest - TiredPerHour * hours);
            if (p.Rest <= 5) p.Asleep = true;
        }
    }

    public static void Feed(PetState p) { Wake(p); p.Food = Clamp(p.Food + 30); p.Joy = Clamp(p.Joy + 3); }

    public static void Play(PetState p) { Wake(p); p.Joy = Clamp(p.Joy + 25); p.Rest = Clamp(p.Rest - 10); p.Food = Clamp(p.Food - 5); }

    public static void Stroke(PetState p) => p.Joy = Clamp(p.Joy + 10);

    public static void ToggleSleep(PetState p) => p.Asleep = !p.Asleep;

    public static string Mood(PetState p) => p switch
    {
        { Asleep: true } => "Đang ngủ",
        { Food: < 25 } => "Đói bụng",
        { Joy: < 25 } => "Buồn thiu",
        { Rest: < 20 } => "Buồn ngủ",
        { Joy: > 85, Food: > 60 } => "Thích lắm",
        _ => "Vui vẻ",
    };

    public static int AgeDays(PetState p, DateTimeOffset now) => Math.Max(1, (int)(now - p.Adopted).TotalDays + 1);

    private static void Wake(PetState p) => p.Asleep = false;

    private static double Clamp(double v) => Math.Clamp(v, 0, 100);
}
