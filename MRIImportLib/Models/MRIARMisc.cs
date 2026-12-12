using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public class MRIARMisc : IMRITable
    {
        public string TableName { get { return "ARMISC"; } }

        public string GetProperty(string propertyName)
        {
            var properties = typeof(MRIARMisc)
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (property.Name == propertyName && property.CanRead)
                    return property.GetValue(this, null).ToString();
            }

            throw new ArgumentException("Can't find property");
        }

        public void SetProperty(string propertyName, string value, int row, int col)
        {
            Type myType = typeof(MRIARMisc);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string ACCOUNTID { get; set; }
        public string ENTITYID { get; set; }
        public string TRANDATE { get; set; }
        public string DESCRPTN { get; set; }
        public string TRANAMT { get; set; }
        public string ARINCCAT { get; set; }
        public string ARITEM { get; set; }
        public string UpdateQuery { get; set; }
        public int LineNumber { get; set; }

    }
}
