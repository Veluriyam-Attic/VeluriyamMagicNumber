using VeluriyamMagicNumber.Sample;
using Terraria.ID;

var recipe = new RecipeDemo();

recipe.AddIngredient(9, 5);   // 光标放在 9 上按 Ctrl + .：使用 ItemID.Wood
recipe.AddTile(0);            // 光标放在 0 上按 Ctrl + .：使用 TileID.Dirt
recipe.AddIngredient(2);      // 光标放在 2 上按 Ctrl + .：使用 ItemID.DirtBlock

foreach (var step in recipe.Steps)
{
    Console.WriteLine(step);
}
