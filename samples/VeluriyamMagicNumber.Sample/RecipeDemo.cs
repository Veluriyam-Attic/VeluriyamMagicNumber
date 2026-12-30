using Terraria.ID;
using VeluriyamMagicNumber;

namespace VeluriyamMagicNumber.Sample;

public sealed class RecipeDemo
{
    public List<string> Steps { get; } = [];

    public RecipeDemo AddIngredient(
        [MagicNumber(typeof(ItemID))] int itemID,
        int stack = 1)
    {
        Steps.Add($"Ingredient: {itemID} x{stack}");
        return this;
    }

    public RecipeDemo AddTile(
        [MagicNumber(typeof(TileID))] int tileID)
    {
        Steps.Add($"Tile: {tileID}");
        return this;
    }
}
