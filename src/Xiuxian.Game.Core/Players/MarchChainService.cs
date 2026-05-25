using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Players;

public sealed class MarchChainService(
    XiuxianDbContext db,
    IPlayerService players,
    ILifeSkillService lifeSkills) : IMarchChainService
{
    private static readonly string[] Chain = ["历练", "打坐", "挖矿", "采药"];

    public async Task TryContinueChainAfterSettleAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return;
        var flags = PlayerFlagsHelper.Load(p);
        if (!flags.MarchChainActive) return;

        var step = flags.MarchChainStep;
        if (step >= Chain.Length)
        {
            flags.MarchChainActive = false;
            flags.MarchChainStep = 0;
            PlayerFlagsHelper.Save(p, flags);
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var nextType = Chain[step];
        flags.MarchChainStep = step + 1;
        PlayerFlagsHelper.Save(p, flags);
        await db.SaveChangesAsync(cancellationToken);

        switch (nextType)
        {
            case "历练":
                await players.StartAfkAsync(wxId, "历练", p.CurrentMapId, cancellationToken);
                break;
            case "打坐":
                await players.StartAfkAsync(wxId, "打坐", null, cancellationToken);
                break;
            case "挖矿":
                if (p.CurrentMineAreaId > 0)
                    await lifeSkills.StartMineAfkAsync(wxId, cancellationToken);
                else
                    await AdvancePastMissingAsync(p, flags, cancellationToken);
                break;
            case "采药":
                if (p.CurrentHerbAreaId > 0)
                    await lifeSkills.StartHerbAfkAsync(wxId, cancellationToken);
                else
                    await AdvancePastMissingAsync(p, flags, cancellationToken);
                break;
        }
    }

    private async Task AdvancePastMissingAsync(
        Infrastructure.Data.Entities.PlayerEntity p, PlayerFlagsState flags, CancellationToken ct)
    {
        flags.MarchChainStep++;
        PlayerFlagsHelper.Save(p, flags);
        await db.SaveChangesAsync(ct);
        if (flags.MarchChainStep < Chain.Length)
            await TryContinueChainAfterSettleAsync(p.WxId, ct);
        else
        {
            flags.MarchChainActive = false;
            PlayerFlagsHelper.Save(p, flags);
            await db.SaveChangesAsync(ct);
        }
    }
}
