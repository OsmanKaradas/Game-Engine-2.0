class Program
{
    static void Main(string[] args)
    {
        using(Game game = new Game(540, 360))
        {
            game.Run();
        }
    }
}