namespace Xiuxian.Game.Core.Battlefield;

internal static class BattlefieldMatchChatBinding
{
    public static void BindAux(BattlefieldAuxState aux, string? chatId)
    {
        if (!string.IsNullOrWhiteSpace(chatId))
            aux.BattlefieldChatId = chatId;
    }

    public static string? ResolveChatId(BattlefieldAuxState aux, string? incomingChatId) =>
        !string.IsNullOrWhiteSpace(incomingChatId) ? incomingChatId : aux.BattlefieldChatId;
}
