using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Players;

public sealed class PlayerActivityService(XiuxianDbContext db) : IPlayerActivityService
{
    public async Task NoteActivityAsync(string wxId, string chatId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(wxId) || string.IsNullOrWhiteSpace(chatId)) return;
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return;
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.LastChatId == chatId) return;
        flags.LastChatId = chatId;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetLastChatIdAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is null ? null : PlayerFlagsHelper.Load(p).LastChatId;
    }
}
