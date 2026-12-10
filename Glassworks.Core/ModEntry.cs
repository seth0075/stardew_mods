using StardewModdingAPI;

namespace Glassworks.Core;

public sealed class ModEntry : Mod
{
    public override void Entry(IModHelper helper)
    {
        var content = new GlassworksContent(helper);
        helper.Events.Content.AssetRequested += content.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += (_, _) =>
            BrowserCompatibility.Apply(this.ModManifest.UniqueID, helper.ModRegistry, this.Monitor);
    }
}
