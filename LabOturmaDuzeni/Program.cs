using System;
using System.Windows.Forms;
using LabOturmaDuzeni.Forms;

namespace LabOturmaDuzeni
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Application.ThreadException += (sender, args) =>
            {
                MessageBox.Show(
                    "Beklenmeyen bir hata oluştu:\n\n" + args.Exception.Message,
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            Application.Run(new MainForm());
        }
    }
}
