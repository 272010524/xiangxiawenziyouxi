namespace Xiuxian.Game.Abstractions.Admin;

public sealed record PagedMembersQuery(
    int Page = 1,
    int PageSize = 20,
    string? Search = null,
    string? SortBy = null,
    bool SortDesc = true);

public sealed record PagedMembersResult(
    IReadOnlyList<PlayerMemberDto> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record AdminOverviewDto(
    int RegisteredPlayerCount,
    int BoundGroupCount,
    string BoundGroupSummary,
    string DatabasePath,
    string BotSettingsPath,
    string HookStatus,
    string HookStatusLabel,
    long TotalCallbacks,
    string? LastCallbackAt,
    string? TcpEndpoint,
    bool TcpListening,
    string Version,
    string ProcessStartedAt,
    string? LastInboundAt,
    string? LastReplyAt,
    string? LastFailureAt,
    int ConsecutiveFailures,
    string HookPipelineStatus,
    string ConfigStatus,
    int CommandRegistryCount,
    string DoctorLastCheck);

public sealed record BotSettingsDto(
    string SettingsFilePath,
    IReadOnlyList<BoundGroupDto> BoundGroups,
    IReadOnlyList<RecentGroupDto> RecentGroups,
    string BoundGroupSummary);

public sealed record BoundGroupDto(string Id, string Name);

public sealed record RecentGroupDto(string Id, string Name);

public sealed record ItemDefinitionDto(string Key, string Name);

public sealed record ApiResultDto(bool Ok, string Message);

public sealed record ConfigFileDto(
    string FileName,
    string DisplayName,
    bool SupportsVisualEditor);
