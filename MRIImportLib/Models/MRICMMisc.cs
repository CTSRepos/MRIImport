using System;
using System.Reflection;

namespace MRILib.Models
{
    public class MRICMMisc :IMRITable
    {
        public string TableName { get { return "CMMISC"; } }
        public int LineNumber{ get; set; }
        public string UpdateQuery{ get; set; }
        public void SetProperty(string propertyName, string value, int row, int col)
        {
            Type myType = typeof(MRICMMisc);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string GetProperty(string propertyName)
        {
            var properties = typeof(MRICMMisc)
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (property.Name == propertyName && property.CanRead)
                    return property.GetValue(this, null).ToString();
            }

            throw new ArgumentException("Can't find property");
        }

        public string CMBATCHI{ get; set; } = "";
        public string ITEM{ get; set; } = "";
        public string BLDGID{ get; set; } = "";
        public string LEASID{ get; set; } = "";
        public string TRANDATE{ get; set; } = "";
        public string INCCAT{ get; set; } = "";
        public string SRCCODE{ get; set; } = "";
        public string DESCRPTN{ get; set; } = "";
        public string TRANAMT{ get; set; } = "";
        public string REFNMBR{ get; set; } = "";

    }
}
