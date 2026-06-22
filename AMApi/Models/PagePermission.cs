namespace AMApi.Models;

public class PagePermission
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string PageKey { get; set; } = string.Empty;
    public User User { get; set; } = null!;
}
