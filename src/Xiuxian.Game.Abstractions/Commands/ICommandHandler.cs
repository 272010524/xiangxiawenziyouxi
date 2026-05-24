namespace Xiuxian.Game.Abstractions.Commands;

public interface ICommandHandler
{
    /// <summary>主关键字，如「注册」「历练」。</summary>
    string Name { get; }

    /// <summary>别名，如「菜单」「帮助」。</summary>
    IEnumerable<string> Aliases => Array.Empty<string>();

    Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken);
}
