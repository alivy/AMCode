namespace AMApi.Models;

public static class SystemPages
{
    public static readonly IReadOnlyList<PageDefinition> All = new[]
    {
        new PageDefinition("order-analysis",   "订单分析",   "📦"),
        new PageDefinition("inventory-report", "库存报告",   "📊"),
        new PageDefinition("user-behavior",    "用户行为",   "👥"),
        new PageDefinition("revenue-trend",    "营收趋势",   "📈"),
        new PageDefinition("logistics-track",  "物流追踪",   "🚚"),
    };
}

public record PageDefinition(string Key, string Name, string Icon);
