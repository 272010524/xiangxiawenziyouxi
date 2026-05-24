namespace Xiuxian.Game.Abstractions.Mentorship;

public interface IMentorshipService
{
    Task<string> ShowMentorshipAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RequestApprenticeAsync(string wxId, long masterPlayerId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AcceptApprenticeAsync(string wxId, long apprenticePlayerId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GraduateAsync(string wxId, CancellationToken cancellationToken = default);
}
