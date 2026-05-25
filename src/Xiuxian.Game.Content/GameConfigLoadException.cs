namespace Xiuxian.Game.Content;

/// <summary>必需玩法 JSON 缺失或损坏时抛出，启动阶段 Fail-Fast。</summary>
public sealed class GameConfigLoadException : Exception
{
    public string FileName { get; }

    public GameConfigLoadException(string fileName, string message)
        : base(message)
    {
        FileName = fileName;
    }

    public GameConfigLoadException(string fileName, string message, Exception inner)
        : base(message, inner)
    {
        FileName = fileName;
    }
}
