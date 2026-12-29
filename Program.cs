global using Microsoft.Xna.Framework;
global using Microsoft.Xna.Framework.Graphics;
global using Microsoft.Xna.Framework.Input;

try
{
    using var game = new Game1();
    Console.WriteLine("starting");
    game.Run();
}
catch (Exception ex)
{
    File.WriteAllText("crash.txt", ex.ToString());
}
