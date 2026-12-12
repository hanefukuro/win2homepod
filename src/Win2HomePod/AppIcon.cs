namespace Win2HomePod;

internal static class AppIcon
{
    // Embed the same multi-resolution icon in the executable, window and tray.
    public static Icon Load(int size)
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("Win2HomePod.AppIcon")
            ?? throw new InvalidOperationException("Application icon resource is missing.");
        using var source = new Icon(stream, new Size(size, size));
        return (Icon)source.Clone();
    }
}
