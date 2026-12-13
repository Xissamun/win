using WinHello.Core.Abstractions;
using WinHello.Core.Models;

namespace WinHello.Core.Tweaks;

/// <summary>
/// Default tweak engine. Apply writes the desired values and stores the original
/// state; revert restores that state (or removes values that did not exist).
/// </summary>
public sealed class TweakService : ITweakService
{
    internal const string JournalKey = "tweaks-journal";

    private readonly IRegistryService _registry;
    private readonly IStateStore _state;

    public TweakService(IRegistryService registry, IStateStore state)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _state = state ?? throw new ArgumentNullException(nameof(state));
    }

    public IReadOnlyList<TweakPlanItem> Plan(TweaksDocument document, DeviceProfile profile)
    {
        ArgumentNullException.ThrowIfNull(document);

        var items = new List<TweakPlanItem>();

        foreach (var tweak in document.ForProfile(profile))
        {
            try
            {
                var address = ToAddress(tweak);
                var desired = TweakValueConverter.FromJson(tweak.Type, tweak.Data);
                var current = _registry.ReadValue(address);
                items.Add(new TweakPlanItem(
                    tweak,
                    desired,
                    current,
                    !RegistryValueComparer.AreEqual(desired, current)));
            }
            catch (Exception ex)
            {
                items.Add(new TweakPlanItem(tweak, null, null, false, ex.Message));
            }
        }

        return items;
    }

    public async Task<TweakApplyResult> ApplyAsync(
        TweaksDocument document,
        DeviceProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        var journal = await LoadJournalAsync(cancellationToken).ConfigureAwait(false) ?? new TweakJournal();
        var errors = new List<TweakOperationError>();
        var applied = 0;
        var alreadyApplied = 0;

        foreach (var tweak in document.ForProfile(profile))
        {
            RegistryValueAddress address;
            RegistryValueData desired;

            try
            {
                address = ToAddress(tweak);
                desired = TweakValueConverter.FromJson(tweak.Type, tweak.Data);
            }
            catch (Exception ex)
            {
                errors.Add(new TweakOperationError(tweak.Id, ex.Message));
                continue;
            }

            RegistryValueData? current;
            try
            {
                current = _registry.ReadValue(address);
            }
            catch (Exception ex)
            {
                errors.Add(new TweakOperationError(tweak.Id, ex.Message));
                continue;
            }

            if (RegistryValueComparer.AreEqual(desired, current))
            {
                alreadyApplied++;
                continue;
            }

            try
            {
                _registry.WriteValue(address, desired);
            }
            catch (Exception ex)
            {
                errors.Add(new TweakOperationError(tweak.Id, ex.Message));
                continue;
            }

            applied++;
            RecordOriginalState(journal, tweak, current, desired);
        }

        if (journal.Entries.Count > 0)
        {
            await _state.WriteAsync(JournalKey, journal, cancellationToken).ConfigureAwait(false);
        }

        return new TweakApplyResult(applied, alreadyApplied, errors.Count, errors);
    }

    public async Task<TweakRevertResult> RevertAsync(CancellationToken cancellationToken = default)
    {
        var journal = await LoadJournalAsync(cancellationToken).ConfigureAwait(false);
        if (journal is null || journal.Entries.Count == 0)
        {
            return new TweakRevertResult(0, 0, Array.Empty<TweakOperationError>());
        }

        var errors = new List<TweakOperationError>();
        var failedEntries = new List<TweakJournalEntry>();
        var reverted = 0;

        foreach (var entry in journal.Entries.AsEnumerable().Reverse())
        {
            try
            {
                var address = ToAddress(entry);

                if (entry.ExistedBefore && entry.PreviousValue is not null)
                {
                    _registry.WriteValue(address, TweakValueConverter.FromSnapshot(entry.PreviousValue));
                }
                else
                {
                    _registry.DeleteValue(address);
                }

                reverted++;
            }
            catch (Exception ex)
            {
                errors.Add(new TweakOperationError(entry.TweakId, ex.Message));
                failedEntries.Add(entry);
            }
        }

        if (failedEntries.Count == 0)
        {
            await _state.DeleteAsync(JournalKey, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            journal.Entries.Clear();
            journal.Entries.AddRange(Enumerable.Reverse(failedEntries));
            await _state.WriteAsync(JournalKey, journal, cancellationToken).ConfigureAwait(false);
        }

        return new TweakRevertResult(reverted, errors.Count, errors);
    }

    public Task<TweakJournal?> GetJournalAsync(CancellationToken cancellationToken = default) =>
        LoadJournalAsync(cancellationToken);

    private Task<TweakJournal?> LoadJournalAsync(CancellationToken cancellationToken) =>
        _state.ReadAsync<TweakJournal>(JournalKey, cancellationToken);

    private static void RecordOriginalState(
        TweakJournal journal,
        TweakDefinition tweak,
        RegistryValueData? current,
        RegistryValueData desired)
    {
        var alreadyRecorded = journal.Entries.Any(
            entry => string.Equals(entry.TweakId, tweak.Id, StringComparison.Ordinal));

        if (alreadyRecorded)
        {
            return;
        }

        journal.Entries.Add(new TweakJournalEntry
        {
            TweakId = tweak.Id,
            RegistryPath = tweak.Registry,
            ValueName = tweak.Value,
            ExistedBefore = current is not null,
            PreviousValue = current is null ? null : TweakValueConverter.ToSnapshot(current),
            AppliedValue = TweakValueConverter.ToSnapshot(desired),
            AppliedAt = DateTimeOffset.Now,
        });
    }

    private static RegistryValueAddress ToAddress(TweakDefinition tweak)
    {
        var key = RegistryPathParser.Parse(tweak.Registry);
        return new RegistryValueAddress(key.Root, key.View, key.Path, tweak.Value);
    }

    private static RegistryValueAddress ToAddress(TweakJournalEntry entry)
    {
        var key = RegistryPathParser.Parse(entry.RegistryPath);
        return new RegistryValueAddress(key.Root, key.View, key.Path, entry.ValueName);
    }
}
