using Xiuxian.Game.Abstractions.Babies;
using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ImmortalBabyHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await baby.ShowAsync(context.Message.SenderWxId, ct));
}

public sealed class ImmortalBabyBirthHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "孕育仙宝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var name = context.Args.ElementAtOrDefault(0);
        var gender = context.Args.ElementAtOrDefault(1);
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(gender))
            return CommandResult.Reply("用法：【孕育仙宝#名字#性别】");
        var (_, reply) = await baby.BirthAsync(context.Message.SenderWxId, name, gender, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyRenameHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝改名";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var name = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(name)) return CommandResult.Reply("用法：【仙宝改名#名字】");
        var (_, reply) = await baby.RenameAsync(context.Message.SenderWxId, name, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyTrainHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "培育仙宝";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var count))
            return CommandResult.Reply("用法：【培育仙宝#灵晶数目】");
        var (_, reply) = await baby.TrainAsync(context.Message.SenderWxId, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyFamilyJoyHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "天伦之乐";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var count))
            return CommandResult.Reply("用法：【天伦之乐#绑定天晶数目】");
        var (_, reply) = await baby.FamilyJoyAsync(context.Message.SenderWxId, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyAttributesHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝属性";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await baby.ShowAttributesAsync(context.Message.SenderWxId, ct));
}

public sealed class ImmortalBabyEquipmentHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply(await baby.ShowEquipmentAsync(context.Message.SenderWxId, ct));
        var (_, reply) = await baby.EquipAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyUnequipHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "取下仙宝装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var slot = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(slot)) return CommandResult.Reply("用法：【取下仙宝装备#位置】");
        var (_, reply) = await baby.UnequipAsync(context.Message.SenderWxId, slot, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyPotentialHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝潜能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await baby.ShowPotentialAsync(context.Message.SenderWxId, ct));
}

public sealed class ImmortalBabyResetPotentialHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝潜能洗点";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await baby.ResetPotentialAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AllocateImmortalBabyConstitutionHandler(IImmortalBabyService baby) : AllocateImmortalBabyPotentialHandlerBase(baby)
{
    public override string Name => "分配仙宝体质";
    public override IEnumerable<string> Aliases => ["仙宝分配体质"];
    protected override string Stat => "体质";
}

public sealed class AllocateImmortalBabyStrengthHandler(IImmortalBabyService baby) : AllocateImmortalBabyPotentialHandlerBase(baby)
{
    public override string Name => "分配仙宝力量";
    public override IEnumerable<string> Aliases => ["仙宝分配力量"];
    protected override string Stat => "力量";
}

public sealed class AllocateImmortalBabyEnduranceHandler(IImmortalBabyService baby) : AllocateImmortalBabyPotentialHandlerBase(baby)
{
    public override string Name => "分配仙宝耐力";
    public override IEnumerable<string> Aliases => ["仙宝分配耐力"];
    protected override string Stat => "耐力";
}

public sealed class AllocateImmortalBabyAgilityHandler(IImmortalBabyService baby) : AllocateImmortalBabyPotentialHandlerBase(baby)
{
    public override string Name => "分配仙宝敏捷";
    public override IEnumerable<string> Aliases => ["仙宝分配敏捷"];
    protected override string Stat => "敏捷";
}

public abstract class AllocateImmortalBabyPotentialHandlerBase(IImmortalBabyService baby) : ICommandHandler
{
    public abstract string Name { get; }
    public virtual IEnumerable<string> Aliases => [];
    protected abstract string Stat { get; }

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var points))
            return CommandResult.Reply($"用法：【{Name}#数值】");
        var (_, reply) = await baby.AllocatePotentialAsync(context.Message.SenderWxId, Stat, points, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImmortalBabyJoinPartyHandler(IImmortalBabyService baby) : ICommandHandler
{
    public string Name => "仙宝组队";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await baby.JoinPartyAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
