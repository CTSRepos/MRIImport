using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MRILib.Models
{
    internal class XLSResult
    {
        public List<IMRITable> dataList = new List<IMRITable>();
        public int startRow;
    }
}
