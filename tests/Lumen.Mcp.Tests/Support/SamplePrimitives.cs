using Lumen.Authorization.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace Lumen.Mcp.Tests.Support;

internal static class SamplePermissions
{
    public const string InventoryView = "Inventory.View";
    public const string InventoryManage = "Inventory.Manage";
    public const string InventoryAudit = "Inventory.Audit";
}

internal static class SampleNames
{
    public const string Ping = "ping";
    public const string ListStock = "list_stock";
    public const string DeleteStock = "delete_stock";
    public const string FailingTool = "failing_tool";
    public const string ConventionTool = "convention_tool";
    public const string InheritedTool = "inherited_tool";
    public const string ClassProtectedTool = "class_protected_tool";
    public const string RestockPrompt = "restock_prompt";
    public const string ConventionPrompt = "convention_prompt";
    public const string StockSummaryResource = "stock_summary";
    public const string ConventionResource = "convention_resource";
    public const string StockSummaryUri = "stock://summary";
    public const string ConventionResourceUri = "stock://convention";
    public const string FailureMessage = "sample tool failure";
    public const string SkuArgument = "sku";
}

[McpServerToolType]
public sealed class InventoryTools
{
    [McpServerTool(Name = SampleNames.Ping)]
    public static string Ping(ToolExecutionLog executions)
    {
        executions.Record(SampleNames.Ping);
        return SampleNames.Ping;
    }

    [McpServerTool(Name = SampleNames.ListStock), RequirePermission(SamplePermissions.InventoryView)]
    public static string ListStock(ToolExecutionLog executions)
    {
        executions.Record(SampleNames.ListStock);
        return SampleNames.ListStock;
    }

    [McpServerTool(Name = SampleNames.DeleteStock), RequirePermission(SamplePermissions.InventoryManage)]
    public static string DeleteStock(ToolExecutionLog executions, string sku)
    {
        executions.Record(SampleNames.DeleteStock);
        return sku;
    }

    [McpServerTool(Name = SampleNames.FailingTool), RequirePermission(SamplePermissions.InventoryView)]
    public static string Fail(ToolExecutionLog executions)
    {
        executions.Record(SampleNames.FailingTool);
        throw new InvalidOperationException(SampleNames.FailureMessage);
    }
}

[McpServerToolType]
public sealed class ConventionTools
{
    [McpServerTool(Name = SampleNames.ConventionTool), RequirePermission]
    public static string Convention(ToolExecutionLog executions)
    {
        executions.Record(SampleNames.ConventionTool);
        return SampleNames.ConventionTool;
    }
}

public abstract class InheritableTools
{
    [McpServerTool(Name = SampleNames.InheritedTool), RequirePermission(SamplePermissions.InventoryManage)]
    public string Inherited(ToolExecutionLog executions)
    {
        executions.Record(SampleNames.InheritedTool);
        return SampleNames.InheritedTool;
    }
}

[McpServerToolType]
public sealed class DerivedTools : InheritableTools;

[McpServerToolType, RequirePermission(SamplePermissions.InventoryAudit)]
public sealed class ClassProtectedTools
{
    [McpServerTool(Name = SampleNames.ClassProtectedTool)]
    public static string Protected(ToolExecutionLog executions)
    {
        executions.Record(SampleNames.ClassProtectedTool);
        return SampleNames.ClassProtectedTool;
    }
}

[McpServerPromptType]
public sealed class SamplePrompts
{
    [McpServerPrompt(Name = SampleNames.RestockPrompt), RequirePermission(SamplePermissions.InventoryManage)]
    public static string Restock() => SampleNames.RestockPrompt;

    [McpServerPrompt(Name = SampleNames.ConventionPrompt), RequirePermission]
    public static string Convention() => SampleNames.ConventionPrompt;
}

[McpServerResourceType]
public sealed class SampleResources
{
    [McpServerResource(UriTemplate = SampleNames.StockSummaryUri, Name = SampleNames.StockSummaryResource)]
    [RequirePermission(SamplePermissions.InventoryView)]
    public static string Summary() => SampleNames.StockSummaryResource;

    [McpServerResource(UriTemplate = SampleNames.ConventionResourceUri, Name = SampleNames.ConventionResource)]
    [RequirePermission]
    public static string Convention() => SampleNames.ConventionResource;
}

[McpServerToolType]
public sealed class AnonymousTools
{
    public const string Name = "anonymous_tool";

    [McpServerTool(Name = Name), AllowAnonymous]
    public static string Anonymous() => Name;
}

internal static class SampleScopes
{
    public const string InventoryWrite = "inventory:write";
    public const string InventoryRead = "inventory:read";
    public const string InventoryAdmin = "inventory:admin";
}

[McpServerToolType]
public sealed class ScopedTools
{
    public const string ScopedDelete = "scoped_delete";
    public const string ScopeOnly = "scope_only";
    public const string TwoScopes = "two_scopes";

    [McpServerTool(Name = ScopedDelete)]
    [RequirePermission(SamplePermissions.InventoryManage), RequireScope(SampleScopes.InventoryWrite)]
    public static string Delete(ToolExecutionLog executions)
    {
        executions.Record(ScopedDelete);
        return ScopedDelete;
    }

    [McpServerTool(Name = ScopeOnly), RequireScope(SampleScopes.InventoryRead)]
    public static string Read() => ScopeOnly;

    [McpServerTool(Name = TwoScopes)]
    [RequireScope(SampleScopes.InventoryRead), RequireScope(SampleScopes.InventoryAdmin)]
    public static string Admin() => TwoScopes;
}

[McpServerToolType]
public sealed class UnmarkedTools
{
    public const string Name = "unmarked_tool";

    [McpServerTool(Name = Name)]
    public static string Unmarked() => Name;
}

[McpServerPromptType]
public sealed class UnmarkedPrompts
{
    public const string Name = "unmarked_prompt";

    [McpServerPrompt(Name = Name)]
    public static string Unmarked() => Name;
}

[McpServerResourceType]
public sealed class UnmarkedResources
{
    public const string Name = "unmarked_resource";
    public const string Uri = "stock://unmarked";

    [McpServerResource(UriTemplate = Uri, Name = Name)]
    public static string Unmarked() => Name;
}
