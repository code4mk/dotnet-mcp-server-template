namespace DotnetMcpTemplate.Services.Demo;

/// <summary>One item in the demo workspace. The in-memory counterpart of <c>SamplePost</c>.</summary>
public sealed record DemoItem(int Id, int OwnerUserId, string OwnerName, string Title, string Summary, string Status);

/// <summary>
/// The demo workspace: a fixed, in-memory dataset with no external dependency.
///
/// Two of the five tools read this and two call the sample HTTP API, and the contrast is deliberate.
/// `list_posts` and `list_users` show a tool that depends on a network call — timeouts, retries, a base
/// URL to configure. `show_dashboard` and `search` show one that does not, which is what most tools in a
/// real server look like once the data is already local. Keeping both means neither shape has to be
/// imagined from the other.
///
/// Registered as a singleton: it never changes, so there is nothing to scope per request. Services that
/// read it need no fake in their tests — see DashboardServiceTests and SearchServiceTests.
///
/// Every name below is invented.
/// </summary>
public sealed class DemoData
{
    /// <summary>
    /// Deliberately not pre-sorted. Grouping walks this list in order, so if the per-owner counts happened to
    /// come out descending on their own, DashboardService's ordering would be untestable: the test would pass
    /// with the sort deleted. Owner 5 has the most items and appears late, and owners 2 and 3 are tied with
    /// owner 3 appearing first, so both the sort and its tie-break have to be doing real work.
    ///
    /// Four places are pinned to these contents and will fail if you edit them, by design:
    /// DashboardServiceTests.Orders_owners_by_count_then_by_id and .Orders_statuses_by_count_then_by_name,
    /// ToolTests.A_tool_backed_by_demo_data_needs_no_external_call, and mcp-app/src/data.ts, which mirrors
    /// this list item for item so the UI's dev fixtures match what the server returns. Update all four.
    /// </summary>
    public IReadOnlyList<DemoItem> Items { get; } =
    [
        new(1, 1, "Ren Okafor", "Billing rewrite", "Replace the invoicing service and migrate open balances.", "done"),
        new(2, 1, "Ren Okafor", "Search relevance", "Tune ranking so recent documents score higher.", "paused"),
        new(3, 1, "Ren Okafor", "Audit log retention", "Keep two years of audit entries in cold storage.", "done"),
        new(4, 3, "Wren Castellan", "Edge cache", "Cache public reads at the edge and measure the hit rate.", "active"),
        new(5, 3, "Wren Castellan", "Design tokens", "One source of truth for colour, spacing and type.", "done"),
        new(6, 2, "Kai Lindgren", "Onboarding flow", "Cut the sign-up steps from nine to four.", "done"),
        new(7, 2, "Kai Lindgren", "Incident runbooks", "Write runbooks for the five most frequent alerts.", "paused"),
        new(8, 5, "Noor Abadi", "Data export", "Let an account export everything it owns as JSON.", "done"),
        new(9, 5, "Noor Abadi", "Mobile offline mode", "Queue writes locally and reconcile on reconnect.", "active"),
        new(10, 5, "Noor Abadi", "Partner single sign-on", "SAML for the three largest partners.", "done"),
        new(11, 5, "Noor Abadi", "Usage metering", "Count billable events per account, hourly.", "active"),
        new(12, 4, "Ira Halvorsen", "Cold storage archive", "Move anything older than two years off hot disks.", "paused"),
    ];

    /// <summary>The item with this id, or null. Callers decide whether absence is an error.</summary>
    public DemoItem? Find(int id) => Items.FirstOrDefault(item => item.Id == id);
}
