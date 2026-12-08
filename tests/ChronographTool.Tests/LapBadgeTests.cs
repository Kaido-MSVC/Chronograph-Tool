using ChronographTool.Models;
using ChronographTool.ViewModels;

namespace ChronographTool.Tests;

/// <summary>最快／最慢 badge 至少 3 圈才顯示；判斷依據仍是 StopwatchEngine.FindExtremes。</summary>
public class LapBadgeTests
{
    private static List<LapRecord> Laps(params int[] splitsMs)
    {
        var laps = new List<LapRecord>();
        var cumulative = TimeSpan.Zero;
        for (int i = 0; i < splitsMs.Length; i++)
        {
            var split = TimeSpan.FromMilliseconds(splitsMs[i]);
            cumulative += split;
            laps.Add(new LapRecord(i + 1, split, cumulative));
        }
        return laps;
    }

    [Fact]
    public void TwoLaps_ShowNoBadge()
    {
        var laps = Laps(1500, 900);
        var items = laps.Select(l => new LapItemViewModel(l)).ToList();

        LapItemViewModel.MarkExtremes(items, laps);

        Assert.DoesNotContain(items, i => i.IsFastest || i.IsSlowest);
    }

    [Fact]
    public void ThreeLaps_MarkFastestAndSlowest()
    {
        var laps = Laps(1500, 900, 2100);
        var items = laps.Select(l => new LapItemViewModel(l)).ToList();

        LapItemViewModel.MarkExtremes(items, laps);

        Assert.Equal([2], items.Where(i => i.IsFastest).Select(i => i.Number));
        Assert.Equal([3], items.Where(i => i.IsSlowest).Select(i => i.Number));
    }
}
