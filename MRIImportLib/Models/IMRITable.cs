using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public interface IMRITable
    {
        public string TableName { get; }
        public string UpdateQuery { get; set; }
        public int LineNumber { get; set; }
        public string GetProperty(string propertyName);
        public void SetProperty(string propertyName, string value, int row, int col);
    }
}
