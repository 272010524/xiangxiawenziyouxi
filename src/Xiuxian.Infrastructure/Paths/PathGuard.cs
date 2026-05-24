namespace Xiuxian.Infrastructure.Paths;

public static class PathGuard
{
    public static bool TryResolveUnder(string root, string relativeOrAbsolute, out string fullPath, out string? error)
    {
        fullPath = "";
        error = null;
        try
        {
            var rootFull = Path.GetFullPath(root);
            var candidate = Path.IsPathRooted(relativeOrAbsolute)
                ? Path.GetFullPath(relativeOrAbsolute)
                : Path.GetFullPath(Path.Combine(rootFull, relativeOrAbsolute));

            if (!candidate.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            {
                error = "路径越界";
                return false;
            }

            fullPath = candidate;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
