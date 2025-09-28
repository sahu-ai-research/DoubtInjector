using DoubtInjector;
using System.Runtime.InteropServices;

namespace DoubtInjectorTest
{
    internal class Program
    {
        [DllImport("user32.dll")]
        static extern bool OpenClipboard(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool CloseClipboard();

        [DllImport("user32.dll")]
        static extern bool SetClipboardData(uint uFormat, IntPtr data);

        static void Main(string[] args)
        {
            var eliza = new Disruptor();

            while (true)
            {
                Console.WriteLine("\nPaste text to doubt (or 'exit'):");
                var input = Console.ReadLine();
                if (input == "exit") break;

                var doubt = eliza.GenerateDoubt(input);
                if (doubt != null)
                {
                    string doubtAnswer = $"Doubt: {doubt}\r\n" +
                                          "Reformulate message, %%SEND%% anyway, or %%ABORT%% to end conversation.";
                    ClipboardSupport.SetClipboardText(doubtAnswer);
                    Console.WriteLine(doubtAnswer);
                    Console.WriteLine("✓ Copied!");
                }
            }
        }
    }
}