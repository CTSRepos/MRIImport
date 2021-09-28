using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MRILib
{
    public class MRILog
    {
        public string UserId { get; set; }
        public string Db { get; set; }
        public string Page { get; set; }
        public void Information(string Message)
        {
            Write("INF", Message, "");
        }

        public void Error(string Message, string Error)
        {
            Write("ERR", Message, Error);
        }


        private void Write(string type, string Message, string Error)
        {
            string dirname = $"{AppDomain.CurrentDomain.BaseDirectory}Logs";
            if (!Directory.Exists(dirname))
            {
                DirectoryInfo dd = new DirectoryInfo(dirname);
                dd.Create();
            }
            string filename = $"{dirname}\\Log-{DateTime.Now.ToString("yyyy-MM-dd")}.txt";
            System.IO.File.AppendAllText(filename, $"[{DateTime.Now.ToString("yyyy-MM-dd hh:mm:ss tt")}] [{type}] [{UserId.PadRight(15, ' ')}] [{Db.PadRight(15, ' ')}] [{Page.PadRight(15, ' ')}] [{Message}] {Error} {Environment.NewLine}");
        }
    }
}
