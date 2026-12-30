namespace VeluriyamMagicNumber.Tests;

internal static class TestSources
{
    public static string Program(string body, bool importTerrariaId = true)
    {
        var usings = importTerrariaId ? "using Terraria.ID;" : string.Empty;

        return $$"""
            using System;
            using VeluriyamMagicNumber;
            {{usings}}

            namespace Terraria.ID
            {
                public static class ItemID
                {
                    public const int DirtBlock = 9;
                    public const short StoneBlock = 1;
                }

                public static class TileID
                {
                    public const ushort Dirt = 0;
                    public const int Stone = 1;
                }

                public static class DuplicateID
                {
                    public const int First = 77;
                    public const int Second = 77;
                }

                public static class NegativeID
                {
                    public const short None = -1;
                }

                public static class NonPublicID
                {
                    private const int Secret = 123;
                    internal const int Internal = 124;
                    public const int Public = 125;
                }
            }

            namespace TestCode
            {
                public sealed class Recipe
                {
                    public Recipe AddIngredient(
                        [MagicNumber(typeof(Terraria.ID.ItemID))] int itemID,
                        int stack = 1) => this;

                    public Recipe AddTile(
                        [MagicNumber(typeof(Terraria.ID.TileID))] int tileID,
                        int stack = 1) => this;

                    public Recipe AddPair(
                        [MagicNumber(typeof(Terraria.ID.ItemID))] int itemID,
                        [MagicNumber(typeof(Terraria.ID.TileID))] int tileID,
                        int stack = 1) => this;

                    public Recipe AddDuplicate(
                        [MagicNumber(typeof(Terraria.ID.DuplicateID))] int id) => this;

                    public Recipe AddNegative(
                        [MagicNumber(typeof(Terraria.ID.NegativeID))] int id) => this;

                    public Recipe AddUnmarked(int itemID, int stack = 1) => this;

                    public Recipe AddNonPublic(
                        [MagicNumber(typeof(Terraria.ID.NonPublicID))] int id) => this;

                    public Recipe AddParams(
                        [MagicNumber(typeof(Terraria.ID.ItemID))] params int[] ids) => this;
                }

                public static class Entry
                {
                    public static void Run()
                    {
            {{body}}
                    }
                }
            }
            """;
    }
}
