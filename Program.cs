class Program
{
    static void Main(string[] args)
    {
        using(Test game = new Test(1920, 1080))
        {
            game.Run();
        }
    }
}