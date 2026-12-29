global using Microsoft.Xna.Framework;
global using Microsoft.Xna.Framework.Graphics;
global using Microsoft.Xna.Framework.Input;

try
{
    using var game = new Game1();
    game.Run();
}
catch (Exception ex)
{
    Console.WriteLine("=== CRASH ===");
    Console.WriteLine(ex);
    Console.WriteLine("\nPress any key to exit...");
    Console.ReadKey();
}
