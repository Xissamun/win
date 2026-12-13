namespace WinHello.Core.Security;

/// <summary>Plans, applies, verifies and reverts the security configuration.</summary>
public interface ISecurityService
{
    Task<SecurityPlan> PlanAsync(
        SecuritySettings settings,
        CancellationToken cancellationToken = default);

    Task<SecurityApplyResult> ApplyAsync(
        SecuritySettings settings,
        CancellationToken cancellationToken = default);

    Task<SecurityVerification> VerifyAsync(
        SecuritySettings settings,
        CancellationToken cancellationToken = default);

    Task<SecurityRevertResult> RevertAsync(CancellationToken cancellationToken = default);

    Task<SecuritySnapshot?> GetSnapshotAsync(CancellationToken cancellationToken = default);
}
