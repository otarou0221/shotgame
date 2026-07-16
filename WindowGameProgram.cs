using System.Windows.Forms;

namespace ShootingGame.Windows;

internal static class WindowGameProgram
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new GameForm());
    }
}
