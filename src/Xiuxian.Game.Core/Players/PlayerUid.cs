namespace Xiuxian.Game.Core.Players;

public static class PlayerUid
{
    public const long DisplayOffset = 168000;

    public static long ToDisplay(long id) => id > 0 && id < DisplayOffset ? id + DisplayOffset : id;

    public static long ToInternal(long uid) => uid > DisplayOffset ? uid - DisplayOffset : uid;
}
