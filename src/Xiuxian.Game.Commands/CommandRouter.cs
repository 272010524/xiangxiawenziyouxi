using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands;

public sealed class CommandRouter(IEnumerable<ICommandHandler> handlers) : ICommandRouter
{
    private readonly Dictionary<string, ICommandHandler> _map = BuildMap(handlers);

    public async Task<CommandResult> DispatchAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var key = context.CommandName.Trim();
        if (string.IsNullOrEmpty(key))
            return CommandResult.NotHandled();

        if (!_map.TryGetValue(key, out var handler) &&
            MenuCommandAliases.Map.TryGetValue(key, out var fullName))
            _map.TryGetValue(fullName, out handler);

        if (handler is null)
            return CommandResult.NotHandled();

        return await handler.HandleAsync(context, cancellationToken);
    }

    private static Dictionary<string, ICommandHandler> BuildMap(IEnumerable<ICommandHandler> handlers)
    {
        var dict = new Dictionary<string, ICommandHandler>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in handlers)
        {
            dict[h.Name] = h;
            foreach (var alias in h.Aliases)
                dict[alias] = h;
        }
        return dict;
    }
}
