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
    public IReadOnlyList<DemoItem> Items { get; } =
    [
        new(1, 1, "Ren Okafor", "Billing rewrite", "Replace the invoicing service and migrate open balances.", "active"),
        new(2, 1, "Ren Okafor", "Search relevance", "Tune ranking so recent documents score higher.", "active"),
        new(3, 1, "Ren Okafor", "Audit log retention", "Keep two years of audit entries in cold storage.", "done"),
        new(4, 2, "Kai Lindgren", "Edge cache", "Cache public reads at the edge and measure the hit rate.", "active"),
        new(5, 2, "Kai Lindgren", "Onboarding flow", "Cut the sign-up steps from nine to four.", "paused"),
        new(6, 3, "Wren Castellan", "Mobile offline mode", "Queue writes locally and reconcile on reconnect.", "active"),
        new(7, 3, "Wren Castellan", "Design tokens", "One source of truth for colour, spacing and type.", "done"),
        new(8, 4, "Ira Halvorsen", "Incident runbooks", "Write runbooks for the five most frequent alerts.", "paused"),
        new(9, 5, "Noor Abadi", "Data export", "Let an account export everything it owns as JSON.", "active"),
    ];

    /// <summary>The item with this id, or null. Callers decide whether absence is an error.</summary>
    public DemoItem? Find(int id) => Items.FirstOrDefault(item => item.Id == id);
}
