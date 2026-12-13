using WinHello.Core.Models;

namespace WinHello.Core.Tweaks;

/// <summary>Plans, applies and reverts tweaks, keeping a journal of original values.</summary>
public interface ITweakService
{
    IReadOnlyList<TweakPlanItem> Plan(TweaksDocument document, DeviceProfile profile);

    Task<TweakApplyResult> ApplyAsync(
        TweaksDocument document,
        DeviceProfile profile,
        CancellationToken cancellationToken = default);

    Task<TweakRevertResult> RevertAsync(CancellationToken cancellationToken = default);

    Task<TweakJournal?> GetJournalAsync(CancellationToken cancellationToken = default);
}
