namespace Oire.MastoSharp.Tests;

public class PaginationTests {
    // A list of IDs 1 to 10 (10 the newest), served newest first in pages of three, as Mastodon
    // serves min_id pages: the three items just above min_id, newest first, with a prev link to
    // the newest of them.
    private static Page<int> ServeNewer(Paging paging) {
        var minId = int.Parse(paging.MinId!, System.Globalization.CultureInfo.InvariantCulture);
        var items = Enumerable.Range(minId + 1, 3).Where(id => id <= 10).Reverse().ToList();

        return items.Count == 0
            ? new Page<int>([], null, null)
            : new Page<int>(items, Paging.Older(items[^1].ToString(System.Globalization.CultureInfo.InvariantCulture)),
                Paging.Newer(items[0].ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public async Task FetchNewer_WalksThreePages_OldestFirst() {
        var requested = new List<Paging>();

        var result = await Pagination.FetchNewerAsync<int>(
            (paging, _) => {
                requested.Add(paging);
                return Task.FromResult(ServeNewer(paging));
            },
            "2", maxItems: 100, CancellationToken.None);

        result.Items.Should().Equal(3, 4, 5, 6, 7, 8, 9, 10);
        result.Complete.Should().BeTrue();
        requested.Select(paging => paging.MinId).Should().Equal("2", "5", "8", "10");
    }

    [Fact]
    public async Task FetchNewer_WithAnEmptyFirstPage_IsCompleteAndEmpty() {
        var result = await Pagination.FetchNewerAsync<int>(
            (paging, _) => Task.FromResult(ServeNewer(paging)), "10", maxItems: 100, CancellationToken.None);

        result.Items.Should().BeEmpty();
        result.Complete.Should().BeTrue();
    }

    [Fact]
    public async Task FetchNewer_StopsAtMaxItems_KeepingTheOldest() {
        var result = await Pagination.FetchNewerAsync<int>(
            (paging, _) => Task.FromResult(ServeNewer(paging)), "0", maxItems: 4, CancellationToken.None);

        result.Items.Should().Equal(1, 2, 3, 4);
        result.Complete.Should().BeFalse();
    }

    [Fact]
    public async Task FetchNewer_StopsWhenAPageHasNoNewerPage() {
        var result = await Pagination.FetchNewerAsync<int>(
            (_, _) => Task.FromResult(new Page<int>([5, 4], null, null)), "3", maxItems: 100, CancellationToken.None);

        result.Items.Should().Equal(4, 5);
        result.Complete.Should().BeTrue();
    }

    [Fact]
    public async Task FetchNewer_StopsWhenAPageLinksToItself() {
        var calls = 0;

        var result = await Pagination.FetchNewerAsync<int>(
            (_, _) => {
                calls++;
                return Task.FromResult(new Page<int>([4], null, Paging.Newer("3")));
            },
            "3", maxItems: 100, CancellationToken.None);

        calls.Should().Be(1);
        result.Items.Should().Equal(4);
    }

    [Fact]
    public async Task FetchNewer_PassesTheCancellationToken() {
        using var cancellation = new CancellationTokenSource();
        CancellationToken seen = default;

        await Pagination.FetchNewerAsync<int>(
            (_, token) => {
                seen = token;
                return Task.FromResult(new Page<int>([], null, null));
            },
            "1", maxItems: 1, cancellation.Token);

        seen.Should().Be(cancellation.Token);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task FetchNewer_RefusesAMaximumBelowOne(int maxItems) {
        var act = () => Pagination.FetchNewerAsync<int>(
            (_, _) => Task.FromResult(new Page<int>([], null, null)), "1", maxItems, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task Enumerate_WalksTheNextPages_UntilThereIsNone() {
        var pages = new Dictionary<string, Page<int>>(StringComparer.Ordinal) {
            ["latest"] = new([9, 8, 7], Paging.Older("7"), Paging.Newer("9")),
            ["7"] = new([6, 5, 4], Paging.Older("4"), Paging.Newer("6")),
            ["4"] = new([3], null, Paging.Newer("3")),
        };

        var items = new List<int>();
        await foreach (var item in Pagination.EnumerateAsync<int>(
            (paging, _) => Task.FromResult(pages[paging.MaxId ?? "latest"]),
            cancellationToken: CancellationToken.None)) {
            items.Add(item);
        }

        items.Should().Equal(9, 8, 7, 6, 5, 4, 3);
    }

    [Fact]
    public async Task Enumerate_StopsWhenAPageLinksToItself() {
        var calls = 0;

        var items = new List<int>();
        await foreach (var item in Pagination.EnumerateAsync<int>(
            (_, _) => {
                calls++;
                return Task.FromResult(new Page<int>([4], Paging.Older("5"), null));
            },
            Paging.Older("5"), CancellationToken.None)) {
            items.Add(item);
        }

        calls.Should().Be(1);
        items.Should().Equal(4);
    }

    [Fact]
    public async Task Enumerate_StopsAtAnEmptyPage_AndStartsWhereItIsTold() {
        var requested = new List<Paging>();

        var items = new List<int>();
        await foreach (var item in Pagination.EnumerateAsync<int>(
            (paging, _) => {
                requested.Add(paging);
                return Task.FromResult(paging.MaxId == "5"
                    ? new Page<int>([4, 3], Paging.Older("3"), null)
                    : new Page<int>([], Paging.Older("1"), null));
            },
            Paging.Older("5"), CancellationToken.None)) {
            items.Add(item);
        }

        items.Should().Equal(4, 3);
        requested.Select(paging => paging.MaxId).Should().Equal("5", "3");
    }
}
