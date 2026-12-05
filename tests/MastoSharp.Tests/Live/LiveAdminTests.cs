using Oire.MastoSharp.Admin;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Tests.Live;

/// <summary>
/// The live suite's admin tests, as <c>alice</c>, an admin on the Docker servers. They run only
/// with <c>MASTOSHARP_LIVE_ADMIN=1</c>.
/// </summary>
[Collection(LiveCollection.Name)]
[Trait("Category", LiveServer.Category)]
public class LiveAdminTests {
    [SkippableFact]
    public async Task TheAccounts_AreListed_AndBobIsAmongThem() {
        LiveServer.RequireAdmin();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.AdminAccounts);
        var bobId = (await (await LiveServer.GetBobAsync()).Accounts.VerifyCredentialsAsync()).Id;

        var accounts = await alice.Admin.Accounts.GetAsync(
            new AdminAccountParameters { Origin = AdminAccountOrigin.Local }, new Paging(Limit: 100));

        accounts.Items.Should().Contain(account => account.Id == bobId && account.Username == "bob");
    }

    [SkippableFact]
    public async Task ADomainBlock_IsCreated_AndDeleted() {
        LiveServer.RequireAdmin();
        LiveServer.RequireWrite();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.AdminDomainBlocks);

        var block = await alice.Admin.DomainBlocks.CreateAsync("blocked.live-test.example");

        try {
            block.Domain.Should().Be("blocked.live-test.example");
            (await alice.Admin.DomainBlocks.GetByIdAsync(block.Id)).Domain.Should().Be("blocked.live-test.example");
        } finally {
            await alice.Admin.DomainBlocks.DeleteAsync(block.Id);
        }
    }

    [SkippableFact]
    public async Task Dimensions_OverTheLastWeek_AreRead() {
        LiveServer.RequireAdmin();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.AdminMetrics);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var dimensions = await alice.Admin.Metrics.GetDimensionsAsync(
            [AdminDimensionKey.Languages, AdminDimensionKey.SoftwareVersions], today.AddDays(-7), today);

        dimensions.Select(dimension => dimension.Key)
            .Should().Contain([AdminDimensionKey.Languages, AdminDimensionKey.SoftwareVersions]);
    }

    [SkippableFact]
    public async Task ServerChecks_AreRead() {
        LiveServer.RequireAdmin();
        var alice = await LiveServer.GetAliceAsync();
        await LiveServer.RequireFeatureAsync(alice, ServerFeature.AdminServerChecks);

        var checks = await alice.Admin.ServerChecks.GetAsync();

        checks.Should().OnlyContain(check => check.Title.Length > 0);
    }
}
